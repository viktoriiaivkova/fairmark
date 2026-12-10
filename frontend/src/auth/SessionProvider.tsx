import { type ReactNode, useEffect, useState, useSyncExternalStore } from 'react'
import { SessionContext } from './sessionContext'
import { createSessionStore } from './sessionStore'

/**
 * Gives the pages the logged-in user and the access token (in memory only, Architecture Overview).
 * When the app opens, it first asks the API to renew the session with the refresh cookie,
 * so a reload or a reopened browser keeps the user signed in (FM-28 AC-1).
 */
function SessionProvider({ children }: { children: ReactNode }) {
  // One store per app. useState with a function creates it on the first render only.
  const [store] = useState(createSessionStore)
  // Re-renders the pages whenever the store changes (sign in, renewal, expiry).
  const state = useSyncExternalStore(store.subscribe, store.getState)

  useEffect(() => {
    const disconnect = store.connect()
    void store.restore()
    return disconnect
  }, [store])

  // Until the API answers, it is not known which pages the user may see: show nothing rather
  // than flash the Login page at a signed-in user.
  if (state.status === 'restoring') return null

  return (
    <SessionContext.Provider
      value={{
        session: state.session,
        sessionExpired: state.sessionExpired,
        signIn: store.signIn,
        signOut: store.signOut,
        authorizedRequest: store.authorizedRequest,
      }}
    >
      {children}
    </SessionContext.Provider>
  )
}

export default SessionProvider
