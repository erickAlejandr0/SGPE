import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { ErrorMsg } from '@/shared/components/Modal'
import { casosApi } from './api'
import CasoCabecera from './CasoCabecera'
import CasoLinea from './CasoLinea'
import NotaForm from './NotaForm'

/** Detalle de un caso desde el lado del psicólogo: línea de tiempo y notas. */
export default function CasoDetallePage() {
  const id = Number(useParams().id)
  const qc = useQueryClient()
  const detalle = useQuery({ queryKey: ['casos', id], queryFn: () => casosApi.obtener(id) })
  const nota = useMutation({
    mutationFn: (texto: string) => casosApi.nota(id, texto),
    onSuccess: (r) => {
      qc.setQueryData(['casos', id], r)
      qc.invalidateQueries({ queryKey: ['casos'], exact: true })
    },
  })

  if (detalle.isLoading) return <p className="text-slate-500">Cargando…</p>
  if (detalle.error || !detalle.data)
    return (
      <div className="space-y-3">
        <ErrorMsg error={detalle.error ?? new Error('Caso no encontrado.')} />
        <Link to="/casos" className="text-sm text-brand-700 hover:underline">
          ← Mis casos
        </Link>
      </div>
    )

  const { caso, eventos } = detalle.data
  return (
    <div className="space-y-5">
      <Link to="/casos" className="text-sm text-brand-700 hover:underline">
        ← Mis casos
      </Link>
      <CasoCabecera caso={caso} enlacePaciente />
      <section>
        <h2 className="mb-3 text-lg font-semibold">Trazabilidad</h2>
        <CasoLinea eventos={eventos} />
      </section>
      {caso.estado === 'Cerrado' ? (
        <p className="text-sm text-slate-500">El caso está cerrado. Solo la dirección puede reabrirlo.</p>
      ) : (
        <NotaForm onEnviar={(t) => nota.mutateAsync(t)} error={nota.error} pendiente={nota.isPending} />
      )}
    </div>
  )
}
