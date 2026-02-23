export class ApiError extends Error {
  status: number
  errors?: string[]

  constructor(status: number, message: string, errors?: string[]) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.errors = errors
  }
}

type UnauthorizedHandler = () => void
type TokenProvider = () => string | null

const API_BASE_URL = (import.meta.env.VITE_API_BASE_URL as string | undefined)?.replace(/\/+$/, '')
let authTokenProvider: TokenProvider | null = null
let unauthorizedHandler: UnauthorizedHandler | null = null

if (!API_BASE_URL) {
  throw new Error('VITE_API_BASE_URL is not set.')
}

function buildUrl(path: string) {
  return `${API_BASE_URL}${path}`
}

export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const response = await fetch(buildUrl(path), {
    headers: {
      ...(init?.body ? { 'Content-Type': 'application/json' } : {}),
      ...(init?.headers ?? {}),
    },
    ...init,
  })

  if (!response.ok) {
    let message = `Request failed with status ${response.status}`
    let errors: string[] | undefined

    try {
      const errorBody = (await response.json()) as {
        message?: string
        title?: string
        detail?: string
        errors?: string[]
      }
      message = errorBody.message ?? errorBody.detail ?? errorBody.title ?? message
      errors = Array.isArray(errorBody.errors) ? errorBody.errors : undefined
    } catch {
      // Ignore parse errors for non-JSON responses.
    }

    throw new ApiError(response.status, message, errors)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export async function authFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const token = authTokenProvider?.()

  const headers = new Headers(init?.headers ?? {})
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }
  if (init?.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json')
  }

  try {
    return await apiFetch<T>(path, { ...init, headers })
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      unauthorizedHandler?.()
    }
    throw error
  }
}

export function configureAuthHttp(options: {
  getToken: TokenProvider
  onUnauthorized: UnauthorizedHandler
}) {
  authTokenProvider = options.getToken
  unauthorizedHandler = options.onUnauthorized
}

export function toQueryString(params: Record<string, string | number | undefined>) {
  const searchParams = new URLSearchParams()

  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      searchParams.set(key, String(value))
    }
  }

  return searchParams.toString()
}
