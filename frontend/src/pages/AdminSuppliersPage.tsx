import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { ApiError } from '../api/http'
import { createSupplier, deleteSupplier, fetchSuppliers, updateSupplier, type SupplierDto } from '../api/adminApi'

interface SupplierFormState {
  name: string
  contactPerson: string
  email: string
  phone: string
}

const EMPTY_FORM: SupplierFormState = {
  name: '',
  contactPerson: '',
  email: '',
  phone: '',
}

function toFormState(supplier: SupplierDto): SupplierFormState {
  return {
    name: supplier.name,
    contactPerson: supplier.contactPerson ?? '',
    email: supplier.email ?? '',
    phone: supplier.phone ?? '',
  }
}

export function AdminSuppliersPage() {
  const [suppliers, setSuppliers] = useState<SupplierDto[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)
  const [refreshKey, setRefreshKey] = useState(0)
  const [showInactive, setShowInactive] = useState(true)
  const [editingSupplierId, setEditingSupplierId] = useState<string | null>(null)
  const [form, setForm] = useState<SupplierFormState>(EMPTY_FORM)
  const [saving, setSaving] = useState(false)
  const [busySupplierId, setBusySupplierId] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    async function loadSuppliers() {
      setLoading(true)
      setError(null)
      try {
        const data = await fetchSuppliers({ includeInactive: showInactive })
        if (!cancelled) {
          setSuppliers(data)
        }
      } catch (err) {
        if (!cancelled) {
          setSuppliers([])
          setError(err instanceof Error ? err.message : 'Failed to load suppliers.')
        }
      } finally {
        if (!cancelled) {
          setLoading(false)
        }
      }
    }

    void loadSuppliers()
    return () => {
      cancelled = true
    }
  }, [refreshKey, showInactive])

  function resetForm() {
    setEditingSupplierId(null)
    setForm(EMPTY_FORM)
    setActionError(null)
  }

  function handleEdit(supplier: SupplierDto) {
    setEditingSupplierId(supplier.id)
    setForm(toFormState(supplier))
    setActionError(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setActionError(null)

    const payload = {
      name: form.name.trim(),
      contactPerson: form.contactPerson.trim() || null,
      email: form.email.trim() || null,
      phone: form.phone.trim() || null,
    }

    try {
      if (editingSupplierId) {
        await updateSupplier(editingSupplierId, payload)
      } else {
        await createSupplier(payload)
      }
      resetForm()
      setRefreshKey((value) => value + 1)
    } catch (err) {
      if (err instanceof ApiError) {
        setActionError(err.errors?.join(' ') || err.message)
      } else {
        setActionError('Failed to save supplier.')
      }
    } finally {
      setSaving(false)
    }
  }

  async function handleSoftDelete(supplier: SupplierDto) {
    const confirmed = window.confirm(`Deactivate supplier ${supplier.name}?`)
    if (!confirmed) return

    setBusySupplierId(supplier.id)
    setActionError(null)
    try {
      await deleteSupplier(supplier.id)
      if (editingSupplierId === supplier.id) {
        resetForm()
      }
      setRefreshKey((value) => value + 1)
    } catch (err) {
      setActionError(err instanceof Error ? err.message : 'Failed to deactivate supplier.')
    } finally {
      setBusySupplierId(null)
    }
  }

  return (
    <main className="med-layout admin-page">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Admin Suppliers</h1>
          <span className="med-card__badge">{suppliers.length} rows</span>
        </div>

        <div className="admin-toolbar">
          <label className="admin-check">
            <input type="checkbox" checked={showInactive} onChange={(event) => setShowInactive(event.target.checked)} />
            Show inactive
          </label>
        </div>

        {actionError ? <div className="state-box state-box--error">{actionError}</div> : null}
        {loading ? <div className="state-box">Loading suppliers...</div> : null}
        {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

        {!loading && !error ? (
          suppliers.length === 0 ? (
            <div className="state-box">No suppliers found.</div>
          ) : (
            <div className="adminList adminGridTable adminGridTable--suppliers" aria-label="Suppliers list">
              <div className="adminGridHeader adminGridHeader--suppliers" aria-hidden="true">
                <div className="colName">Name</div>
                <div className="colContact">Contact</div>
                <div className="colStatus">Status</div>
                <div className="colActions">Actions</div>
              </div>
              {suppliers.map((supplier) => {
                const isBusy = busySupplierId === supplier.id
                return (
                  <article key={supplier.id} className={`adminRow adminGridRow adminGridRow--suppliers${!supplier.isActive ? ' is-deleted' : ''}`}>
                    <div className="adminRowCell adminRowCell--name colName">
                      <div className="adminRowCellLabel">Name</div>
                      <div className="adminRowPrimary" title={supplier.name}>
                        {supplier.name}
                      </div>
                      <div className="adminRowSubtle" title={supplier.email ?? ''}>
                        {supplier.email || 'No email'}
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--contact colContact">
                      <div className="adminRowCellLabel">Contact</div>
                      <div className="adminRowValue" title={supplier.contactPerson ?? supplier.phone ?? ''}>
                        {supplier.contactPerson || supplier.phone || '—'}
                      </div>
                    </div>

                    <div className="adminRowCell adminRowCell--status colStatus">
                      <div className="adminRowCellLabel">Status</div>
                      <div className="adminRowValue">
                        <span className={`status-badge ${supplier.isActive ? 'status-badge--delivered' : 'status-badge--cancelled'}`}>
                          {supplier.isActive ? 'Active' : 'Inactive'}
                        </span>
                      </div>
                    </div>

                    <div className="adminRowActions colActions">
                      <button type="button" className="btn-secondary" onClick={() => handleEdit(supplier)}>
                        Edit
                      </button>
                      {supplier.isActive ? (
                        <button type="button" className="btn-danger" onClick={() => handleSoftDelete(supplier)} disabled={isBusy}>
                          {isBusy ? 'Saving...' : 'Deactivate'}
                        </button>
                      ) : null}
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
            <h2>{editingSupplierId ? 'Edit Supplier' : 'Create Supplier'}</h2>
            {editingSupplierId ? (
              <button type="button" className="btn-secondary" onClick={resetForm}>
                New
              </button>
            ) : null}
          </div>

          <form className="admin-form" onSubmit={handleSubmit}>
            <label className="admin-field">
              Name
              <input value={form.name} onChange={(event) => setForm((c) => ({ ...c, name: event.target.value }))} required />
            </label>
            <label className="admin-field">
              Contact Person
              <input
                value={form.contactPerson}
                onChange={(event) => setForm((c) => ({ ...c, contactPerson: event.target.value }))}
                placeholder="Jane Doe"
              />
            </label>
            <label className="admin-field">
              Email
              <input
                type="email"
                value={form.email}
                onChange={(event) => setForm((c) => ({ ...c, email: event.target.value }))}
                placeholder="supplier@example.com"
              />
            </label>
            <label className="admin-field">
              Phone
              <input value={form.phone} onChange={(event) => setForm((c) => ({ ...c, phone: event.target.value }))} placeholder="+1..." />
            </label>

            <div className="admin-form__actions">
              <button type="submit" disabled={saving}>
                {saving ? 'Saving...' : editingSupplierId ? 'Save Changes' : 'Create Supplier'}
              </button>
              <button type="button" className="btn-secondary" onClick={resetForm} disabled={saving}>
                Reset
              </button>
            </div>
          </form>
        </div>
      </section>
    </main>
  )
}
