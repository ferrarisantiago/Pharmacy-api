import type { MedicationDetails as MedicationDetailsType } from '../api/medicationsApi'

interface MedicationDetailsProps {
  medication: MedicationDetailsType | null
  loading: boolean
  error: string | null
}

export function MedicationDetails({ medication, loading, error }: MedicationDetailsProps) {
  const isLowStock = Boolean(
    medication && medication.stockQuantity <= medication.minimumStockLevel,
  )

  return (
    <div className="med-card med-card--details">
      <div className="med-card__header">
        <h2>Details</h2>
      </div>

      {loading ? <div className="state-box">Loading medication details...</div> : null}
      {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

      {!loading && !error && !medication ? (
        <div className="state-box">Select a medication to view details.</div>
      ) : null}

      {!loading && !error && medication ? (
        <div className="details-panel">
          {medication.imageUrl ? (
            <img
              className="details-panel__image"
              src={medication.imageUrl}
              alt={`${medication.name} preview`}
            />
          ) : null}

          <div className="details-grid">
            <div>
              <div className="details-label">Name</div>
              <div className="details-value">{medication.name}</div>
            </div>
            <div>
              <div className="details-label">Code</div>
              <div className="details-value">{medication.code}</div>
            </div>
            <div>
              <div className="details-label">Stock</div>
              <div className="details-value">
                {medication.stockQuantity}
                {isLowStock ? <span className="low-stock-text low-stock-text--inline"> Stock is low</span> : null}
              </div>
            </div>
            <div>
              <div className="details-label">Minimum Stock Level</div>
              <div className="details-value">{medication.minimumStockLevel}</div>
            </div>
            <div className="details-grid__full">
              <div className="details-label">Description</div>
              <div className="details-value">{medication.description}</div>
            </div>
            <div className="details-grid__full">
              <div className="details-label">Indications</div>
              <div className="details-value">{medication.indications}</div>
            </div>
          </div>
        </div>
      ) : null}
    </div>
  )
}
