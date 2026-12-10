import '@testing-library/jest-dom/vitest'
import '../i18n/i18n'
import { cleanup } from '@testing-library/react'
import { afterEach, beforeEach, vi } from 'vitest'
import { stubApi } from './api'

// No test talks to a real API: by default the visitor has no session.
// Tests that need answers call stubApi() again.
beforeEach(() => {
  localStorage.clear()
  stubApi()
})

// Unmount whatever a test rendered, so the next test starts with an empty page.
afterEach(() => {
  cleanup()
  vi.unstubAllGlobals()
})
