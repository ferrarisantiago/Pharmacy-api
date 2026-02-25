import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { ApiError } from '../api/http'
import { fetchAdminRangeReport, fetchSupervisorTodayReport, type AdminRangeReport } from '../api/adminApi'
import type { StorageTodayReport, StorageTopMedicationReportItem } from '../api/ordersApi'

function todayDateInputValue() {
  return new Date().toISOString().slice(0, 10)
}

function TopMedicationsResponsiveList({
  items,
  emptyMessage,
  keyPrefix,
}: {
  items: StorageTopMedicationReportItem[]
  emptyMessage: string
  keyPrefix: string
}) {
  if (items.length === 0) {
    return <div className="state-box">{emptyMessage}</div>
  }

  return (
    <div className="admin-row-list admin-row-list--topmeds" aria-label="Top medications">
      {items.map((item) => (
        <article key={`${keyPrefix}-${item.medicationId}-${item.code}`} className="admin-row-card admin-row-card--report">
          <div className="admin-row-card__cell admin-row-card__cell--name">
            <div className="admin-row-card__label">Medication</div>
            <div className="admin-row-card__value admin-row-card__value--title" title={item.name}>
              {item.name}
            </div>
          </div>

          <div className="admin-row-card__cell admin-row-card__cell--code">
            <div className="admin-row-card__label">Code</div>
            <div className="admin-row-card__value admin-row-card__value--mono" title={item.code}>
              {item.code}
            </div>
          </div>

          <div className="admin-row-card__cell admin-row-card__cell--qty">
            <div className="admin-row-card__label">Qty</div>
            <div className="admin-row-card__value admin-row-card__value--numeric">{item.totalQuantitySold}</div>
          </div>
        </article>
      ))}
    </div>
  )
}

export function AdminReportsPage() {
  const [todayReport, setTodayReport] = useState<StorageTodayReport | null>(null)
  const [todayLoading, setTodayLoading] = useState(true)
  const [todayError, setTodayError] = useState<string | null>(null)

  const [fromDate, setFromDate] = useState(todayDateInputValue())
  const [toDate, setToDate] = useState(todayDateInputValue())
  const [rangeReport, setRangeReport] = useState<AdminRangeReport | null>(null)
  const [rangeLoading, setRangeLoading] = useState(false)
  const [rangeError, setRangeError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    async function loadTodayReport() {
      setTodayLoading(true)
      setTodayError(null)

      try {
        const data = await fetchSupervisorTodayReport()
        if (!cancelled) {
          setTodayReport(data)
        }
      } catch (err) {
        if (!cancelled) {
          setTodayReport(null)
          setTodayError(err instanceof Error ? err.message : 'Failed to load today report.')
        }
      } finally {
        if (!cancelled) {
          setTodayLoading(false)
        }
      }
    }

    void loadTodayReport()

    return () => {
      cancelled = true
    }
  }, [])

  async function handleLoadRange(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setRangeLoading(true)
    setRangeError(null)

    try {
      const data = await fetchAdminRangeReport(fromDate, toDate)
      setRangeReport(data)
    } catch (err) {
      if (err instanceof ApiError) {
        setRangeReport(null)
        setRangeError(err.message)
      } else {
        setRangeReport(null)
        setRangeError('Failed to load range report.')
      }
    } finally {
      setRangeLoading(false)
    }
  }

  return (
    <main className="med-layout admin-page">
      <section className="med-card med-card--left">
        <div className="med-card__header">
          <h1 className="med-page-title">Supervisor Reports</h1>
          <span className="med-card__badge">UTC Date Logic</span>
        </div>

        <div className="med-card__header admin-subheader">
          <h2>Today Report</h2>
          <span className="med-card__badge">Same as Storage</span>
        </div>

        {todayLoading ? <div className="state-box">Loading today report...</div> : null}
        {!todayLoading && todayError ? <div className="state-box state-box--error">{todayError}</div> : null}
        {!todayLoading && !todayError && todayReport ? (
          <>
            <div className="report-stats">
              <div className="report-stat">
                <div className="report-stat__label">Date (UTC)</div>
                <div className="report-stat__value report-stat__value--small">{todayReport.date}</div>
              </div>
              <div className="report-stat">
                <div className="report-stat__label">Delivered Orders</div>
                <div className="report-stat__value">{todayReport.deliveredOrdersCount}</div>
              </div>
              <div className="report-stat">
                <div className="report-stat__label">Delivered Quantity</div>
                <div className="report-stat__value">{todayReport.deliveredItemsTotalQuantity}</div>
              </div>
            </div>
            <TopMedicationsResponsiveList
              items={todayReport.topMedications}
              emptyMessage="No delivered orders recorded for today."
              keyPrefix="today"
            />
          </>
        ) : null}
      </section>

      <section className="med-right-panel">
        <div className="med-card med-card--details">
          <div className="med-card__header">
            <h2>Date Range Report</h2>
          </div>

          <form className="admin-form" onSubmit={handleLoadRange}>
            <div className="admin-grid admin-grid--2">
              <label className="admin-field">
                From (UTC date)
                <input type="date" value={fromDate} onChange={(event) => setFromDate(event.target.value)} required />
              </label>
              <label className="admin-field">
                To (UTC date)
                <input type="date" value={toDate} onChange={(event) => setToDate(event.target.value)} required />
              </label>
            </div>
            <div className="admin-form__actions">
              <button type="submit" disabled={rangeLoading}>
                {rangeLoading ? 'Loading...' : 'Load Range Report'}
              </button>
            </div>
          </form>

          {rangeError ? <div className="state-box state-box--error">{rangeError}</div> : null}

          {rangeReport ? (
            <>
              <div className="report-stats">
                <div className="report-stat">
                  <div className="report-stat__label">From</div>
                  <div className="report-stat__value report-stat__value--small">{rangeReport.from}</div>
                </div>
                <div className="report-stat">
                  <div className="report-stat__label">To</div>
                  <div className="report-stat__value report-stat__value--small">{rangeReport.to}</div>
                </div>
                <div className="report-stat">
                  <div className="report-stat__label">Delivered Orders</div>
                  <div className="report-stat__value">{rangeReport.deliveredOrdersCount}</div>
                </div>
                <div className="report-stat">
                  <div className="report-stat__label">Delivered Quantity</div>
                  <div className="report-stat__value">{rangeReport.deliveredItemsTotalQuantity}</div>
                </div>
              </div>

              <TopMedicationsResponsiveList
                items={rangeReport.topMedications}
                emptyMessage="No delivered orders found in the selected UTC date range."
                keyPrefix="range"
              />
            </>
          ) : null}
        </div>
      </section>
    </main>
  )
}
