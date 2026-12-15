import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { casosApi } from './api'
import { AVISO_NO_EMERGENCIAS, colorEstadoCaso, colorUrgencia, ETIQUETA_ESTADO, etiquetaMotivo } from './etiquetas'

export default function MisCasosPage() {
  const { data, error, isLoading } = useQuery({ queryKey: ['casos'], queryFn: casosApi.listar })

  return (
    <div className="space-y-4">
      <h1 className="text-2xl font-bold">Mis casos elevados</h1>
      <p className="text-sm text-slate-600">
        Casos que has elevado a la dirección. Para elevar uno nuevo, abre la ficha del paciente y usa «Elevar caso».
      </p>
      <p className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-900">{AVISO_NO_EMERGENCIAS}</p>

      <ErrorMsg error={error} />
      {isLoading && <p className="text-slate-500">Cargando…</p>}
      {data?.length === 0 && <p className="text-sm text-slate-500">No has elevado ningún caso.</p>}
      <ul className="space-y-3">
        {data?.map((c) => (
          <li key={c.id}>
            <Link to={`/casos/${c.id}`} className="card block p-4 transition hover:border-brand-600">
              <div className="flex flex-wrap items-center gap-2">
                <span className="font-semibold">{c.asunto}</span>
                <span className={`rounded-full px-2 py-0.5 text-xs ${colorEstadoCaso[c.estado]}`}>{ETIQUETA_ESTADO[c.estado]}</span>
                <span className={`rounded-full px-2 py-0.5 text-xs ${colorUrgencia[c.urgencia]}`}>{c.urgencia}</span>
              </div>
              <p className="mt-1 text-sm text-slate-600">
                {c.pacienteNombre} · {etiquetaMotivo(c.motivo)} · elevado el {fmtFecha(c.creadoEn)}
              </p>
            </Link>
          </li>
        ))}
      </ul>
    </div>
  )
}
