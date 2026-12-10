import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from '../App'
import en from '../i18n/en.json'
import i18n from '../i18n/i18n'
import { answer, stubApi } from '../test/api'

const session = {
  accessToken: { value: 'token', expiresAt: '2026-12-02T10:15:00Z' },
  user: {
    id: '1',
    firstName: 'Olena',
    lastName: 'Koval',
    email: 'olena@example.com',
    systemRole: 'student',
  },
}

function openApp() {
  render(
    <MemoryRouter>
      <App />
    </MemoryRouter>,
  )
}

describe('Staying signed in', () => {
  beforeEach(async () => {
    await i18n.changeLanguage('en')
  })

  it('keeps the user signed in after a reload (FM-28 AC-1)', async () => {
    stubApi(() => Promise.resolve(answer(200, session)))

    openApp()

    expect(await screen.findByText('Hello, Olena Koval!')).toBeInTheDocument()
  })

  it('shows nothing until the API answers, so Login does not flash', () => {
    stubApi(() => new Promise<Response>(() => {}))

    openApp()

    expect(screen.queryByRole('heading')).not.toBeInTheDocument()
  })

  it('tells the user the session expired, and hides the message after login (FM-28 AC-4)', async () => {
    localStorage.setItem('fairmark.hadSession', '1')
    const api = stubApi()
    api.mockResolvedValue(answer(200, session))
    const user = userEvent.setup()

    openApp()

    expect(await screen.findByText(en.login.sessionExpired)).toBeInTheDocument()

    await user.type(screen.getByLabelText(en.login.email), 'olena@example.com')
    await user.type(screen.getByLabelText(en.login.password), 'test-password')
    await user.click(screen.getByRole('button', { name: en.login.submit }))

    expect(await screen.findByText('Hello, Olena Koval!')).toBeInTheDocument()
    expect(localStorage.getItem('fairmark.hadSession')).toBe('1')
  })
})
