import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import { inicioDeSemana, sumarDias } from '@/shared/lib/semana'
import { citasApi } from './api'
import CalendarioPage from './CalendarioPage'

vi.mock('@/features/pacientes/api', () => ({ pacientesApi: { listarActivos: vi.fn().mockResolvedValue([]) } }))
vi.mock('./api', () => ({ citasApi: { listar: vi.fn(), guardar: vi.fn(), eliminar: vi.fn() } }))

describe('CalendarioPage', () => {
  beforeEach(() => vi.mocked(citasApi.listar).mockReset())

  it('dibuja la cita en el día correspondiente y abre su edición al hacer clic', async () => {
    const miercoles = sumarDias(inicioDeSemana(new Date()), 2)
    miercoles.setHours(10, 0, 0, 0)
    vi.mocked(citasApi.listar).mockResolvedValue([
      { id: 1, pacienteId: 1, pacienteNombre: 'Ana Lopez', inicio: miercoles.toISOString(), duracionMin: 50, estado: 'Programada', notas: null },
    ])
    renderConProveedores(<CalendarioPage />)

    const dias = screen.getAllByTestId('dia')
    expect(dias).toHaveLength(7)
    const boton = await within(dias[2]).findByRole('button', { name: /Ana Lopez/ })
    expect(within(dias[1]).queryByText(/Ana Lopez/)).not.toBeInTheDocument()

    await userEvent.click(boton)
    expect(await screen.findByText('Editar cita')).toBeInTheDocument()
  })

  it('abre "Nueva cita" al hacer clic en un espacio libre', async () => {
    vi.mocked(citasApi.listar).mockResolvedValue([])
    renderConProveedores(<CalendarioPage />)

    await userEvent.click(screen.getAllByTestId('dia')[0])

    expect(await screen.findByText('Nueva cita')).toBeInTheDocument()
  })

  it('pide la semana siguiente al navegar', async () => {
    vi.mocked(citasApi.listar).mockResolvedValue([])
    renderConProveedores(<CalendarioPage />)
    await screen.findAllByTestId('dia')
    const primera = vi.mocked(citasApi.listar).mock.calls[0][0]!.desde!

    await userEvent.click(screen.getByRole('button', { name: 'Semana siguiente' }))

    await vi.waitFor(() => expect(vi.mocked(citasApi.listar).mock.calls.length).toBeGreaterThan(1))
    const ultima = vi.mocked(citasApi.listar).mock.calls.at(-1)![0]!.desde!
    expect(new Date(ultima).getTime() - new Date(primera).getTime()).toBeGreaterThanOrEqual(6.9 * 24 * 3600 * 1000)
  })
})
