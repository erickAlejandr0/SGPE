import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { CasoDetalle, EstadoCaso } from '@/features/casos/types'
import { renderConProveedores } from '@/test/utils'
import CasoAdminPage from './CasoAdminPage'

const api = vi.hoisted(() => ({ obtener: vi.fn(), reunion: vi.fn(), estado: vi.fn(), cerrar: vi.fn(), nota: vi.fn(), listar: vi.fn() }))
vi.mock('./adminApi', () => ({ casosAdminApi: api }))

const detalle = (estado: EstadoCaso, revision = 1): CasoDetalle => ({
  caso: {
    id: 5, pacienteId: 1, pacienteNombre: 'Ana Lopez', psicologoId: 2, psicologoNombre: 'Dr. Ruiz', motivo: 'NecesitaDerivacion',
    urgencia: 'Alta', asunto: 'Solicito reunión', estado, autogestionado: false, reunionEn: null,
    resultado: estado === 'Cerrado' ? 'Derivado' : null, revision, creadoEn: '2026-06-01T10:00:00Z',
    cerradoEn: null, ultimoMovimiento: '2026-06-01T10:00:00Z',
  },
  eventos: [
    { id: 1, fecha: '2026-06-01T10:00:00Z', actorId: 2, actorNombre: 'Dr. Ruiz', tipo: 'Creado', texto: null },
    { id: 2, fecha: '2026-06-01T11:00:00Z', actorId: 1, actorNombre: 'Directora', tipo: 'Visto', texto: null },
  ],
})

const montar = () =>
  renderConProveedores(
    <Routes>
      <Route path="/admin/casos/:id" element={<CasoAdminPage />} />
    </Routes>,
    '/admin/casos/5',
  )

describe('CasoAdminPage', () => {
  beforeEach(() => {
    Object.values(api).forEach((f) => f.mockReset())
  })

  it('muestra el caso, la urgencia y la trazabilidad, con el recordatorio de lo clínico en persona', async () => {
    api.obtener.mockResolvedValue(detalle('Abierto'))
    montar()

    expect(await screen.findByText('Solicito reunión')).toBeInTheDocument()
    expect(screen.getByText('Caso elevado')).toBeInTheDocument()
    expect(screen.getByText('Visto por la dirección')).toBeInTheDocument()
    expect(screen.getByText(/se conversan en persona/)).toBeInTheDocument()
  })

  it('pasa el caso a seguimiento enviando la revisión que se está viendo', async () => {
    // Tras el cambio la página vuelve a pedir el caso: ya llega en seguimiento.
    api.obtener.mockResolvedValueOnce(detalle('Abierto', 3)).mockResolvedValue(detalle('EnSeguimiento', 4))
    api.estado.mockResolvedValue(detalle('EnSeguimiento', 4))
    montar()

    await userEvent.click(await screen.findByRole('button', { name: 'Pasar a seguimiento' }))

    await waitFor(() => expect(api.estado).toHaveBeenCalledWith(5, 'EnSeguimiento', 3))
    expect(await screen.findByText('En seguimiento', { selector: 'span' })).toBeInTheDocument()
  })

  it('programa una reunión', async () => {
    api.obtener.mockResolvedValue(detalle('Abierto', 2))
    api.reunion.mockResolvedValue(detalle('ReunionProgramada', 3))
    montar()

    await userEvent.click(await screen.findByRole('button', { name: 'Programar reunión' }))
    await userEvent.type(screen.getByLabelText(/Lugar o indicaciones/), 'Mi oficina')
    await userEvent.click(screen.getByRole('button', { name: 'Programar' }))

    await waitFor(() => expect(api.reunion).toHaveBeenCalledWith(5, expect.stringMatching(/^\d{4}-\d{2}-\d{2}T/), 2, 'Mi oficina'))
  })

  it('cierra el caso con un resultado', async () => {
    api.obtener.mockResolvedValue(detalle('EnSeguimiento', 4))
    api.cerrar.mockResolvedValue(detalle('Cerrado', 5))
    montar()

    await userEvent.click(await screen.findByRole('button', { name: 'Cerrar caso' }))
    await userEvent.selectOptions(screen.getByLabelText('Resultado'), 'Derivado')
    await userEvent.click(screen.getAllByRole('button', { name: 'Cerrar caso' }).at(-1)!)

    await waitFor(() => expect(api.cerrar).toHaveBeenCalledWith(5, 'Derivado', 4, ''))
  })

  it('un caso cerrado solo se puede reabrir: no ofrece notas ni reuniones', async () => {
    api.obtener.mockResolvedValue(detalle('Cerrado', 6))
    api.estado.mockResolvedValue(detalle('Abierto', 7))
    montar()

    await screen.findByText('Solicito reunión')
    expect(screen.queryByRole('button', { name: 'Programar reunión' })).not.toBeInTheDocument()
    expect(screen.queryByLabelText('Agregar una nota')).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Reabrir caso' }))
    await waitFor(() => expect(api.estado).toHaveBeenCalledWith(5, 'Abierto', 6))
  })

  it('avisa del conflicto cuando alguien más cambió el caso', async () => {
    api.obtener.mockResolvedValue(detalle('Abierto', 1))
    api.estado.mockRejectedValue(new Error('El caso cambió mientras lo editabas. Recarga e inténtalo de nuevo.'))
    montar()

    await userEvent.click(await screen.findByRole('button', { name: 'Pasar a seguimiento' }))

    expect(await screen.findByText(/cambió mientras lo editabas/)).toBeInTheDocument()
  })
})
