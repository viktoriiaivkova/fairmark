import { type FormEvent, type HTMLAttributes, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { Link, useNavigate } from 'react-router'
import { ApiError } from '../api/client'
import { errorKey } from '../i18n/errorKey'
import { register } from './authApi'
import {
  type RegisterErrors,
  type RegisterField,
  trimRegisterData,
  validateRegisterData,
} from './registerValidation'
import { useSession } from './sessionContext'

interface FieldSettings {
  name: RegisterField
  type: 'text' | 'password'
  autoComplete: string
  inputMode?: HTMLAttributes<HTMLInputElement>['inputMode']
}

// The email is type="text": with type="email" the browser may change what the user typed.
const fields: FieldSettings[] = [
  { name: 'firstName', type: 'text', autoComplete: 'given-name' },
  { name: 'lastName', type: 'text', autoComplete: 'family-name' },
  { name: 'email', type: 'text', autoComplete: 'email', inputMode: 'email' },
  { name: 'password', type: 'password', autoComplete: 'new-password' },
]

const emptyForm = { firstName: '', lastName: '', email: '', password: '' }

function RegisterPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { setSession } = useSession()
  const [form, setForm] = useState(emptyForm)
  // Codes, not texts: when the language changes, the errors are translated again.
  const [errors, setErrors] = useState<RegisterErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [isSending, setIsSending] = useState(false)

  function showErrors(fieldErrors: RegisterErrors, generalError: string | null) {
    setErrors(fieldErrors)
    setFormError(generalError)
    // FM-26 AC-5: everything is kept except the password.
    setForm((current) => ({ ...current, password: '' }))
  }

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()

    const data = trimRegisterData(form)
    const invalid = validateRegisterData(data)
    if (Object.keys(invalid).length > 0) {
      showErrors(invalid, null)
      return
    }

    setErrors({})
    setFormError(null)
    setIsSending(true)
    try {
      setSession(await register(data))
      await navigate('/')
    } catch (error) {
      const fieldErrors = toFieldErrors(error)
      showErrors(fieldErrors, Object.keys(fieldErrors).length === 0 ? 'unexpected' : null)
    } finally {
      setIsSending(false)
    }
  }

  return (
    <main>
      <h1>{t('register.title')}</h1>
      <form noValidate onSubmit={(event) => void handleSubmit(event)}>
        {fields.map(({ name, ...input }) => {
          const error = errors[name]
          return (
            <p key={name}>
              <label htmlFor={name}>{t(`register.${name}`)}</label>{' '}
              <input
                {...input}
                id={name}
                name={name}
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
        })}
        {formError && <p role="alert">{t(errorKey(formError))}</p>}
        <button type="submit" disabled={isSending}>
          {t('register.submit')}
        </button>
      </form>
      <p>
        {t('register.haveAccount')} <Link to="/login">{t('register.login')}</Link>
      </p>
    </main>
  )
}

/** Errors that belong to a field of the form. Empty if the problem is something else. */
function toFieldErrors(error: unknown): RegisterErrors {
  if (!(error instanceof ApiError)) return {}
  if (error.code === 'email_taken') return { email: 'email_taken' }

  const result: RegisterErrors = {}
  for (const { name } of fields) {
    const code = error.fieldErrors[name]?.[0]
    if (code) result[name] = code
  }
  return result
}

export default RegisterPage
