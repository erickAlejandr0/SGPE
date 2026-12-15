import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { onUnauthorized, tokenStore } from '@/shared/api/client'
import { authApi } from './api'
import type { AuthResponse, Psicologo } from './types'

interface AuthState {
  usuario: Psicologo | null
  cargando: boolean
  login: (email: string, password: string) => Promise<void>
  registrar: (nombre: string, email: string, password: string) => Promise<void>
  salir: () => void
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const qc = useQueryClient()
  const [usuario, setUsuario] = useState<Psicologo | null>(null)
  const [cargando, setCargando] = useState(() => tokenStore.get() !== null)

  const salir = useCallback(() => {
    tokenStore.clear()
    setUsuario(null)
    qc.clear()
  }, [qc])

  useEffect(() => {
    onUnauthorized.handler = salir
  }, [salir])

  // Restaura la sesión si ya hay un token guardado.
  useEffect(() => {
    if (!tokenStore.get()) return
    authApi
      .me()
      .then(setUsuario)
      .catch(() => tokenStore.clear())
      .finally(() => setCargando(false))
  }, [])

  const aceptar = (r: AuthResponse) => {
    tokenStore.set(r.token)
    setUsuario(r.psicologo)
  }

  const value = useMemo<AuthState>(
    () => ({
      usuario,
      cargando,
      salir,
      login: async (email, password) => aceptar(await authApi.login(email, password)),
      registrar: async (nombre, email, password) => aceptar(await authApi.registrar(nombre, email, password)),
    }),
    [usuario, cargando, salir],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth debe usarse dentro de AuthProvider')
  return ctx
}
