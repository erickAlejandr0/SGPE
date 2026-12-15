import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import LoginPage from './LoginPage'

const login = vi.fn()
const registrar = vi.fn()
vi.mock('./AuthContext', () => ({ useAuth: () => ({ login, registrar }) }))

describe('LoginPage', () => {
  beforeEach(() => {
    login.mockReset()
    registrar.mockReset()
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

  it('cambia al modo registro y pide el nombre', async () => {
    registrar.mockResolvedValue(undefined)
    renderConProveedores(<LoginPage />)
    expect(screen.queryByLabelText('Nombre completo')).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Crear una cuenta' }))
    await userEvent.type(screen.getByLabelText('Nombre completo'), 'Dra. Ana')
    await userEvent.type(screen.getByLabelText('Correo'), 'ana@test.com')
    await userEvent.type(screen.getByLabelText(/Contraseña/), 'Clave1234!')
    await userEvent.click(screen.getByRole('button', { name: 'Crear cuenta' }))

    await waitFor(() => expect(registrar).toHaveBeenCalledWith('Dra. Ana', 'ana@test.com', 'Clave1234!'))
  })
})
