import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { useSession } from '../auth/sessionContext'

function HomePage() {
  const { t } = useTranslation()
  const { session } = useSession()

  return (
    <main>
      <h1>Fairmark</h1>
      {session ? (
        <p>
          {t('home.greeting', {
            firstName: session.user.firstName,
            lastName: session.user.lastName,
          })}
        </p>
      ) : (
        <>
          <p>{t('home.welcome')}</p>
          <Link to="/register">{t('home.register')}</Link>
        </>
      )}
    </main>
  )
}

export default HomePage
