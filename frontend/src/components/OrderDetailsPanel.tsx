import type { OrderDetails } from '../api/ordersApi'

interface OrderDetailsPanelProps {
  title?: string
  order: OrderDetails | null
  loading: boolean
  error: string | null
  emptyMessage?: string
}

export function OrderDetailsPanel({
  title = 'Order Details',
  order,
  loading,
  error,
  emptyMessage = 'Select an order to view details.',
}: OrderDetailsPanelProps) {
  return (
    <div className="med-card med-card--details">
      <div className="med-card__header">
        <h2>{title}</h2>
      </div>

      {loading ? <div className="state-box">Loading order details...</div> : null}
      {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}
      {!loading && !error && !order ? <div className="state-box">{emptyMessage}</div> : null}

      {!loading && !error && order ? (
        <div className="details-panel">
          <div className="details-grid">
            <div>
              <div className="details-label">Order Id</div>
              <div className="details-value">#{order.id}</div>
            </div>
            <div>
              <div className="details-label">Status</div>
              <div className="details-value">
                <span className={`status-badge status-badge--${order.status.toLowerCase()}`}>
                  {order.status}
                </span>
              </div>
            </div>
            <div>
              <div className="details-label">Customer</div>
              <div className="details-value">{order.customerName}</div>
            </div>
            <div>
              <div className="details-label">Created</div>
              <div className="details-value">{new Date(order.createdAt).toLocaleString()}</div>
            </div>
            {order.deliveredAt ? (
              <div>
                <div className="details-label">Delivered</div>
                <div className="details-value">{new Date(order.deliveredAt).toLocaleString()}</div>
              </div>
            ) : null}
            {order.cancelledAt ? (
              <div>
                <div className="details-label">Cancelled</div>
                <div className="details-value">{new Date(order.cancelledAt).toLocaleString()}</div>
              </div>
            ) : null}
            {order.cancelledReason ? (
              <div className="details-grid__full">
                <div className="details-label">Cancel Reason</div>
                <div className="details-value">{order.cancelledReason}</div>
              </div>
            ) : null}
            <div className="details-grid__full">
              <div className="details-label">Items</div>
              <div className="order-items">
                {order.items.map((item) => (
                  <div key={`${order.id}-${item.medicationId}`} className="order-items__row">
                    <div>
                      <div className="order-items__name">{item.name}</div>
                      <div className="order-items__meta">{item.code}</div>
                    </div>
                    <div className="order-items__qty">Qty: {item.quantity}</div>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  )
}
