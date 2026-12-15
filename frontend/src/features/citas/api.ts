import { api } from '@/shared/api/client'
import type { Cita, CitaInput } from './types'

export interface FiltroCitas {
  desde?: string
  hasta?: string
  pacienteId?: number
}

export const citasApi = {
  listar: (f: FiltroCitas = {}) => {
    const q = new URLSearchParams()
    if (f.desde) q.set('desde', f.desde)
    if (f.hasta) q.set('hasta', f.hasta)
    if (f.pacienteId) q.set('pacienteId', String(f.pacienteId))
    const s = q.toString()
    return api.get<Cita[]>(`/citas${s ? `?${s}` : ''}`)
  },
  guardar: (id: number | null, datos: CitaInput) =>
    id ? api.put<Cita>(`/citas/${id}`, datos) : api.post<Cita>('/citas', datos),
  eliminar: (id: number) => api.del(`/citas/${id}`),
}
