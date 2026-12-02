export const languages = ['uk', 'en'] as const

export type Language = (typeof languages)[number]

export const defaultLanguage: Language = 'uk'

const storageKey = 'fairmark.language'

function isLanguage(value: string | null): value is Language {
  return languages.some((language) => language === value)
}

/** The language the user chose earlier, or Ukrainian. */
export function loadLanguage(): Language {
  try {
    const saved = localStorage.getItem(storageKey)
    return isLanguage(saved) ? saved : defaultLanguage
  } catch {
    // The browser may forbid localStorage (privacy settings); the site must still open.
    return defaultLanguage
  }
}

export function saveLanguage(language: Language): void {
  try {
    localStorage.setItem(storageKey, language)
  } catch {
    // The language still changes, it is just not remembered.
  }
}
