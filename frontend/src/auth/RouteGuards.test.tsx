import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { MemoryRouter, Route, Routes } from 'react-router'
import type { Session } from './authApi'
import { GuestOnly, RequireSession } from './RouteGuards'
import { SessionContext } from './sessionContext'

const session: Session = {
  accessToken: { value: 'token', expiresAt: '2026-12-02T10:15:00Z' },
  user: {
    id: '1',
    firstName: 'Olena',
    lastName: 'Koval',
    email: 'o@example.com',
    systemRole: 'student',
  },
}

function openAt(path: string, current: Session | null) {
  render(
    <SessionContext.Provider
      value={{
        session: current,
        sessionExpired: false,
        signIn: vi.fn(),
        signOut: vi.fn(),
        authorizedRequest: vi.fn(),
      }}
    >
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route element={<GuestOnly />}>
            <Route path="/login" element={<p>Login page</p>} />
            <Route path="/register" element={<p>Register page</p>} />
          </Route>
          <Route element={<RequireSession />}>
            <Route path="/" element={<p>Home page</p>} />
          </Route>
        </Routes>
      </MemoryRouter>
    </SessionContext.Provider>,
  )
}

describe('Route guards', () => {
  it('send a guest from a protected page to Login (FM-27 AC-5)', () => {
    openAt('/', null)

    expect(screen.getByText('Login page')).toBeInTheDocument()
  })

  it.each(['/login', '/register'])(
    'send a logged-in user from %s to the home page (FM-27 AC-6)',
    (path) => {
      openAt(path, session)

      expect(screen.getByText('Home page')).toBeInTheDocument()
    },
  )

  it('let a logged-in user open a protected page', () => {
    openAt('/', session)

    expect(screen.getByText('Home page')).toBeInTheDocument()
  })
})
