# Fairmark web app

Commands are in the [main README](../README.md).

## Languages

The interface is in Ukrainian (default) and English.

**Rule: every story with UI includes Ukrainian and English texts.** Do not write interface text directly in
components. The exceptions are the product name and the language names on the switcher.

### How to add a text

1. Add the text under the same key to both files:

   `src/i18n/uk.json`

   ```json
   { "home": { "welcome": "Ласкаво просимо до Fairmark" } }
   ```

   `src/i18n/en.json`

   ```json
   { "home": { "welcome": "Welcome to Fairmark" } }
   ```

2. Use the key in the component:

   ```tsx
   const { t } = useTranslation()

   return <p>{t('home.welcome')}</p>
   ```

3. Run the checks:
   - `npm run typecheck` finds a key that does not exist
   - `npm test` finds a key or a text that is missing in one of the languages

Keys are grouped by page or feature: `home.welcome`, `register.title`.

The API returns error codes, not texts. Translate them in the same files.
