import { useTranslation } from 'react-i18next'
import LanguageSwitcher from './i18n/LanguageSwitcher'

function App() {
  const { t } = useTranslation()

  return (
    <>
      <header>
        <LanguageSwitcher />
      </header>
      <main>
        <h1>Fairmark</h1>
        <p>{t('home.welcome')}</p>
      </main>
    </>
  )
}

export default App
