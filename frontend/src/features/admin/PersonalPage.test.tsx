import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import PersonalPage from './PersonalPage'
import type { Credencial, Personal } from './types'

vi.mock('@/features/auth/AuthContext', () => ({ useAuth: () => ({ usuario: { id: 1, nombre: 'Directora' } }) }))

const cuenta = (o: Partial<Personal>): Personal => ({
  id: 2, nombre: 'Ana Pérez', email: 'ana@test.com', roles: ['Psicologo'], activo: true,
  debeCambiarPassword: false, ultimoLoginEn: null, creadoEn: '2026-06-01T00:00:00Z', pacientes: 3, ...o,
})
const directora = cuenta({ id: 1, nombre: 'Directora', email: 'dir@test.com', roles: ['Psicologo', 'Admin'] })

const api = vi.hoisted(() => ({
  listar: vi.fn(), crear: vi.fn(), actualizar: vi.fn(), cambiarRoles: vi.fn(),
  cambiarActivo: vi.fn(), restablecer: vi.fn(), historial: vi.fn(),
}))
vi.mock('./personalApi', () => ({ personalApi: api }))

describe('PersonalPage', () => {
  beforeEach(() => {
    Object.values(api).forEach((f) => f.mockReset())
    api.listar.mockResolvedValue([directora, cuenta({}), cuenta({ id: 3, nombre: 'Luis Gómez', email: 'luis@test.com', activo: false })])
  })

  it('lista al personal con sus roles, pacientes y estado', async () => {
    renderConProveedores(<PersonalPage />)

    expect(await screen.findByText('Ana Pérez')).toBeInTheDocument()
    expect(screen.getByText('Psicólogo/a + Administración')).toBeInTheDocument()
    expect(screen.getByText('Desactivada')).toBeInTheDocument()
    expect(screen.getByText('(tú)')).toBeInTheDocument()
  })

  it('no ofrece desactivar ni restablecer la propia cuenta', async () => {
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    const filaPropia = screen.getByText('Directora', { selector: 'span.font-medium' }).closest('tr')!
    expect(within(filaPropia).queryByRole('button', { name: 'Desactivar' })).not.toBeInTheDocument()
    expect(within(filaPropia).queryByRole('button', { name: 'Restablecer clave' })).not.toBeInTheDocument()
    expect(within(filaPropia).getByRole('button', { name: 'Roles' })).toBeInTheDocument()
  })

  it('crea una cuenta con los roles marcados y muestra la contraseña temporal una sola vez', async () => {
    const creada: Credencial = { cuenta: cuenta({ id: 9, nombre: 'Marta Ruiz', email: 'marta@test.com', debeCambiarPassword: true }), passwordTemporal: 'Xk7mPq2NrT9vBw4h' }
    api.crear.mockResolvedValue(creada)
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    await userEvent.click(screen.getByRole('button', { name: 'Nueva cuenta' }))
    await userEvent.type(screen.getByLabelText('Nombre completo'), 'Marta Ruiz')
    await userEvent.type(screen.getByLabelText('Correo'), 'marta@test.com')
    await userEvent.click(screen.getByLabelText(/Administración/))
    await userEvent.click(screen.getByRole('button', { name: 'Crear cuenta' }))

    expect(api.crear).toHaveBeenCalledWith({ nombre: 'Marta Ruiz', email: 'marta@test.com', roles: ['Psicologo', 'Admin'] })
    expect(await screen.findByTestId('password-temporal')).toHaveTextContent('Xk7mPq2NrT9vBw4h')
    expect(screen.getByText(/no se volverá a mostrar/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Listo, ya la anoté' }))
    expect(screen.queryByTestId('password-temporal')).not.toBeInTheDocument()
  })

  it('no deja crear una cuenta sin ningún rol', async () => {
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    await userEvent.click(screen.getByRole('button', { name: 'Nueva cuenta' }))
    await userEvent.click(screen.getByLabelText(/Psicólogo\/a/))

    expect(screen.getByRole('button', { name: 'Crear cuenta' })).toBeDisabled()
  })

  it('cambia los roles de una cuenta', async () => {
    api.cambiarRoles.mockResolvedValue(cuenta({ roles: ['Psicologo', 'Admin'] }))
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    const fila = screen.getByText('Ana Pérez').closest('tr')!
    await userEvent.click(within(fila).getByRole('button', { name: 'Roles' }))
    await userEvent.click(screen.getByLabelText(/Administración/))
    await userEvent.click(screen.getByRole('button', { name: 'Guardar roles' }))

    await waitFor(() => expect(api.cambiarRoles).toHaveBeenCalledWith(2, ['Psicologo', 'Admin']))
  })

  it('restablece la contraseña tras confirmar y muestra la nueva temporal', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    api.restablecer.mockResolvedValue({ cuenta: cuenta({}), passwordTemporal: 'NuevaTemporal123' })
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    const fila = screen.getByText('Ana Pérez').closest('tr')!
    await userEvent.click(within(fila).getByRole('button', { name: 'Restablecer clave' }))

    expect(await screen.findByTestId('password-temporal')).toHaveTextContent('NuevaTemporal123')
  })

  it('desactiva una cuenta solo si se confirma y reactiva sin pedir confirmación', async () => {
    const confirmar = vi.spyOn(window, 'confirm').mockReturnValueOnce(false).mockReturnValue(true)
    api.cambiarActivo.mockResolvedValue(cuenta({}))
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    const ana = screen.getByText('Ana Pérez').closest('tr')!
    await userEvent.click(within(ana).getByRole('button', { name: 'Desactivar' }))
    expect(api.cambiarActivo).not.toHaveBeenCalled()

    await userEvent.click(within(ana).getByRole('button', { name: 'Desactivar' }))
    await waitFor(() => expect(api.cambiarActivo).toHaveBeenCalledWith(2, false))

    const luis = screen.getByText('Luis Gómez').closest('tr')!
    confirmar.mockClear()
    await userEvent.click(within(luis).getByRole('button', { name: 'Reactivar' }))
    await waitFor(() => expect(api.cambiarActivo).toHaveBeenCalledWith(3, true))
    expect(confirmar).not.toHaveBeenCalled()
  })

  it('muestra el error del servidor, por ejemplo al intentar dejar el sistema sin administradores', async () => {
    api.cambiarRoles.mockRejectedValue(new Error('Debe quedar al menos un administrador activo.'))
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    await userEvent.click(within(screen.getByText('Ana Pérez').closest('tr')!).getByRole('button', { name: 'Roles' }))
    await userEvent.click(screen.getByLabelText(/Administración/))
    await userEvent.click(screen.getByRole('button', { name: 'Guardar roles' }))

    expect(await screen.findByText('Debe quedar al menos un administrador activo.')).toBeInTheDocument()
  })

  it('muestra el historial de una cuenta con quién hizo cada cambio', async () => {
    api.historial.mockResolvedValue([
      { id: 2, fecha: '2026-06-02T10:00:00Z', actorId: 1, actorNombre: 'Directora', contexto: 'admin', accion: 'cambiar_roles', entidadTipo: 'Cuenta', entidadId: 2, detalle: 'Psicologo → Psicologo, Admin', ip: null },
      { id: 1, fecha: '2026-06-01T10:00:00Z', actorId: 1, actorNombre: 'Directora', contexto: 'admin', accion: 'crear_cuenta', entidadTipo: 'Cuenta', entidadId: 2, detalle: 'Psicologo', ip: null },
    ])
    renderConProveedores(<PersonalPage />)
    await screen.findByText('Ana Pérez')

    await userEvent.click(within(screen.getByText('Ana Pérez').closest('tr')!).getByRole('button', { name: 'Historial' }))

    expect(await screen.findByText('Roles modificados')).toBeInTheDocument()
    expect(screen.getByText('Cuenta creada')).toBeInTheDocument()
    expect(screen.getByText('Psicologo → Psicologo, Admin')).toBeInTheDocument()
  })
})
