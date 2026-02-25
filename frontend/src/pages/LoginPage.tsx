import { useState } from 'react'
import type { FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'

export function LoginPage() {
  const { login, isAuthenticated, role } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  if (isAuthenticated && role) {
    return <Navigate to={role === 'Storage' ? '/storage' : role === 'Supervisor' ? '/admin/medications' : '/search'} replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setLoading(true)
    setError(null)

    try {
      await login(email.trim(), password)

      const state = location.state as { from?: string } | null
      const requestedPath = state?.from

      if (requestedPath) {
        navigate(requestedPath, { replace: true })
      } else {
        navigate('/', { replace: true })
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Login failed.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <main className="auth-page">
      <section className="auth-card">
        <h1>Login</h1>
        <p className="muted-text">Use your Pharmacy API credentials to continue.</p>

        {error ? <div className="state-box state-box--error">{error}</div> : null}

        <form className="auth-form" onSubmit={handleSubmit}>
          <label>
            Email
            <input
              type="text"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="pharmacist@local"
              autoComplete="username"
            />
          </label>

          <label>
            Password
            <input
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Password123!"
              autoComplete="current-password"
            />
          </label>

          <button type="submit" disabled={loading}>
            {loading ? 'Signing in...' : 'Login'}
          </button>
        </form>

        <div className="auth-hint">
          <div>Pharmacist: pharmacist@local / Password123!</div>
          <div>Storage: storage@local / Password123!</div>
          <div>Supervisor: supervisor@local / Password123!</div>
        </div>
      </section>
    </main>
  )
}
