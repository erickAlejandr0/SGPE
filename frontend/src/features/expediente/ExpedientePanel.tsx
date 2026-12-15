import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { expedienteApi } from './api'
import EntradaFormModal from './EntradaFormModal'
import { TIPOS, type Entrada, type EstadoEntrada } from './types'
import VersionesModal from './VersionesModal'

const colorEstado: Record<EstadoEntrada, string> = {
  Borrador: 'bg-amber-100 text-amber-800',
  Firmada: 'bg-brand-100 text-brand-800',
  Anulada: 'bg-red-100 text-red-700',
}

function AnularModal({ entrada, onClose }: { entrada: Entrada; onClose: () => void }) {
  const qc = useQueryClient()
  const [motivo, setMotivo] = useState('')
  const anular = useMutation({
    mutationFn: () => expedienteApi.anular(entrada.id, motivo, entrada.revision),
    onSuccess: onClose,
    onSettled: () => qc.invalidateQueries({ queryKey: ['expediente', entrada.pacienteId] }),
  })
  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    anular.mutate()
  }
  return (
    <Modal titulo="Anular entrada" onClose={onClose}>
      <form onSubmit={onSubmit} className="space-y-3">
        <p className="text-sm text-slate-600">
          La entrada no se borra: queda marcada como anulada, conserva todo su historial y ya no admite cambios.
        </p>
        <Campo label="Motivo de la anulación">
          <input className="input" required maxLength={500} value={motivo} onChange={(e) => setMotivo(e.target.value)} />
        </Campo>
        <ErrorMsg error={anular.error} />
        <div className="flex gap-2 pt-2">
          <button type="button" className="btn-ghost ml-auto" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-danger" disabled={anular.isPending}>
            Anular entrada
          </button>
        </div>
      </form>
    </Modal>
  )
}

function EntradaCard({ entrada, onEditar, onHistorial, onAnular }: {
  entrada: Entrada
  onEditar: () => void
  onHistorial: () => void
  onAnular: () => void
}) {
  const qc = useQueryClient()
  const firmar = useMutation({
    mutationFn: () => expedienteApi.firmar(entrada.id, entrada.revision),
    onSettled: () => qc.invalidateQueries({ queryKey: ['expediente', entrada.pacienteId] }),
  })
  const anulada = entrada.estado === 'Anulada'

  return (
    <article className={`card p-4 ${anulada ? 'opacity-70' : ''}`}>
      <div className="flex flex-wrap items-center gap-2 text-sm">
        <span className="text-slate-500">{TIPOS[entrada.tipo]}</span>
        <span className={`rounded-full px-2 py-0.5 text-xs ${colorEstado[entrada.estado]}`}>{entrada.estado}</span>
        {entrada.versionActual > 1 && <span className="text-xs text-slate-500">versión {entrada.versionActual}</span>}
        <span className="ml-auto text-xs text-slate-500">{fmtFecha(entrada.actualizadaEn)}</span>
      </div>
      <h3 className={`mt-1 font-semibold ${anulada ? 'line-through' : ''}`}>{entrada.titulo}</h3>
      <p className="mt-1 text-sm whitespace-pre-wrap text-slate-700">{entrada.texto}</p>
      {entrada.ultimoMotivo && entrada.versionActual > 1 && (
        <p className="mt-2 text-xs text-slate-500">Última corrección: {entrada.ultimoMotivo}</p>
      )}
      {anulada && <p className="mt-2 text-xs text-red-700">Anulada: {entrada.motivoAnulacion}</p>}
      <ErrorMsg error={firmar.error} />
      <div className="mt-3 flex flex-wrap gap-2">
        {entrada.estado === 'Borrador' && (
          <>
            <button className="btn-ghost px-3 py-1" onClick={onEditar}>Editar</button>
            <button
              className="btn-primary px-3 py-1"
              disabled={firmar.isPending}
              onClick={() => confirm('Al firmar, la entrada se congela: cualquier cambio posterior quedará registrado como una versión nueva. ¿Firmar?') && firmar.mutate()}
            >
              Firmar
            </button>
          </>
        )}
        {entrada.estado === 'Firmada' && (
          <button className="btn-ghost px-3 py-1" onClick={onEditar}>Corregir</button>
        )}
        <button className="btn-ghost px-3 py-1" onClick={onHistorial}>
          Historial{entrada.versionActual > 1 ? ` (${entrada.versionActual})` : ''}
        </button>
        {!anulada && (
          <button className="btn-ghost ml-auto px-3 py-1 text-red-600" onClick={onAnular}>Anular</button>
        )}
      </div>
    </article>
  )
}

export default function ExpedientePanel({ pacienteId }: { pacienteId: number }) {
  const [editor, setEditor] = useState<{ entrada: Entrada | null } | null>(null)
  const [historial, setHistorial] = useState<Entrada | null>(null)
  const [anulando, setAnulando] = useState<Entrada | null>(null)

  const expediente = useQuery({ queryKey: ['expediente', pacienteId], queryFn: () => expedienteApi.obtener(pacienteId) })
  const entradas = expediente.data?.entradas ?? []

  return (
    <section>
      <div className="mb-3 flex items-center gap-3">
        <h2 className="text-lg font-semibold">Expediente clínico</h2>
        <button className="btn-primary ml-auto" onClick={() => setEditor({ entrada: null })}>
          Nueva entrada
        </button>
      </div>
      <ErrorMsg error={expediente.error} />
      {expediente.isLoading && <p className="text-sm text-slate-500">Cargando…</p>}
      {!expediente.isLoading && entradas.length === 0 && (
        <p className="text-sm text-slate-500">Aún no hay entradas en el expediente.</p>
      )}
      <div className="space-y-3">
        {entradas.map((e) => (
          <EntradaCard
            key={e.id}
            entrada={e}
            onEditar={() => setEditor({ entrada: e })}
            onHistorial={() => setHistorial(e)}
            onAnular={() => setAnulando(e)}
          />
        ))}
      </div>
      {editor && <EntradaFormModal pacienteId={pacienteId} entrada={editor.entrada} onClose={() => setEditor(null)} />}
      {historial && <VersionesModal entrada={historial} onClose={() => setHistorial(null)} />}
      {anulando && <AnularModal entrada={anulando} onClose={() => setAnulando(null)} />}
    </section>
  )
}
