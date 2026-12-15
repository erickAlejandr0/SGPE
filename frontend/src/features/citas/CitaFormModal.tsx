import { useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { pacientesApi } from '@/features/pacientes/api'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { aInputLocal } from '@/shared/lib/fechas'
import { citasApi } from './api'
import { ESTADOS } from './estados'
import type { Cita, CitaInput, EstadoCita } from './types'

interface Props {
  /** Cita a editar; si se omite, se crea una nueva. */
  cita?: Cita | null
  /** Inicio sugerido (ISO) para una cita nueva. */
  inicio?: string
  /** Paciente preseleccionado para una cita nueva. */
  pacienteId?: number
  onClose: () => void
}

const siguienteHora = () => {
  const d = new Date()
  d.setHours(d.getHours() + 1, 0, 0, 0)
  return d.toISOString()
}

export default function CitaFormModal({ cita, inicio, pacienteId, onClose }: Props) {
  const qc = useQueryClient()
  const [datos, setDatos] = useState({
    pacienteId: cita?.pacienteId ?? pacienteId ?? 0,
    inicio: aInputLocal(cita?.inicio ?? inicio ?? siguienteHora()),
    duracionMin: cita?.duracionMin ?? 50,
    estado: (cita?.estado ?? 'Programada') as EstadoCita,
    notas: cita?.notas ?? null,
  })

  const pacientes = useQuery({ queryKey: ['pacientes', 'activos'], queryFn: pacientesApi.listarActivos })
  const pacienteSel = datos.pacienteId || pacientes.data?.[0]?.id || 0

  const terminar = () => {
    qc.invalidateQueries({ queryKey: ['citas'] })
    qc.invalidateQueries({ queryKey: ['resumen'] })
    onClose()
  }

  const guardar = useMutation({
    mutationFn: () => {
      const body: CitaInput = { ...datos, pacienteId: pacienteSel, inicio: new Date(datos.inicio).toISOString() }
      return citasApi.guardar(cita?.id ?? null, body)
    },
    onSuccess: terminar,
  })
  const eliminar = useMutation({ mutationFn: () => citasApi.eliminar(cita!.id), onSuccess: terminar })

  const set = <K extends keyof typeof datos>(k: K, v: (typeof datos)[K]) => setDatos((s) => ({ ...s, [k]: v }))

  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    guardar.mutate()
  }

  const enLista = pacientes.data?.some((p) => p.id === pacienteSel)

  return (
    <Modal titulo={cita ? 'Editar cita' : 'Nueva cita'} onClose={onClose}>
      <form onSubmit={onSubmit} className="space-y-3">
        <Campo label="Paciente">
          <select className="input" required value={pacienteSel} onChange={(e) => set('pacienteId', Number(e.target.value))}>
            {/* Al editar, el paciente puede estar inactivo y no venir en la lista de activos. */}
            {cita && !enLista && <option value={cita.pacienteId}>{cita.pacienteNombre}</option>}
            {pacientes.data?.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre} {p.apellido}
              </option>
            ))}
          </select>
        </Campo>
        <div className="grid grid-cols-2 gap-3">
          <Campo label="Inicio">
            <input className="input" type="datetime-local" required value={datos.inicio} onChange={(e) => set('inicio', e.target.value)} />
          </Campo>
          <Campo label="Duración (min)">
            <input className="input" type="number" min={10} max={480} step={5} required value={datos.duracionMin} onChange={(e) => set('duracionMin', Number(e.target.value))} />
          </Campo>
        </div>
        <Campo label="Estado">
          <select className="input" value={datos.estado} onChange={(e) => set('estado', e.target.value as EstadoCita)}>
            {ESTADOS.map((s) => (
              <option key={s}>{s}</option>
            ))}
          </select>
        </Campo>
        <Campo label="Notas de sesión">
          <textarea className="input" rows={4} value={datos.notas ?? ''} onChange={(e) => set('notas', e.target.value || null)} />
        </Campo>
        <ErrorMsg error={guardar.error ?? eliminar.error} />
        <div className="flex items-center gap-2 pt-2">
          {cita && (
            <button
              type="button"
              className="btn-ghost text-red-600"
              disabled={eliminar.isPending}
              onClick={() => confirm('¿Eliminar esta cita?') && eliminar.mutate()}
            >
              Eliminar
            </button>
          )}
          <button type="button" className="btn-ghost ml-auto" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending || !pacienteSel}>
            Guardar
          </button>
        </div>
      </form>
    </Modal>
  )
}
