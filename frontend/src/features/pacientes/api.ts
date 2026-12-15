import { api } from '@/shared/api/client'
import type { Paciente, PacienteInput } from './types'

export const pacientesApi = {
  listar: (q = '') => api.get<Paciente[]>(`/pacientes?q=${encodeURIComponent(q)}`),
  listarActivos: () => api.get<Paciente[]>('/pacientes?soloActivos=true'),
  obtener: (id: number) => api.get<Paciente>(`/pacientes/${id}`),
  guardar: (id: number | null, datos: PacienteInput) =>
    id ? api.put<Paciente>(`/pacientes/${id}`, datos) : api.post<Paciente>('/pacientes', datos),
  eliminar: (id: number) => api.del(`/pacientes/${id}`),
}
