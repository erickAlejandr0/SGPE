import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { citasApi } from '@/features/citas/api'
import CitaFormModal from '@/features/citas/CitaFormModal'
import { colorEstado } from '@/features/citas/estados'
import type { Cita } from '@/features/citas/types'
import ElevarCasoModal from '@/features/casos/ElevarCasoModal'
import ExpedientePanel from '@/features/expediente/ExpedientePanel'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { edadDesde } from '@/shared/lib/semana'
import { pacientesApi } from './api'
import PacienteFormModal from './PacienteFormModal'

export default function PacienteFichaPage() {
  const id = Number(useParams().id)
  const [citaModal, setCitaModal] = useState<{ cita: Cita | null } | null>(null)
  const [editando, setEditando] = useState(false)
  const [elevando, setElevando] = useState(false)
  const [ahora] = useState(() => new Date().toISOString())

  const paciente = useQuery({ queryKey: ['pacientes', 'ficha', id], queryFn: () => pacientesApi.obtener(id) })
  const citas = useQuery({ queryKey: ['citas', 'paciente', id], queryFn: () => citasApi.listar({ pacienteId: id }) })

  if (paciente.isLoading) return <p className="text-slate-500">Cargando…</p>
  if (paciente.error || !paciente.data)
    return (
      <div className="space-y-3">
        <ErrorMsg error={paciente.error ?? new Error('Paciente no encontrado.')} />
        <Link to="/pacientes" className="text-sm text-brand-700 hover:underline">
          ← Volver a pacientes
        </Link>
      </div>
    )

  const p = paciente.data
  const historial = [...(citas.data ?? [])].sort((a, b) => b.inicio.localeCompare(a.inicio))
  const completadas = historial.filter((c) => c.estado === 'Completada').length
  const proxima = [...historial].reverse().find((c) => c.estado === 'Programada' && c.inicio >= ahora)

  return (
    <div className="space-y-6">
      <Link to="/pacientes" className="text-sm text-brand-700 hover:underline">
        ← Pacientes
      </Link>

      <section className="card flex flex-wrap items-start gap-4 p-5">
        <div className="min-w-0 flex-1">
          <div className="flex flex-wrap items-center gap-2">
            <h1 className="text-2xl font-bold">
              {p.nombre} {p.apellido}
            </h1>
            <span className={`rounded-full px-2 py-0.5 text-xs ${p.activo ? 'bg-brand-100 text-brand-800' : 'bg-slate-200 text-slate-600'}`}>
              {p.activo ? 'Activo' : 'Inactivo'}
            </span>
          </div>
          <dl className="mt-3 grid gap-x-8 gap-y-1 text-sm sm:grid-cols-2">
            {p.fechaNacimiento && (
              <div>
                <dt className="inline text-slate-500">Edad: </dt>
                <dd className="inline">{edadDesde(p.fechaNacimiento)} años</dd>
              </div>
            )}
            {p.email && (
              <div>
                <dt className="inline text-slate-500">Correo: </dt>
                <dd className="inline">{p.email}</dd>
              </div>
            )}
            {p.telefono && (
              <div>
                <dt className="inline text-slate-500">Teléfono: </dt>
                <dd className="inline">{p.telefono}</dd>
              </div>
            )}
          </dl>
          {p.motivo && (
            <p className="mt-3 text-sm">
              <span className="text-slate-500">Motivo de consulta: </span>
              {p.motivo}
            </p>
          )}
        </div>
        <div className="flex gap-2">
          <button className="btn-ghost" onClick={() => setEditando(true)}>
            Editar datos
          </button>
          <button className="btn-ghost" onClick={() => setElevando(true)}>
            Elevar caso
          </button>
          <button className="btn-primary" onClick={() => setCitaModal({ cita: null })} disabled={!p.activo}>
            Nueva cita
          </button>
        </div>
      </section>

      <div className="grid gap-4 sm:grid-cols-3">
        <div className="card p-4">
          <p className="text-sm text-slate-500">Sesiones registradas</p>
          <p className="text-2xl font-bold text-brand-700">{historial.length}</p>
        </div>
        <div className="card p-4">
          <p className="text-sm text-slate-500">Completadas</p>
          <p className="text-2xl font-bold text-brand-700">{completadas}</p>
        </div>
        <div className="card p-4">
          <p className="text-sm text-slate-500">Próxima cita</p>
          <p className="text-base font-semibold text-brand-700">{proxima ? fmtFecha(proxima.inicio) : '—'}</p>
        </div>
      </div>

      <ExpedientePanel pacienteId={p.id} />

      <section>
        <h2 className="mb-3 text-lg font-semibold">Historial de sesiones</h2>
        <ErrorMsg error={citas.error} />
        {historial.length === 0 && !citas.isLoading && <p className="text-sm text-slate-500">Aún no hay citas para este paciente.</p>}
        <ol className="space-y-3 border-l-2 border-slate-200 pl-5">
          {historial.map((c) => (
            <li key={c.id} className="relative">
              <span className="absolute top-3 -left-[1.6rem] h-3 w-3 rounded-full border-2 border-white bg-brand-600" />
              <article className="card p-4">
                <div className="flex flex-wrap items-center gap-2 text-sm">
                  <span className="font-medium">{fmtFecha(c.inicio)}</span>
                  <span className="text-slate-500">· {c.duracionMin} min</span>
                  <span className={`rounded-full px-2 py-0.5 text-xs ${colorEstado[c.estado]}`}>{c.estado}</span>
                  <button className="btn-ghost ml-auto px-3 py-1" onClick={() => setCitaModal({ cita: c })}>
                    {c.notas ? 'Editar' : 'Agregar nota'}
                  </button>
                </div>
                {c.notas && <p className="mt-2 text-sm whitespace-pre-wrap text-slate-700">{c.notas}</p>}
              </article>
            </li>
          ))}
        </ol>
      </section>

      {citaModal && <CitaFormModal cita={citaModal.cita} pacienteId={p.id} onClose={() => setCitaModal(null)} />}
      {editando && <PacienteFormModal paciente={p} onClose={() => setEditando(false)} />}
      {elevando && (
        <ElevarCasoModal pacienteId={p.id} pacienteNombre={`${p.nombre} ${p.apellido}`} onClose={() => setElevando(false)} />
      )}
    </div>
  )
}
