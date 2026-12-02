import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import en from './en.json'
import { defaultLanguage, languages, loadLanguage } from './languages'
import uk from './uk.json'

// Tells programs that read the page aloud which language it is in.
i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language
})

void i18n.use(initReactI18next).init({
  resources: {
    uk: { translation: uk },
    en: { translation: en },
  },
  lng: loadLanguage(),
  fallbackLng: defaultLanguage,
  supportedLngs: languages,
  interpolation: {
    // React already escapes text, so i18next must not do it a second time.
    escapeValue: false,
  },
})

export default i18n
