import { useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { Rol } from '@/features/auth/types'
import Modal, { ErrorMsg } from '@/shared/components/Modal'
import { personalApi } from './personalApi'
import RolesChecks from './RolesChecks'
import type { Personal } from './types'

export default function RolesModal({ personal, onClose }: { personal: Personal; onClose: () => void }) {
  const qc = useQueryClient()
  const [roles, setRoles] = useState<Rol[]>(personal.roles)
  const guardar = useMutation({
    mutationFn: () => personalApi.cambiarRoles(personal.id, roles),
    onSuccess: () => {
      qc.invalidateQueries({ queryKey: ['personal'] })
      onClose()
    },
  })

  return (
    <Modal titulo={`Roles de ${personal.nombre}`} onClose={onClose}>
      <div className="space-y-4">
        <RolesChecks valor={roles} onChange={setRoles} />
        <p className="text-xs text-slate-500">
          Los cambios aplican de inmediato, aunque la persona tenga la sesión abierta.
        </p>
        <ErrorMsg error={guardar.error} />
        <div className="flex justify-end gap-2">
          <button className="btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={guardar.isPending || roles.length === 0} onClick={() => guardar.mutate()}>
            Guardar roles
          </button>
        </div>
      </div>
    </Modal>
  )
}
