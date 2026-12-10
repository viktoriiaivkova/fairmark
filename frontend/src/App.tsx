import { Navigate, Route, Routes } from 'react-router'
import LoginPage from './auth/LoginPage'
import RegisterPage from './auth/RegisterPage'
import { GuestOnly, RequireSession } from './auth/RouteGuards'
import SessionProvider from './auth/SessionProvider'
import UserMenu from './auth/UserMenu'
import HomePage from './home/HomePage'
import LanguageSwitcher from './i18n/LanguageSwitcher'

function App() {
  return (
    <SessionProvider>
      <header>
        <LanguageSwitcher />
        <UserMenu />
      </header>
      <Routes>
        {/* Routes without a path only check access and then show the page inside them. */}
        <Route element={<GuestOnly />}>
          <Route path="/login" element={<LoginPage />} />
          <Route path="/register" element={<RegisterPage />} />
        </Route>
        <Route element={<RequireSession />}>
          <Route path="/" element={<HomePage />} />
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </SessionProvider>
  )
}

export default App
