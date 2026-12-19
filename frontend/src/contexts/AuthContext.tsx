import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import {
  apiRequest,
  clearStoredAuth,
  getStoredTokens,
  setStoredTenantId,
  setStoredTokens,
} from '../services/apiClient'
import type { AuthResponse, TenantSummary, UserProfile } from '../types/api'

interface AuthContextValue {
  user: UserProfile | null
  activeTenant: TenantSummary | null
  isLoading: boolean
  isAuthenticated: boolean
  loginWithResponse: (auth: AuthResponse) => void
  selectTenant: (tenantId: string) => void
  refreshProfile: () => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient()
  const [user, setUser] = useState<UserProfile | null>(null)
  const [activeTenantId, setActiveTenantId] = useState<string | null>(() => getStoredTokens().tenantId)
  const [isLoading, setIsLoading] = useState(true)

  const syncTenantSelection = useCallback((profile: UserProfile, preferredTenantId: string | null) => {
    const valid = profile.tenants.find((t) => t.id === preferredTenantId) ?? profile.tenants[0] ?? null
    const nextId = valid?.id ?? null
    setActiveTenantId(nextId)
    setStoredTenantId(nextId)
  }, [])

  const refreshProfile = useCallback(async () => {
    const { accessToken, tenantId } = getStoredTokens()
    if (!accessToken) {
      setUser(null)
      setIsLoading(false)
      return
    }
    try {
      const profile = await apiRequest<UserProfile>('/auth/me')
      setUser(profile)
      syncTenantSelection(profile, tenantId)
    } catch {
      clearStoredAuth()
      setUser(null)
      setActiveTenantId(null)
    } finally {
      setIsLoading(false)
    }
  }, [syncTenantSelection])

  useEffect(() => {
    refreshProfile()
  }, [refreshProfile])

  const loginWithResponse = useCallback(
    (auth: AuthResponse) => {
      setStoredTokens(auth.accessToken, auth.refreshToken)
      setUser(auth.user)
      syncTenantSelection(auth.user, getStoredTokens().tenantId)
      queryClient.clear()
    },
    [queryClient, syncTenantSelection],
  )

  const selectTenant = useCallback(
    (tenantId: string) => {
      setActiveTenantId(tenantId)
      setStoredTenantId(tenantId)
      queryClient.invalidateQueries()
    },
    [queryClient],
  )

  const logout = useCallback(async () => {
    const { refreshToken } = getStoredTokens()
    if (refreshToken) {
      try {
        await apiRequest('/auth/logout', { method: 'POST', body: JSON.stringify({ refreshToken }) }, true)
      } catch {
        // ignore logout error
      }
    }
    clearStoredAuth()
    setUser(null)
    setActiveTenantId(null)
    queryClient.clear()
  }, [queryClient])

  const activeTenant = user?.tenants.find((t) => t.id === activeTenantId) ?? null

  return (
    <AuthContext.Provider
      value={{
        user,
        activeTenant,
        isLoading,
        isAuthenticated: Boolean(user),
        loginWithResponse,
        selectTenant,
        refreshProfile,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth deve ser usado dentro de AuthProvider')
  return ctx
}
