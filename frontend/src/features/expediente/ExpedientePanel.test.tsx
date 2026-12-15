import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import { expedienteApi } from './api'
import ExpedientePanel from './ExpedientePanel'
import type { Entrada, Version } from './types'

vi.mock('./api', () => ({
  expedienteApi: {
    obtener: vi.fn(), crear: vi.fn(), actualizar: vi.fn(), firmar: vi.fn(),
    anular: vi.fn(), versiones: vi.fn(), restaurar: vi.fn(), verificar: vi.fn(),
  },
}))

const entrada = (o: Partial<Entrada> = {}): Entrada => ({
  id: 1, pacienteId: 7, tipo: 'NotaSesion', citaId: null, estado: 'Borrador', versionActual: 1, revision: 1,
  titulo: 'Sesión 1', texto: 'Paciente refiere ansiedad leve', creadoEn: '2030-01-10T15:00:00Z',
  actualizadaEn: '2030-01-10T15:00:00Z', firmadaEn: null, anuladaEn: null, motivoAnulacion: null, ultimoMotivo: null, ...o,
})

const mostrar = (...entradas: Entrada[]) =>
  vi.mocked(expedienteApi.obtener).mockResolvedValue({ pacienteId: 7, entradas })

describe('ExpedientePanel', () => {
  beforeEach(() => {
    vi.resetAllMocks()
    vi.spyOn(window, 'confirm').mockReturnValue(true)
  })

  it('sin entradas muestra el estado vacío', async () => {
    mostrar()
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    expect(await screen.findByText(/Aún no hay entradas/)).toBeInTheDocument()
  })

  it('un borrador ofrece Editar y Firmar; una firmada, Corregir; una anulada, solo Historial', async () => {
    mostrar(
      entrada({ id: 1, titulo: 'Borrador A' }),
      entrada({ id: 2, titulo: 'Firmada B', estado: 'Firmada' }),
      entrada({ id: 3, titulo: 'Anulada C', estado: 'Anulada', motivoAnulacion: 'Paciente equivocado' }),
    )
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    const a = (await screen.findByText('Borrador A')).closest('article')!
    const b = screen.getByText('Firmada B').closest('article')!
    const c = screen.getByText('Anulada C').closest('article')!
    expect(within(a).getByRole('button', { name: 'Firmar' })).toBeInTheDocument()
    expect(within(a).getByRole('button', { name: 'Editar' })).toBeInTheDocument()
    expect(within(b).getByRole('button', { name: 'Corregir' })).toBeInTheDocument()
    expect(within(b).queryByRole('button', { name: 'Firmar' })).not.toBeInTheDocument()
    expect(within(c).queryByRole('button', { name: /Anular|Corregir|Editar|Firmar/ })).not.toBeInTheDocument()
    expect(within(c).getByText(/Paciente equivocado/)).toBeInTheDocument()
  })

  it('crea una entrada nueva con el tipo, título y texto escritos', async () => {
    mostrar()
    vi.mocked(expedienteApi.crear).mockResolvedValue(entrada())
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    await userEvent.click(await screen.findByRole('button', { name: 'Nueva entrada' }))
    await userEvent.selectOptions(screen.getByLabelText('Tipo'), 'Evaluacion')
    await userEvent.type(screen.getByLabelText('Título'), 'Evaluación inicial')
    await userEvent.type(screen.getByLabelText('Contenido'), 'Resultados')
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    await waitFor(() => expect(expedienteApi.crear).toHaveBeenCalledWith(7, { tipo: 'Evaluacion', titulo: 'Evaluación inicial', texto: 'Resultados' }))
  })

  it('firmar pide confirmación y envía la revisión que el usuario tenía', async () => {
    mostrar(entrada({ revision: 4 }))
    vi.mocked(expedienteApi.firmar).mockResolvedValue(entrada({ estado: 'Firmada' }))
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    await userEvent.click(await screen.findByRole('button', { name: 'Firmar' }))

    expect(window.confirm).toHaveBeenCalled()
    await waitFor(() => expect(expedienteApi.firmar).toHaveBeenCalledWith(1, 4))
  })

  it('corregir una entrada firmada exige motivo y lo envía junto con la revisión', async () => {
    mostrar(entrada({ estado: 'Firmada', revision: 3 }))
    vi.mocked(expedienteApi.actualizar).mockResolvedValue(entrada({ estado: 'Firmada', versionActual: 2 }))
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    await userEvent.click(await screen.findByRole('button', { name: 'Corregir' }))
    expect(screen.getByText(/se guarda como una versión nueva/)).toBeInTheDocument()
    const texto = screen.getByLabelText('Contenido')
    await userEvent.clear(texto)
    await userEvent.type(texto, 'Ansiedad severa')
    await userEvent.type(screen.getByLabelText('Motivo de la corrección'), 'Error de captura')
    await userEvent.click(screen.getByRole('button', { name: 'Guardar corrección' }))

    await waitFor(() =>
      expect(expedienteApi.actualizar).toHaveBeenCalledWith(1, {
        titulo: 'Sesión 1', texto: 'Ansiedad severa', revisionBase: 3, motivo: 'Error de captura',
      }),
    )
  })

  it('un conflicto de edición simultánea se muestra y el modal sigue abierto', async () => {
    mostrar(entrada())
    vi.mocked(expedienteApi.actualizar).mockRejectedValue(new Error('La entrada cambió mientras la editabas. Recárgala para ver la última versión.'))
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    await userEvent.click(await screen.findByRole('button', { name: 'Editar' }))
    await userEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(await screen.findByText(/cambió mientras la editabas/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Guardar' })).toBeInTheDocument()
  })

  it('anular exige un motivo y llama a la API con él', async () => {
    mostrar(entrada({ estado: 'Firmada', revision: 2 }))
    vi.mocked(expedienteApi.anular).mockResolvedValue(entrada({ estado: 'Anulada' }))
    renderConProveedores(<ExpedientePanel pacienteId={7} />)

    await userEvent.click(await screen.findByRole('button', { name: 'Anular' }))
    await userEvent.type(screen.getByLabelText('Motivo de la anulación'), 'Paciente equivocado')
    await userEvent.click(screen.getByRole('button', { name: 'Anular entrada' }))

    await waitFor(() => expect(expedienteApi.anular).toHaveBeenCalledWith(1, 'Paciente equivocado', 2))
  })

  describe('historial de versiones', () => {
    const versiones: Version[] = [
      { numero: 1, titulo: 'Sesión 1', texto: 'Paciente refiere ansiedad leve', motivo: null, autorId: 1, fecha: '2030-01-10T15:00:00Z', hash: 'a'.repeat(64) },
      { numero: 2, titulo: 'Sesión 1', texto: 'Paciente refiere ansiedad severa', motivo: 'Error de captura', autorId: 1, fecha: '2030-01-11T15:00:00Z', hash: 'b'.repeat(64) },
    ]

    beforeEach(() => {
      mostrar(entrada({ estado: 'Firmada', versionActual: 2, revision: 5, texto: versiones[1].texto, ultimoMotivo: 'Error de captura' }))
      vi.mocked(expedienteApi.versiones).mockResolvedValue(versiones)
    })

    it('compara la versión vigente con la anterior resaltando lo agregado y lo quitado', async () => {
      renderConProveedores(<ExpedientePanel pacienteId={7} />)

      await userEvent.click(await screen.findByRole('button', { name: 'Historial (2)' }))

      const diff = await screen.findByTestId('diff')
      expect(diff.querySelector('[data-tipo="quitado"]')).toHaveTextContent('leve')
      expect(diff.querySelector('[data-tipo="agregado"]')).toHaveTextContent('severa')
      expect(screen.getByText(/Motivo: Error de captura/)).toBeInTheDocument()
    })

    it('restaurar una versión antigua envía su número y la revisión actual', async () => {
      vi.mocked(expedienteApi.restaurar).mockResolvedValue(entrada({ versionActual: 3 }))
      renderConProveedores(<ExpedientePanel pacienteId={7} />)

      await userEvent.click(await screen.findByRole('button', { name: 'Historial (2)' }))
      await userEvent.click(await screen.findByRole('button', { name: /Versión 1/ }))
      await userEvent.click(screen.getByRole('button', { name: 'Restaurar esta versión' }))

      await waitFor(() => expect(expedienteApi.restaurar).toHaveBeenCalledWith(1, 1, 5))
    })

    it('la versión vigente no se puede restaurar y la verificación muestra el resultado', async () => {
      vi.mocked(expedienteApi.verificar).mockResolvedValue({ integra: false, versionesRevisadas: 2, versionInvalida: 1, mensaje: 'La versión 1 no coincide con su sello' })
      renderConProveedores(<ExpedientePanel pacienteId={7} />)

      await userEvent.click(await screen.findByRole('button', { name: 'Historial (2)' }))
      await screen.findByTestId('diff')
      expect(screen.queryByRole('button', { name: 'Restaurar esta versión' })).not.toBeInTheDocument()

      await userEvent.click(screen.getByRole('button', { name: 'Verificar integridad' }))
      expect(await screen.findByRole('status')).toHaveTextContent('no coincide con su sello')
    })
  })
})
