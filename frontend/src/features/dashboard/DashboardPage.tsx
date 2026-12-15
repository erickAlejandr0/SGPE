import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import { ErrorMsg } from '@/shared/components/Modal'
import { fmtFecha } from '@/shared/lib/fechas'
import { resumenApi } from './api'

function Tarjeta({ titulo, valor }: { titulo: string; valor: number }) {
  return (
    <div className="card p-5">
      <p className="text-sm text-slate-500">{titulo}</p>
      <p className="mt-1 text-3xl font-bold text-brand-700">{valor}</p>
    </div>
  )
}

export default function DashboardPage() {
  const { data, error, isLoading } = useQuery({
    queryKey: ['resumen'],
    queryFn: resumenApi.obtener,
  })

  if (isLoading) return <p className="text-slate-500">Cargando…</p>
  if (error) return <ErrorMsg error={error} />
  if (!data) return null

  return (
    <div className="space-y-6">
      <h1 className="text-2xl font-bold">Resumen</h1>
      <div className="grid gap-4 sm:grid-cols-3">
        <Tarjeta titulo="Pacientes activos" valor={data.pacientesActivos} />
        <Tarjeta titulo="Citas de hoy" valor={data.citasHoy} />
        <Tarjeta titulo="Citas pendientes" valor={data.citasPendientes} />
      </div>

      <section className="card p-5">
        <div className="mb-3 flex items-center justify-between">
          <h2 className="font-semibold">Próximas citas</h2>
          <Link to="/citas" className="text-sm text-brand-700 hover:underline">
            Ver todas
          </Link>
        </div>
        {data.proximas.length === 0 ? (
          <p className="text-sm text-slate-500">No hay citas programadas.</p>
        ) : (
          <ul className="divide-y divide-slate-100">
            {data.proximas.map((c) => (
              <li key={c.id} className="flex justify-between py-2 text-sm">
                <span className="font-medium">{c.pacienteNombre}</span>
                <span className="text-slate-500">{fmtFecha(c.inicio)}</span>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}
