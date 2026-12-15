import type { Rol } from '@/features/auth/types'

export interface Personal {
  id: number
  nombre: string
  email: string
  roles: Rol[]
  activo: boolean
  debeCambiarPassword: boolean
  ultimoLoginEn: string | null
  creadoEn: string
  pacientes: number
}

export interface Credencial {
  cuenta: Personal
  passwordTemporal: string
}

export interface Evento {
  id: number
  fecha: string
  actorId: number | null
  actorNombre: string | null
  contexto: string
  accion: string
  entidadTipo: string | null
  entidadId: number | null
  detalle: string | null
  ip: string | null
}

export interface ResumenAdmin {
  personalActivo: number
  psicologosActivos: number
  totalPacientes: number
  casosAbiertos: number
  casosAbiertosPorUrgencia: Record<string, number>
  casosSinMovimiento: number
  diasSinMovimiento: number
  eventosUltimas24h: number
}

export interface PacienteAdmin {
  id: number
  nombre: string
  apellido: string
  activo: boolean
  psicologoId: number
  psicologoNombre: string
  creadoEn: string
  casosAbiertos: number
}

export interface PaginaAuditoria {
  items: Evento[]
  siguiente: number | null
}
