import { useEffect, useState } from 'react'
import { fetchStorageTodayReport, type StorageTodayReport } from '../api/ordersApi'

export function StorageReportsPage() {
  const [report, setReport] = useState<StorageTodayReport | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    async function loadReport() {
      setLoading(true)
      setError(null)

      try {
        const data = await fetchStorageTodayReport()
        if (!cancelled) {
          setReport(data)
        }
      } catch (err) {
        if (!cancelled) {
          setReport(null)
          setError(err instanceof Error ? err.message : 'Failed to load reports.')
        }
      } finally {
        if (!cancelled) {
          setLoading(false)
        }
      }
    }

    void loadReport()

    return () => {
      cancelled = true
    }
  }, [])

  return (
    <main className="med-layout">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Storage Reports</h1>
          <span className="med-card__badge">Today (UTC)</span>
        </div>

        {loading ? <div className="state-box">Loading today report...</div> : null}
        {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

        {!loading && !error && report ? (
          <div className="report-stats">
            <div className="report-stat">
              <div className="report-stat__label">Date (UTC)</div>
              <div className="report-stat__value report-stat__value--small">{report.date}</div>
            </div>
            <div className="report-stat">
              <div className="report-stat__label">Delivered Orders</div>
              <div className="report-stat__value">{report.deliveredOrdersCount}</div>
            </div>
            <div className="report-stat">
              <div className="report-stat__label">Delivered Quantity</div>
              <div className="report-stat__value">{report.deliveredItemsTotalQuantity}</div>
            </div>
          </div>
        ) : null}
      </section>

      <section className="med-right-panel">
        <div className="med-card med-card--details">
          <div className="med-card__header">
            <h2>Top Medications (Today)</h2>
            {report ? <span className="med-card__badge">{report.topMedications.length} rows</span> : null}
          </div>

          {loading ? <div className="state-box">Loading top medications...</div> : null}
          {!loading && error ? <div className="state-box state-box--error">{error}</div> : null}

          {!loading && !error && report ? (
            report.topMedications.length === 0 ? (
              <div className="state-box">No delivered orders recorded for today.</div>
            ) : (
              <div className="report-table-wrap">
                <table className="report-table">
                  <thead>
                    <tr>
                      <th>Name</th>
                      <th>Code</th>
                      <th className="report-table__num">Qty</th>
                    </tr>
                  </thead>
                  <tbody>
                    {report.topMedications.map((item) => (
                      <tr key={`${item.medicationId}-${item.code}`}>
                        <td>{item.name}</td>
                        <td>{item.code}</td>
                        <td className="report-table__num">{item.totalQuantitySold}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )
          ) : null}
        </div>
      </section>
    </main>
  )
}
