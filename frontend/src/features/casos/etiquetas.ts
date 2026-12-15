import type { EstadoCaso, Motivo, ResultadoCaso, TipoEvento, Urgencia } from './types'

export const MOTIVOS: { valor: Motivo; etiqueta: string }[] = [
  { valor: 'RiesgoPersonal', etiqueta: 'Riesgo para la persona' },
  { valor: 'RiesgoATerceros', etiqueta: 'Riesgo para terceros' },
  { valor: 'SolicitudEntidadExterna', etiqueta: 'Solicitud de una entidad externa' },
  { valor: 'NecesitaDerivacion', etiqueta: 'Necesita derivación' },
  { valor: 'ConvivenciaInstitucional', etiqueta: 'Convivencia institucional' },
  { valor: 'Otro', etiqueta: 'Otro' },
]
export const etiquetaMotivo = (m: Motivo) => MOTIVOS.find((x) => x.valor === m)?.etiqueta ?? m

export const URGENCIAS: { valor: Urgencia; etiqueta: string; ayuda: string }[] = [
  { valor: 'Baja', etiqueta: 'Baja', ayuda: 'Puede esperar a la próxima revisión.' },
  { valor: 'Media', etiqueta: 'Media', ayuda: 'Conviene atenderlo esta semana.' },
  { valor: 'Alta', etiqueta: 'Alta', ayuda: 'Requiere atención en los próximos días.' },
  { valor: 'Inmediata', etiqueta: 'Inmediata', ayuda: 'Requiere hablar con la dirección hoy.' },
]

export const colorUrgencia: Record<Urgencia, string> = {
  Baja: 'bg-slate-200 text-slate-700',
  Media: 'bg-sky-100 text-sky-800',
  Alta: 'bg-amber-100 text-amber-800',
  Inmediata: 'bg-red-100 text-red-700',
}

export const ETIQUETA_ESTADO: Record<EstadoCaso, string> = {
  Abierto: 'Abierto',
  ReunionProgramada: 'Reunión programada',
  EnSeguimiento: 'En seguimiento',
  Cerrado: 'Cerrado',
}
export const colorEstadoCaso: Record<EstadoCaso, string> = {
  Abierto: 'bg-brand-100 text-brand-800',
  ReunionProgramada: 'bg-violet-100 text-violet-800',
  EnSeguimiento: 'bg-sky-100 text-sky-800',
  Cerrado: 'bg-slate-200 text-slate-600',
}

export const RESULTADOS: { valor: ResultadoCaso; etiqueta: string }[] = [
  { valor: 'SinAccionAdicional', etiqueta: 'Sin acción adicional' },
  { valor: 'Derivado', etiqueta: 'Derivado a otra instancia' },
  { valor: 'SeguimientoInterno', etiqueta: 'Seguimiento interno' },
  { valor: 'EscaladoExterno', etiqueta: 'Escalado a una entidad externa' },
]
export const etiquetaResultado = (r: ResultadoCaso) => RESULTADOS.find((x) => x.valor === r)?.etiqueta ?? r

export const ETIQUETA_EVENTO: Record<TipoEvento, string> = {
  Creado: 'Caso elevado',
  Visto: 'Visto por la dirección',
  ReunionProgramada: 'Reunión programada',
  EstadoCambiado: 'Cambio de estado',
  Nota: 'Nota',
  Cerrado: 'Caso cerrado',
  Reabierto: 'Caso reabierto',
}

export const AVISO_NO_CLINICO =
  'Aquí solo se registra un asunto administrativo. Los datos clínicos se conversan en persona con la dirección, nunca por el sistema.'
export const AVISO_NO_EMERGENCIAS =
  'SGPE no es un canal de emergencias. Si hay un riesgo inmediato, contacta a la dirección en persona o por teléfono ahora mismo.'
