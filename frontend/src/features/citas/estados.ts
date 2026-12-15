import type { EstadoCita } from './types'

export const ESTADOS: EstadoCita[] = ['Programada', 'Completada', 'Cancelada']

export const colorEstado: Record<EstadoCita, string> = {
  Programada: 'bg-brand-100 text-brand-800',
  Completada: 'bg-slate-200 text-slate-700',
  Cancelada: 'bg-red-100 text-red-700',
}
