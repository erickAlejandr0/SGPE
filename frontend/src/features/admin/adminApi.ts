import { api } from '@/shared/api/client'
import type { Caso, CasoDetalle, EstadoCaso, ResultadoCaso, Urgencia } from '@/features/casos/types'
import type { PacienteAdmin, PaginaAuditoria, ResumenAdmin } from './types'

const qs = (params: Record<string, string | number | undefined>) => {
  const p = new URLSearchParams()
  Object.entries(params).forEach(([k, v]) => v !== undefined && v !== '' && p.set(k, String(v)))
  const s = p.toString()
  return s ? `?${s}` : ''
}

export const adminApi = {
  resumen: () => api.get<ResumenAdmin>('/admin/resumen'),
  pacientes: (q?: string, psicologoId?: number) => api.get<PacienteAdmin[]>(`/admin/pacientes${qs({ q, psicologoId })}`),
  auditoria: (f: { desde?: string; hasta?: string; actorId?: number; accion?: string; antesDeId?: number; limite?: number }) =>
    api.get<PaginaAuditoria>(`/admin/auditoria${qs(f)}`),
}

export const casosAdminApi = {
  listar: (f: { estado?: EstadoCaso; urgencia?: Urgencia; psicologoId?: number }) => api.get<Caso[]>(`/admin/casos${qs(f)}`),
  obtener: (id: number) => api.get<CasoDetalle>(`/admin/casos/${id}`),
  reunion: (id: number, fecha: string, revision: number, texto?: string) =>
    api.post<CasoDetalle>(`/admin/casos/${id}/reunion`, { fecha, revision, texto: texto || null }),
  estado: (id: number, estado: EstadoCaso, revision: number, texto?: string) =>
    api.post<CasoDetalle>(`/admin/casos/${id}/estado`, { estado, revision, texto: texto || null }),
  cerrar: (id: number, resultado: ResultadoCaso, revision: number, texto?: string) =>
    api.post<CasoDetalle>(`/admin/casos/${id}/cerrar`, { resultado, revision, texto: texto || null }),
  nota: (id: number, texto: string) => api.post<CasoDetalle>(`/admin/casos/${id}/notas`, { texto }),
}
