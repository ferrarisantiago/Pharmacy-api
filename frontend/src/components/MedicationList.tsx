import type { MedicationListItem } from '../api/medicationsApi'

interface MedicationListProps {
  items: MedicationListItem[]
  selectedMedicationId: number | null
  loading: boolean
  error: string | null
  page: number
  totalPages: number
  totalCount: number
  onSelectMedication: (id: number) => void
  onAddToCart: (item: MedicationListItem) => void
  onPreviousPage: () => void
  onNextPage: () => void
}

export function MedicationList({
  items,
  selectedMedicationId,
  loading,
  error,
  page,
  totalPages,
  totalCount,
  onSelectMedication,
  onAddToCart,
  onPreviousPage,
  onNextPage,
}: MedicationListProps) {
  return (
    <div className="med-card">
      <div className="med-card__header">
        <h2>Medications</h2>
        <span className="med-card__badge">{totalCount} total</span>
      </div>

      {loading ? <div className="state-box">Loading medications...</div> : null}
      {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

      {!loading && !error ? (
        <>
          <div className="med-list">
            {items.length === 0 ? (
              <div className="state-box">No medications found.</div>
            ) : (
              items.map((item) => {
                const isSelected = item.id === selectedMedicationId
                const isLowStock = item.stockQuantity <= item.minimumStockLevel
                return (
                  <div key={item.id} className={`med-list__row ${isSelected ? 'is-selected' : ''}`}>
                    <button
                      type="button"
                      className="med-list__rowButton"
                      onClick={() => onSelectMedication(item.id)}
                    >
                      <div className="med-list__name">{item.name}</div>
                      <div className="med-list__meta">
                        <span>{item.code}</span>
                        <span>Stock: {item.stockQuantity}</span>
                      </div>
                      {isLowStock ? <div className="low-stock-text">Low stock</div> : null}
                    </button>
                    <button
                      type="button"
                      className="med-list__addBtn"
                      onClick={() => onAddToCart(item)}
                      disabled={item.stockQuantity <= 0}
                    >
                      Add to cart
                    </button>
                  </div>
                )
              })
            )}
          </div>

          <div className="med-pagination">
            <button type="button" onClick={onPreviousPage} disabled={page <= 1}>
              Previous
            </button>
            <span>
              Page {Math.max(1, page)} of {Math.max(1, totalPages)}
            </span>
            <button type="button" onClick={onNextPage} disabled={page >= totalPages}>
              Next
            </button>
          </div>
        </>
      ) : null}
    </div>
  )
}
