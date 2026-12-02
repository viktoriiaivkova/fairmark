import { type ReactNode, useState } from 'react'
import type { Session } from './authApi'
import { SessionContext } from './sessionContext'

/**
 * Keeps the logged-in user and the access token in memory only (Architecture Overview).
 * A page reload forgets them until FM-28 is done.
 */
function SessionProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(null)

  return (
    <SessionContext.Provider value={{ session, setSession }}>{children}</SessionContext.Provider>
  )
}

export default SessionProvider
