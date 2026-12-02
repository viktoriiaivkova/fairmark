import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { MemoryRouter } from 'react-router'
import App from './App'

describe('App', () => {
  it('shows the product name as the main heading', () => {
    render(<App />, { wrapper: MemoryRouter })

    expect(screen.getByRole('heading', { level: 1, name: 'Fairmark' })).toBeInTheDocument()
  })
})
