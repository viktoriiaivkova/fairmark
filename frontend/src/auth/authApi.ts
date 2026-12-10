import { postJson } from '../api/client'

export interface User {
  id: string
  firstName: string
  lastName: string
  email: string
  systemRole: 'student' | 'teacher' | 'admin'
}

/** What the API returns when the user is logged in. */
export interface Session {
  accessToken: { value: string; expiresAt: string }
  user: User
}

export interface RegisterData {
  firstName: string
  lastName: string
  email: string
  password: string
}

export function register(data: RegisterData): Promise<Session> {
  return postJson<Session>('/api/auth/register', data)
}

export interface LoginData {
  email: string
  password: string
}

export function login(data: LoginData): Promise<Session> {
  return postJson<Session>('/api/auth/login', data)
}

/** Renews the session with the refresh cookie (FM-28): a new access token and a new cookie. */
export function refresh(): Promise<Session> {
  return postJson<Session>('/api/auth/refresh')
}

/** Ends the session of this browser (FM-29). The API also removes the refresh cookie. */
export function logout(): Promise<void> {
  return postJson<void>('/api/auth/logout')
}
