import { screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import MisCasosPage from './MisCasosPage'
import type { Caso } from './types'

const listar = vi.hoisted(() => vi.fn())
vi.mock('./api', () => ({ casosApi: { listar } }))

const caso: Caso = {
  id: 3, pacienteId: 1, pacienteNombre: 'Ana Lopez', psicologoId: 2, psicologoNombre: 'Dr. Ruiz', motivo: 'Otro',
  urgencia: 'Media', asunto: 'Coordinar derivación', estado: 'ReunionProgramada', autogestionado: false,
  reunionEn: null, resultado: null, revision: 2, creadoEn: '2026-06-01T10:00:00Z', cerradoEn: null,
  ultimoMovimiento: '2026-06-02T10:00:00Z',
}

describe('MisCasosPage', () => {
  beforeEach(() => {
    listar.mockReset()
  })

  it('lista los casos elevados con su estado y enlaza al detalle', async () => {
    listar.mockResolvedValue([caso])
    renderConProveedores(<MisCasosPage />)

    const enlace = await screen.findByRole('link', { name: /Coordinar derivación/ })
    expect(enlace).toHaveAttribute('href', '/casos/3')
    expect(screen.getByText('Reunión programada')).toBeInTheDocument()
    expect(screen.getByText(/no es un canal de emergencias/)).toBeInTheDocument()
  })

  it('indica cuando no hay casos', async () => {
    listar.mockResolvedValue([])
    renderConProveedores(<MisCasosPage />)

    expect(await screen.findByText('No has elevado ningún caso.')).toBeInTheDocument()
  })
})
