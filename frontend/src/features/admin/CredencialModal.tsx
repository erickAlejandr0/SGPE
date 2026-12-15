import { useState } from 'react'
import Modal from '@/shared/components/Modal'
import type { Credencial } from './types'

/** Muestra la contraseña temporal una sola vez: en el servidor solo queda su huella (hash). */
export default function CredencialModal({
  credencial,
  motivo,
  onClose,
}: {
  credencial: Credencial
  motivo: 'creada' | 'restablecida'
  onClose: () => void
}) {
  const [copiada, setCopiada] = useState(false)

  const copiar = async () => {
    await navigator.clipboard.writeText(credencial.passwordTemporal)
    setCopiada(true)
  }

  return (
    <Modal titulo={motivo === 'creada' ? 'Cuenta creada' : 'Contraseña restablecida'} onClose={() => {}}>
      <div className="space-y-4 text-sm">
        <p>
          Entrega estas credenciales a <strong>{credencial.cuenta.nombre}</strong> en persona o por un canal seguro.
        </p>
        <dl className="card space-y-2 bg-slate-50 p-3">
          <div>
            <dt className="text-xs text-slate-500">Correo</dt>
            <dd className="font-medium">{credencial.cuenta.email}</dd>
          </div>
          <div>
            <dt className="text-xs text-slate-500">Contraseña temporal</dt>
            <dd>
              <code className="select-all text-base font-semibold tracking-wide" data-testid="password-temporal">
                {credencial.passwordTemporal}
              </code>
            </dd>
          </div>
        </dl>
        <p className="rounded-lg bg-amber-50 px-3 py-2 text-amber-800">
          Esta contraseña <strong>no se volverá a mostrar</strong>. Si se pierde, podrás restablecerla desde el panel de
          personal. La persona deberá cambiarla al iniciar sesión.
        </p>
        <div className="flex justify-end gap-2">
          <button className="btn-ghost" onClick={copiar}>
            {copiada ? 'Copiada ✓' : 'Copiar contraseña'}
          </button>
          <button className="btn-primary" onClick={onClose}>
            Listo, ya la anoté
          </button>
        </div>
      </div>
    </Modal>
  )
}
