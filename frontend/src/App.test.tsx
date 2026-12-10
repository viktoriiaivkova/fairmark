import { render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from './App'
import en from './i18n/en.json'
import i18n from './i18n/i18n'

function openAt(path: string) {
  render(
    <MemoryRouter initialEntries={[path]}>
      <App />
    </MemoryRouter>,
  )
}

describe('App', () => {
  beforeEach(async () => {
    await i18n.changeLanguage('en')
  })

  // FM-27 AC-5: a guest sees only Login and Register.
  it.each(['/', '/some/unknown/page'])('sends a guest from %s to Login', async (path) => {
    openAt(path)

    expect(await screen.findByRole('heading', { name: en.login.title })).toBeInTheDocument()
  })

  it('lets a guest open Register', async () => {
    openAt('/register')

    expect(await screen.findByRole('heading', { name: en.register.title })).toBeInTheDocument()
  })
})
