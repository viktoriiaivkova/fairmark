import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from '../App'
import en from '../i18n/en.json'
import i18n from '../i18n/i18n'

const fetchMock = vi.fn<typeof fetch>()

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

function answer(status: number, body: unknown) {
  return new Response(JSON.stringify(body), { status })
}

const email = () => screen.getByLabelText(en.login.email)
const password = () => screen.getByLabelText(en.login.password)
const submit = () => screen.getByRole('button', { name: en.login.submit })

/** Opens the Login page and fills it in. An empty text leaves the field empty. */
async function openAndFill(emailText = 'olena@example.com', passwordText = 'test-password') {
  const user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={['/login']}>
      <App />
    </MemoryRouter>,
  )
  await user.click(email())
  if (emailText !== '') await user.paste(emailText)
  await user.click(password())
  if (passwordText !== '') await user.paste(passwordText)
  return user
}

describe('Login page', () => {
  beforeEach(async () => {
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
    await i18n.changeLanguage('en')
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('logs the user in and opens the home page', async () => {
    fetchMock.mockResolvedValue(answer(200, session))
    const user = await openAndFill('  Olena@Example.com ', ' pass word ')

    await user.click(submit())

    expect(await screen.findByText('Hello, Olena Koval!')).toBeInTheDocument()
    const [url, request] = fetchMock.mock.calls[0]
    expect(url).toBe('/api/auth/login')
    expect(request?.method).toBe('POST')
    // AC-1: the email is trimmed (the API ignores its letter case); the password is not changed.
    expect(JSON.parse(request?.body as string)).toEqual({
      email: 'Olena@Example.com',
      password: ' pass word ',
    })
  })

  it('shows one message for a wrong email or password and keeps the email', async () => {
    fetchMock.mockResolvedValue(answer(401, { status: 401, code: 'invalid_credentials' }))
    const user = await openAndFill()

    await user.click(submit())

    expect(await screen.findByText('Incorrect email or password')).toBeInTheDocument()
    expect(email()).toHaveValue('olena@example.com')
    expect(password()).toHaveValue('')
  })

  it('tells a blocked user to contact the administrator', async () => {
    fetchMock.mockResolvedValue(answer(403, { status: 403, code: 'account_blocked' }))
    const user = await openAndFill()

    await user.click(submit())

    expect(
      await screen.findByText('Your account is blocked. Contact the administrator.'),
    ).toBeInTheDocument()
  })

  it.each([
    ['email', '', 'test-password'],
    ['email', '   ', 'test-password'],
    ['password', 'olena@example.com', ''],
  ] as const)('requires the %s without sending the form', async (name, emailText, passwordText) => {
    const user = await openAndFill(emailText, passwordText)

    await user.click(submit())

    const input = name === 'email' ? email() : password()
    expect(input).toHaveAccessibleDescription(en.errors.required)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each([
    ['cannot be reached', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['fails', () => Promise.resolve(answer(500, { code: 'internal_error' }))],
  ])('asks to try again when the API %s', async (_, respond) => {
    fetchMock.mockImplementation(respond)
    const user = await openAndFill()

    await user.click(submit())

    expect(await screen.findByText(en.errors.unexpected)).toBeInTheDocument()
    expect(submit()).toBeEnabled()
  })

  it('cannot be sent twice', async () => {
    let finish: (response: Response) => void = () => {}
    fetchMock.mockReturnValue(new Promise<Response>((resolve) => (finish = resolve)))
    const user = await openAndFill()

    await user.click(submit())

    expect(submit()).toBeDisabled()
    await user.type(email(), '{Enter}')
    expect(fetchMock).toHaveBeenCalledOnce()

    finish(answer(200, session))
    expect(await screen.findByText('Hello, Olena Koval!')).toBeInTheDocument()
  })
})
