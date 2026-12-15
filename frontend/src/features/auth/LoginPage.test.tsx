import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import LoginPage from './LoginPage'

const login = vi.fn()
vi.mock('./AuthContext', () => ({ useAuth: () => ({ login }) }))

describe('LoginPage', () => {
  beforeEach(() => {
    login.mockReset()
  })

  it('envía correo y contraseña al iniciar sesión', async () => {
    login.mockResolvedValue(undefined)
    renderConProveedores(<LoginPage />)

    await userEvent.type(screen.getByLabelText('Correo'), 'demo@sgpe.com')
    await userEvent.type(screen.getByLabelText('Contraseña'), 'Demo1234!')
    await userEvent.click(screen.getByRole('button', { name: 'Iniciar sesión' }))

    expect(login).toHaveBeenCalledWith('demo@sgpe.com', 'Demo1234!')
  })

  it('muestra el mensaje de error cuando las credenciales son incorrectas', async () => {
    login.mockRejectedValue(new Error('Correo o contraseña incorrectos.'))
    renderConProveedores(<LoginPage />)

    await userEvent.type(screen.getByLabelText('Correo'), 'a@a.com')
    await userEvent.type(screen.getByLabelText('Contraseña'), 'mala')
    await userEvent.click(screen.getByRole('button', { name: 'Iniciar sesión' }))

    expect(await screen.findByText('Correo o contraseña incorrectos.')).toBeInTheDocument()
  })

  it('ya no permite crear cuentas: el registro lo hace la dirección', () => {
    renderConProveedores(<LoginPage />)

    expect(screen.queryByRole('button', { name: /crear/i })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Nombre completo')).not.toBeInTheDocument()
    expect(screen.getByText(/La dirección crea las cuentas/)).toBeInTheDocument()
  })
})
