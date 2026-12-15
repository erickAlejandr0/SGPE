import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import ElevarCasoModal from './ElevarCasoModal'

const elevar = vi.hoisted(() => vi.fn())
vi.mock('./api', () => ({ casosApi: { elevar } }))

describe('ElevarCasoModal', () => {
  beforeEach(() => {
    elevar.mockReset()
  })

  it('avisa que no se registran datos clínicos y envía motivo, urgencia y asunto', async () => {
    elevar.mockResolvedValue({ caso: { id: 7 }, eventos: [] })
    const onClose = vi.fn()
    renderConProveedores(<ElevarCasoModal pacienteId={4} pacienteNombre="Ana Lopez" onClose={onClose} />)

    expect(screen.getByText(/datos clínicos se conversan en persona/)).toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText('Motivo'), 'RiesgoPersonal')
    await userEvent.selectOptions(screen.getByLabelText(/^Urgencia/), 'Alta')
    await userEvent.type(screen.getByLabelText(/Asunto/), 'Solicito reunión urgente')
    await userEvent.click(screen.getByRole('button', { name: 'Elevar a la dirección' }))

    expect(elevar).toHaveBeenCalledWith({ pacienteId: 4, motivo: 'RiesgoPersonal', urgencia: 'Alta', asunto: 'Solicito reunión urgente' })
    await vi.waitFor(() => expect(onClose).toHaveBeenCalled())
  })

  it('con urgencia inmediata recuerda que el sistema no es un canal de emergencias', async () => {
    renderConProveedores(<ElevarCasoModal pacienteId={4} pacienteNombre="Ana Lopez" onClose={vi.fn()} />)
    expect(screen.queryByText(/no es un canal de emergencias/)).not.toBeInTheDocument()

    await userEvent.selectOptions(screen.getByLabelText(/^Urgencia/), 'Inmediata')

    expect(screen.getByText(/no es un canal de emergencias/)).toBeInTheDocument()
  })

  it('limita el asunto a 200 caracteres y muestra el error del servidor', async () => {
    elevar.mockRejectedValue(new Error('El paciente no existe.'))
    renderConProveedores(<ElevarCasoModal pacienteId={4} pacienteNombre="Ana Lopez" onClose={vi.fn()} />)

    expect(screen.getByLabelText(/Asunto/)).toHaveAttribute('maxlength', '200')
    await userEvent.type(screen.getByLabelText(/Asunto/), 'Asunto válido')
    await userEvent.click(screen.getByRole('button', { name: 'Elevar a la dirección' }))

    expect(await screen.findByText('El paciente no existe.')).toBeInTheDocument()
  })
})
