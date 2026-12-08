import { useTranslation } from 'react-i18next'
import { useSession } from '../auth/sessionContext'

/** Shown only to logged-in users (see RequireSession). */
function HomePage() {
  const { t } = useTranslation()
  const { session } = useSession()

  return (
    <main>
      <h1>Fairmark</h1>
      {session && (
        <p>
          {t('home.greeting', {
            firstName: session.user.firstName,
            lastName: session.user.lastName,
          })}
        </p>
      )}
    </main>
  )
}

export default HomePage
