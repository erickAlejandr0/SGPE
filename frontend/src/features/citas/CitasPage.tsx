import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { pacientesApi } from '@/features/pacientes/api'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { aInputLocal, fmtFecha } from '@/shared/lib/fechas'
import { citasApi } from './api'
import type { Cita, CitaInput, EstadoCita } from './types'

const ESTADOS: EstadoCita[] = ['Programada', 'Completada', 'Cancelada']
const colores: Record<EstadoCita, string> = {
  Programada: 'bg-brand-100 text-brand-800',
  Completada: 'bg-slate-200 text-slate-700',
  Cancelada: 'bg-red-100 text-red-700',
}

interface Formulario extends Omit<CitaInput, 'inicio'> {
  inicio: string // valor de datetime-local
}

export default function CitasPage() {
  const qc = useQueryClient()
  const [filtro, setFiltro] = useState<EstadoCita | ''>('')
  const [editando, setEditando] = useState<{ id: number | null; datos: Formulario } | null>(null)

  const citas = useQuery({ queryKey: ['citas'], queryFn: citasApi.listar })
  const pacientes = useQuery({
    queryKey: ['pacientes', 'activos'],
    queryFn: pacientesApi.listarActivos,
  })

  const invalidar = () => {
    qc.invalidateQueries({ queryKey: ['citas'] })
    qc.invalidateQueries({ queryKey: ['resumen'] })
  }

  const guardar = useMutation({
    mutationFn: ({ id, datos }: { id: number | null; datos: Formulario }) => {
      const body: CitaInput = { ...datos, inicio: new Date(datos.inicio).toISOString() }
      return citasApi.guardar(id, body)
    },
    onSuccess: () => {
      invalidar()
      setEditando(null)
    },
  })
  const eliminar = useMutation({ mutationFn: citasApi.eliminar, onSuccess: invalidar })

  const nueva = () => {
    guardar.reset()
    const d = new Date()
    d.setHours(d.getHours() + 1, 0, 0, 0)
    setEditando({
      id: null,
      datos: {
        pacienteId: pacientes.data?.[0]?.id ?? 0,
        inicio: aInputLocal(d.toISOString()),
        duracionMin: 50,
        estado: 'Programada',
        notas: null,
      },
    })
  }

  const editar = (c: Cita) => {
    guardar.reset()
    setEditando({
      id: c.id,
      datos: {
        pacienteId: c.pacienteId,
        inicio: aInputLocal(c.inicio),
        duracionMin: c.duracionMin,
        estado: c.estado,
        notas: c.notas,
      },
    })
  }

  const set = <K extends keyof Formulario>(k: K, v: Formulario[K]) =>
    setEditando((s) => s && { ...s, datos: { ...s.datos, [k]: v } })

  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    if (editando) guardar.mutate(editando)
  }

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
        <button className="btn-primary" onClick={nueva} disabled={!pacientes.data?.length}>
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
                  <span className={`rounded-full px-2 py-0.5 text-xs ${colores[c.estado]}`}>{c.estado}</span>
                </td>
                <td className="space-x-2 px-4 py-3 text-right whitespace-nowrap">
                  <button className="btn-ghost" onClick={() => editar(c)}>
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

      {editando && (
        <Modal titulo={editando.id ? 'Editar cita' : 'Nueva cita'} onClose={() => setEditando(null)}>
          <form onSubmit={onSubmit} className="space-y-3">
            <Campo label="Paciente">
              <select
                className="input"
                required
                value={editando.datos.pacienteId}
                onChange={(e) => set('pacienteId', Number(e.target.value))}
              >
                {/* En edición el paciente puede estar inactivo y no aparecer en la lista de activos. */}
                {editando.id && !pacientes.data?.some((p) => p.id === editando.datos.pacienteId) && (
                  <option value={editando.datos.pacienteId}>
                    {citas.data?.find((c) => c.id === editando.id)?.pacienteNombre}
                  </option>
                )}
                {pacientes.data?.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.nombre} {p.apellido}
                  </option>
                ))}
              </select>
            </Campo>
            <div className="grid grid-cols-2 gap-3">
              <Campo label="Inicio">
                <input className="input" type="datetime-local" required value={editando.datos.inicio} onChange={(e) => set('inicio', e.target.value)} />
              </Campo>
              <Campo label="Duración (min)">
                <input className="input" type="number" min={10} max={480} step={5} required value={editando.datos.duracionMin} onChange={(e) => set('duracionMin', Number(e.target.value))} />
              </Campo>
            </div>
            <Campo label="Estado">
              <select className="input" value={editando.datos.estado} onChange={(e) => set('estado', e.target.value as EstadoCita)}>
                {ESTADOS.map((s) => (
                  <option key={s}>{s}</option>
                ))}
              </select>
            </Campo>
            <Campo label="Notas de sesión">
              <textarea className="input" rows={4} value={editando.datos.notas ?? ''} onChange={(e) => set('notas', e.target.value || null)} />
            </Campo>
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
