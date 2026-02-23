import { useEffect, useMemo, useState } from 'react'
import type { FormEvent } from 'react'
import type { MedicationDetails as MedicationDetailsType } from '../api/medicationsApi'
import {
  MEDICATIONS_PAGE_SIZE,
  fetchMedicationDetails,
  fetchMedications,
} from '../api/medicationsApi'
import { MedicationDetails } from '../components/MedicationDetails'
import { MedicationList } from '../components/MedicationList'
import { useCart } from '../context/CartContext'

export function MedicationsPage() {
  const { addItem } = useCart()
  const [queryInput, setQueryInput] = useState('')
  const [activeQuery, setActiveQuery] = useState('')
  const [page, setPage] = useState(1)

  const [listItems, setListItems] = useState<Awaited<ReturnType<typeof fetchMedications>>['items']>([])
  const [totalCount, setTotalCount] = useState(0)
  const [totalPages, setTotalPages] = useState(1)
  const [listLoading, setListLoading] = useState(false)
  const [listError, setListError] = useState<string | null>(null)

  const [selectedMedicationId, setSelectedMedicationId] = useState<number | null>(null)
  const [selectedMedication, setSelectedMedication] = useState<MedicationDetailsType | null>(null)
  const [detailsLoading, setDetailsLoading] = useState(false)
  const [detailsError, setDetailsError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false

    async function loadList() {
      setListLoading(true)
      setListError(null)

      try {
        const result = await fetchMedications({
          query: activeQuery,
          page,
          pageSize: MEDICATIONS_PAGE_SIZE,
        })

        if (cancelled) {
          return
        }

        setListItems(result.items)
        setTotalCount(result.totalCount)
        setTotalPages(Math.max(1, result.totalPages))

        if (result.page !== page) {
          setPage(result.page)
        }

        // Keep selection only if the selected medication remains visible on this page.
        if (!result.items.some((item) => item.id === selectedMedicationId)) {
          setSelectedMedicationId(null)
          setSelectedMedication(null)
          setDetailsError(null)
        }
      } catch (err) {
        if (cancelled) {
          return
        }

        setListError(err instanceof Error ? err.message : 'Failed to load medications.')
        setListItems([])
        setTotalCount(0)
        setTotalPages(1)
      } finally {
        if (!cancelled) {
          setListLoading(false)
        }
      }
    }

    void loadList()

    return () => {
      cancelled = true
    }
  }, [activeQuery, page])

  async function handleSelectMedication(id: number) {
    setSelectedMedicationId(id)
    setDetailsLoading(true)
    setDetailsError(null)

    try {
      const details = await fetchMedicationDetails(id)
      setSelectedMedication(details)
    } catch (err) {
      setSelectedMedication(null)
      setDetailsError(err instanceof Error ? err.message : 'Failed to load medication details.')
    } finally {
      setDetailsLoading(false)
    }
  }

  function handleSearchSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSelectedMedicationId(null)
    setSelectedMedication(null)
    setDetailsError(null)
    setPage(1)
    setActiveQuery(queryInput.trim())
  }

  const paginationSummary = useMemo(() => {
    if (totalCount === 0) {
      return '0 results'
    }

    const start = (page - 1) * MEDICATIONS_PAGE_SIZE + 1
    const end = Math.min(totalCount, page * MEDICATIONS_PAGE_SIZE)
    return `${start}-${end} of ${totalCount}`
  }, [page, totalCount])

  return (
    <main className="med-layout">
      <section className="med-card med-card--left">
        <h1 className="med-page-title">Pharmacy Medications</h1>
        <form className="med-search" onSubmit={handleSearchSubmit}>
          <label htmlFor="med-query" className="med-label">
            Search by code or name
          </label>
          <div className="med-search__controls">
            <input
              id="med-query"
              type="text"
              value={queryInput}
              onChange={(e) => setQueryInput(e.target.value)}
              placeholder="e.g. amox, MED-001"
            />
            <button type="submit" disabled={listLoading}>
              {listLoading ? 'Searching...' : 'Search'}
            </button>
          </div>
        </form>

        <div className="med-search__summary">{paginationSummary}</div>

        <MedicationList
          items={listItems}
          selectedMedicationId={selectedMedicationId}
          loading={listLoading}
          error={listError}
          page={page}
          totalPages={totalPages}
          totalCount={totalCount}
          onSelectMedication={handleSelectMedication}
          onAddToCart={(item) =>
            addItem({
              medicationId: item.id,
              name: item.name,
              code: item.code,
              stockQuantity: item.stockQuantity,
            })
          }
          onPreviousPage={() => setPage((current) => Math.max(1, current - 1))}
          onNextPage={() => setPage((current) => Math.min(totalPages, current + 1))}
        />
      </section>

      <section className="med-right-panel">
        <MedicationDetails medication={selectedMedication} loading={detailsLoading} error={detailsError} />
      </section>
    </main>
  )
}
