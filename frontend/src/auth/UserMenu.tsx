import { useState } from 'react'
import { useTranslation } from 'react-i18next'
import { useNavigate } from 'react-router'
import { useSession } from './sessionContext'

/** The signed-in user and the Log out button. It is in the header, so it is on every page (FM-29 AC-1). */
function UserMenu() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { session, signOut } = useSession()
  const [isLeaving, setIsLeaving] = useState(false)

  if (!session) return null

  async function handleLogout() {
    setIsLeaving(true)
    await signOut()
    // AC-2. replace: the Back button does not lead to the page the user has just left (AC-3).
    await navigate('/login', { replace: true })
  }

  return (
    <nav aria-label={t('userMenu.label')}>
      {session.user.firstName} {session.user.lastName}{' '}
      <button type="button" disabled={isLeaving} onClick={() => void handleLogout()}>
        {t('userMenu.logout')}
      </button>
    </nav>
  )
}

export default UserMenu
