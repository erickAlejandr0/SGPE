export type TipoEntrada = 'NotaSesion' | 'Evaluacion' | 'PlanTratamiento' | 'Consentimiento'
export type EstadoEntrada = 'Borrador' | 'Firmada' | 'Anulada'

export const TIPOS: Record<TipoEntrada, string> = {
  NotaSesion: 'Nota de sesión',
  Evaluacion: 'Evaluación',
  PlanTratamiento: 'Plan de tratamiento',
  Consentimiento: 'Consentimiento',
}

export interface Entrada {
  id: number
  pacienteId: number
  tipo: TipoEntrada
  citaId: number | null
  estado: EstadoEntrada
  versionActual: number
  /** Contador de cambios: se devuelve al guardar para detectar ediciones simultáneas. */
  revision: number
  titulo: string
  texto: string
  creadoEn: string
  actualizadaEn: string
  firmadaEn: string | null
  anuladaEn: string | null
  motivoAnulacion: string | null
  ultimoMotivo: string | null
}

export interface Expediente {
  pacienteId: number
  entradas: Entrada[]
}

export interface Version {
  numero: number
  titulo: string
  texto: string
  motivo: string | null
  autorId: number
  fecha: string
  hash: string
}

export interface Verificacion {
  integra: boolean
  versionesRevisadas: number
  versionInvalida: number | null
  mensaje: string
}

export interface EntradaInput {
  tipo: TipoEntrada
  titulo: string
  texto: string
  citaId?: number | null
}
