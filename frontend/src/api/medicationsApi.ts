export interface MedicationListItem {
  id: number
  code: string
  name: string
  stockQuantity: number
  imageUrl?: string | null
}

export interface MedicationDetails {
  id: number
  code: string
  name: string
  description: string
  indications: string
  stockQuantity: number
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

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/+$/, '')
export const MEDICATIONS_PAGE_SIZE = 10

if (!API_BASE_URL) {
  throw new Error('VITE_API_BASE_URL is not set.')
}

function toQueryString(params: Record<string, string | number | undefined>) {
  const searchParams = new URLSearchParams()

  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      searchParams.set(key, String(value))
    }
  }

  return searchParams.toString()
}

async function fetchJson<T>(path: string): Promise<T> {
  const response = await fetch(`${API_BASE_URL}${path}`)

  if (!response.ok) {
    let message = `Request failed with status ${response.status}`

    try {
      const errorBody = (await response.json()) as { message?: string; title?: string }
      message = errorBody.message ?? errorBody.title ?? message
    } catch {
      // Ignore JSON parse errors for non-JSON responses.
    }

    throw new Error(message)
  }

  return (await response.json()) as T
}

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

  const data = await fetchJson<unknown>(`/api/medications?${queryString}`)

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
  return fetchJson<MedicationDetails>(`/api/medications/${id}`)
}
