import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { Rol } from '@/features/auth/types'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { personalApi } from './personalApi'
import RolesChecks from './RolesChecks'
import type { Credencial, Personal } from './types'

/** Crea una cuenta nueva o edita nombre y correo de una existente. */
export default function PersonalFormModal({
  personal,
  onClose,
  onCreada,
}: {
  personal: Personal | null
  onClose: () => void
  onCreada: (c: Credencial) => void
}) {
  const qc = useQueryClient()
  const [nombre, setNombre] = useState(personal?.nombre ?? '')
  const [email, setEmail] = useState(personal?.email ?? '')
  const [roles, setRoles] = useState<Rol[]>(personal?.roles ?? ['Psicologo'])

  const guardar = useMutation<Credencial | Personal>({
    mutationFn: () =>
      personal ? personalApi.actualizar(personal.id, { nombre, email }) : personalApi.crear({ nombre, email, roles }),
    onSuccess: (r) => {
      qc.invalidateQueries({ queryKey: ['personal'] })
      if ('passwordTemporal' in r) onCreada(r)
      else onClose()
    },
  })

  const enviar = (e: FormEvent) => {
    e.preventDefault()
    guardar.mutate()
  }

  return (
    <Modal titulo={personal ? 'Editar cuenta' : 'Nueva cuenta'} onClose={onClose}>
      <form onSubmit={enviar} className="space-y-4">
        <Campo label="Nombre completo">
          <input className="input" value={nombre} onChange={(e) => setNombre(e.target.value)} required minLength={2} />
        </Campo>
        <Campo label="Correo">
          <input className="input" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </Campo>
        {!personal && <RolesChecks valor={roles} onChange={setRoles} />}
        {!personal && (
          <p className="text-xs text-slate-500">
            Al crear la cuenta se generará una contraseña temporal que verás una sola vez. La persona deberá cambiarla al
            entrar.
          </p>
        )}

        <ErrorMsg error={guardar.error} />
        <div className="flex justify-end gap-2">
          <button type="button" className="btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending || (!personal && roles.length === 0)}>
            {personal ? 'Guardar' : 'Crear cuenta'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
