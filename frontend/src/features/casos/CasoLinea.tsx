import { fmtFecha } from '@/shared/lib/fechas'
import { ETIQUETA_EVENTO } from './etiquetas'
import type { CasoEvento } from './types'

export default function CasoLinea({ eventos }: { eventos: CasoEvento[] }) {
  return (
    <ol className="space-y-3 border-l-2 border-slate-200 pl-5">
      {eventos.map((e) => (
        <li key={e.id} className="relative">
          <span className="absolute top-2 -left-[1.6rem] h-3 w-3 rounded-full border-2 border-white bg-brand-600" />
          <p className="text-sm">
            <span className="font-medium">{ETIQUETA_EVENTO[e.tipo]}</span>
            <span className="text-slate-500">
              {' '}
              · {e.actorNombre} · {fmtFecha(e.fecha)}
            </span>
          </p>
          {e.texto && <p className="mt-1 rounded-lg bg-slate-50 px-3 py-2 text-sm whitespace-pre-wrap">{e.texto}</p>}
        </li>
      ))}
    </ol>
  )
}
