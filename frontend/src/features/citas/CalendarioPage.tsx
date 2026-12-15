import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { aInputLocal } from '@/shared/lib/fechas'
import {
  bloqueDeCita,
  diasDeSemana,
  fechaDesdeOffset,
  inicioDeSemana,
  mismoDia,
  sumarDias,
} from '@/shared/lib/semana'
import { ErrorMsg } from '@/shared/components/Modal'
import { citasApi } from './api'
import CitaFormModal from './CitaFormModal'
import type { Cita } from './types'

const HORA_INI = 7
const HORA_FIN = 21
const PX_HORA = 56
const PX_MIN = PX_HORA / 60
const HORAS = Array.from({ length: HORA_FIN - HORA_INI }, (_, i) => HORA_INI + i)

const estilo: Record<Cita['estado'], string> = {
  Programada: 'bg-brand-600 text-white border-brand-800',
  Completada: 'bg-slate-500 text-white border-slate-700',
  Cancelada: 'bg-red-100 text-red-800 border-red-300 opacity-70 line-through',
}

export default function CalendarioPage() {
  const [hoy] = useState(() => new Date())
  const [lunes, setLunes] = useState(() => inicioDeSemana(new Date()))
  const [modal, setModal] = useState<{ cita: Cita | null; inicio?: string } | null>(null)

  const dias = diasDeSemana(lunes)
  const desde = lunes.toISOString()
  const { data, error } = useQuery({
    queryKey: ['citas', 'semana', desde],
    queryFn: () => citasApi.listar({ desde, hasta: sumarDias(lunes, 7).toISOString() }),
  })

  const rango = `${dias[0].toLocaleDateString('es', { day: 'numeric', month: 'short' })} – ${dias[6].toLocaleDateString('es', { day: 'numeric', month: 'short', year: 'numeric' })}`
  const minutosAhora = hoy.getHours() * 60 + hoy.getMinutes()

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-2">
        <h1 className="mr-auto text-2xl font-bold">Calendario</h1>
        <button className="btn-ghost" aria-label="Semana anterior" onClick={() => setLunes(sumarDias(lunes, -7))}>
          ←
        </button>
        <button className="btn-ghost" onClick={() => setLunes(inicioDeSemana(new Date()))}>
          Hoy
        </button>
        <button className="btn-ghost" aria-label="Semana siguiente" onClick={() => setLunes(sumarDias(lunes, 7))}>
          →
        </button>
        <span className="min-w-44 text-center text-sm font-medium text-slate-600">{rango}</span>
      </div>

      <ErrorMsg error={error} />
      <p className="text-sm text-slate-500">Haz clic en un espacio libre para agendar o en una cita para editarla.</p>

      <div className="card overflow-x-auto">
        <div className="min-w-[760px]">
          {/* Encabezado de días */}
          <div className="grid grid-cols-[3.5rem_repeat(7,1fr)] border-b border-slate-200 text-center text-sm">
            <div />
            {dias.map((d) => (
              <div key={d.toISOString()} className={`py-2 ${mismoDia(d, hoy) ? 'font-semibold text-brand-700' : 'text-slate-600'}`}>
                <div className="text-xs uppercase">{d.toLocaleDateString('es', { weekday: 'short' })}</div>
                <div className={mismoDia(d, hoy) ? 'mx-auto w-7 rounded-full bg-brand-700 leading-7 text-white' : ''}>{d.getDate()}</div>
              </div>
            ))}
          </div>

          {/* Rejilla */}
          <div className="grid grid-cols-[3.5rem_repeat(7,1fr)]">
            <div>
              {HORAS.map((h) => (
                <div key={h} style={{ height: PX_HORA }} className="pr-2 text-right text-xs text-slate-400">
                  <span className="relative -top-2">{String(h).padStart(2, '0')}:00</span>
                </div>
              ))}
            </div>

            {dias.map((dia) => (
              <div
                key={dia.toISOString()}
                data-testid="dia"
                className="relative cursor-pointer border-l border-slate-100"
                style={{
                  height: PX_HORA * HORAS.length,
                  backgroundImage: `repeating-linear-gradient(to bottom, transparent 0, transparent ${PX_HORA - 1}px, #e2e8f0 ${PX_HORA - 1}px, #e2e8f0 ${PX_HORA}px)`,
                }}
                onClick={(e) => {
                  const y = e.clientY - e.currentTarget.getBoundingClientRect().top
                  setModal({ cita: null, inicio: fechaDesdeOffset(dia, y, HORA_INI, PX_MIN).toISOString() })
                }}
              >
                {mismoDia(dia, hoy) && minutosAhora >= HORA_INI * 60 && minutosAhora < HORA_FIN * 60 && (
                  <div className="pointer-events-none absolute right-0 left-0 z-10 border-t-2 border-red-500" style={{ top: (minutosAhora - HORA_INI * 60) * PX_MIN }} />
                )}
                {(data ?? [])
                  .filter((c) => mismoDia(new Date(c.inicio), dia))
                  .map((c) => {
                    const b = bloqueDeCita(c.inicio, c.duracionMin, HORA_INI, HORA_FIN, PX_MIN)
                    if (!b) return null
                    return (
                      <button
                        key={c.id}
                        type="button"
                        title={`${c.pacienteNombre} · ${aInputLocal(c.inicio).slice(11)} · ${c.estado}`}
                        className={`absolute right-0.5 left-0.5 overflow-hidden rounded border px-1.5 py-0.5 text-left text-xs leading-tight ${estilo[c.estado]}`}
                        style={{ top: b.top, height: b.height }}
                        onClick={(e) => {
                          e.stopPropagation()
                          setModal({ cita: c })
                        }}
                      >
                        <span className="font-semibold">{aInputLocal(c.inicio).slice(11)}</span> {c.pacienteNombre}
                      </button>
                    )
                  })}
              </div>
            ))}
          </div>
        </div>
      </div>

      {modal && <CitaFormModal cita={modal.cita} inicio={modal.inicio} onClose={() => setModal(null)} />}
    </div>
  )
}
