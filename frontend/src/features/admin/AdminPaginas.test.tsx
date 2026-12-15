import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import AuditoriaPage from './AuditoriaPage'
import PacientesAdminPage from './PacientesAdminPage'
import ResumenAdminPage from './ResumenAdminPage'

const admin = vi.hoisted(() => ({ resumen: vi.fn(), pacientes: vi.fn(), auditoria: vi.fn() }))
const personal = vi.hoisted(() => ({ listar: vi.fn() }))
vi.mock('./adminApi', () => ({ adminApi: admin }))
vi.mock('./personalApi', () => ({ personalApi: personal }))

const evento = (id: number, accion: string) => ({
  id, fecha: '2026-06-01T10:00:00Z', actorId: 2, actorNombre: 'Ana', contexto: 'psicologo', accion,
  entidadTipo: 'Paciente', entidadId: 9, detalle: null, ip: '10.0.0.1',
})

describe('páginas de administración', () => {
  beforeEach(() => {
    Object.values(admin).forEach((f) => f.mockReset())
    personal.listar.mockReset()
    personal.listar.mockResolvedValue([{ id: 2, nombre: 'Ana', roles: ['Psicologo'] }])
  })

  it('el resumen muestra cifras, urgencias y avisa de casos sin movimiento', async () => {
    admin.resumen.mockResolvedValue({
      personalActivo: 4, psicologosActivos: 3, totalPacientes: 21, casosAbiertos: 5,
      casosAbiertosPorUrgencia: { Baja: 1, Media: 2, Alta: 1, Inmediata: 1 }, casosSinMovimiento: 2,
      diasSinMovimiento: 7, eventosUltimas24h: 33,
    })
    renderConProveedores(<ResumenAdminPage />)

    expect(await screen.findByText('21')).toBeInTheDocument()
    expect(screen.getByText('33')).toBeInTheDocument()
    expect(screen.getByText(/llevan.*más de.*7 días sin movimiento/s)).toBeInTheDocument()
    expect(screen.getByText(/Inmediata:/)).toHaveTextContent('Inmediata: 1')
    expect(screen.getByText(/no incluye contenido clínico/)).toBeInTheDocument()
  })

  it('la lista de pacientes no muestra datos clínicos y filtra por psicólogo', async () => {
    admin.pacientes.mockResolvedValue([
      { id: 1, nombre: 'Ana', apellido: 'Lopez', activo: true, psicologoId: 2, psicologoNombre: 'Dr. Ruiz', creadoEn: '2026-05-01T00:00:00Z', casosAbiertos: 1 },
    ])
    renderConProveedores(<PacientesAdminPage />)

    expect(await screen.findByText('Ana Lopez')).toBeInTheDocument()
    expect(screen.getByText('Dr. Ruiz')).toBeInTheDocument()
    expect(screen.queryByText('Motivo')).not.toBeInTheDocument()

    await userEvent.selectOptions(await screen.findByLabelText('Psicólogo'), '2')
    await vi.waitFor(() => expect(admin.pacientes).toHaveBeenLastCalledWith('', 2))
  })

  it('la auditoría carga por páginas con «Cargar más» y aplica filtros', async () => {
    admin.auditoria
      .mockResolvedValueOnce({ items: [evento(30, 'ver_expediente'), evento(29, 'login_ok')], siguiente: 29 })
      .mockResolvedValueOnce({ items: [evento(28, 'crear_paciente')], siguiente: null })
      .mockResolvedValue({ items: [evento(30, 'ver_expediente')], siguiente: null })
    renderConProveedores(<AuditoriaPage />)

    expect(await screen.findByText('ver_expediente')).toBeInTheDocument()
    expect(screen.queryByText('crear_paciente')).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Cargar más' }))

    expect(await screen.findByText('crear_paciente')).toBeInTheDocument()
    expect(admin.auditoria).toHaveBeenCalledWith(expect.objectContaining({ antesDeId: 29, limite: 50 }))
    expect(screen.queryByRole('button', { name: 'Cargar más' })).not.toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('Acción'), 'login_ok')
    await vi.waitFor(() => expect(admin.auditoria).toHaveBeenLastCalledWith(expect.objectContaining({ accion: 'login_ok' })))
    const tabla = screen.getByRole('table')
    expect(within(tabla).getAllByRole('row').length).toBeGreaterThan(1)
  })
})
