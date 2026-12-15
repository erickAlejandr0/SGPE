import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { pacientesApi } from './api'
import type { PacienteInput } from './types'

const vacio: PacienteInput = {
  nombre: '',
  apellido: '',
  email: null,
  telefono: null,
  fechaNacimiento: null,
  motivo: null,
  activo: true,
}

export default function PacientesPage() {
  const qc = useQueryClient()
  const [busqueda, setBusqueda] = useState('')
  const [editando, setEditando] = useState<{ id: number | null; datos: PacienteInput } | null>(null)

  const { data, error, isLoading } = useQuery({
    queryKey: ['pacientes', busqueda],
    queryFn: () => pacientesApi.listar(busqueda),
  })

  const invalidar = () => {
    qc.invalidateQueries({ queryKey: ['pacientes'] })
    qc.invalidateQueries({ queryKey: ['resumen'] })
    qc.invalidateQueries({ queryKey: ['citas'] })
  }

  const guardar = useMutation({
    mutationFn: ({ id, datos }: { id: number | null; datos: PacienteInput }) => pacientesApi.guardar(id, datos),
    onSuccess: () => {
      invalidar()
      setEditando(null)
    },
  })

  const eliminar = useMutation({ mutationFn: pacientesApi.eliminar, onSuccess: invalidar })

  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    if (editando) guardar.mutate(editando)
  }

  const set = <K extends keyof PacienteInput>(k: K, v: PacienteInput[K]) =>
    setEditando((s) => s && { ...s, datos: { ...s.datos, [k]: v } })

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
        <button className="btn-primary" onClick={() => (guardar.reset(), setEditando({ id: null, datos: vacio }))}>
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
                  {p.nombre} {p.apellido}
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
                  <button
                    className="btn-ghost"
                    onClick={() => (guardar.reset(), setEditando({ id: p.id, datos: { ...p } }))}
                  >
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

      {editando && (
        <Modal titulo={editando.id ? 'Editar paciente' : 'Nuevo paciente'} onClose={() => setEditando(null)}>
          <form onSubmit={onSubmit} className="space-y-3">
            <div className="grid grid-cols-2 gap-3">
              <Campo label="Nombre">
                <input className="input" required value={editando.datos.nombre} onChange={(e) => set('nombre', e.target.value)} />
              </Campo>
              <Campo label="Apellido">
                <input className="input" required value={editando.datos.apellido} onChange={(e) => set('apellido', e.target.value)} />
              </Campo>
            </div>
            <Campo label="Correo">
              <input className="input" type="email" value={editando.datos.email ?? ''} onChange={(e) => set('email', e.target.value || null)} />
            </Campo>
            <div className="grid grid-cols-2 gap-3">
              <Campo label="Teléfono">
                <input className="input" value={editando.datos.telefono ?? ''} onChange={(e) => set('telefono', e.target.value || null)} />
              </Campo>
              <Campo label="Fecha de nacimiento">
                <input className="input" type="date" value={editando.datos.fechaNacimiento ?? ''} onChange={(e) => set('fechaNacimiento', e.target.value || null)} />
              </Campo>
            </div>
            <Campo label="Motivo de consulta">
              <textarea className="input" rows={3} value={editando.datos.motivo ?? ''} onChange={(e) => set('motivo', e.target.value || null)} />
            </Campo>
            <label className="flex items-center gap-2 text-sm">
              <input type="checkbox" checked={editando.datos.activo} onChange={(e) => set('activo', e.target.checked)} />
              Paciente activo
            </label>
            <ErrorMsg error={guardar.error} />
            <div className="flex justify-end gap-2 pt-2">
              <button type="button" className="btn-ghost" onClick={() => setEditando(null)}>
                Cancelar
              </button>
              <button className="btn-primary" disabled={guardar.isPending}>
                Guardar
              </button>
            </div>
          </form>
        </Modal>
      )}
    </div>
  )
}
