import uk from './uk.json'

type ErrorCode = keyof typeof uk.errors

function isErrorCode(code: string): code is ErrorCode {
  return Object.hasOwn(uk.errors, code)
}

/** Translation key of an error code. An unknown code gets a general message. */
export function errorKey(code: string): `errors.${ErrorCode}` {
  return isErrorCode(code) ? `errors.${code}` : 'errors.unexpected'
}
