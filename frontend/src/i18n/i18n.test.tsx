import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from '../App'
import en from './en.json'
import i18n from './i18n'
import { defaultLanguage, loadLanguage } from './languages'
import uk from './uk.json'

/** All keys of a translation file, for example "login.title". */
function keysOf(texts: object, prefix = ''): string[] {
  return Object.entries(texts).flatMap(([key, value]) =>
    typeof value === 'object' ? keysOf(value, `${prefix}${key}.`) : [`${prefix}${key}`],
  )
}

function valuesOf(texts: object): string[] {
  return Object.values(texts).flatMap((value) =>
    typeof value === 'object' ? valuesOf(value) : [value],
  )
}

describe('Localization', () => {
  beforeEach(async () => {
    localStorage.clear()
    await i18n.changeLanguage(defaultLanguage)
  })

  it('shows Ukrainian by default', async () => {
    render(<App />, { wrapper: MemoryRouter })

    expect(await screen.findByRole('heading', { name: uk.login.title })).toBeInTheDocument()
    expect(document.documentElement.lang).toBe('uk')
  })

  it('switches the language and back', async () => {
    const user = userEvent.setup()
    render(<App />, { wrapper: MemoryRouter })

    await user.click(await screen.findByRole('button', { name: 'EN' }))

    expect(await screen.findByRole('heading', { name: en.login.title })).toBeInTheDocument()
    expect(document.documentElement.lang).toBe('en')
    expect(screen.getByRole('button', { name: 'EN' })).toHaveAttribute('aria-pressed', 'true')

    await user.click(await screen.findByRole('button', { name: 'UA' }))

    expect(await screen.findByRole('heading', { name: uk.login.title })).toBeInTheDocument()
  })

  it('opens in the saved language after a reload', async () => {
    const user = userEvent.setup()
    render(<App />, { wrapper: MemoryRouter })
    await user.click(await screen.findByRole('button', { name: 'EN' }))

    // Loads the module again, as the browser does after a reload.
    vi.resetModules()
    const { default: reloaded } = await import('./i18n')

    expect(reloaded.language).toBe('en')
    expect(document.documentElement.lang).toBe('en')
  })

  it('ignores an unknown saved language', () => {
    localStorage.setItem('fairmark.language', 'fr')

    expect(loadLanguage()).toBe('uk')
  })

  it('works when the browser forbids localStorage', async () => {
    const forbid = () => {
      throw new Error('Access denied')
    }
    const getItem = vi.spyOn(Storage.prototype, 'getItem').mockImplementation(forbid)
    const setItem = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(forbid)

    try {
      const user = userEvent.setup()
      render(<App />, { wrapper: MemoryRouter })
      await user.click(await screen.findByRole('button', { name: 'EN' }))

      expect(await screen.findByRole('heading', { name: en.login.title })).toBeInTheDocument()
      expect(loadLanguage()).toBe('uk')
    } finally {
      getItem.mockRestore()
      setItem.mockRestore()
    }
  })
})

describe('Translation files', () => {
  it('have the same keys', () => {
    expect(keysOf(en).sort()).toEqual(keysOf(uk).sort())
  })

  it('have no empty texts', () => {
    expect([...valuesOf(uk), ...valuesOf(en)].filter((text) => text.trim() === '')).toEqual([])
  })
})
