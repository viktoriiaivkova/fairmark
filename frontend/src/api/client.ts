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

/**
 * Sends JSON and returns the JSON answer.
 * Throws ApiError if the API reports an error, and another error if it cannot be reached.
 */
export async function postJson<TResponse>(url: string, body: unknown): Promise<TResponse> {
  const response = await fetch(url, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
    body: JSON.stringify(body),
  })

  if (!response.ok) {
    const problem = await readProblem(response)
    throw new ApiError(response.status, problem.code, problem.errors ?? {})
  }

  return (await response.json()) as TResponse
}

async function readProblem(response: Response): Promise<ProblemDetails> {
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    // Not JSON: for example, the dev server answers this way when the API is not running.
    return {}
  }
}
