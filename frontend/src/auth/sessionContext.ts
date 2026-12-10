import { createContext, useContext } from 'react'
import type { Session } from './authApi'
import type { SessionStore } from './sessionStore'

interface SessionContextValue {
  /** null = the visitor is a guest. */
  session: Session | null
  /** The session ended because it could not be renewed; Login shows a message (FM-28 AC-4). */
  sessionExpired: boolean
  signIn: (session: Session) => void
  signOut: () => Promise<void>
  authorizedRequest: SessionStore['authorizedRequest']
}

export const SessionContext = createContext<SessionContextValue | null>(null)

export function useSession(): SessionContextValue {
  const value = useContext(SessionContext)
  if (value === null) {
    throw new Error('useSession must be used inside SessionProvider')
  }
  return value
}
