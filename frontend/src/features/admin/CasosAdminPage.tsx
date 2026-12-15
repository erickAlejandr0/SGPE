import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router-dom'
import { colorEstadoCaso, colorUrgencia, ETIQUETA_ESTADO, etiquetaMotivo, URGENCIAS } from '@/features/casos/etiquetas'
import type { EstadoCaso, Urgencia } from '@/features/casos/types'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { casosAdminApi } from './adminApi'

const ESTADOS: EstadoCaso[] = ['Abierto', 'ReunionProgramada', 'EnSeguimiento', 'Cerrado']

export default function CasosAdminPage() {
  const [params, setParams] = useSearchParams()
  const estado = (params.get('estado') as EstadoCaso | null) ?? undefined
  const urgencia = (params.get('urgencia') as Urgencia | null) ?? undefined

  const { data, error, isLoading } = useQuery({
    queryKey: ['admin', 'casos', estado, urgencia],
    queryFn: () => casosAdminApi.listar({ estado, urgencia }),
  })

  const filtrar = (clave: string, valor: string) => {
    const n = new URLSearchParams(params)
    if (valor) n.set(clave, valor)
    else n.delete(clave)
    setParams(n)
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Casos elevados</h1>
        <select aria-label="Estado" className="input ml-auto max-w-48" value={estado ?? ''} onChange={(e) => filtrar('estado', e.target.value)}>
          <option value="">Todos los estados</option>
          {ESTADOS.map((e) => (
            <option key={e} value={e}>
              {ETIQUETA_ESTADO[e]}
            </option>
          ))}
        </select>
        <select aria-label="Urgencia" className="input max-w-48" value={urgencia ?? ''} onChange={(e) => filtrar('urgencia', e.target.value)}>
          <option value="">Todas las urgencias</option>
          {URGENCIAS.map((u) => (
            <option key={u.valor} value={u.valor}>
              {u.etiqueta}
            </option>
          ))}
        </select>
      </div>

      <ErrorMsg error={error} />
      {isLoading && <p className="text-slate-500">Cargando…</p>}
      {data?.length === 0 && <p className="text-sm text-slate-500">No hay casos con esos filtros.</p>}
      <ul className="space-y-3">
        {data?.map((c) => (
          <li key={c.id}>
            <Link to={`/admin/casos/${c.id}`} className="card block p-4 transition hover:border-brand-600">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-semibold">{c.asunto}</span>
                <span className={`rounded-full px-2 py-0.5 text-xs ${colorEstadoCaso[c.estado]}`}>{ETIQUETA_ESTADO[c.estado]}</span>
                <span className={`rounded-full px-2 py-0.5 text-xs ${colorUrgencia[c.urgencia]}`}>{c.urgencia}</span>
                {c.autogestionado && <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs text-amber-800">Autogestionado</span>}
              </div>
              <p className="mt-1 text-sm text-slate-600">
                {c.pacienteNombre} · {c.psicologoNombre} · {etiquetaMotivo(c.motivo)} · último movimiento {fmtFecha(c.ultimoMovimiento)}
              </p>
            </Link>
          </li>
        ))}
      </ul>
    </div>
  )
}
