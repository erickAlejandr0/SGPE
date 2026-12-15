import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { adminApi } from './adminApi'
import { personalApi } from './personalApi'

export default function PacientesAdminPage() {
  const [busqueda, setBusqueda] = useState('')
  const [psicologoId, setPsicologoId] = useState<number | undefined>()

  const personal = useQuery({ queryKey: ['personal'], queryFn: personalApi.listar })
  const { data, error, isLoading } = useQuery({
    queryKey: ['admin', 'pacientes', busqueda, psicologoId],
    queryFn: () => adminApi.pacientes(busqueda, psicologoId),
  })

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-3">
        <h1 className="text-2xl font-bold">Pacientes del centro</h1>
        <select
          aria-label="Psicólogo"
          className="input ml-auto max-w-48"
          value={psicologoId ?? ''}
          onChange={(e) => setPsicologoId(e.target.value ? Number(e.target.value) : undefined)}
        >
          <option value="">Todos los psicólogos</option>
          {personal.data
            ?.filter((p) => p.roles.includes('Psicologo'))
            .map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre}
              </option>
            ))}
        </select>
        <input className="input max-w-xs" placeholder="Buscar por nombre…" value={busqueda} onChange={(e) => setBusqueda(e.target.value)} />
      </div>
      <p className="text-sm text-slate-600">
        Vista de gestión: no incluye motivo de consulta, contacto ni expediente. Cada consulta queda registrada en la auditoría.
      </p>

      <ErrorMsg error={error} />
      <div className="card overflow-x-auto">
        <table className="w-full text-left text-sm">
          <thead className="border-b border-slate-200 text-slate-500">
            <tr>
              <th className="px-4 py-3">Paciente</th>
              <th className="px-4 py-3">Psicólogo/a</th>
              <th className="px-4 py-3">Alta</th>
              <th className="px-4 py-3">Casos abiertos</th>
              <th className="px-4 py-3">Estado</th>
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
                <td className="px-4 py-3">{p.psicologoNombre}</td>
                <td className="px-4 py-3 text-slate-600">{fmtFecha(p.creadoEn)}</td>
                <td className="px-4 py-3">{p.casosAbiertos}</td>
                <td className="px-4 py-3">
                  <span className={`rounded-full px-2 py-0.5 text-xs ${p.activo ? 'bg-brand-100 text-brand-800' : 'bg-slate-200 text-slate-600'}`}>
                    {p.activo ? 'Activo' : 'Inactivo'}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
}
