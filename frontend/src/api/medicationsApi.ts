import { authFetch, toQueryString } from './http'

export interface MedicationListItem {
  id: number
  code: string
  name: string
  stockQuantity: number
  minimumStockLevel: number
  imageUrl?: string | null
}

export interface MedicationDetails {
  id: number
  code: string
  name: string
  description: string
  indications: string
  stockQuantity: number
  minimumStockLevel: number
  imageUrl?: string | null
}

export interface MedicationsPageResult {
  items: MedicationListItem[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

interface BackendPagedResponse<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages?: number
}

export const MEDICATIONS_PAGE_SIZE = 10

function isBackendPagedResponse<T>(value: unknown): value is BackendPagedResponse<T> {
  if (!value || typeof value !== 'object') {
    return false
  }

  const candidate = value as Partial<BackendPagedResponse<T>>
  return (
    Array.isArray(candidate.items) &&
    typeof candidate.page === 'number' &&
    typeof candidate.pageSize === 'number' &&
    typeof candidate.totalCount === 'number'
  )
}

export async function fetchMedications(params: {
  query: string
  page: number
  pageSize?: number
}): Promise<MedicationsPageResult> {
  const pageSize = params.pageSize ?? MEDICATIONS_PAGE_SIZE
  const queryString = toQueryString({
    query: params.query,
    page: params.page,
    pageSize,
  })

  const data = await authFetch<unknown>(`/api/medications?${queryString}`)

  if (Array.isArray(data)) {
    const allItems = data as MedicationListItem[]
    const totalCount = allItems.length
    const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
    const safePage = Math.min(Math.max(1, params.page), totalPages)
    const start = (safePage - 1) * pageSize
    const items = allItems.slice(start, start + pageSize)

    return {
      items,
      page: safePage,
      pageSize,
      totalCount,
      totalPages,
    }
  }

  if (isBackendPagedResponse<MedicationListItem>(data)) {
    const totalPages =
      typeof data.totalPages === 'number' && data.totalPages > 0
        ? data.totalPages
        : Math.max(1, Math.ceil(data.totalCount / data.pageSize))

    return {
      items: data.items,
      page: data.page,
      pageSize: data.pageSize,
      totalCount: data.totalCount,
      totalPages,
    }
  }

  throw new Error('Unexpected medications response format.')
}

export function fetchMedicationDetails(id: number): Promise<MedicationDetails> {
  return authFetch<MedicationDetails>(`/api/medications/${id}`)
}
