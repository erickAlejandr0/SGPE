export interface Paciente {
  id: number
  nombre: string
  apellido: string
  email: string | null
  telefono: string | null
  fechaNacimiento: string | null
  motivo: string | null
  activo: boolean
}

export type PacienteInput = Omit<Paciente, 'id'>
