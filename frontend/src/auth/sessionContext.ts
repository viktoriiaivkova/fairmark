import { createContext, useContext } from 'react'
import type { Session } from './authApi'

interface SessionContextValue {
  /** null = the visitor is a guest. */
  session: Session | null
  setSession: (session: Session | null) => void
}

export const SessionContext = createContext<SessionContextValue | null>(null)

export function useSession(): SessionContextValue {
  const value = useContext(SessionContext)
  if (value === null) {
    throw new Error('useSession must be used inside SessionProvider')
  }
  return value
}
