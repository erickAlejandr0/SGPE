import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { URGENCIAS, colorUrgencia } from '@/features/casos/etiquetas'
import type { Urgencia } from '@/features/casos/types'
import { ErrorMsg } from '@/shared/components/Modal'
import { adminApi } from './adminApi'

function Cifra({ titulo, valor, aviso, to }: { titulo: string; valor: number; aviso?: boolean; to?: string }) {
  const cuerpo = (
    <div className={`card h-full p-4 ${aviso ? 'border-amber-300 bg-amber-50' : ''}`}>
      <p className="text-sm text-slate-500">{titulo}</p>
      <p className={`text-3xl font-bold ${aviso ? 'text-amber-700' : 'text-brand-700'}`}>{valor}</p>
    </div>
  )
  return to ? <Link to={to}>{cuerpo}</Link> : cuerpo
}

export default function ResumenAdminPage() {
  const { data, error, isLoading } = useQuery({ queryKey: ['admin', 'resumen'], queryFn: adminApi.resumen })

  return (
    <div className="space-y-5">
      <h1 className="text-2xl font-bold">Resumen de administración</h1>
      <ErrorMsg error={error} />
      {isLoading && <p className="text-slate-500">Cargando…</p>}
      {data && (
        <>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Cifra titulo="Personal activo" valor={data.personalActivo} to="/admin/personal" />
            <Cifra titulo="Pacientes" valor={data.totalPacientes} to="/admin/pacientes" />
            <Cifra titulo="Casos abiertos" valor={data.casosAbiertos} to="/admin/casos" />
            <Cifra titulo="Acciones en 24 h" valor={data.eventosUltimas24h} to="/admin/auditoria" />
          </div>

          {data.casosSinMovimiento > 0 && (
            <Link to="/admin/casos" className="block rounded-lg bg-amber-50 px-4 py-3 text-sm text-amber-900">
              <strong>{data.casosSinMovimiento}</strong> {data.casosSinMovimiento === 1 ? 'caso abierto lleva' : 'casos abiertos llevan'} más de{' '}
              {data.diasSinMovimiento} días sin movimiento.
            </Link>
          )}

          <section className="card p-5">
            <h2 className="mb-3 text-lg font-semibold">Casos abiertos por urgencia</h2>
            <ul className="flex flex-wrap gap-3">
              {URGENCIAS.map((u) => (
                <li key={u.valor}>
                  <Link
                    to={`/admin/casos?urgencia=${u.valor}`}
                    className={`block rounded-lg px-4 py-2 text-sm ${colorUrgencia[u.valor as Urgencia]}`}
                  >
                    {u.etiqueta}: <strong>{data.casosAbiertosPorUrgencia[u.valor] ?? 0}</strong>
                  </Link>
                </li>
              ))}
            </ul>
          </section>
          <p className="text-xs text-slate-500">
            Esta vista es solo de gestión: no incluye contenido clínico. {data.psicologosActivos} psicólogos activos.
          </p>
        </>
      )}
    </div>
  )
}
