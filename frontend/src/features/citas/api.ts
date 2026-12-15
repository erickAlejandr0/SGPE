import { api } from '@/shared/api/client'
import type { Cita, CitaInput } from './types'

export const citasApi = {
  listar: () => api.get<Cita[]>('/citas'),
  guardar: (id: number | null, datos: CitaInput) =>
    id ? api.put<Cita>(`/citas/${id}`, datos) : api.post<Cita>('/citas', datos),
  eliminar: (id: number) => api.del(`/citas/${id}`),
}
