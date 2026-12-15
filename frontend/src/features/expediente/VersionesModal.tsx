import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Modal, { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { expedienteApi } from './api'
import { diffPalabras } from './diff'
import type { Entrada } from './types'

const clase = {
  igual: '',
  agregado: 'rounded bg-green-100 text-green-900',
  quitado: 'rounded bg-red-100 text-red-800 line-through',
} as const

export function Diff({ antes, despues }: { antes: string; despues: string }) {
  return (
    <p className="text-sm whitespace-pre-wrap" data-testid="diff">
      {diffPalabras(antes, despues).map((t, i) => (
        <span key={i} className={clase[t.tipo]} data-tipo={t.tipo}>
          {t.texto}
        </span>
      ))}
    </p>
  )
}

export default function VersionesModal({ entrada, onClose }: { entrada: Entrada; onClose: () => void }) {
  const qc = useQueryClient()
  const [elegida, setElegida] = useState<number | null>(null)
  const [comparar, setComparar] = useState(true)

  const versiones = useQuery({ queryKey: ['expediente', 'versiones', entrada.id, entrada.versionActual], queryFn: () => expedienteApi.versiones(entrada.id) })
  const verificar = useMutation({ mutationFn: () => expedienteApi.verificar(entrada.id) })
  const restaurar = useMutation({
    mutationFn: (numero: number) => expedienteApi.restaurar(entrada.id, numero, entrada.revision),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['expediente', entrada.pacienteId] })
      onClose()
    },
  })

  const lista = versiones.data ?? []
  const numero = elegida ?? entrada.versionActual
  const actual = lista.find((v) => v.numero === numero)
  const anterior = lista.find((v) => v.numero === numero - 1)
  const puedeRestaurar = entrada.estado === 'Firmada' && numero !== entrada.versionActual

  return (
    <Modal titulo={`Historial: ${entrada.titulo}`} onClose={onClose} ancho="max-w-4xl">
      <div className="grid gap-4 md:grid-cols-[14rem_1fr]">
        <ol className="space-y-1" aria-label="Versiones">
          {[...lista].reverse().map((v) => (
            <li key={v.numero}>
              <button
                type="button"
                onClick={() => setElegida(v.numero)}
                aria-current={v.numero === numero}
                className={`w-full rounded-lg border px-3 py-2 text-left text-sm ${v.numero === numero ? 'border-brand-600 bg-brand-100' : 'border-slate-200 hover:bg-slate-50'}`}
              >
                <span className="font-medium">Versión {v.numero}</span>
                {v.numero === entrada.versionActual && <span className="ml-2 text-xs text-brand-700">vigente</span>}
                <span className="block text-xs text-slate-500">{fmtFecha(v.fecha)}</span>
                {v.motivo && <span className="block truncate text-xs text-slate-600">{v.motivo}</span>}
              </button>
            </li>
          ))}
        </ol>

        <div className="min-w-0 space-y-3">
          {versiones.isLoading && <p className="text-sm text-slate-500">Cargando…</p>}
          <ErrorMsg error={versiones.error ?? restaurar.error ?? verificar.error} />
          {actual && (
            <>
              <div className="flex flex-wrap items-center gap-3">
                <h3 className="font-semibold">{actual.titulo}</h3>
                {anterior && (
                  <label className="ml-auto flex items-center gap-2 text-sm">
                    <input type="checkbox" checked={comparar} onChange={(e) => setComparar(e.target.checked)} />
                    Comparar con la versión {anterior.numero}
                  </label>
                )}
              </div>
              {actual.motivo && <p className="text-sm text-slate-600">Motivo: {actual.motivo}</p>}
              <div className="max-h-96 overflow-y-auto rounded-lg border border-slate-200 p-3">
                {anterior && comparar ? (
                  <Diff antes={`${anterior.titulo}\n${anterior.texto}`} despues={`${actual.titulo}\n${actual.texto}`} />
                ) : (
                  <p className="text-sm whitespace-pre-wrap">{actual.texto}</p>
                )}
              </div>
            </>
          )}
          {verificar.data && (
            <p className={`rounded-lg px-3 py-2 text-sm ${verificar.data.integra ? 'bg-green-50 text-green-800' : 'bg-red-50 text-red-700'}`} role="status">
              {verificar.data.mensaje}
            </p>
          )}
        </div>
      </div>

      <div className="mt-4 flex items-center gap-2">
        <button className="btn-ghost" onClick={() => verificar.mutate()} disabled={verificar.isPending}>
          Verificar integridad
        </button>
        {puedeRestaurar && (
          <button
            className="btn-ghost"
            disabled={restaurar.isPending}
            onClick={() =>
              confirm(`Se creará una versión nueva con el contenido de la versión ${numero}. El historial se conserva. ¿Restaurar?`) &&
              restaurar.mutate(numero)
            }
          >
            Restaurar esta versión
          </button>
        )}
        <button className="btn-primary ml-auto" onClick={onClose}>
          Cerrar
        </button>
      </div>
    </Modal>
  )
}
