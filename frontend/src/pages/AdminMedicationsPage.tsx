import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { ApiError } from '../api/http'
import {
  adjustMedicationStock,
  createAdminMedication,
  fetchAdminMedications,
  fetchMedicationMovements,
  fetchSuppliers,
  restoreAdminMedication,
  softDeleteAdminMedication,
  updateAdminMedication,
  type AdminMedicationDto,
  type AdminUpsertMedicationRequest,
  type MedicationStockMovementDto,
  type SupplierDto,
} from '../api/adminApi'

interface MedicationFormState {
  code: string
  name: string
  description: string
  indications: string
  imageUrl: string
  stockQuantity: string
  minimumStockLevel: string
  supplierId: string
}

const EMPTY_FORM: MedicationFormState = {
  code: '',
  name: '',
  description: '',
  indications: '',
  imageUrl: '',
  stockQuantity: '0',
  minimumStockLevel: '0',
  supplierId: '',
}

function toFormState(medication: AdminMedicationDto): MedicationFormState {
  return {
    code: medication.code,
    name: medication.name,
    description: medication.description,
    indications: medication.indications,
    imageUrl: medication.imageUrl ?? '',
    stockQuantity: String(medication.stockQuantity),
    minimumStockLevel: String(medication.minimumStockLevel),
    supplierId: medication.supplierId ?? '',
  }
}

function buildPayload(form: MedicationFormState): AdminUpsertMedicationRequest {
  return {
    code: form.code.trim(),
    name: form.name.trim(),
    description: form.description.trim(),
    indications: form.indications.trim(),
    imageUrl: form.imageUrl.trim() || null,
    stockQuantity: Number(form.stockQuantity),
    minimumStockLevel: Number(form.minimumStockLevel),
    supplierId: form.supplierId || null,
  }
}

export function AdminMedicationsPage() {
  const navigate = useNavigate()
  const [medications, setMedications] = useState<AdminMedicationDto[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [query, setQuery] = useState('')
  const [showDeleted, setShowDeleted] = useState(false)
  const [refreshKey, setRefreshKey] = useState(0)
  const [editingMedicationId, setEditingMedicationId] = useState<number | null>(null)
  const [form, setForm] = useState<MedicationFormState>(EMPTY_FORM)
  const [saving, setSaving] = useState(false)
  const [busyMedicationId, setBusyMedicationId] = useState<number | null>(null)
  const [suppliers, setSuppliers] = useState<SupplierDto[]>([])
  const [suppliersError, setSuppliersError] = useState<string | null>(null)
  const [detailTab, setDetailTab] = useState<'details' | 'history'>('details')
  const [movements, setMovements] = useState<MedicationStockMovementDto[]>([])
  const [movementsLoading, setMovementsLoading] = useState(false)
  const [movementsError, setMovementsError] = useState<string | null>(null)
  const [movementsRefreshKey, setMovementsRefreshKey] = useState(0)
  const [adjustQuantity, setAdjustQuantity] = useState('')
  const [adjustNotes, setAdjustNotes] = useState('')
  const [adjustingStock, setAdjustingStock] = useState(false)

  useEffect(() => {
    let cancelled = false

    async function loadMedications() {
      setLoading(true)
      setError(null)

      try {
        const data = await fetchAdminMedications({ query, includeDeleted: showDeleted })
        if (!cancelled) {
          setMedications(data)
        }
      } catch (err) {
        if (!cancelled) {
          setMedications([])
          setError(err instanceof Error ? err.message : 'Failed to load medications.')
        }
      } finally {
        if (!cancelled) {
          setLoading(false)
        }
      }
    }

    void loadMedications()

    return () => {
      cancelled = true
    }
  }, [query, showDeleted, refreshKey])

  useEffect(() => {
    let cancelled = false

    async function loadSuppliers() {
      try {
        const data = await fetchSuppliers({ includeInactive: true })
        if (!cancelled) {
          setSuppliers(data)
          setSuppliersError(null)
        }
      } catch (err) {
        if (!cancelled) {
          setSuppliers([])
          setSuppliersError(err instanceof Error ? err.message : 'Failed to load suppliers.')
        }
      }
    }

    void loadSuppliers()

    return () => {
      cancelled = true
    }
  }, [])

  useEffect(() => {
    let cancelled = false

    async function loadMovements() {
      if (detailTab !== 'history' || editingMedicationId == null) {
        setMovements([])
        setMovementsError(null)
        setMovementsLoading(false)
        return
      }

      setMovementsLoading(true)
      setMovementsError(null)

      try {
        const data = await fetchMedicationMovements(editingMedicationId)
        if (!cancelled) {
          setMovements(data)
        }
      } catch (err) {
        if (!cancelled) {
          setMovements([])
          setMovementsError(err instanceof Error ? err.message : 'Failed to load stock history.')
        }
      } finally {
        if (!cancelled) {
          setMovementsLoading(false)
        }
      }
    }

    void loadMovements()

    return () => {
      cancelled = true
    }
  }, [detailTab, editingMedicationId, movementsRefreshKey])

  function resetForm() {
    setEditingMedicationId(null)
    setForm(EMPTY_FORM)
    setActionError(null)
    setDetailTab('details')
    setAdjustQuantity('')
    setAdjustNotes('')
  }

  function handleFormFieldChange<K extends keyof MedicationFormState>(key: K, value: MedicationFormState[K]) {
    setForm((current) => ({ ...current, [key]: value }))
  }

  function handleEdit(medication: AdminMedicationDto) {
    setEditingMedicationId(medication.id)
    setForm(toFormState(medication))
    setActionError(null)
    setDetailTab('details')
  }

  async function handleAdjustStock(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (editingMedicationId == null) {
      setActionError('Select a medication before adjusting stock.')
      return
    }

    const quantity = Number(adjustQuantity)
    if (!Number.isInteger(quantity) || quantity === 0) {
      setActionError('Adjustment quantity must be a non-zero integer.')
      return
    }

    setAdjustingStock(true)
    setActionError(null)

    try {
      const response = await adjustMedicationStock(editingMedicationId, { quantity, notes: adjustNotes || null })
      setForm((current) => ({ ...current, stockQuantity: String(response.stockQuantity) }))
      setMedications((current) =>
        current.map((medication) =>
          medication.id === editingMedicationId ? { ...medication, stockQuantity: response.stockQuantity } : medication,
        ),
      )
      setAdjustQuantity('')
      setAdjustNotes('')
      setMovementsRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to adjust stock.')
    } finally {
      setAdjustingStock(false)
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setActionError(null)

    try {
      const payload = buildPayload(form)
      if (editingMedicationId == null) {
        await createAdminMedication(payload)
      } else {
        await updateAdminMedication(editingMedicationId, payload)
      }

      resetForm()
      setRefreshKey((value) => value + 1)
    } catch (err) {
      if (err instanceof ApiError) {
        setActionError(err.message)
      } else {
        setActionError('Failed to save medication.')
      }
    } finally {
      setSaving(false)
    }
  }

  async function handleDelete(medication: AdminMedicationDto) {
    const confirmed = window.confirm(`Soft-delete medication ${medication.code} (${medication.name})?`)
    if (!confirmed) {
      return
    }

    setBusyMedicationId(medication.id)
    setActionError(null)

    try {
      await softDeleteAdminMedication(medication.id)
      if (editingMedicationId === medication.id) {
        resetForm()
      }
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to delete medication.')
    } finally {
      setBusyMedicationId(null)
    }
  }

  async function handleRestore(medication: AdminMedicationDto) {
    setBusyMedicationId(medication.id)
    setActionError(null)

    try {
      await restoreAdminMedication(medication.id)
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to restore medication.')
    } finally {
      setBusyMedicationId(null)
    }
  }

  return (
    <main className="med-layout admin-page">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Admin Medications</h1>
          <span className="med-card__badge">{medications.length} rows</span>
        </div>

        <div className="admin-toolbar">
          <label className="admin-field">
            Search
            <input
              type="search"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Code or name"
            />
          </label>

          <label className="admin-check">
            <input
              type="checkbox"
              checked={showDeleted}
              onChange={(event) => setShowDeleted(event.target.checked)}
            />
            Show deleted
          </label>
        </div>

        {actionError ? <div className="state-box state-box--error">{actionError}</div> : null}
        {loading ? <div className="state-box">Loading medications...</div> : null}
        {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

        {!loading && !error ? (
          medications.length === 0 ? (
            <div className="state-box">No medications found.</div>
          ) : (
            <div className="adminList adminGridTable adminGridTable--medications" aria-label="Medications list">
              <div className="adminGridHeader adminGridHeader--medications" aria-hidden="true">
                <div className="colCode">Code</div>
                <div className="colName">Name</div>
                <div className="colStock">Stock</div>
                <div className="colActions">Actions</div>
              </div>
              {medications.map((medication) => {
                const isBusy = busyMedicationId === medication.id
                const isLowStock = medication.stockQuantity <= medication.minimumStockLevel

                return (
                  <article
                    key={medication.id}
                    className={`adminRow adminGridRow adminGridRow--medications${medication.isDeleted ? ' is-deleted' : ''}`}
                  >
                    <div className="adminRowCell adminRowCell--code colCode">
                      <div className="adminRowCellLabel">Code</div>
                      <div className="adminRowCode" title={medication.code}>
                        {medication.code}
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--name colName">
                      <div className="adminRowCellLabel">Name</div>
                      <div className="adminRowPrimary" title={medication.name}>
                        {medication.name}
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--stock colStock">
                      <div className="adminRowCellLabel">Stock</div>
                      <div className="adminRowValue">{medication.stockQuantity}</div>
                    </div>

                    <div className="adminRowActions colActions" aria-label={`Actions for ${medication.name}`}>
                      {isLowStock && medication.supplierId ? (
                        <button
                          type="button"
                          className="btn-secondary"
                          onClick={() =>
                            navigate(
                              `/admin/purchase-orders?medicationId=${medication.id}&supplierId=${medication.supplierId}&quantity=${Math.max(
                                1,
                                medication.minimumStockLevel * 2 - medication.stockQuantity,
                              )}`,
                            )
                          }
                          title="Generate Purchase Order"
                        >
                          PO
                        </button>
                      ) : null}
                      <button type="button" className="btn-secondary" onClick={() => handleEdit(medication)}>
                        Edit
                      </button>
                      {medication.isDeleted ? (
                        <button type="button" onClick={() => handleRestore(medication)} disabled={isBusy}>
                          {isBusy ? 'Restoring...' : 'Restore'}
                        </button>
                      ) : (
                        <button type="button" className="btn-danger" onClick={() => handleDelete(medication)} disabled={isBusy}>
                          {isBusy ? 'Deleting...' : 'Delete'}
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
            <h2>{editingMedicationId == null ? 'Create Medication' : `Edit Medication #${editingMedicationId}`}</h2>
            {editingMedicationId != null ? (
              <div className="admin-form__actions">
                <button type="button" className={detailTab === 'details' ? '' : 'btn-secondary'} onClick={() => setDetailTab('details')}>
                  Details
                </button>
                <button type="button" className={detailTab === 'history' ? '' : 'btn-secondary'} onClick={() => setDetailTab('history')}>
                  Stock History
                </button>
                <button type="button" className="btn-secondary" onClick={resetForm}>
                  New
                </button>
              </div>
            ) : null}
          </div>

          {detailTab === 'history' && editingMedicationId != null ? (
            <div className="admin-form">
              <form className="admin-form" onSubmit={handleAdjustStock}>
                <div className="admin-grid admin-grid--2">
                  <label className="admin-field">
                    Adjust Quantity (+/-)
                    <input
                      type="number"
                      value={adjustQuantity}
                      onChange={(event) => setAdjustQuantity(event.target.value)}
                      placeholder="-5 or 20"
                      required
                    />
                  </label>
                  <label className="admin-field">
                    Notes (optional)
                    <input value={adjustNotes} onChange={(event) => setAdjustNotes(event.target.value)} placeholder="Manual count correction" />
                  </label>
                </div>
                <div className="admin-form__actions">
                  <button type="submit" disabled={adjustingStock}>
                    {adjustingStock ? 'Applying...' : 'Apply Adjustment'}
                  </button>
                </div>
              </form>

              {movementsLoading ? <div className="state-box">Loading stock history...</div> : null}
              {!movementsLoading && movementsError ? <div className="state-box state-box--error">{movementsError}</div> : null}
              {!movementsLoading && !movementsError ? (
                movements.length === 0 ? (
                  <div className="state-box">No stock movements recorded for this medication.</div>
                ) : (
                  <div className="adminStockHistory" aria-label="Stock History">
                    <div className="adminGridHeader adminGridHeader--movements" aria-hidden="true">
                      <div>Date</div>
                      <div>Type</div>
                      <div className="colQty">Qty</div>
                      <div>User</div>
                      <div>Notes</div>
                    </div>
                    {movements.map((movement) => (
                      <div key={movement.id} className="adminGridRow adminGridRow--movements adminStockHistoryRow">
                        <div className="adminStockHistoryCell">
                          <div className="adminRowCellLabel">Date</div>
                          <div className="adminRowValue">{new Date(movement.createdAt).toLocaleString()}</div>
                        </div>
                        <div className="adminStockHistoryCell">
                          <div className="adminRowCellLabel">Type</div>
                          <div className="adminRowValue">{movement.type}</div>
                        </div>
                        <div className="adminStockHistoryCell colQty">
                          <div className="adminRowCellLabel">Qty</div>
                          <div
                            className={`adminRowValue adminStockHistoryQty ${
                              movement.type === 'Purchase'
                                ? 'is-positive'
                                : movement.type === 'Sale'
                                  ? 'is-negative'
                                  : 'is-neutral'
                            }`}
                          >
                            {movement.quantity > 0 ? `+${movement.quantity}` : movement.quantity}
                          </div>
                        </div>
                        <div className="adminStockHistoryCell">
                          <div className="adminRowCellLabel">User</div>
                          <div className="adminRowPrimary" title={movement.createdByUser}>
                            {movement.createdByUser}
                          </div>
                        </div>
                        <div className="adminStockHistoryCell">
                          <div className="adminRowCellLabel">Notes</div>
                          <div className="adminRowPrimary" title={movement.notes ?? ''}>
                            {movement.notes || '—'}
                          </div>
                        </div>
                      </div>
                    ))}
                  </div>
                )
              ) : null}
            </div>
          ) : (
            <form className="admin-form" onSubmit={handleSubmit}>
              <label className="admin-field">
                Code
                <input value={form.code} onChange={(event) => handleFormFieldChange('code', event.target.value)} required />
              </label>

              <label className="admin-field">
                Name
                <input value={form.name} onChange={(event) => handleFormFieldChange('name', event.target.value)} required />
              </label>

              <label className="admin-field">
                Description
                <textarea
                  rows={3}
                  value={form.description}
                  onChange={(event) => handleFormFieldChange('description', event.target.value)}
                  required
                />
              </label>

              <label className="admin-field">
                Indications
                <textarea
                  rows={3}
                  value={form.indications}
                  onChange={(event) => handleFormFieldChange('indications', event.target.value)}
                  required
                />
              </label>

              <label className="admin-field">
                Supplier
                <select value={form.supplierId} onChange={(event) => handleFormFieldChange('supplierId', event.target.value)}>
                  <option value="">Unassigned</option>
                  {suppliers.map((supplier) => (
                    <option key={supplier.id} value={supplier.id}>
                      {supplier.name}
                      {!supplier.isActive ? ' (Inactive)' : ''}
                    </option>
                  ))}
                </select>
              </label>
              {suppliersError ? <div className="state-box state-box--error">{suppliersError}</div> : null}

              <label className="admin-field">
                Image URL
                <input
                  type="url"
                  value={form.imageUrl}
                  onChange={(event) => handleFormFieldChange('imageUrl', event.target.value)}
                  placeholder="https://..."
                />
              </label>

              <div className="admin-grid admin-grid--2">
                <label className="admin-field">
                  Stock Quantity
                  <input
                    type="number"
                    min={0}
                    value={form.stockQuantity}
                    onChange={(event) => handleFormFieldChange('stockQuantity', event.target.value)}
                    required
                  />
                </label>

                <label className="admin-field">
                  Minimum Stock Level
                  <input
                    type="number"
                    min={0}
                    value={form.minimumStockLevel}
                    onChange={(event) => handleFormFieldChange('minimumStockLevel', event.target.value)}
                    required
                  />
                </label>
              </div>

              <div className="admin-form__actions">
                <button type="submit" disabled={saving}>
                  {saving ? 'Saving...' : editingMedicationId == null ? 'Create Medication' : 'Save Changes'}
                </button>
                <button type="button" className="btn-secondary" onClick={resetForm} disabled={saving}>
                  Reset
                </button>
              </div>
            </form>
          )}
        </div>
      </section>
    </main>
  )
}
