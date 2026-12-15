export type Motivo =
  | 'RiesgoPersonal'
  | 'RiesgoATerceros'
  | 'SolicitudEntidadExterna'
  | 'NecesitaDerivacion'
  | 'ConvivenciaInstitucional'
  | 'Otro'
export type Urgencia = 'Baja' | 'Media' | 'Alta' | 'Inmediata'
export type EstadoCaso = 'Abierto' | 'ReunionProgramada' | 'EnSeguimiento' | 'Cerrado'
export type ResultadoCaso = 'SinAccionAdicional' | 'Derivado' | 'SeguimientoInterno' | 'EscaladoExterno'
export type TipoEvento = 'Creado' | 'Visto' | 'ReunionProgramada' | 'EstadoCambiado' | 'Nota' | 'Cerrado' | 'Reabierto'

export interface Caso {
  id: number
  pacienteId: number
  pacienteNombre: string
  psicologoId: number
  psicologoNombre: string
  motivo: Motivo
  urgencia: Urgencia
  asunto: string
  estado: EstadoCaso
  autogestionado: boolean
  reunionEn: string | null
  resultado: ResultadoCaso | null
  revision: number
  creadoEn: string
  cerradoEn: string | null
  ultimoMovimiento: string
}

export interface CasoEvento {
  id: number
  fecha: string
  actorId: number
  actorNombre: string
  tipo: TipoEvento
  texto: string | null
}

export interface CasoDetalle {
  caso: Caso
  eventos: CasoEvento[]
}

export interface ElevarCasoInput {
  pacienteId: number
  motivo: Motivo
  urgencia: Urgencia
  asunto: string
}
