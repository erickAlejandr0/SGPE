export type Rol = 'Psicologo' | 'Admin'

export interface Psicologo {
  id: number
  nombre: string
  email: string
  roles: Rol[]
  debeCambiarPassword: boolean
}

export interface AuthResponse {
  token: string
  expiraEn: string
  psicologo: Psicologo
}
