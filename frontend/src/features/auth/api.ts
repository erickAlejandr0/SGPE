import { api } from '@/shared/api/client'
import type { AuthResponse, Psicologo } from './types'

export const authApi = {
  login: (email: string, password: string) => api.post<AuthResponse>('/auth/login', { email, password }),
  registrar: (nombre: string, email: string, password: string) =>
    api.post<AuthResponse>('/auth/register', { nombre, email, password }),
  me: () => api.get<Psicologo>('/auth/me'),
}
