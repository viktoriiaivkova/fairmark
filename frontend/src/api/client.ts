/** Errors per field, for example { email: ["email_invalid"] }. */
export type FieldErrors = Record<string, string[]>

/** The API answered with an error. Codes are translated by the interface (ADR-002). */
export class ApiError extends Error {
  readonly status: number
  readonly code: string | undefined
  readonly fieldErrors: FieldErrors

  constructor(status: number, code: string | undefined, fieldErrors: FieldErrors) {
    super(`The API answered with ${status}`)
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
  }
}

interface ProblemDetails {
  code?: string
  errors?: FieldErrors
}

export interface JsonRequest {
  method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'
  body?: unknown
  /** The access token for the Authorization header. */
  accessToken?: string
}

/**
 * Sends a request and returns the JSON answer (undefined for an empty one).
 * Throws ApiError if the API reports an error, and another error if it cannot be reached.
 * Cookies go with the request automatically: the web app and the API share one origin.
 */
export async function requestJson<TResponse>(
  url: string,
  { method = 'GET', body, accessToken }: JsonRequest = {},
): Promise<TResponse> {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`

  const response = await fetch(url, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (!response.ok) {
    const problem = await readProblem(response)
    throw new ApiError(response.status, problem.code, problem.errors ?? {})
  }

  const text = await response.text()
  return (text === '' ? undefined : JSON.parse(text)) as TResponse
}

/** Sends JSON with POST and returns the JSON answer. */
export function postJson<TResponse>(url: string, body?: unknown): Promise<TResponse> {
  return requestJson<TResponse>(url, { method: 'POST', body })
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    // Not JSON: for example, the dev server answers this way when the API is not running.
    return {}
  }
}
