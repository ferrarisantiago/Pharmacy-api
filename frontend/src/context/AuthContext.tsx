import { createContext, useContext, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { ApiError, configureAuthHttp } from '../api/http'
import { loginApi, type AuthRole } from '../api/authApi'

interface AuthState {
  token: string | null
  role: AuthRole | null
  email: string | null
}

interface AuthContextValue extends AuthState {
  isAuthenticated: boolean
  login: (email: string, password: string) => Promise<void>
  logout: () => void
}

const AUTH_STORAGE_KEY = 'pharmacy.auth'
const AuthContext = createContext<AuthContextValue | undefined>(undefined)

function readStoredAuth(): AuthState {
  try {
    const raw = localStorage.getItem(AUTH_STORAGE_KEY)
    if (!raw) return { token: null, role: null, email: null }
    const parsed = JSON.parse(raw) as AuthState
    if (!parsed.token || !parsed.role || !parsed.email) {
      return { token: null, role: null, email: null }
    }
    return parsed
  } catch {
    return { token: null, role: null, email: null }
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<AuthState>(() => readStoredAuth())

  const logout = () => {
    setState({ token: null, role: null, email: null })
  }

  useEffect(() => {
    if (state.token && state.role && state.email) {
      localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(state))
    } else {
      localStorage.removeItem(AUTH_STORAGE_KEY)
    }
  }, [state])

  useEffect(() => {
    configureAuthHttp({
      getToken: () => state.token,
      onUnauthorized: () => {
        setState((current) => (current.token ? { token: null, role: null, email: null } : current))
      },
    })
  }, [state.token])

  const value = useMemo<AuthContextValue>(
    () => ({
      ...state,
      isAuthenticated: Boolean(state.token),
      login: async (email: string, password: string) => {
        try {
          const response = await loginApi({ email, password })
          setState({
            token: response.token,
            role: response.role,
            email: response.email,
          })
        } catch (error) {
          if (error instanceof ApiError && error.status === 401) {
            throw new Error('Invalid email or password.')
          }
          if (error instanceof ApiError && error.status === 403) {
            throw new Error(error.message || 'User is deactivated.')
          }
          throw error
        }
      },
      logout,
    }),
    [state],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) {
    throw new Error('useAuth must be used within AuthProvider')
  }
  return context
}
