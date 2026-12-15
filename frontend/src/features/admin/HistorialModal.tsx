import { useQuery } from '@tanstack/react-query'
import Modal, { ErrorMsg } from '@/shared/components/Modal'
import { personalApi } from './personalApi'
import { etiquetaAccion } from './roles'
import type { Personal } from './types'

export default function HistorialModal({ personal, onClose }: { personal: Personal; onClose: () => void }) {
  const { data, error, isLoading } = useQuery({
    queryKey: ['personal', personal.id, 'historial'],
    queryFn: () => personalApi.historial(personal.id),
  })

  return (
    <Modal titulo={`Historial de ${personal.nombre}`} onClose={onClose} ancho="max-w-xl">
      <ErrorMsg error={error} />
      {isLoading && <p className="text-sm text-slate-500">Cargando…</p>}
      {data?.length === 0 && <p className="text-sm text-slate-500">Sin movimientos.</p>}
      <ol className="space-y-3">
        {data?.map((e) => (
          <li key={e.id} className="border-l-2 border-brand-100 pl-3 text-sm">
            <p className="font-medium">{etiquetaAccion(e.accion)}</p>
            {e.detalle && <p className="text-slate-600">{e.detalle}</p>}
            <p className="text-xs text-slate-500">
              {new Date(e.fecha).toLocaleString()} · {e.actorNombre ?? 'Sistema'}
            </p>
          </li>
        ))}
      </ol>
      <div className="mt-4 flex justify-end">
        <button className="btn-ghost" onClick={onClose}>
          Cerrar
        </button>
      </div>
    </Modal>
  )
}
