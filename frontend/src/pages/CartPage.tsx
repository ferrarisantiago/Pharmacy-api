import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { ApiError } from '../api/http'
import { createOrder } from '../api/ordersApi'
import { useAuth } from '../context/AuthContext'
import { useCart } from '../context/CartContext'

export function CartPage() {
  const navigate = useNavigate()
  const { email } = useAuth()
  const { items, totalQuantity, increaseQuantity, decreaseQuantity, removeItem, clearCart } = useCart()
  const [submitting, setSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [validationErrors, setValidationErrors] = useState<string[]>([])

  const canSubmit = useMemo(() => items.length > 0 && !submitting, [items.length, submitting])

  async function handleSendOrder() {
    if (!canSubmit) {
      return
    }

    setSubmitting(true)
    setError(null)
    setValidationErrors([])

    try {
      const result = await createOrder({
        items: items.map((item) => ({
          medicationId: item.medicationId,
          quantity: item.quantity,
        })),
      })

      clearCart()
      navigate('/orders', { state: { selectedOrderId: result.id } })
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message)
        setValidationErrors(err.errors ?? [])
      } else {
        setError('Failed to send order.')
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="med-layout">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Cart</h1>
          <span className="med-card__badge">{items.length} items</span>
        </div>

        {error ? <div className="state-box state-box--error">{error}</div> : null}
        {validationErrors.length > 0 ? (
          <div className="state-box state-box--error">
            <ul className="plain-list">
              {validationErrors.map((item) => (
                <li key={item}>{item}</li>
              ))}
            </ul>
          </div>
        ) : null}

        <div className="med-list">
          {items.length === 0 ? (
            <div className="state-box">Your cart is empty.</div>
          ) : (
            items.map((item) => (
              <div key={item.medicationId} className="cart-row">
                <div className="cart-row__info">
                  <div className="med-list__name">{item.name}</div>
                  <div className="med-list__meta">
                    <span>{item.code}</span>
                    <span>Stock: {item.stockQuantity}</span>
                  </div>
                </div>
                <div className="cart-row__controls">
                  <button type="button" onClick={() => decreaseQuantity(item.medicationId)}>
                    -
                  </button>
                  <span className="cart-row__qty">{item.quantity}</span>
                  <button
                    type="button"
                    onClick={() => increaseQuantity(item.medicationId)}
                    disabled={item.quantity >= item.stockQuantity}
                  >
                    +
                  </button>
                  <button
                    type="button"
                    className="btn-secondary"
                    onClick={() => removeItem(item.medicationId)}
                  >
                    Remove
                  </button>
                </div>
              </div>
            ))
          )}
        </div>
      </section>

      <section className="med-right-panel">
        <div className="med-card med-card--details">
          <div className="med-card__header">
            <h2>Order Summary</h2>
          </div>
          <div className="details-grid">
            <div>
              <div className="details-label">Customer</div>
              <div className="details-value">{email ?? 'Authenticated Pharmacist'}</div>
            </div>
            <div>
              <div className="details-label">Line Items</div>
              <div className="details-value">{items.length}</div>
            </div>
            <div>
              <div className="details-label">Total Quantity</div>
              <div className="details-value">{totalQuantity}</div>
            </div>
          </div>

          <div className="stack-actions">
            <button type="button" onClick={handleSendOrder} disabled={!canSubmit}>
              {submitting ? 'Sending...' : 'Send Order'}
            </button>
            <button type="button" className="btn-secondary" onClick={clearCart} disabled={items.length === 0}>
              Clear Cart
            </button>
          </div>
        </div>
      </section>
    </main>
  )
}
