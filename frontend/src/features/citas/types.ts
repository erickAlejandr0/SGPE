export type EstadoCita = 'Programada' | 'Completada' | 'Cancelada'

export interface Cita {
  id: number
  pacienteId: number
  pacienteNombre: string
  inicio: string
  duracionMin: number
  estado: EstadoCita
  notas: string | null
}

export interface CitaInput {
  pacienteId: number
  inicio: string
  duracionMin: number
  estado: EstadoCita
  notas: string | null
}
