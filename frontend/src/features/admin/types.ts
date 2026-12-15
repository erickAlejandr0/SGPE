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
