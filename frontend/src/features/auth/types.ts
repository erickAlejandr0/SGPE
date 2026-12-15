export interface Psicologo {
  id: number
  nombre: string
  email: string
}

export interface AuthResponse {
  token: string
  expiraEn: string
  psicologo: Psicologo
}
