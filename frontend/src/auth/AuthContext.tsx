import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { apiFetch, setAuthToken, setUnauthorizedHandler } from '../api/client'
import { isRole } from './roles'
import type { Role } from './roles'

// Khớp với POST /api/auth/login và GET /api/auth/me trong docs/api-contract.md.
interface UserResponse {
  username: string
  displayName: string
  role: string
}

interface LoginResponse {
  accessToken: string
  tokenType: string
  expiresAtUtc: string
  user: UserResponse
}

export interface User {
  username: string
  displayName: string
  role: Role
}

interface Session {
  token: string
  expiresAtUtc: string
  user: User
}

interface AuthState {
  user: User | null
  /** true trong lúc kiểm tra lại phiên đã lưu khi mở trang. */
  restoring: boolean
  login: (username: string, password: string) => Promise<User>
  logout: () => void
}

// sessionStorage: phiên mất khi đóng tab, giảm rủi ro token nằm lâu trên máy dùng chung.
const STORAGE_KEY = 'ssi03.session'

const AuthContext = createContext<AuthState | null>(null)

function toUser(response: UserResponse): User {
  if (!isRole(response.role)) throw new Error(`Unknown role: ${response.role}`)
  return { username: response.username, displayName: response.displayName, role: response.role }
}

function readStoredSession(): Session | null {
  try {
    const raw = sessionStorage.getItem(STORAGE_KEY)
    if (!raw) return null
    const session = JSON.parse(raw) as Session
    if (new Date(session.expiresAtUtc).getTime() <= Date.now()) return null
    return session
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null)
  const [restoring, setRestoring] = useState(true)

  const logout = useCallback(() => {
    sessionStorage.removeItem(STORAGE_KEY)
    setAuthToken(null)
    setUser(null)
  }, [])

  useEffect(() => {
    setUnauthorizedHandler(logout)
    return () => setUnauthorizedHandler(null)
  }, [logout])

  // Mở lại trang: dùng token đã lưu và hỏi /api/auth/me để chắc token còn hợp lệ.
  useEffect(() => {
    const stored = readStoredSession()
    if (!stored) {
      sessionStorage.removeItem(STORAGE_KEY)
      setRestoring(false)
      return
    }
    setAuthToken(stored.token)
    apiFetch<UserResponse>('/api/auth/me')
      .then((me) => setUser(toUser(me)))
      .catch(() => logout())
      .finally(() => setRestoring(false))
  }, [logout])

  const login = useCallback(async (username: string, password: string) => {
    const response = await apiFetch<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    })
    const loggedIn = toUser(response.user)
    const session: Session = {
      token: response.accessToken,
      expiresAtUtc: response.expiresAtUtc,
      user: loggedIn,
    }
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session))
    setAuthToken(session.token)
    setUser(loggedIn)
    return loggedIn
  }, [])

  const value = useMemo(() => ({ user, restoring, login, logout }), [user, restoring, login, logout])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthState {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
