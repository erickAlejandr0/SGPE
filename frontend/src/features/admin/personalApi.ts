import { api } from '@/shared/api/client'
import type { Rol } from '@/features/auth/types'
import type { Credencial, Evento, Personal } from './types'

export const personalApi = {
  listar: () => api.get<Personal[]>('/admin/personal'),
  crear: (datos: { nombre: string; email: string; roles: Rol[] }) => api.post<Credencial>('/admin/personal', datos),
  actualizar: (id: number, datos: { nombre: string; email: string }) => api.put<Personal>(`/admin/personal/${id}`, datos),
  cambiarRoles: (id: number, roles: Rol[]) => api.put<Personal>(`/admin/personal/${id}/roles`, { roles }),
  cambiarActivo: (id: number, activo: boolean) => api.patch<Personal>(`/admin/personal/${id}/activo`, { activo }),
  restablecer: (id: number) => api.post<Credencial>(`/admin/personal/${id}/restablecer-password`, {}),
  historial: (id: number) => api.get<Evento[]>(`/admin/personal/${id}/historial`),
}
