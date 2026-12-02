import { useTranslation } from 'react-i18next'
import { type Language, languages, saveLanguage } from './languages'

// Language names are not translated: people look for their own language.
const names: Record<Language, string> = { uk: 'UA', en: 'EN' }

function LanguageSwitcher() {
  const { t, i18n } = useTranslation()

  function choose(language: Language) {
    saveLanguage(language)
    void i18n.changeLanguage(language)
  }

  return (
    <div role="group" aria-label={t('language.label')}>
      {languages.map((language) => (
        <button
          key={language}
          type="button"
          aria-pressed={i18n.resolvedLanguage === language}
          onClick={() => choose(language)}
        >
          {names[language]}
        </button>
      ))}
    </div>
  )
}

export default LanguageSwitcher
