import { ApiError, type JsonRequest, requestJson } from '../api/client'
import { logout, refresh, type Session } from './authApi'

export interface SessionState {
  /** restoring: the app has just opened and asks the API whether a session exists. */
  status: 'restoring' | 'signedIn' | 'signedOut'
  /** null unless signed in. The access token lives only here, in memory (Architecture Overview). */
  session: Session | null
  /** The user was signed in, but the session could not be renewed (FM-28 AC-4). */
  sessionExpired: boolean
}

export interface SessionStore {
  getState(): SessionState
  subscribe(listener: () => void): () => void
  /** Asks the API for a new access token with the refresh cookie. Called once when the app opens. */
  restore(): Promise<void>
  signIn(session: Session): void
  /**
   * Logs out in this browser (FM-29): the API ends the session, and every open tab of the app
   * forgets the user (AC-4).
   */
  signOut(): Promise<void>
  /** Starts listening to the other tabs. Returns the function that stops it. */
  connect(): () => void
  /**
   * A request in the name of the signed-in user. If the access token has run out (401), the session is
   * renewed once and the request is repeated, so the user does not notice (FM-28 AC-3).
   */
  authorizedRequest<TResponse>(
    url: string,
    request?: Omit<JsonRequest, 'accessToken'>,
  ): Promise<TResponse>
}

// Not a secret: only remembers that this browser had a session, so that a failed renewal
// can say "your session has expired" instead of showing Login without a word.
const hadSessionKey = 'fairmark.hadSession'

// Tabs of the same browser and origin talk over this channel (FM-29 AC-4).
const channelName = 'fairmark.session'
const signedOutMessage = 'signedOut'

function rememberSession(had: boolean) {
  try {
    if (had) localStorage.setItem(hadSessionKey, '1')
    else localStorage.removeItem(hadSessionKey)
  } catch {
    // The browser forbids localStorage: only the message after expiry is lost.
  }
}

function hadSession(): boolean {
  try {
    return localStorage.getItem(hadSessionKey) === '1'
  } catch {
    return false
  }
}

export function createSessionStore(): SessionStore {
  let state: SessionState = { status: 'restoring', session: null, sessionExpired: false }
  const listeners = new Set<() => void>()
  // One renewal at a time: requests that fail together wait for the same answer.
  // The API also accepts a just-replaced token for a short time, for other tabs (FM-28 AC-5).
  let renewal: Promise<Session | null> | null = null

  function setState(next: Partial<SessionState>) {
    state = { ...state, ...next }
    listeners.forEach((listener) => listener())
  }

  function signIn(session: Session) {
    rememberSession(true)
    setState({ status: 'signedIn', session, sessionExpired: false })
  }

  function signOutBecauseExpired() {
    const expired = hadSession()
    rememberSession(false)
    setState({ status: 'signedOut', session: null, sessionExpired: expired })
  }

  function forget() {
    rememberSession(false)
    setState({ status: 'signedOut', session: null, sessionExpired: false })
  }

  function tellOtherTabs(message: string) {
    // Older browsers have no BroadcastChannel: other tabs then notice at their next request,
    // when the API refuses to renew the session.
    if (typeof BroadcastChannel === 'undefined') return
    const channel = new BroadcastChannel(channelName)
    channel.postMessage(message)
    channel.close()
  }

  function renew(): Promise<Session | null> {
    renewal ??= refresh()
      .then((session) => {
        signIn(session)
        return session
      })
      .catch((error: unknown) => {
        if (error instanceof ApiError && error.status === 401) {
          signOutBecauseExpired()
          return null
        }
        throw error
      })
      .finally(() => {
        renewal = null
      })
    return renewal
  }

  return {
    getState: () => state,

    subscribe(listener) {
      listeners.add(listener)
      return () => listeners.delete(listener)
    },

    async restore() {
      try {
        await renew()
      } catch {
        // The API cannot be reached: show Login; the user can try again from there.
        if (state.status === 'restoring') setState({ status: 'signedOut' })
      }
    },

    signIn,

    async signOut() {
      try {
        await logout()
      } catch {
        // The API cannot be reached. The user still leaves this device; the cookie may stay
        // until it expires, but the access token is gone from memory.
      } finally {
        forget()
        tellOtherTabs(signedOutMessage)
      }
    },

    connect() {
      if (typeof BroadcastChannel === 'undefined') return () => {}
      // A channel does not receive its own messages, only those of other tabs.
      const channel = new BroadcastChannel(channelName)
      channel.onmessage = (event: MessageEvent) => {
        if (event.data === signedOutMessage && state.status === 'signedIn') forget()
      }
      return () => channel.close()
    },

    async authorizedRequest<TResponse>(
      url: string,
      request: Omit<JsonRequest, 'accessToken'> = {},
    ) {
      const send = (accessToken: string | undefined) =>
        requestJson<TResponse>(url, { ...request, accessToken })

      try {
        return await send(state.session?.accessToken.value)
      } catch (error) {
        if (!(error instanceof ApiError && error.status === 401)) throw error
      }

      const renewed = await renew()
      if (!renewed) throw new ApiError(401, 'session_expired', {})
      return send(renewed.accessToken.value)
    },
  }
}
