import { type FormEvent, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { errorKey } from '../i18n/errorKey'
import { login, type LoginData } from './authApi'
import { useSession } from './sessionContext'

type LoginField = keyof LoginData

const emptyForm: LoginData = { email: '', password: '' }

// Answers of the API that are shown above the button, not next to a field (FM-27 AC-2, AC-3).
const formErrorCodes = ['invalid_credentials', 'account_blocked']

function LoginPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { signIn, sessionExpired } = useSession()
  const [form, setForm] = useState(emptyForm)
  // Codes, not texts: when the language changes, the errors are translated again.
  const [errors, setErrors] = useState<Partial<Record<LoginField, string>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [isSending, setIsSending] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()

    // AC-1: the email is trimmed; the password is sent exactly as typed.
    const data = { email: form.email.trim(), password: form.password }
    const missing: Partial<Record<LoginField, string>> = {}
    if (data.email === '') missing.email = 'required'
    if (data.password === '') missing.password = 'required'

    setErrors(missing)
    setFormError(null)
    if (Object.keys(missing).length > 0) return

    setIsSending(true)
    try {
      signIn(await login(data))
      await navigate('/') // AC-4
    } catch (error) {
      const code = error instanceof ApiError ? error.code : undefined
      setFormError(code && formErrorCodes.includes(code) ? code : 'unexpected')
      setForm((current) => ({ ...current, password: '' }))
    } finally {
      setIsSending(false)
    }
  }

  function renderField(name: LoginField, type: string, autoComplete: string) {
    const error = errors[name]
    return (
      <p>
        <label htmlFor={name}>{t(`login.${name}`)}</label>{' '}
        <input
          id={name}
          name={name}
          type={type}
          autoComplete={autoComplete}
          inputMode={name === 'email' ? 'email' : undefined}
          required
          value={form[name]}
          onChange={(event) => setForm({ ...form, [name]: event.target.value })}
          aria-invalid={error !== undefined}
          aria-describedby={error && `${name}-error`}
        />{' '}
        {error && (
          <span id={`${name}-error`} role="alert">
            {t(errorKey(error))}
          </span>
        )}
      </p>
    )
  }

  return (
    <main>
      <h1>{t('login.title')}</h1>
      {/* FM-28 AC-4. Hidden after an error, so only one message is shown at a time. */}
      {sessionExpired && !formError && <p role="status">{t('login.sessionExpired')}</p>}
      <form noValidate onSubmit={(event) => void handleSubmit(event)}>
        {/* type="text": with type="email" the browser may change what the user typed. */}
        {renderField('email', 'text', 'email')}
        {renderField('password', 'password', 'current-password')}
        {formError && <p role="alert">{t(errorKey(formError))}</p>}
        <button type="submit" disabled={isSending}>
          {t('login.submit')}
        </button>
      </form>
      <p>
        {t('login.noAccount')} <Link to="/register">{t('login.register')}</Link>
      </p>
    </main>
  )
}

export default LoginPage
