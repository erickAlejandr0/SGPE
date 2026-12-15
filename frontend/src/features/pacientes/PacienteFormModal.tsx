import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { pacientesApi } from './api'
import type { Paciente, PacienteInput } from './types'

const vacio: PacienteInput = {
  nombre: '',
  apellido: '',
  email: null,
  telefono: null,
  fechaNacimiento: null,
  motivo: null,
  activo: true,
}

export default function PacienteFormModal({ paciente, onClose }: { paciente?: Paciente | null; onClose: () => void }) {
  const qc = useQueryClient()
  const [datos, setDatos] = useState<PacienteInput>(paciente ? { ...paciente } : vacio)

  const guardar = useMutation({
    mutationFn: () => pacientesApi.guardar(paciente?.id ?? null, datos),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['pacientes'] })
      qc.invalidateQueries({ queryKey: ['resumen'] })
      qc.invalidateQueries({ queryKey: ['citas'] })
      onClose()
    },
  })

  const set = <K extends keyof PacienteInput>(k: K, v: PacienteInput[K]) => setDatos((s) => ({ ...s, [k]: v }))
  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    guardar.mutate()
  }

  return (
    <Modal titulo={paciente ? 'Editar paciente' : 'Nuevo paciente'} onClose={onClose}>
      <form onSubmit={onSubmit} className="space-y-3">
        <div className="grid grid-cols-2 gap-3">
          <Campo label="Nombre">
            <input className="input" required value={datos.nombre} onChange={(e) => set('nombre', e.target.value)} />
          </Campo>
          <Campo label="Apellido">
            <input className="input" required value={datos.apellido} onChange={(e) => set('apellido', e.target.value)} />
          </Campo>
        </div>
        <Campo label="Correo">
          <input className="input" type="email" value={datos.email ?? ''} onChange={(e) => set('email', e.target.value || null)} />
        </Campo>
        <div className="grid grid-cols-2 gap-3">
          <Campo label="Teléfono">
            <input className="input" value={datos.telefono ?? ''} onChange={(e) => set('telefono', e.target.value || null)} />
          </Campo>
          <Campo label="Fecha de nacimiento">
            <input className="input" type="date" value={datos.fechaNacimiento ?? ''} onChange={(e) => set('fechaNacimiento', e.target.value || null)} />
          </Campo>
        </div>
        <Campo label="Motivo de consulta">
          <textarea className="input" rows={3} value={datos.motivo ?? ''} onChange={(e) => set('motivo', e.target.value || null)} />
        </Campo>
        <label className="flex items-center gap-2 text-sm">
          <input type="checkbox" checked={datos.activo} onChange={(e) => set('activo', e.target.checked)} />
          Paciente activo
        </label>
        <ErrorMsg error={guardar.error} />
        <div className="flex justify-end gap-2 pt-2">
          <button type="button" className="btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending}>
            Guardar
          </button>
        </div>
      </form>
    </Modal>
  )
}
