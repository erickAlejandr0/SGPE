import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import CambiarPasswordPage from './CambiarPasswordPage'

const cambiarPassword = vi.fn()
vi.mock('./AuthContext', () => ({
  useAuth: () => ({ usuario: { nombre: 'Dra. Ana' }, cambiarPassword, salir: vi.fn() }),
}))

async function llenar(actual: string, nueva: string, repetir: string) {
  await userEvent.type(screen.getByLabelText('Contraseña temporal'), actual)
  await userEvent.type(screen.getByLabelText(/^Nueva contraseña/), nueva)
  await userEvent.type(screen.getByLabelText('Repite la nueva contraseña'), repetir)
  await userEvent.click(screen.getByRole('button', { name: 'Guardar y continuar' }))
}

describe('CambiarPasswordPage', () => {
  beforeEach(() => {
    cambiarPassword.mockReset()
  })

  it('envía la contraseña temporal y la nueva', async () => {
    cambiarPassword.mockResolvedValue(undefined)
    renderConProveedores(<CambiarPasswordPage />)

    await llenar('Temporal-1234', 'MiClavePropia-2026', 'MiClavePropia-2026')

    expect(cambiarPassword).toHaveBeenCalledWith('Temporal-1234', 'MiClavePropia-2026')
  })

  it('no envía nada si la confirmación no coincide', async () => {
    renderConProveedores(<CambiarPasswordPage />)

    await llenar('Temporal-1234', 'MiClavePropia-2026', 'otra-distinta-xx')

    expect(await screen.findByText('Las contraseñas nuevas no coinciden.')).toBeInTheDocument()
    expect(cambiarPassword).not.toHaveBeenCalled()
  })

  it('no permite reutilizar la contraseña temporal', async () => {
    renderConProveedores(<CambiarPasswordPage />)

    await llenar('Temporal-1234', 'Temporal-1234', 'Temporal-1234')

    expect(await screen.findByText(/distinta de la temporal/)).toBeInTheDocument()
    expect(cambiarPassword).not.toHaveBeenCalled()
  })

  it('muestra el error del servidor, por ejemplo una temporal incorrecta', async () => {
    cambiarPassword.mockRejectedValue(new Error('La contraseña actual no es correcta.'))
    renderConProveedores(<CambiarPasswordPage />)

    await llenar('mala-clave-xx', 'MiClavePropia-2026', 'MiClavePropia-2026')

    expect(await screen.findByText('La contraseña actual no es correcta.')).toBeInTheDocument()
  })
})
