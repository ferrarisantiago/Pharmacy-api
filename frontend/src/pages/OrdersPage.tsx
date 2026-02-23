import { useEffect, useMemo, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { fetchMyOrders, fetchOrderDetails, type OrderDetails, type OrderStatus, type OrderSummary } from '../api/ordersApi'
import { OrderDetailsPanel } from '../components/OrderDetailsPanel'

type OrdersTab = 'All' | OrderStatus

export function OrdersPage() {
  const location = useLocation()
  const [orders, setOrders] = useState<OrderSummary[]>([])
  const [listLoading, setListLoading] = useState(false)
  const [listError, setListError] = useState<string | null>(null)
  const [tab, setTab] = useState<OrdersTab>('All')
  const [selectedOrderId, setSelectedOrderId] = useState<number | null>(null)
  const [selectedOrder, setSelectedOrder] = useState<OrderDetails | null>(null)
  const [detailsLoading, setDetailsLoading] = useState(false)
  const [detailsError, setDetailsError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    async function loadOrders() {
      setListLoading(true)
      setListError(null)

      try {
        const data = await fetchMyOrders()
        if (cancelled) return
        setOrders(data)

        const routeState = location.state as { selectedOrderId?: number } | null
        const initialSelection = routeState?.selectedOrderId
        if (initialSelection && data.some((o) => o.id === initialSelection)) {
          setSelectedOrderId(initialSelection)
        } else if (selectedOrderId && data.some((o) => o.id === selectedOrderId)) {
          // keep selection
        } else {
          setSelectedOrderId(data[0]?.id ?? null)
          setSelectedOrder(null)
          setDetailsError(null)
        }
      } catch (err) {
        if (cancelled) return
        setOrders([])
        setListError(err instanceof Error ? err.message : 'Failed to load orders.')
      } finally {
        if (!cancelled) {
          setListLoading(false)
        }
      }
    }

    void loadOrders()

    return () => {
      cancelled = true
    }
  }, [])

  useEffect(() => {
    let cancelled = false

    async function loadDetails() {
      if (!selectedOrderId) {
        setSelectedOrder(null)
        setDetailsError(null)
        return
      }

      setDetailsLoading(true)
      setDetailsError(null)

      try {
        const data = await fetchOrderDetails(selectedOrderId)
        if (!cancelled) {
          setSelectedOrder(data)
        }
      } catch (err) {
        if (!cancelled) {
          setSelectedOrder(null)
          setDetailsError(err instanceof Error ? err.message : 'Failed to load order details.')
        }
      } finally {
        if (!cancelled) {
          setDetailsLoading(false)
        }
      }
    }

    void loadDetails()

    return () => {
      cancelled = true
    }
  }, [selectedOrderId])

  const filteredOrders = useMemo(
    () => (tab === 'All' ? orders : orders.filter((order) => order.status === tab)),
    [orders, tab],
  )

  return (
    <main className="med-layout">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">My Orders</h1>
          <span className="med-card__badge">{orders.length} total</span>
        </div>

        <div className="tabs">
          {(['All', 'Pending', 'Delivered', 'Cancelled'] as OrdersTab[]).map((value) => (
            <button
              key={value}
              type="button"
              className={`tab-btn ${tab === value ? 'is-active' : ''}`}
              onClick={() => setTab(value)}
            >
              {value}
            </button>
          ))}
        </div>

        {listLoading ? <div className="state-box">Loading orders...</div> : null}
        {!listLoading && listError ? <div className="state-box state-box--error">{listError}</div> : null}

        {!listLoading && !listError ? (
          <div className="med-list">
            {filteredOrders.length === 0 ? (
              <div className="state-box">No orders found for the selected filter.</div>
            ) : (
              filteredOrders.map((order) => (
                <button
                  key={order.id}
                  type="button"
                  className={`med-list__rowButton med-list__rowButton--card ${
                    selectedOrderId === order.id ? 'is-selected' : ''
                  }`}
                  onClick={() => setSelectedOrderId(order.id)}
                >
                  <div className="order-summary-row">
                    <div>
                      <div className="med-list__name">Order #{order.id}</div>
                      <div className="med-list__meta">
                        <span>{new Date(order.createdAt).toLocaleString()}</span>
                        <span>Total Qty: {order.totalQuantity}</span>
                      </div>
                      {order.status === 'Cancelled' && order.cancelledAt ? (
                        <div className="order-meta-extra order-meta-extra--cancelled">
                          Cancelled: {new Date(order.cancelledAt).toLocaleString()}
                        </div>
                      ) : null}
                    </div>
                    <span className={`status-badge status-badge--${order.status.toLowerCase()}`}>
                      {order.status}
                    </span>
                  </div>
                </button>
              ))
            )}
          </div>
        ) : null}
      </section>

      <section className="med-right-panel">
        <OrderDetailsPanel order={selectedOrder} loading={detailsLoading} error={detailsError} />
      </section>
    </main>
  )
}
