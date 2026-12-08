import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from '../App'
import en from '../i18n/en.json'
import i18n from '../i18n/i18n'
import uk from '../i18n/uk.json'

const fetchMock = vi.fn<typeof fetch>()

const valid = {
  firstName: 'Olena',
  lastName: 'Koval',
  email: 'olena@example.com',
  password: 'test-password',
}

const session = {
  accessToken: { value: 'token', expiresAt: '2026-12-02T10:15:00Z' },
  user: {
    id: '1',
    firstName: 'Olena',
    lastName: 'Koval',
    email: valid.email,
    systemRole: 'student',
  },
}

function answer(status: number, body: unknown) {
  return new Response(JSON.stringify(body), { status })
}

function field(name: keyof typeof valid) {
  return screen.getByLabelText(en.register[name])
}

/** Opens the Register page and fills it in. An empty text leaves the field empty. */
async function openAndFill(changes: Partial<typeof valid> = {}) {
  const user = userEvent.setup()
  render(
    <MemoryRouter initialEntries={['/register']}>
      <App />
    </MemoryRouter>,
  )
  const values = { ...valid, ...changes }
  for (const name of Object.keys(values) as (keyof typeof valid)[]) {
    await user.click(field(name))
    if (values[name] !== '') await user.paste(values[name])
  }
  return user
}

const submit = () => screen.getByRole('button', { name: en.register.submit })

describe('Register page', () => {
  beforeEach(async () => {
    fetchMock.mockReset()
    vi.stubGlobal('fetch', fetchMock)
    await i18n.changeLanguage('en')
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('opens from the Login page and links back to it', async () => {
    const user = userEvent.setup()
    render(
      <MemoryRouter initialEntries={['/login']}>
        <App />
      </MemoryRouter>,
    )

    await user.click(screen.getByRole('link', { name: en.login.register }))
    expect(screen.getByRole('heading', { name: en.register.title })).toBeInTheDocument()

    await user.click(screen.getByRole('link', { name: en.register.login }))
    expect(screen.getByRole('heading', { name: en.login.title })).toBeInTheDocument()
  })

  it('logs the new user in and opens the home page', async () => {
    fetchMock.mockResolvedValue(answer(201, session))
    const user = await openAndFill({ email: '  olena@example.com ', password: ' pass word ' })

    await user.click(submit())

    expect(await screen.findByText('Hello, Olena Koval!')).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: en.register.title })).not.toBeInTheDocument()
    const [url, request] = fetchMock.mock.calls[0]
    expect(url).toBe('/api/auth/register')
    expect(request?.method).toBe('POST')
    // The email is trimmed, the password is not.
    expect(JSON.parse(request?.body as string)).toEqual({ ...valid, password: ' pass word ' })
  })

  it.each([
    ['firstName', '', en.errors.required],
    ['firstName', '   ', en.errors.required],
    ['firstName', 'a'.repeat(101), en.errors.too_long],
    ['lastName', '', en.errors.required],
    ['lastName', 'a'.repeat(101), en.errors.too_long],
    ['email', '', en.errors.required],
    ['email', 'olena', en.errors.email_invalid],
    ['email', 'olena@example', en.errors.email_invalid],
    ['email', 'ole na@example.com', en.errors.email_invalid],
    ['email', `${'a'.repeat(250)}@example.com`, en.errors.too_long],
    ['password', '', en.errors.required],
    ['password', '1234567', en.errors.password_length],
    ['password', 'a'.repeat(129), en.errors.password_length],
  ] as const)('rejects %s "%s" without sending it', async (name, value, message) => {
    const user = await openAndFill({ [name]: value })

    await user.click(submit())

    expect(field(name)).toHaveAccessibleDescription(message)
    expect(screen.getAllByRole('alert')).toHaveLength(1)
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each([
    ['firstName', 'a'.repeat(100)],
    ['lastName', 'a'.repeat(100)],
    ['password', 'a'.repeat(8)],
    ['password', 'a'.repeat(128)],
  ] as const)('accepts %s "%s"', async (name, value) => {
    fetchMock.mockResolvedValue(answer(201, session))
    const user = await openAndFill({ [name]: value })

    await user.click(submit())

    expect(fetchMock).toHaveBeenCalledOnce()
  })

  it('keeps the entered values after an error, except the password', async () => {
    const user = await openAndFill({ email: 'olena' })

    await user.click(submit())

    expect(field('firstName')).toHaveValue('Olena')
    expect(field('lastName')).toHaveValue('Koval')
    expect(field('email')).toHaveValue('olena')
    expect(field('password')).toHaveValue('')
  })

  it('shows next to the email that it is taken', async () => {
    fetchMock.mockResolvedValue(answer(409, { status: 409, code: 'email_taken' }))
    const user = await openAndFill()

    await user.click(submit())

    expect(await screen.findByText('An account with this email already exists')).toBeInTheDocument()
    expect(field('email')).toHaveAccessibleDescription(en.errors.email_taken)
    expect(field('email')).toHaveValue(valid.email)
    expect(field('password')).toHaveValue('')
  })

  it('shows field errors found by the API', async () => {
    fetchMock.mockResolvedValue(answer(400, { errors: { email: ['email_invalid'] } }))
    const user = await openAndFill()

    await user.click(submit())

    expect(await screen.findByText(en.errors.email_invalid)).toBeInTheDocument()
    expect(field('email')).toHaveAccessibleDescription(en.errors.email_invalid)
  })

  it('translates shown errors when the language changes', async () => {
    const user = await openAndFill({ email: 'olena' })
    await user.click(submit())

    await user.click(screen.getByRole('button', { name: 'UA' }))

    expect(screen.getByText(uk.errors.email_invalid)).toBeInTheDocument()
  })

  it.each([
    ['cannot be reached', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['fails', () => Promise.resolve(answer(500, { code: 'internal_error' }))],
    ['answers with something else', () => Promise.resolve(new Response('', { status: 502 }))],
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
    await user.type(field('firstName'), '{Enter}')
    expect(fetchMock).toHaveBeenCalledOnce()

    finish(answer(201, session))
    expect(await screen.findByText('Hello, Olena Koval!')).toBeInTheDocument()
  })
})
