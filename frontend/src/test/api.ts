import { vi } from 'vitest'

/** A JSON answer of the fake API. */
export function answer(status: number, body: unknown) {
  return new Response(JSON.stringify(body), { status })
}

/** No session yet: what the API says to a guest who opens the app. */
export const noSession = () =>
  Promise.resolve(answer(401, { status: 401, code: 'session_expired' }))

/**
 * Replaces fetch. Every app start asks /api/auth/refresh first; by default it answers "no session",
 * pass `refresh` to change that. All other requests go to the returned mock, so a test sees
 * only the requests it is about.
 */
export function stubApi(refresh: () => Promise<Response> = noSession) {
  const api = vi.fn<(url: string, init?: RequestInit) => Promise<Response>>()
  const refreshMock = vi.fn(refresh)
  vi.stubGlobal(
    'fetch',
    vi.fn<typeof fetch>((input, init) =>
      String(input) === '/api/auth/refresh' ? refreshMock() : api(String(input), init),
    ),
  )
  return Object.assign(api, { refresh: refreshMock })
}
