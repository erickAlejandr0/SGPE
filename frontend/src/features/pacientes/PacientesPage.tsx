import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { ErrorMsg } from '@/shared/components/Modal'
import { pacientesApi } from './api'
import PacienteFormModal from './PacienteFormModal'
import type { Paciente } from './types'

export default function PacientesPage() {
  const qc = useQueryClient()
  const [busqueda, setBusqueda] = useState('')
  const [modal, setModal] = useState<{ paciente: Paciente | null } | null>(null)

  const { data, error, isLoading } = useQuery({
    queryKey: ['pacientes', busqueda],
    queryFn: () => pacientesApi.listar(busqueda),
  })

  const eliminar = useMutation({
    mutationFn: pacientesApi.eliminar,
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['pacientes'] })
      qc.invalidateQueries({ queryKey: ['resumen'] })
      qc.invalidateQueries({ queryKey: ['citas'] })
    },
  })

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Pacientes</h1>
        <input
          className="input ml-auto max-w-xs"
          placeholder="Buscar por nombre…"
          value={busqueda}
          onChange={(e) => setBusqueda(e.target.value)}
        />
        <button className="btn-primary" onClick={() => setModal({ paciente: null })}>
          Nuevo paciente
        </button>
      </div>

      <ErrorMsg error={error ?? eliminar.error} />
      <div className="card overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-slate-200 text-slate-500">
            <tr>
              <th className="px-4 py-3">Nombre</th>
              <th className="px-4 py-3">Contacto</th>
              <th className="px-4 py-3">Motivo</th>
              <th className="px-4 py-3">Estado</th>
              <th className="px-4 py-3" />
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {isLoading && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={5}>
                  Cargando…
                </td>
              </tr>
            )}
            {data?.length === 0 && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={5}>
                  No hay pacientes.
                </td>
              </tr>
            )}
            {data?.map((p) => (
              <tr key={p.id}>
                <td className="px-4 py-3 font-medium">
                  <Link to={`/pacientes/${p.id}`} className="text-brand-700 hover:underline">
                    {p.nombre} {p.apellido}
                  </Link>
                </td>
                <td className="px-4 py-3 text-slate-600">
                  {p.email}
                  {p.email && p.telefono && <br />}
                  {p.telefono}
                </td>
                <td className="px-4 py-3 text-slate-600">{p.motivo}</td>
                <td className="px-4 py-3">
                  <span
                    className={`rounded-full px-2 py-0.5 text-xs ${p.activo ? 'bg-brand-100 text-brand-800' : 'bg-slate-200 text-slate-600'}`}
                  >
                    {p.activo ? 'Activo' : 'Inactivo'}
                  </span>
                </td>
                <td className="space-x-2 px-4 py-3 text-right whitespace-nowrap">
                  <button className="btn-ghost" onClick={() => setModal({ paciente: p })}>
                    Editar
                  </button>
                  <button
                    className="btn-ghost text-red-600"
                    onClick={() =>
                      confirm(`¿Eliminar a ${p.nombre} ${p.apellido}? También se borrarán sus citas.`) &&
                      eliminar.mutate(p.id)
                    }
                  >
                    Eliminar
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {modal && <PacienteFormModal paciente={modal.paciente} onClose={() => setModal(null)} />}
    </div>
  )
}
