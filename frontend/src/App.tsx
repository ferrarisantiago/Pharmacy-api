import { useMemo } from 'react'
import { NavLink, Navigate, Outlet, Route, Routes, useLocation } from 'react-router-dom'
import { useCart } from './context/CartContext'
import { useAuth } from './context/AuthContext'
import { CartPage } from './pages/CartPage'
import { LoginPage } from './pages/LoginPage'
import { MedicationsPage } from './pages/MedicationsPage'
import { OrdersPage } from './pages/OrdersPage'
import { StorageReportsPage } from './pages/StorageReportsPage'
import { StoragePage } from './pages/StoragePage'
import './styles/medications.css'

type AllowedRole = 'Pharmacist' | 'Storage'

function RequireAuth({ roles }: { roles: AllowedRole[] }) {
  const auth = useAuth()
  const location = useLocation()

  if (!auth.isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (!auth.role || !roles.includes(auth.role)) {
    const fallback = auth.role === 'Storage' ? '/storage' : '/search'
    return <Navigate to={fallback} replace />
  }

  return <Outlet />
}

function AppShell() {
  const { totalQuantity } = useCart()
  const { isAuthenticated, role, email, logout } = useAuth()

  const navLinks = useMemo(() => {
    if (!isAuthenticated || !role) {
      return [{ to: '/login', label: 'Login' }]
    }

    if (role === 'Storage') {
      return [
        { to: '/storage', label: 'Storage' },
        { to: '/storage/reports', label: 'Reports' },
      ]
    }

    return [
      { to: '/search', label: 'Search' },
      { to: '/cart', label: `Cart${totalQuantity > 0 ? ` (${totalQuantity})` : ''}` },
      { to: '/orders', label: 'My Orders' },
    ]
  }, [isAuthenticated, role, totalQuantity])

  return (
    <div className="app-shell">
      <header className="top-nav">
        <div className="top-nav__left">
          <div className="top-nav__brand">Pharmacy</div>
          <nav className="top-nav__links" aria-label="Primary">
            {navLinks.map((link) => (
              <NavLink
                key={link.to}
                to={link.to}
                end={link.to === '/login' || link.to === '/search' || link.to === '/storage'}
                className={({ isActive }) => `nav-link ${isActive ? 'is-active' : ''}`}
              >
                {link.label}
              </NavLink>
            ))}
          </nav>
        </div>

        <div className="top-nav__customer">
          {isAuthenticated ? (
            <>
              <label>Signed In</label>
              <div className="top-nav__authRow">
                <span className="top-nav__email">{email}</span>
                <button type="button" className="btn-secondary" onClick={logout}>
                  Logout
                </button>
              </div>
            </>
          ) : (
            <>
              <label>Authentication</label>
              <div className="top-nav__email">Please sign in</div>
            </>
          )}
        </div>
      </header>

      <Routes>
        <Route path="/login" element={<LoginPage />} />

        <Route element={<RequireAuth roles={['Pharmacist']} />}>
          <Route path="/search" element={<MedicationsPage />} />
          <Route path="/cart" element={<CartPage />} />
          <Route path="/orders" element={<OrdersPage />} />
        </Route>

        <Route element={<RequireAuth roles={['Storage']} />}>
          <Route path="/storage" element={<StoragePage />} />
          <Route path="/storage/reports" element={<StorageReportsPage />} />
        </Route>

        <Route
          path="/"
          element={
            isAuthenticated ? (
              <Navigate to={role === 'Storage' ? '/storage' : '/search'} replace />
            ) : (
              <Navigate to="/login" replace />
            )
          }
        />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </div>
  )
}

export default AppShell
