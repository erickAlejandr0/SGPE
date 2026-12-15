import { api } from '@/shared/api/client'
import type { Entrada, EntradaInput, Expediente, Verificacion, Version } from './types'

export const expedienteApi = {
  obtener: (pacienteId: number) => api.get<Expediente>(`/pacientes/${pacienteId}/expediente`),
  crear: (pacienteId: number, datos: EntradaInput) =>
    api.post<Entrada>(`/pacientes/${pacienteId}/expediente/entradas`, datos),
  /** Borrador: se edita en el sitio. Firmada: crea una versión nueva y exige `motivo`. */
  actualizar: (id: number, d: { titulo: string; texto: string; revisionBase: number; motivo?: string }) =>
    api.put<Entrada>(`/entradas/${id}`, d),
  firmar: (id: number, revisionBase: number) => api.post<Entrada>(`/entradas/${id}/firmar`, { revisionBase }),
  anular: (id: number, motivo: string, revisionBase: number) =>
    api.post<Entrada>(`/entradas/${id}/anular`, { motivo, revisionBase }),
  versiones: (id: number) => api.get<Version[]>(`/entradas/${id}/versiones`),
  restaurar: (id: number, numero: number, revisionBase: number) =>
    api.post<Entrada>(`/entradas/${id}/versiones/${numero}/restaurar`, { revisionBase }),
  verificar: (id: number) => api.get<Verificacion>(`/entradas/${id}/verificar`),
}
