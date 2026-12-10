import { beforeEach, describe, expect, it } from 'vitest'
import { ApiError } from '../api/client'
import { answer, stubApi } from '../test/api'
import type { Session } from './authApi'
import { createSessionStore } from './sessionStore'

function sessionWithToken(token: string): Session {
  return {
    accessToken: { value: token, expiresAt: '2026-12-02T10:15:00Z' },
    user: {
      id: '1',
      firstName: 'Olena',
      lastName: 'Koval',
      email: 'olena@example.com',
      systemRole: 'student',
    },
  }
}

const renewed = () => Promise.resolve(answer(200, sessionWithToken('new-token')))
const expired = () => Promise.resolve(answer(401, { status: 401, code: 'session_expired' }))
const unauthorized = () => Promise.resolve(answer(401, { status: 401 }))

function authorizationOf(init: RequestInit | undefined) {
  return (init?.headers as Record<string, string>).Authorization
}

describe('Session store', () => {
  beforeEach(() => {
    localStorage.clear()
  })

  describe('restore', () => {
    it('signs in with the refresh cookie (FM-28 AC-1)', async () => {
      stubApi(renewed)
      const store = createSessionStore()

      await store.restore()

      expect(store.getState()).toMatchObject({ status: 'signedIn', sessionExpired: false })
      expect(store.getState().session?.accessToken.value).toBe('new-token')
    })

    it('treats a visitor without a session as a guest, without a message', async () => {
      stubApi(expired)
      const store = createSessionStore()

      await store.restore()

      expect(store.getState()).toMatchObject({ status: 'signedOut', sessionExpired: false })
    })

    it('says the session expired if this browser had one (FM-28 AC-4)', async () => {
      stubApi(renewed)
      const first = createSessionStore()
      await first.restore()

      // A week later the browser opens again, and the API no longer accepts the cookie.
      stubApi(expired)
      const later = createSessionStore()
      await later.restore()

      expect(later.getState()).toMatchObject({ status: 'signedOut', sessionExpired: true })
    })

    it('shows Login when the API cannot be reached', async () => {
      stubApi(() => Promise.reject(new TypeError('Failed to fetch')))
      const store = createSessionStore()

      await store.restore()

      expect(store.getState()).toMatchObject({ status: 'signedOut', sessionExpired: false })
    })

    it('asks the API only once when called twice at the same time', async () => {
      const api = stubApi(renewed)
      const store = createSessionStore()

      await Promise.all([store.restore(), store.restore()])

      expect(api.refresh).toHaveBeenCalledOnce()
    })
  })

  describe('authorizedRequest', () => {
    it('sends the access token', async () => {
      const api = stubApi()
      api.mockResolvedValue(answer(200, { ok: true }))
      const store = createSessionStore()
      store.signIn(sessionWithToken('token'))

      expect(await store.authorizedRequest('/api/users/me')).toEqual({ ok: true })
      expect(authorizationOf(api.mock.calls[0][1])).toBe('Bearer token')
    })

    it('renews an expired access token and repeats the request unnoticed (FM-28 AC-3)', async () => {
      const api = stubApi(renewed)
      api.mockImplementation((_, init) =>
        authorizationOf(init) === 'Bearer new-token'
          ? Promise.resolve(answer(200, { ok: true }))
          : unauthorized(),
      )
      const store = createSessionStore()
      store.signIn(sessionWithToken('old-token'))

      const result = await store.authorizedRequest('/api/things', {
        method: 'POST',
        body: { a: 1 },
      })

      expect(result).toEqual({ ok: true })
      expect(api).toHaveBeenCalledTimes(2)
      expect(api.mock.calls[1][1]?.body).toBe('{"a":1}')
      expect(store.getState().session?.accessToken.value).toBe('new-token')
    })

    it('renews once for several requests that fail together', async () => {
      const api = stubApi(renewed)
      api.mockImplementation((_, init) =>
        authorizationOf(init) === 'Bearer new-token'
          ? Promise.resolve(answer(200, {}))
          : unauthorized(),
      )
      const store = createSessionStore()
      store.signIn(sessionWithToken('old-token'))

      await Promise.all([store.authorizedRequest('/api/a'), store.authorizedRequest('/api/b')])

      expect(api.refresh).toHaveBeenCalledOnce()
    })

    it('signs the user out with a message when the session cannot be renewed (FM-28 AC-4)', async () => {
      const api = stubApi(expired)
      api.mockImplementation(unauthorized)
      const store = createSessionStore()
      store.signIn(sessionWithToken('old-token'))

      const error = await store.authorizedRequest('/api/things').catch((e: unknown) => e)

      expect(error).toBeInstanceOf(ApiError)
      expect((error as ApiError).code).toBe('session_expired')
      expect(store.getState()).toMatchObject({
        status: 'signedOut',
        session: null,
        sessionExpired: true,
      })
    })

    it('does not renew on other errors', async () => {
      const api = stubApi(renewed)
      api.mockResolvedValue(answer(403, { status: 403, code: 'forbidden' }))
      const store = createSessionStore()
      store.signIn(sessionWithToken('token'))

      await expect(store.authorizedRequest('/api/things')).rejects.toBeInstanceOf(ApiError)
      expect(api.refresh).not.toHaveBeenCalled()
    })
  })
})
