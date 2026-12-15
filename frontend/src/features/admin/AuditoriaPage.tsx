import { useState } from 'react'
import { useInfiniteQuery, useQuery } from '@tanstack/react-query'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { adminApi } from './adminApi'
import { personalApi } from './personalApi'

const LIMITE = 50

export default function AuditoriaPage() {
  const [actorId, setActorId] = useState<number | undefined>()
  const [accion, setAccion] = useState('')
  const [desde, setDesde] = useState('')
  const [hasta, setHasta] = useState('')

  const personal = useQuery({ queryKey: ['personal'], queryFn: personalApi.listar })
  const eventos = useInfiniteQuery({
    queryKey: ['admin', 'auditoria', actorId, accion, desde, hasta],
    initialPageParam: undefined as number | undefined,
    queryFn: ({ pageParam }) =>
      adminApi.auditoria({
        actorId,
        accion: accion || undefined,
        desde: desde ? new Date(desde).toISOString() : undefined,
        // «hasta» incluye el día completo elegido.
        hasta: hasta ? new Date(`${hasta}T23:59:59`).toISOString() : undefined,
        antesDeId: pageParam,
        limite: LIMITE,
      }),
    getNextPageParam: (p) => p.siguiente ?? undefined,
  })

  const items = eventos.data?.pages.flatMap((p) => p.items) ?? []

  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold">Auditoría</h1>
      <p className="text-sm text-slate-600">
        Registro de acciones del sistema. Nunca contiene contraseñas ni contenido clínico; solo quién hizo qué y cuándo.
      </p>

      <div className="flex flex-wrap items-end gap-3">
        <label className="text-sm">
          <span className="mb-1 block text-slate-600">Persona</span>
          <select className="input" value={actorId ?? ''} onChange={(e) => setActorId(e.target.value ? Number(e.target.value) : undefined)}>
            <option value="">Todas</option>
            {personal.data?.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre}
              </option>
            ))}
          </select>
        </label>
        <label className="text-sm">
          <span className="mb-1 block text-slate-600">Acción</span>
          <input className="input" value={accion} onChange={(e) => setAccion(e.target.value)} placeholder="p. ej. ver_expediente" />
        </label>
        <label className="text-sm">
          <span className="mb-1 block text-slate-600">Desde</span>
          <input className="input" type="date" value={desde} onChange={(e) => setDesde(e.target.value)} />
        </label>
        <label className="text-sm">
          <span className="mb-1 block text-slate-600">Hasta</span>
          <input className="input" type="date" value={hasta} onChange={(e) => setHasta(e.target.value)} />
        </label>
      </div>

      <ErrorMsg error={eventos.error} />
      <div className="card overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-slate-200 text-slate-500">
            <tr>
              <th className="px-4 py-3">Fecha</th>
              <th className="px-4 py-3">Persona</th>
              <th className="px-4 py-3">Acción</th>
              <th className="px-4 py-3">Objeto</th>
              <th className="px-4 py-3">Detalle</th>
              <th className="px-4 py-3">Origen</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {eventos.isLoading && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={6}>
                  Cargando…
                </td>
              </tr>
            )}
            {!eventos.isLoading && items.length === 0 && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={6}>
                  Sin eventos con esos filtros.
                </td>
              </tr>
            )}
            {items.map((e) => (
              <tr key={e.id}>
                <td className="px-4 py-2 whitespace-nowrap text-slate-600">{fmtFecha(e.fecha)}</td>
                <td className="px-4 py-2">{e.actorNombre ?? (e.actorId ? `#${e.actorId}` : '—')}</td>
                <td className="px-4 py-2 font-mono text-xs">{e.accion}</td>
                <td className="px-4 py-2 text-slate-600">{e.entidadTipo ? `${e.entidadTipo} #${e.entidadId ?? ''}` : '—'}</td>
                <td className="px-4 py-2 text-slate-600">{e.detalle ?? ''}</td>
                <td className="px-4 py-2 text-xs text-slate-500">
                  {e.contexto}
                  {e.ip ? ` · ${e.ip}` : ''}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {eventos.hasNextPage && (
        <div className="text-center">
          <button className="btn-ghost" disabled={eventos.isFetchingNextPage} onClick={() => eventos.fetchNextPage()}>
            {eventos.isFetchingNextPage ? 'Cargando…' : 'Cargar más'}
          </button>
        </div>
      )}
    </div>
  )
}
