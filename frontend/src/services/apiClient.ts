const API_BASE_URL = import.meta.env.VITE_API_URL ?? 'http://localhost:5000/api/v1'

const STORAGE_ACCESS_KEY = 'hlf_access_token'
const STORAGE_REFRESH_KEY = 'hlf_refresh_token'
const STORAGE_TENANT_KEY = 'hlf_tenant_id'

export interface ApiError {
  status: number
  title: string
  detail?: string
  code?: string
  errors?: Record<string, string[]>
}

export function getStoredTokens() {
  return {
    accessToken: localStorage.getItem(STORAGE_ACCESS_KEY),
    refreshToken: localStorage.getItem(STORAGE_REFRESH_KEY),
    tenantId: localStorage.getItem(STORAGE_TENANT_KEY),
  }
}

export function setStoredTokens(accessToken: string, refreshToken: string) {
  localStorage.setItem(STORAGE_ACCESS_KEY, accessToken)
  localStorage.setItem(STORAGE_REFRESH_KEY, refreshToken)
}

export function setStoredTenantId(tenantId: string | null) {
  if (tenantId) {
    localStorage.setItem(STORAGE_TENANT_KEY, tenantId)
  } else {
    localStorage.removeItem(STORAGE_TENANT_KEY)
  }
}

export function clearStoredAuth() {
  localStorage.removeItem(STORAGE_ACCESS_KEY)
  localStorage.removeItem(STORAGE_REFRESH_KEY)
  localStorage.removeItem(STORAGE_TENANT_KEY)
}

let refreshPromise: Promise<string | null> | null = null

async function tryRefreshAccessToken(): Promise<string | null> {
  if (refreshPromise) return refreshPromise

  const { refreshToken } = getStoredTokens()
  if (!refreshToken) return null

  refreshPromise = (async () => {
    try {
      const res = await fetch(`${API_BASE_URL}/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
      })
      if (!res.ok) {
        clearStoredAuth()
        return null
      }
      const data = await res.json()
      setStoredTokens(data.accessToken, data.refreshToken)
      return data.accessToken as string
    } catch {
      return null
    } finally {
      refreshPromise = null
    }
  })()

  return refreshPromise
}

export async function apiRequest<T>(path: string, init?: RequestInit, skipAuth = false): Promise<T> {
  const makeHeaders = (token: string | null, tenantId: string | null): HeadersInit => {
    const headers: Record<string, string> = {
      'Content-Type': 'application/json',
      ...(init?.headers as Record<string, string> | undefined),
    }
    if (!skipAuth && token) {
      headers['Authorization'] = `Bearer ${token}`
    }
    if (!skipAuth && tenantId) {
      headers['X-Tenant-Id'] = tenantId
    }
    return headers
  }

  const { accessToken, tenantId } = getStoredTokens()
  let response = await fetch(`${API_BASE_URL}${path}`, {
    ...init,
    headers: makeHeaders(accessToken, tenantId),
  })

  if (response.status === 401 && !skipAuth) {
    const newAccessToken = await tryRefreshAccessToken()
    if (newAccessToken) {
      const updated = getStoredTokens()
      response = await fetch(`${API_BASE_URL}${path}`, {
        ...init,
        headers: makeHeaders(newAccessToken, updated.tenantId),
      })
    }
  }

  if (!response.ok) {
    let errorBody: Partial<ApiError> = {}
    try {
      errorBody = await response.json()
    } catch {
      // ignore non-json
    }
    throw {
      status: response.status,
      title: errorBody.title ?? 'Erro na comunicação com o servidor.',
      detail: errorBody.detail,
      code: errorBody.code,
      errors: errorBody.errors,
    } satisfies ApiError
  }

  if (response.status === 204) {
    return undefined as T
  }

  return response.json() as Promise<T>
}

export async function apiDownloadCsv(path: string, filename: string): Promise<void> {
  const { accessToken, tenantId } = getStoredTokens()
  const res = await fetch(`${API_BASE_URL}${path}`, {
    headers: {
      ...(accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
      ...(tenantId ? { 'X-Tenant-Id': tenantId } : {}),
    },
  })
  if (!res.ok) throw new Error('Falha ao exportar relatório.')
  const blob = await res.blob()
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = filename
  a.click()
  URL.revokeObjectURL(url)
}
