import 'i18next'
import type uk from './uk.json'

// Gives t() the list of existing keys: a mistyped key fails `npm run typecheck`.
declare module 'i18next' {
  interface CustomTypeOptions {
    resources: {
      translation: typeof uk
    }
  }
}
