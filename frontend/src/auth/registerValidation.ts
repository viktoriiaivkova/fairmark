import type { RegisterData } from './authApi'

export type RegisterField = keyof RegisterData

/** One error code per invalid field. */
export type RegisterErrors = Partial<Record<RegisterField, string>>

// The same rules as in RegisterRequest.cs. The API checks them again.
const nameMaxLength = 100
const emailMaxLength = 254
const passwordMinLength = 8
const passwordMaxLength = 128
const emailPattern = /^[^\s@\p{C}]+@[^\s@.\p{C}]+(\.[^\s@.\p{C}]+)+$/u

/** Removes the spaces around the names and the email. The password is kept exactly as typed. */
export function trimRegisterData(data: RegisterData): RegisterData {
  return {
    firstName: data.firstName.trim(),
    lastName: data.lastName.trim(),
    email: data.email.trim(),
    password: data.password,
  }
}

/** Checks data that is already trimmed. */
export function validateRegisterData(data: RegisterData): RegisterErrors {
  const errors: RegisterErrors = {}

  const firstNameError = checkText(data.firstName, nameMaxLength)
  if (firstNameError) errors.firstName = firstNameError

  const lastNameError = checkText(data.lastName, nameMaxLength)
  if (lastNameError) errors.lastName = lastNameError

  const emailError =
    checkText(data.email, emailMaxLength) ??
    (emailPattern.test(data.email) ? undefined : 'email_invalid')
  if (emailError) errors.email = emailError

  if (data.password === '') {
    errors.password = 'required'
  } else if (data.password.length < passwordMinLength || data.password.length > passwordMaxLength) {
    errors.password = 'password_length'
  }

  return errors
}

function checkText(text: string, maxLength: number): string | undefined {
  if (text === '') return 'required'
  if (text.length > maxLength) return 'too_long'
  return undefined
}
