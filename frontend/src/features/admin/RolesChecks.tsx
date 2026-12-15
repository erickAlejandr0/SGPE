import type { Rol } from '@/features/auth/types'
import { ROLES } from './roles'

/** Casillas de rol (aditivas). Siempre debe quedar al menos una marcada. */
export default function RolesChecks({ valor, onChange }: { valor: Rol[]; onChange: (r: Rol[]) => void }) {
  const alternar = (rol: Rol) => onChange(valor.includes(rol) ? valor.filter((r) => r !== rol) : [...valor, rol])
  return (
    <fieldset className="space-y-2">
      <legend className="mb-1 text-sm font-medium text-slate-700">Roles</legend>
      {ROLES.map((r) => (
        <label key={r.valor} className="flex items-start gap-2 text-sm">
          <input type="checkbox" className="mt-1" checked={valor.includes(r.valor)} onChange={() => alternar(r.valor)} />
          <span>
            <span className="font-medium">{r.etiqueta}</span>
            <span className="block text-xs text-slate-500">{r.ayuda}</span>
          </span>
        </label>
      ))}
    </fieldset>
  )
}
