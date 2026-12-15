import { Link } from 'react-router-dom'
import { fmtFecha } from '@/shared/lib/fechas'
import { colorEstadoCaso, colorUrgencia, ETIQUETA_ESTADO, etiquetaMotivo, etiquetaResultado } from './etiquetas'
import type { Caso } from './types'

export default function CasoCabecera({ caso, enlacePaciente }: { caso: Caso; enlacePaciente: boolean }) {
  return (
    <section className="card space-y-3 p-5">
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="text-xl font-bold">{caso.asunto}</h1>
        <span className={`rounded-full px-2 py-0.5 text-xs ${colorEstadoCaso[caso.estado]}`}>{ETIQUETA_ESTADO[caso.estado]}</span>
        <span className={`rounded-full px-2 py-0.5 text-xs ${colorUrgencia[caso.urgencia]}`}>Urgencia {caso.urgencia.toLowerCase()}</span>
        {caso.autogestionado && (
          <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs text-amber-800" title="Lo elevó una cuenta con rol de administración">
            Autogestionado
          </span>
        )}
      </div>
      <dl className="grid gap-x-8 gap-y-1 text-sm sm:grid-cols-2">
        <div>
          <dt className="inline text-slate-500">Paciente: </dt>
          <dd className="inline">
            {enlacePaciente ? (
              <Link to={`/pacientes/${caso.pacienteId}`} className="text-brand-700 hover:underline">
                {caso.pacienteNombre}
              </Link>
            ) : (
              caso.pacienteNombre
            )}
          </dd>
        </div>
        <div>
          <dt className="inline text-slate-500">Elevado por: </dt>
          <dd className="inline">{caso.psicologoNombre}</dd>
        </div>
        <div>
          <dt className="inline text-slate-500">Motivo: </dt>
          <dd className="inline">{etiquetaMotivo(caso.motivo)}</dd>
        </div>
        <div>
          <dt className="inline text-slate-500">Fecha: </dt>
          <dd className="inline">{fmtFecha(caso.creadoEn)}</dd>
        </div>
        {caso.reunionEn && (
          <div>
            <dt className="inline text-slate-500">Reunión: </dt>
            <dd className="inline font-medium">{fmtFecha(caso.reunionEn)}</dd>
          </div>
        )}
        {caso.resultado && (
          <div>
            <dt className="inline text-slate-500">Resultado: </dt>
            <dd className="inline font-medium">{etiquetaResultado(caso.resultado)}</dd>
          </div>
        )}
      </dl>
    </section>
  )
}
