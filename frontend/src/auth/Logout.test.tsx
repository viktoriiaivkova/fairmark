import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from '../App'
import en from '../i18n/en.json'
import i18n from '../i18n/i18n'
import { answer, stubApi } from '../test/api'
import type { Session } from './authApi'
import { createSessionStore } from './sessionStore'

const session: Session = {
  accessToken: { value: 'token', expiresAt: '2026-12-02T10:15:00Z' },
  user: {
    id: '1',
    firstName: 'Olena',
    lastName: 'Koval',
    email: 'olena@example.com',
    systemRole: 'student',
  },
}

const signedIn = () => Promise.resolve(answer(200, session))
const logoutButton = () => screen.findByRole('button', { name: en.userMenu.logout })

/** Opens the app as a user whose refresh cookie is still valid. */
function openSignedIn() {
  render(
    <MemoryRouter>
      <App />
    </MemoryRouter>,
  )
}

describe('Log out', () => {
  beforeEach(async () => {
    await i18n.changeLanguage('en')
  })

  it('is offered to a signed-in user in the header (FM-29 AC-1)', async () => {
    stubApi(signedIn)

    openSignedIn()

    expect(await logoutButton()).toBeInTheDocument()
    expect(screen.getByRole('navigation', { name: en.userMenu.label })).toHaveTextContent(
      'Olena Koval',
    )
  })

  it('is not offered to a guest', async () => {
    openSignedIn()

    await screen.findByRole('heading', { name: en.login.title })
    expect(screen.queryByRole('button', { name: en.userMenu.logout })).not.toBeInTheDocument()
  })

  it('ends the session and opens Login without the "expired" message (FM-29 AC-2)', async () => {
    const api = stubApi(signedIn)
    api.mockResolvedValue(new Response(null, { status: 204 }))
    const user = userEvent.setup()
    openSignedIn()

    await user.click(await logoutButton())

    expect(await screen.findByRole('heading', { name: en.login.title })).toBeInTheDocument()
    expect(screen.queryByText(en.login.sessionExpired)).not.toBeInTheDocument()
    const [url, request] = api.mock.calls[0]
    expect(url).toBe('/api/auth/logout')
    expect(request?.method).toBe('POST')
    expect(localStorage.getItem('fairmark.hadSession')).toBeNull()
  })

  it('still logs out on this device when the API cannot be reached', async () => {
    const api = stubApi(signedIn)
    api.mockRejectedValue(new TypeError('Failed to fetch'))
    const user = userEvent.setup()
    openSignedIn()

    await user.click(await logoutButton())

    expect(await screen.findByRole('heading', { name: en.login.title })).toBeInTheDocument()
  })
})

describe('Log out in several tabs', () => {
  it('logs the user out in the other tabs of the browser too (FM-29 AC-4)', async () => {
    const api = stubApi(signedIn)
    api.mockResolvedValue(new Response(null, { status: 204 }))
    // Two stores stand for two tabs; BroadcastChannel connects them as it connects tabs.
    const thisTab = createSessionStore()
    const otherTab = createSessionStore()
    const disconnect = [thisTab.connect(), otherTab.connect()]
    await Promise.all([thisTab.restore(), otherTab.restore()])

    try {
      await thisTab.signOut()

      await vi.waitFor(() => expect(otherTab.getState().status).toBe('signedOut'))
      expect(otherTab.getState()).toMatchObject({ session: null, sessionExpired: false })
    } finally {
      disconnect.forEach((stop) => stop())
    }
  })
})
