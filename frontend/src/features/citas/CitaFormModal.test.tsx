import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { pacientesApi } from '@/features/pacientes/api'
import { renderConProveedores } from '@/test/utils'
import { citasApi } from './api'
import CitaFormModal from './CitaFormModal'

vi.mock('@/features/pacientes/api', () => ({ pacientesApi: { listarActivos: vi.fn() } }))
vi.mock('./api', () => ({ citasApi: { guardar: vi.fn(), eliminar: vi.fn() } }))

const pacientes = [
  { id: 1, nombre: 'Ana', apellido: 'Lopez', email: null, telefono: null, fechaNacimiento: null, motivo: null, activo: true },
  { id: 2, nombre: 'Luis', apellido: 'Perez', email: null, telefono: null, fechaNacimiento: null, motivo: null, activo: true },
]

describe('CitaFormModal', () => {
  beforeEach(() => {
    vi.mocked(pacientesApi.listarActivos).mockResolvedValue(pacientes)
    vi.mocked(citasApi.guardar).mockReset()
  })

  it('crea una cita enviando la fecha en ISO UTC y el primer paciente por defecto', async () => {
    vi.mocked(citasApi.guardar).mockResolvedValue({} as never)
    const onClose = vi.fn()
    renderConProveedores(<CitaFormModal inicio={new Date(2030, 0, 10, 15, 0).toISOString()} onClose={onClose} />)

    await screen.findByRole('option', { name: 'Ana Lopez' })
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    await waitFor(() => expect(citasApi.guardar).toHaveBeenCalled())
    const [id, cuerpo] = vi.mocked(citasApi.guardar).mock.calls[0]
    expect(id).toBeNull()
    expect(cuerpo).toMatchObject({ pacienteId: 1, duracionMin: 50, estado: 'Programada' })
    expect(cuerpo.inicio).toBe(new Date(2030, 0, 10, 15, 0).toISOString())
    await waitFor(() => expect(onClose).toHaveBeenCalled())
  })

  it('muestra el error del servidor (choque de horario) y no cierra el modal', async () => {
    vi.mocked(citasApi.guardar).mockRejectedValue(new Error('Ese horario se cruza con otra cita (Ana Lopez).'))
    const onClose = vi.fn()
    renderConProveedores(<CitaFormModal onClose={onClose} />)

    await screen.findByRole('option', { name: 'Luis Perez' })
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByText(/se cruza con otra cita/)).toBeInTheDocument()
    expect(onClose).not.toHaveBeenCalled()
  })

  it('en edición ofrece eliminar y precarga los datos de la cita', async () => {
    const cita = { id: 9, pacienteId: 2, pacienteNombre: 'Luis Perez', inicio: new Date(2030, 0, 10, 9, 0).toISOString(), duracionMin: 30, estado: 'Completada' as const, notas: 'Buena sesión' }
    renderConProveedores(<CitaFormModal cita={cita} onClose={() => {}} />)

    expect(await screen.findByDisplayValue('Buena sesión')).toBeInTheDocument()
    expect(screen.getByDisplayValue('30')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Eliminar' })).toBeInTheDocument()
  })
})
