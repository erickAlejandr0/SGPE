import type { Rol } from '@/features/auth/types'

export const ROLES: { valor: Rol; etiqueta: string; ayuda: string }[] = [
  { valor: 'Psicologo', etiqueta: 'Psicólogo/a', ayuda: 'Atiende sus propios pacientes, agenda y expedientes.' },
  { valor: 'Admin', etiqueta: 'Administración', ayuda: 'Gestiona el personal y ve casos, pacientes y auditoría (sin contenido clínico).' },
]

export const etiquetaRol = (r: Rol) => ROLES.find((x) => x.valor === r)?.etiqueta ?? r

const ACCIONES: Record<string, string> = {
  crear_cuenta: 'Cuenta creada',
  editar_cuenta: 'Datos editados',
  cambiar_roles: 'Roles modificados',
  activar_cuenta: 'Cuenta activada',
  desactivar_cuenta: 'Cuenta desactivada',
  restablecer_password: 'Contraseña restablecida',
  cambiar_password: 'Cambió su contraseña',
  cuenta_bloqueada: 'Cuenta bloqueada por intentos fallidos',
}
export const etiquetaAccion = (a: string) => ACCIONES[a] ?? a
