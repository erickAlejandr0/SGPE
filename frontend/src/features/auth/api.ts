import { api } from '@/shared/api/client'
import type { AuthResponse, Psicologo } from './types'

export const authApi = {
  login: (email: string, password: string) => api.post<AuthResponse>('/auth/login', { email, password }),
  cambiarPassword: (actual: string, nueva: string) =>
    api.post<AuthResponse>('/auth/cambiar-password', { actual, nueva }),
  me: () => api.get<Psicologo>('/auth/me'),
}
