import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/AuthContext'
import { ErrorMsg } from '@/shared/components/Modal'
import CredencialModal from './CredencialModal'
import HistorialModal from './HistorialModal'
import PersonalFormModal from './PersonalFormModal'
import { personalApi } from './personalApi'
import RolesModal from './RolesModal'
import { etiquetaRol } from './roles'
import type { Credencial, Personal } from './types'

type Modal =
  | { tipo: 'form'; personal: Personal | null }
  | { tipo: 'roles'; personal: Personal }
  | { tipo: 'historial'; personal: Personal }
  | { tipo: 'credencial'; credencial: Credencial; motivo: 'creada' | 'restablecida' }

export default function PersonalPage() {
  const qc = useQueryClient()
  const { usuario } = useAuth()
  const [modal, setModal] = useState<Modal | null>(null)

  const { data, error, isLoading } = useQuery({ queryKey: ['personal'], queryFn: personalApi.listar })

  const refrescar = () => qc.invalidateQueries({ queryKey: ['personal'] })
  const activar = useMutation({
    mutationFn: ({ id, activo }: { id: number; activo: boolean }) => personalApi.cambiarActivo(id, activo),
    onSuccess: refrescar,
  })
  const restablecer = useMutation({
    mutationFn: (id: number) => personalApi.restablecer(id),
    onSuccess: (credencial) => {
      refrescar()
      setModal({ tipo: 'credencial', credencial, motivo: 'restablecida' })
    },
  })

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Personal</h1>
        <button className="btn-primary ml-auto" onClick={() => setModal({ tipo: 'form', personal: null })}>
          Nueva cuenta
        </button>
      </div>
      <p className="text-sm text-slate-600">
        Crea las cuentas del personal y decide qué rol tiene cada quien. Desactivar una cuenta corta su acceso al instante;
        sus pacientes y expedientes se conservan.
      </p>

      <ErrorMsg error={error ?? activar.error ?? restablecer.error} />
      <div className="card overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-slate-200 text-slate-500">
            <tr>
              <th className="px-4 py-3">Nombre</th>
              <th className="px-4 py-3">Roles</th>
              <th className="px-4 py-3">Pacientes</th>
              <th className="px-4 py-3">Último acceso</th>
              <th className="px-4 py-3">Estado</th>
              <th className="px-4 py-3" />
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100">
            {isLoading && (
              <tr>
                <td className="px-4 py-6 text-center text-slate-500" colSpan={6}>
                  Cargando…
                </td>
              </tr>
            )}
            {data?.map((p) => {
              const yo = p.id === usuario?.id
              return (
                <tr key={p.id} className={p.activo ? '' : 'text-slate-400'}>
                  <td className="px-4 py-3">
                    <span className="font-medium">{p.nombre}</span>
                    {yo && <span className="ml-2 text-xs text-slate-500">(tú)</span>}
                    <br />
                    <span className="text-xs text-slate-500">{p.email}</span>
                  </td>
                  <td className="px-4 py-3">{p.roles.map(etiquetaRol).join(' + ')}</td>
                  <td className="px-4 py-3">{p.pacientes}</td>
                  <td className="px-4 py-3 text-slate-600">
                    {p.ultimoLoginEn ? new Date(p.ultimoLoginEn).toLocaleString() : 'Nunca'}
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap">
                    <span
                      className={`rounded-full px-2 py-0.5 text-xs ${p.activo ? 'bg-brand-100 text-brand-800' : 'bg-slate-200 text-slate-600'}`}
                    >
                      {p.activo ? 'Activa' : 'Desactivada'}
                    </span>
                    {p.debeCambiarPassword && (
                      <span className="ml-1 rounded-full bg-amber-100 px-2 py-0.5 text-xs text-amber-800">
                        Clave temporal
                      </span>
                    )}
                  </td>
                  <td className="space-x-1 px-4 py-3 text-right whitespace-nowrap">
                    <button className="btn-ghost" onClick={() => setModal({ tipo: 'form', personal: p })}>
                      Editar
                    </button>
                    <button className="btn-ghost" onClick={() => setModal({ tipo: 'roles', personal: p })}>
                      Roles
                    </button>
                    {!yo && (
                      <button
                        className="btn-ghost"
                        onClick={() =>
                          confirm(
                            `¿Restablecer la contraseña de ${p.nombre}? La actual dejará de funcionar y se generará una temporal nueva.`,
                          ) && restablecer.mutate(p.id)
                        }
                      >
                        Restablecer clave
                      </button>
                    )}
                    <button className="btn-ghost" onClick={() => setModal({ tipo: 'historial', personal: p })}>
                      Historial
                    </button>
                    {!yo && (
                      <button
                        className={`btn-ghost ${p.activo ? 'text-red-600' : ''}`}
                        onClick={() =>
                          (!p.activo ||
                            confirm(`¿Desactivar a ${p.nombre}? Perderá el acceso de inmediato; sus pacientes se conservan.`)) &&
                          activar.mutate({ id: p.id, activo: !p.activo })
                        }
                      >
                        {p.activo ? 'Desactivar' : 'Reactivar'}
                      </button>
                    )}
                  </td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>

      {modal?.tipo === 'form' && (
        <PersonalFormModal
          personal={modal.personal}
          onClose={() => setModal(null)}
          onCreada={(credencial) => setModal({ tipo: 'credencial', credencial, motivo: 'creada' })}
        />
      )}
      {modal?.tipo === 'roles' && <RolesModal personal={modal.personal} onClose={() => setModal(null)} />}
      {modal?.tipo === 'historial' && <HistorialModal personal={modal.personal} onClose={() => setModal(null)} />}
      {modal?.tipo === 'credencial' && (
        <CredencialModal credencial={modal.credencial} motivo={modal.motivo} onClose={() => setModal(null)} />
      )}
    </div>
  )
}
