import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { expedienteApi } from './api'
import { TIPOS, type Entrada, type TipoEntrada } from './types'

interface Props {
  pacienteId: number
  /** Entrada a editar; si se omite, se crea una nueva. */
  entrada?: Entrada | null
  onClose: () => void
}

export default function EntradaFormModal({ pacienteId, entrada, onClose }: Props) {
  const qc = useQueryClient()
  const corrigiendo = entrada?.estado === 'Firmada'
  const [tipo, setTipo] = useState<TipoEntrada>(entrada?.tipo ?? 'NotaSesion')
  const [titulo, setTitulo] = useState(entrada?.titulo ?? '')
  const [texto, setTexto] = useState(entrada?.texto ?? '')
  const [motivo, setMotivo] = useState('')

  const guardar = useMutation({
    mutationFn: () =>
      entrada
        ? expedienteApi.actualizar(entrada.id, {
            titulo,
            texto,
            revisionBase: entrada.revision,
            motivo: corrigiendo ? motivo : undefined,
          })
        : expedienteApi.crear(pacienteId, { tipo, titulo, texto }),
    onSuccess: onClose,
    // Si alguien más la cambió (409), se recarga para que el usuario vea la versión vigente.
    onSettled: () => qc.invalidateQueries({ queryKey: ['expediente', pacienteId] }),
  })

  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    guardar.mutate()
  }

  return (
    <Modal titulo={!entrada ? 'Nueva entrada' : corrigiendo ? 'Corregir entrada firmada' : 'Editar borrador'} onClose={onClose} ancho="max-w-2xl">
      <form onSubmit={onSubmit} className="space-y-3">
        {!entrada && (
          <Campo label="Tipo">
            <select className="input" value={tipo} onChange={(e) => setTipo(e.target.value as TipoEntrada)}>
              {Object.entries(TIPOS).map(([valor, etiqueta]) => (
                <option key={valor} value={valor}>
                  {etiqueta}
                </option>
              ))}
            </select>
          </Campo>
        )}
        <Campo label="Título">
          <input className="input" required maxLength={200} value={titulo} onChange={(e) => setTitulo(e.target.value)} />
        </Campo>
        <Campo label="Contenido">
          <textarea className="input" required rows={12} maxLength={20000} value={texto} onChange={(e) => setTexto(e.target.value)} />
        </Campo>
        {corrigiendo && (
          <>
            <p className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-800">
              Esta entrada está firmada: tu corrección se guarda como una versión nueva y la anterior se conserva en el historial.
            </p>
            <Campo label="Motivo de la corrección">
              <input className="input" required maxLength={500} value={motivo} onChange={(e) => setMotivo(e.target.value)} />
            </Campo>
          </>
        )}
        <ErrorMsg error={guardar.error} />
        <div className="flex items-center gap-2 pt-2">
          <button type="button" className="btn-ghost ml-auto" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending}>
            {corrigiendo ? 'Guardar corrección' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
