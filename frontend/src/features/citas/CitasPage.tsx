import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { pacientesApi } from '@/features/pacientes/api'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { citasApi } from './api'
import CitaFormModal from './CitaFormModal'
import { colorEstado, ESTADOS } from './estados'
import type { Cita, EstadoCita } from './types'

export default function CitasPage() {
  const qc = useQueryClient()
  const [filtro, setFiltro] = useState<EstadoCita | ''>('')
  const [modal, setModal] = useState<{ cita: Cita | null } | null>(null)

  const citas = useQuery({ queryKey: ['citas', 'todas'], queryFn: () => citasApi.listar() })
  const pacientes = useQuery({ queryKey: ['pacientes', 'activos'], queryFn: pacientesApi.listarActivos })

  const eliminar = useMutation({
    mutationFn: citasApi.eliminar,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['citas'] })
      qc.invalidateQueries({ queryKey: ['resumen'] })
    },
  })

  const lista = (citas.data ?? []).filter((c) => !filtro || c.estado === filtro)

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Citas</h1>
        <select className="input ml-auto max-w-[11rem]" value={filtro} onChange={(e) => setFiltro(e.target.value as EstadoCita | '')}>
          <option value="">Todos los estados</option>
          {ESTADOS.map((s) => (
            <option key={s}>{s}</option>
          ))}
        </select>
        <button className="btn-primary" onClick={() => setModal({ cita: null })} disabled={!pacientes.data?.length}>
          Nueva cita
        </button>
      </div>
      {pacientes.data?.length === 0 && (
        <p className="text-sm text-slate-500">Registra al menos un paciente activo para agendar citas.</p>
      )}

      <ErrorMsg error={citas.error ?? eliminar.error} />
      <div className="card overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-slate-200 text-slate-500">
            <tr>
              <th className="px-4 py-3">Fecha y hora</th>
              <th className="px-4 py-3">Paciente</th>
              <th className="px-4 py-3">Duración</th>
              <th className="px-4 py-3">Estado</th>
              <th className="px-4 py-3" />
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {citas.isLoading && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={5}>
                  Cargando…
                </td>
              </tr>
            )}
            {!citas.isLoading && lista.length === 0 && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={5}>
                  No hay citas.
                </td>
              </tr>
            )}
            {lista.map((c) => (
              <tr key={c.id}>
                <td className="px-4 py-3">{fmtFecha(c.inicio)}</td>
                <td className="px-4 py-3 font-medium">{c.pacienteNombre}</td>
                <td className="px-4 py-3 text-slate-600">{c.duracionMin} min</td>
                <td className="px-4 py-3">
                  <span className={`rounded-full px-2 py-0.5 text-xs ${colorEstado[c.estado]}`}>{c.estado}</span>
                </td>
                <td className="space-x-2 px-4 py-3 text-right whitespace-nowrap">
                  <button className="btn-ghost" onClick={() => setModal({ cita: c })}>
                    Editar
                  </button>
                  <button
                    className="btn-ghost text-red-600"
                    onClick={() => confirm('¿Eliminar esta cita?') && eliminar.mutate(c.id)}
                  >
                    Eliminar
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {modal && <CitaFormModal cita={modal.cita} onClose={() => setModal(null)} />}
    </div>
  )
}
