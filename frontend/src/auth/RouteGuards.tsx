import { Navigate, Outlet } from 'react-router'
import { useSession } from './sessionContext'

/** Pages for logged-in users. A guest is sent to Login (FM-27 AC-5). */
export function RequireSession() {
  const { session } = useSession()
  return session ? <Outlet /> : <Navigate to="/login" replace />
}

/** Login and Register. A logged-in user is sent to the home page (FM-27 AC-6). */
export function GuestOnly() {
  const { session } = useSession()
  return session ? <Navigate to="/" replace /> : <Outlet />
}
