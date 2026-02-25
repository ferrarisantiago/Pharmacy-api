import { useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import { useSearchParams } from 'react-router-dom'
import { ApiError } from '../api/http'
import {
  cancelPurchaseOrderApi,
  createPurchaseOrder,
  fetchAdminMedications,
  fetchPurchaseOrders,
  fetchSuppliers,
  receivePurchaseOrder,
  type AdminMedicationDto,
  type PurchaseOrderDto,
  type SupplierDto,
} from '../api/adminApi'

interface DraftItem {
  medicationId: string
  quantity: string
}

export function AdminPurchaseOrdersPage() {
  const [searchParams, setSearchParams] = useSearchParams()
  const [orders, setOrders] = useState<PurchaseOrderDto[]>([])
  const [suppliers, setSuppliers] = useState<SupplierDto[]>([])
  const [medications, setMedications] = useState<AdminMedicationDto[]>([])
  const [loadingOrders, setLoadingOrders] = useState(false)
  const [loadingRefs, setLoadingRefs] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)
  const [selectedSupplierId, setSelectedSupplierId] = useState('')
  const [items, setItems] = useState<DraftItem[]>([{ medicationId: '', quantity: '1' }])
  const [creating, setCreating] = useState(false)
  const [busyOrderId, setBusyOrderId] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    async function loadOrders() {
      setLoadingOrders(true)
      setError(null)
      try {
        const data = await fetchPurchaseOrders()
        if (!cancelled) {
          setOrders(data)
        }
      } catch (err) {
        if (!cancelled) {
          setOrders([])
          setError(err instanceof Error ? err.message : 'Failed to load purchase orders.')
        }
      } finally {
        if (!cancelled) {
          setLoadingOrders(false)
        }
      }
    }

    void loadOrders()
    return () => {
      cancelled = true
    }
  }, [refreshKey])

  useEffect(() => {
    let cancelled = false

    async function loadRefs() {
      setLoadingRefs(true)
      try {
        const [supplierData, medicationData] = await Promise.all([
          fetchSuppliers({ includeInactive: false }),
          fetchAdminMedications({ includeDeleted: false }),
        ])
        if (!cancelled) {
          setSuppliers(supplierData.filter((s) => s.isActive))
          setMedications(medicationData.filter((m) => !m.isDeleted))
        }
      } catch (err) {
        if (!cancelled) {
          setActionError(err instanceof Error ? err.message : 'Failed to load suppliers/medications.')
        }
      } finally {
        if (!cancelled) {
          setLoadingRefs(false)
        }
      }
    }

    void loadRefs()
    return () => {
      cancelled = true
    }
  }, [])

  useEffect(() => {
    const medicationId = searchParams.get('medicationId') ?? ''
    const supplierId = searchParams.get('supplierId') ?? ''
    const quantity = searchParams.get('quantity') ?? '1'

    if (medicationId || supplierId) {
      setSelectedSupplierId(supplierId)
      setItems([{ medicationId, quantity: /^\d+$/.test(quantity) ? quantity : '1' }])
      setSearchParams({}, { replace: true })
    }
  }, [searchParams, setSearchParams])

  const medicationOptions = useMemo(
    () => medications.slice().sort((a, b) => a.name.localeCompare(b.name)),
    [medications],
  )

  function updateItem(index: number, patch: Partial<DraftItem>) {
    setItems((current) => current.map((item, i) => (i === index ? { ...item, ...patch } : item)))
  }

  function addItem() {
    setItems((current) => [...current, { medicationId: '', quantity: '1' }])
  }

  function removeItem(index: number) {
    setItems((current) => (current.length <= 1 ? current : current.filter((_, i) => i !== index)))
  }

  async function handleCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setCreating(true)
    setActionError(null)

    try {
      const normalizedItems = items
        .map((item) => ({
          medicationId: Number(item.medicationId),
          quantity: Number(item.quantity),
        }))
        .filter((item) => Number.isInteger(item.medicationId) && item.medicationId > 0 && Number.isInteger(item.quantity) && item.quantity > 0)

      await createPurchaseOrder({
        supplierId: selectedSupplierId,
        items: normalizedItems,
      })

      setSelectedSupplierId('')
      setItems([{ medicationId: '', quantity: '1' }])
      setRefreshKey((value) => value + 1)
    } catch (err) {
      if (err instanceof ApiError) {
        setActionError(err.errors?.join(' ') || err.message)
      } else {
        setActionError('Failed to create purchase order.')
      }
    } finally {
      setCreating(false)
    }
  }

  async function handleReceive(orderId: string) {
    setBusyOrderId(orderId)
    setActionError(null)
    try {
      await receivePurchaseOrder(orderId)
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to receive purchase order.')
    } finally {
      setBusyOrderId(null)
    }
  }

  async function handleCancel(orderId: string) {
    const confirmed = window.confirm(`Cancel purchase order ${orderId}?`)
    if (!confirmed) return

    setBusyOrderId(orderId)
    setActionError(null)
    try {
      await cancelPurchaseOrderApi(orderId)
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to cancel purchase order.')
    } finally {
      setBusyOrderId(null)
    }
  }

  return (
    <main className="med-layout admin-page">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Purchase Orders</h1>
          <span className="med-card__badge">{orders.length} rows</span>
        </div>

        {actionError ? <div className="state-box state-box--error">{actionError}</div> : null}
        {loadingOrders ? <div className="state-box">Loading purchase orders...</div> : null}
        {!loadingOrders && error ? <div className="state-box state-box--error">{error}</div> : null}

        {!loadingOrders && !error ? (
          orders.length === 0 ? (
            <div className="state-box">No purchase orders yet.</div>
          ) : (
            <div className="adminList adminGridTable adminGridTable--purchaseOrders" aria-label="Purchase orders list">
              <div className="adminGridHeader adminGridHeader--purchaseOrders" aria-hidden="true">
                <div className="colName">Supplier</div>
                <div className="colCreated">Created</div>
                <div className="colStatus">Status</div>
                <div className="colItems">Items</div>
                <div className="colActions">Actions</div>
              </div>

              {orders.map((order) => {
                const isBusy = busyOrderId === order.id
                return (
                  <article key={order.id} className="adminRow adminGridRow adminGridRow--purchaseOrders">
                    <div className="adminRowCell adminRowCell--name colName">
                      <div className="adminRowCellLabel">Supplier</div>
                      <div className="adminRowPrimary" title={order.supplierName}>
                        {order.supplierName}
                      </div>
                      <div className="adminRowSubtle" title={order.createdByUser}>
                        By {order.createdByUser}
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--created colCreated">
                      <div className="adminRowCellLabel">Created</div>
                      <div className="adminRowValue">{new Date(order.createdAt).toLocaleString()}</div>
                    </div>

                    <div className="adminRowCell adminRowCell--status colStatus">
                      <div className="adminRowCellLabel">Status</div>
                      <div className="adminRowValue">
                        <span
                          className={`status-badge ${
                            order.status === 'Cancelled'
                              ? 'status-badge--cancelled'
                              : order.status === 'Received'
                                ? 'status-badge--delivered'
                                : 'status-badge--pending'
                          }`}
                        >
                          {order.status}
                        </span>
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--items colItems">
                      <div className="adminRowCellLabel">Items</div>
                      <div className="adminRowValue">
                        {order.items.length} item{order.items.length === 1 ? '' : 's'}
                      </div>
                    </div>

                    <div className="adminRowActions colActions">
                      {order.status === 'Pending' ? (
                        <>
                          <button type="button" onClick={() => handleReceive(order.id)} disabled={isBusy}>
                            {isBusy ? 'Saving...' : 'Receive'}
                          </button>
                          <button type="button" className="btn-danger" onClick={() => handleCancel(order.id)} disabled={isBusy}>
                            Cancel
                          </button>
                        </>
                      ) : (
                        <button type="button" className="btn-secondary" disabled>
                          {order.status}
                        </button>
                      )}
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
            <h2>Create Purchase Order</h2>
            {loadingRefs ? <span className="med-card__badge">Loading refs...</span> : null}
          </div>

          <form className="admin-form" onSubmit={handleCreate}>
            <label className="admin-field">
              Supplier
              <select value={selectedSupplierId} onChange={(event) => setSelectedSupplierId(event.target.value)} required>
                <option value="">Select supplier</option>
                {suppliers.map((supplier) => (
                  <option key={supplier.id} value={supplier.id}>
                    {supplier.name}
                  </option>
                ))}
              </select>
            </label>

            <div className="admin-form">
              <div className="med-card__header">
                <h3>Items</h3>
                <button type="button" className="btn-secondary" onClick={addItem}>
                  Add Item
                </button>
              </div>

              {items.map((item, index) => (
                <div key={`draft-item-${index}`} className="admin-grid admin-grid--2">
                  <label className="admin-field">
                    Medication
                    <select
                      value={item.medicationId}
                      onChange={(event) => updateItem(index, { medicationId: event.target.value })}
                      required
                    >
                      <option value="">Select medication</option>
                      {medicationOptions.map((medication) => (
                        <option key={medication.id} value={String(medication.id)}>
                          {medication.code} - {medication.name}
                          {medication.stockQuantity <= medication.minimumStockLevel ? ' (Low stock)' : ''}
                        </option>
                      ))}
                    </select>
                  </label>

                  <label className="admin-field">
                    Quantity
                    <div className="adminInlineField">
                      <input
                        type="number"
                        min={1}
                        value={item.quantity}
                        onChange={(event) => updateItem(index, { quantity: event.target.value })}
                        required
                      />
                      <button type="button" className="btn-secondary" onClick={() => removeItem(index)} disabled={items.length <= 1}>
                        Remove
                      </button>
                    </div>
                  </label>
                </div>
              ))}
            </div>

            <div className="admin-form__actions">
              <button type="submit" disabled={creating || loadingRefs}>
                {creating ? 'Creating...' : 'Create Purchase Order'}
              </button>
            </div>
          </form>
        </div>
      </section>
    </main>
  )
}
