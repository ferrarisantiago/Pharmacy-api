import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { ApiError } from '../api/http'
import {
  activateAdminUser,
  changeAdminUserRole,
  createAdminUser,
  deactivateAdminUser,
  fetchAdminUsers,
  type AdminRole,
  type AdminUserDto,
} from '../api/adminApi'

const ROLE_OPTIONS: AdminRole[] = ['Pharmacist', 'Storage', 'Supervisor']

export function AdminUsersPage() {
  const [users, setUsers] = useState<AdminUserDto[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [savingUser, setSavingUser] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [role, setRole] = useState<AdminRole>('Pharmacist')
  const [refreshKey, setRefreshKey] = useState(0)

  useEffect(() => {
    let cancelled = false

    async function loadUsers() {
      setLoading(true)
      setError(null)

      try {
        const data = await fetchAdminUsers()
        if (!cancelled) {
          setUsers(data)
        }
      } catch (err) {
        if (!cancelled) {
          setUsers([])
          setError(err instanceof Error ? err.message : 'Failed to load users.')
        }
      } finally {
        if (!cancelled) {
          setLoading(false)
        }
      }
    }

    void loadUsers()

    return () => {
      cancelled = true
    }
  }, [refreshKey])

  async function handleCreateUser(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setCreating(true)
    setActionError(null)

    try {
      await createAdminUser({
        email: email.trim(),
        password,
        role,
      })
      setEmail('')
      setPassword('')
      setRole('Pharmacist')
      setRefreshKey((value) => value + 1)
    } catch (err) {
      if (err instanceof ApiError) {
        setActionError(err.errors?.join(' ') || err.message)
      } else {
        setActionError('Failed to create user.')
      }
    } finally {
      setCreating(false)
    }
  }

  async function handleChangeRole(userId: string, nextRole: AdminRole) {
    setSavingUser(userId)
    setActionError(null)

    try {
      await changeAdminUserRole(userId, nextRole)
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to change role.')
    } finally {
      setSavingUser(null)
    }
  }

  async function handleToggleActive(user: AdminUserDto) {
    if (user.isActive) {
      const confirmed = window.confirm(`Deactivate ${user.email}?`)
      if (!confirmed) {
        return
      }
    }

    setSavingUser(user.id)
    setActionError(null)

    try {
      if (user.isActive) {
        await deactivateAdminUser(user.id)
      } else {
        await activateAdminUser(user.id)
      }
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to update user status.')
    } finally {
      setSavingUser(null)
    }
  }

  return (
    <main className="med-layout admin-page">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Admin Users</h1>
          <span className="med-card__badge">{users.length} users</span>
        </div>

        {actionError ? <div className="state-box state-box--error">{actionError}</div> : null}
        {loading ? <div className="state-box">Loading users...</div> : null}
        {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

        {!loading && !error ? (
          users.length === 0 ? (
            <div className="state-box">No users found.</div>
          ) : (
            <div className="adminList adminGridTable adminGridTable--users" aria-label="Users list">
              <div className="adminGridHeader adminGridHeader--users" aria-hidden="true">
                <div className="colEmail">Email</div>
                <div className="colRole">Role</div>
                <div className="colStatus">Status</div>
                <div className="colActions">Actions</div>
              </div>
              {users.map((user) => {
                const currentRole = user.roles[0] ?? 'Pharmacist'
                const isBusy = savingUser === user.id

                return (
                  <article key={user.id} className="adminRow adminGridRow adminGridRow--users">
                    <div className="adminRowCell adminRowCell--email colEmail">
                      <div className="adminRowCellLabel">Email</div>
                      <div className="adminRowPrimary" title={user.email}>
                        {user.email}
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--role colRole">
                      <div className="adminRowCellLabel">Role</div>
                      <select
                        className="adminRowSelect"
                        value={currentRole}
                        disabled={isBusy}
                        onChange={(event) => handleChangeRole(user.id, event.target.value as AdminRole)}
                        aria-label={`Role for ${user.email}`}
                      >
                        {ROLE_OPTIONS.map((option) => (
                          <option key={option} value={option}>
                            {option}
                          </option>
                        ))}
                      </select>
                    </div>

                    <div className="adminRowCell adminRowCell--status colStatus">
                      <div className="adminRowCellLabel">Status</div>
                      <div className="adminRowValue">
                        <span className={`status-badge ${user.isActive ? 'status-badge--delivered' : 'status-badge--cancelled'}`}>
                          {user.isActive ? 'Active' : 'Deactivated'}
                        </span>
                      </div>
                    </div>

                    <div className="adminRowActions colActions" aria-label={`Actions for ${user.email}`}>
                      <button
                        type="button"
                        className={user.isActive ? 'btn-danger' : 'btn-secondary'}
                        disabled={isBusy}
                        onClick={() => handleToggleActive(user)}
                      >
                        {isBusy ? 'Saving...' : user.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </div>
                  </article>
                )
              })}
            </div>
          )
        ) : null}
      </section>

      <section className="med-right-panel">
        <div className="med-card med-card--details">
          <div className="med-card__header">
            <h2>Create User</h2>
          </div>

          <form className="admin-form" onSubmit={handleCreateUser}>
            <label className="admin-field">
              Email
              <input
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                placeholder="new.user@local"
                required
              />
            </label>

            <label className="admin-field">
              Password
              <input
                type="password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                placeholder="Password123!"
                autoComplete="new-password"
                required
              />
            </label>

            <label className="admin-field">
              Role
              <select value={role} onChange={(event) => setRole(event.target.value as AdminRole)}>
                {ROLE_OPTIONS.map((option) => (
                  <option key={option} value={option}>
                    {option}
                  </option>
                ))}
              </select>
            </label>

            <div className="admin-form__actions">
              <button type="submit" disabled={creating}>
                {creating ? 'Creating...' : 'Create User'}
              </button>
            </div>
          </form>
        </div>
      </section>
    </main>
  )
}
