import { useEffect, useState } from 'react'
import { ApiError } from '../api/http'
import {
  cancelStorageOrder,
  deliverStorageOrder,
  fetchStorageOrderDetails,
  fetchPendingStorageOrders,
  type OrderDetails,
  type OrderSummary,
} from '../api/ordersApi'

export function StoragePage() {
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [listLoading, setListLoading] = useState(false)
  const [listError, setListError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [selectedOrderId, setSelectedOrderId] = useState<number | null>(null)
  const [selectedOrderDetails, setSelectedOrderDetails] = useState<OrderDetails | null>(null)
  const [detailsLoading, setDetailsLoading] = useState(false)
  const [detailsError, setDetailsError] = useState<string | null>(null)
  const [deliveringOrderId, setDeliveringOrderId] = useState<number | null>(null)
  const [cancellingOrderId, setCancellingOrderId] = useState<number | null>(null)

  async function loadPendingOrders() {
    setListLoading(true)
    setListError(null)

    try {
      const data = await fetchPendingStorageOrders()
      setOrders(data)
      if (!data.some((o) => o.id === selectedOrderId)) {
        setSelectedOrderId(data[0]?.id ?? null)
      }
    } catch (err) {
      setOrders([])
      setListError(err instanceof Error ? err.message : 'Failed to load pending orders.')
    } finally {
      setListLoading(false)
    }
  }

  useEffect(() => {
    void loadPendingOrders()
  }, [])

  useEffect(() => {
    let cancelled = false

    async function loadOrderDetails() {
      if (selectedOrderId == null) {
        setSelectedOrderDetails(null)
        setDetailsError(null)
        setDetailsLoading(false)
        return
      }

      setDetailsLoading(true)
      setDetailsError(null)

      try {
        const data = await fetchStorageOrderDetails(selectedOrderId)
        if (!cancelled) {
          setSelectedOrderDetails(data)
        }
      } catch (err) {
        if (!cancelled) {
          setSelectedOrderDetails(null)
          setDetailsError(err instanceof Error ? err.message : 'Failed to load order items.')
        }
      } finally {
        if (!cancelled) {
          setDetailsLoading(false)
        }
      }
    }

    void loadOrderDetails()

    return () => {
      cancelled = true
    }
  }, [selectedOrderId])

  async function handleDeliver(orderId: number) {
    setDeliveringOrderId(orderId)
    setActionError(null)

    try {
      await deliverStorageOrder(orderId)
      await loadPendingOrders()
      if (selectedOrderId === orderId) {
        setSelectedOrderId(null)
      }
    } catch (err) {
      if (err instanceof ApiError) {
        setActionError(err.message)
      } else {
        setActionError('Failed to deliver order.')
      }
    } finally {
      setDeliveringOrderId(null)
    }
  }

  async function handleCancel(orderId: number) {
    const confirmed = window.confirm(`Cancel order #${orderId}?`)
    if (!confirmed) {
      return
    }

    setCancellingOrderId(orderId)
    setActionError(null)

    try {
      await cancelStorageOrder(orderId)
      await loadPendingOrders()
      if (selectedOrderId === orderId) {
        setSelectedOrderId(null)
      }
    } catch (err) {
      if (err instanceof ApiError) {
        setActionError(err.message)
      } else {
        setActionError('Failed to cancel order.')
      }
    } finally {
      setCancellingOrderId(null)
    }
  }

  return (
    <main className="med-layout">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Storage Dashboard</h1>
          <span className="med-card__badge">{orders.length} pending</span>
        </div>

        {actionError ? <div className="state-box state-box--error">{actionError}</div> : null}
        {listLoading ? <div className="state-box">Loading pending orders...</div> : null}
        {!listLoading && listError ? <div className="state-box state-box--error">{listError}</div> : null}

        {!listLoading && !listError ? (
          <div className="med-list">
            {orders.length === 0 ? (
              <div className="state-box">No pending orders.</div>
            ) : (
              orders.map((order) => (
                <div
                  key={order.id}
                  className={`storage-row ${selectedOrderId === order.id ? 'is-selected' : ''}`}
                >
                  <div className="orderItem">
                    <button
                      type="button"
                      className="med-list__rowButton orderItem__selectButton"
                      onClick={() => setSelectedOrderId(order.id)}
                    >
                      <div className="orderItemHeader">
                        <div className="med-list__name">Order #{order.id}</div>
                        <span className="status-badge status-badge--pending">Pending</span>
                      </div>
                      <div className="orderItemBody">
                        <div className="orderItemBody__line">{order.customerName}</div>
                        <div className="orderItemBody__line orderItemBody__line--muted">
                          Qty: {order.totalQuantity}
                        </div>
                      </div>
                    </button>

                    <div className="orderItemActions">
                      <button
                        type="button"
                        onClick={() => handleDeliver(order.id)}
                        disabled={deliveringOrderId === order.id || cancellingOrderId === order.id}
                      >
                        {deliveringOrderId === order.id ? 'Delivering...' : 'Deliver'}
                      </button>
                      <button
                        type="button"
                        className="btn-danger"
                        onClick={() => handleCancel(order.id)}
                        disabled={deliveringOrderId === order.id || cancellingOrderId === order.id}
                      >
                        {cancellingOrderId === order.id ? 'Cancelling...' : 'Cancel'}
                      </button>
                    </div>
                  </div>
                </div>
              ))
            )}
          </div>
        ) : null}
      </section>

      <section className="med-right-panel">
        <div className="med-card med-card--details">
          <div className="med-card__header">
            <h2>Pending Order Details</h2>
          </div>
          {selectedOrderId == null ? (
            <div className="state-box">Select a pending order to review before delivery.</div>
          ) : detailsLoading ? (
            <div className="state-box">Loading order items...</div>
          ) : detailsError ? (
            <div className="state-box state-box--error">{detailsError}</div>
          ) : selectedOrderDetails == null ? (
            <div className="state-box">Unable to load the selected pending order.</div>
          ) : (
            (() => {
              const order = selectedOrderDetails
              const sortedItems = [...order.items].sort((a, b) => a.name.localeCompare(b.name))
              const totalItems = sortedItems.length
              const totalQuantity = sortedItems.reduce((sum, item) => sum + item.quantity, 0)

              return (
                <div className="details-panel">
                  <div className="details-grid">
                    <div>
                      <div className="details-label">Order Id</div>
                      <div className="details-value">#{order.id}</div>
                    </div>
                    <div>
                      <div className="details-label">Status</div>
                      <div className="details-value">
                        <span className="status-badge status-badge--pending">Pending</span>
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
                    <div>
                      <div className="details-label">Total Items</div>
                      <div className="details-value">{totalItems}</div>
                    </div>
                    <div>
                      <div className="details-label">Total Quantity</div>
                      <div className="details-value">{totalQuantity}</div>
                    </div>
                  </div>

                  <div className="details-items">
                    <div className="med-card__header details-items__header">
                      <h3>Items</h3>
                      <span className="med-card__badge">{totalQuantity} qty</span>
                    </div>
                    <div className="report-table-wrap">
                      <table className="report-table details-items-table">
                        <thead>
                          <tr>
                            <th>Medication</th>
                            <th>Code</th>
                            <th className="report-table__num">Qty</th>
                          </tr>
                        </thead>
                        <tbody>
                          {sortedItems.map((item) => (
                            <tr key={`${order.id}-${item.medicationId}`}>
                              <td>{item.name}</td>
                              <td>{item.code}</td>
                              <td className="report-table__num">{item.quantity}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  </div>
                </div>
              )
            })()
          )}
        </div>
      </section>
    </main>
  )
}
