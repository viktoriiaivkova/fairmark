import { Navigate, Route, Routes } from 'react-router'
import RegisterPage from './auth/RegisterPage'
import SessionProvider from './auth/SessionProvider'
import HomePage from './home/HomePage'
import LanguageSwitcher from './i18n/LanguageSwitcher'

function App() {
  return (
    <SessionProvider>
      <header>
        <LanguageSwitcher />
      </header>
      <Routes>
        <Route path="/" element={<HomePage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </SessionProvider>
  )
}

export default App
