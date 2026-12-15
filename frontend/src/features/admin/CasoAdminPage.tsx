import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import CasoCabecera from '@/features/casos/CasoCabecera'
import CasoLinea from '@/features/casos/CasoLinea'
import { RESULTADOS } from '@/features/casos/etiquetas'
import NotaForm from '@/features/casos/NotaForm'
import type { CasoDetalle, ResultadoCaso } from '@/features/casos/types'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { aInputLocal } from '@/shared/lib/fechas'
import { casosAdminApi } from './adminApi'

type Accion = 'reunion' | 'cerrar' | null

/** Detalle de un caso para la dirección: decide reunión, seguimiento, cierre o reapertura. */
export default function CasoAdminPage() {
  const id = Number(useParams().id)
  const qc = useQueryClient()
  const [accion, setAccion] = useState<Accion>(null)

  const detalle = useQuery({ queryKey: ['admin', 'casos', id], queryFn: () => casosAdminApi.obtener(id) })
  const alActualizar = (r: CasoDetalle) => {
    qc.setQueryData(['admin', 'casos', id], r)
    qc.invalidateQueries({ queryKey: ['admin', 'casos'], exact: false })
    qc.invalidateQueries({ queryKey: ['admin', 'resumen'] })
    setAccion(null)
  }
  const nota = useMutation({ mutationFn: (t: string) => casosAdminApi.nota(id, t), onSuccess: alActualizar })
  const estado = useMutation({
    mutationFn: ({ e, rev }: { e: 'EnSeguimiento' | 'Abierto'; rev: number }) => casosAdminApi.estado(id, e, rev),
    onSuccess: alActualizar,
  })

  if (detalle.isLoading) return <p className="text-slate-500">Cargando…</p>
  if (detalle.error || !detalle.data)
    return (
      <div className="space-y-3">
        <ErrorMsg error={detalle.error ?? new Error('Caso no encontrado.')} />
        <Link to="/admin/casos" className="text-sm text-brand-700 hover:underline">
          ← Casos
        </Link>
      </div>
    )

  const { caso, eventos } = detalle.data
  const cerrado = caso.estado === 'Cerrado'
  return (
    <div className="space-y-5">
      <Link to="/admin/casos" className="text-sm text-brand-700 hover:underline">
        ← Casos
      </Link>
      <CasoCabecera caso={caso} enlacePaciente={false} />
      <p className="rounded-lg bg-sky-50 px-3 py-2 text-sm text-sky-900">
        Los datos clínicos se conversan en persona con quien elevó el caso. Aquí solo se registra la gestión.
      </p>

      <div className="flex flex-wrap gap-2">
        {!cerrado && (
          <>
            <button className="btn-primary" onClick={() => setAccion('reunion')}>
              Programar reunión
            </button>
            {caso.estado !== 'EnSeguimiento' && (
              <button className="btn-ghost" onClick={() => estado.mutate({ e: 'EnSeguimiento', rev: caso.revision })}>
                Pasar a seguimiento
              </button>
            )}
            <button className="btn-ghost" onClick={() => setAccion('cerrar')}>
              Cerrar caso
            </button>
          </>
        )}
        {cerrado && (
          <button className="btn-ghost" onClick={() => estado.mutate({ e: 'Abierto', rev: caso.revision })}>
            Reabrir caso
          </button>
        )}
      </div>
      <ErrorMsg error={estado.error} />

      <section>
        <h2 className="mb-3 text-lg font-semibold">Trazabilidad</h2>
        <CasoLinea eventos={eventos} />
      </section>
      {!cerrado && <NotaForm onEnviar={(t) => nota.mutateAsync(t)} error={nota.error} pendiente={nota.isPending} />}

      {accion === 'reunion' && <ReunionModal id={id} revision={caso.revision} onClose={() => setAccion(null)} onListo={alActualizar} />}
      {accion === 'cerrar' && <CerrarModal id={id} revision={caso.revision} onClose={() => setAccion(null)} onListo={alActualizar} />}
    </div>
  )
}

function ReunionModal({ id, revision, onClose, onListo }: { id: number; revision: number; onClose: () => void; onListo: (r: CasoDetalle) => void }) {
  const [fecha, setFecha] = useState(() => aInputLocal(new Date(Date.now() + 86_400_000).toISOString()))
  const [texto, setTexto] = useState('')
  const guardar = useMutation({
    mutationFn: () => casosAdminApi.reunion(id, new Date(fecha).toISOString(), revision, texto),
    onSuccess: onListo,
  })
  const enviar = (e: FormEvent) => {
    e.preventDefault()
    guardar.mutate()
  }
  return (
    <Modal titulo="Programar reunión" onClose={onClose}>
      <form onSubmit={enviar} className="space-y-4">
        <Campo label="Fecha y hora">
          <input className="input" type="datetime-local" value={fecha} onChange={(e) => setFecha(e.target.value)} required />
        </Campo>
        <Campo label="Lugar o indicaciones (opcional)">
          <input className="input" value={texto} onChange={(e) => setTexto(e.target.value)} maxLength={500} />
        </Campo>
        <ErrorMsg error={guardar.error} />
        <div className="flex justify-end gap-2">
          <button type="button" className="btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending}>
            Programar
          </button>
        </div>
      </form>
    </Modal>
  )
}

function CerrarModal({ id, revision, onClose, onListo }: { id: number; revision: number; onClose: () => void; onListo: (r: CasoDetalle) => void }) {
  const [resultado, setResultado] = useState<ResultadoCaso>('SinAccionAdicional')
  const [texto, setTexto] = useState('')
  const guardar = useMutation({
    mutationFn: () => casosAdminApi.cerrar(id, resultado, revision, texto),
    onSuccess: onListo,
  })
  const enviar = (e: FormEvent) => {
    e.preventDefault()
    guardar.mutate()
  }
  return (
    <Modal titulo="Cerrar caso" onClose={onClose}>
      <form onSubmit={enviar} className="space-y-4">
        <Campo label="Resultado">
          <select className="input" value={resultado} onChange={(e) => setResultado(e.target.value as ResultadoCaso)}>
            {RESULTADOS.map((r) => (
              <option key={r.valor} value={r.valor}>
                {r.etiqueta}
              </option>
            ))}
          </select>
        </Campo>
        <Campo label="Comentario (opcional, sin datos clínicos)">
          <input className="input" value={texto} onChange={(e) => setTexto(e.target.value)} maxLength={500} />
        </Campo>
        <ErrorMsg error={guardar.error} />
        <div className="flex justify-end gap-2">
          <button type="button" className="btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending}>
            Cerrar caso
          </button>
        </div>
      </form>
    </Modal>
  )
}
