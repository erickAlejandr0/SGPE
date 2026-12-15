import type { Cita } from '@/features/citas/types'

export interface Resumen {
  pacientesActivos: number
  citasHoy: number
  citasPendientes: number
  proximas: Cita[]
}
