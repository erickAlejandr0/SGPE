import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '@/features/auth/AuthContext'

const link = ({ isActive }: { isActive: boolean }) =>
  `rounded-lg px-3 py-2 text-sm font-medium transition ${
    isActive ? 'bg-brand-100 text-brand-800' : 'text-slate-600 hover:bg-slate-100'
  }`

export default function Layout() {
  const { usuario, salir, esPsicologo, esAdmin } = useAuth()
  return (
    <div className="min-h-screen">
      <header className="border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-3 px-4 py-3">
          <span className="mr-4 text-lg font-bold text-brand-700">SGPE</span>
          {esPsicologo && (
            <nav aria-label="Consulta" className="flex gap-1">
              <NavLink to="/" end className={link}>
                Resumen
              </NavLink>
              <NavLink to="/pacientes" className={link}>
                Pacientes
              </NavLink>
              <NavLink to="/calendario" className={link}>
                Calendario
              </NavLink>
              <NavLink to="/citas" className={link}>
                Citas
              </NavLink>
              <NavLink to="/casos" className={link}>
                Mis casos
              </NavLink>
            </nav>
          )}
          {esAdmin && (
            <nav
              aria-label="Administración"
              className={`flex items-center gap-1 ${esPsicologo ? 'border-l border-slate-200 pl-3' : ''}`}
            >
              <span className="mr-1 text-xs font-semibold tracking-wide text-slate-400 uppercase">Administración</span>
              <NavLink to="/admin" end className={link}>
                Resumen
              </NavLink>
              <NavLink to="/admin/casos" className={link}>
                Casos
              </NavLink>
              <NavLink to="/admin/personal" className={link}>
                Personal
              </NavLink>
              <NavLink to="/admin/pacientes" className={link}>
                Pacientes
              </NavLink>
              <NavLink to="/admin/auditoria" className={link}>
                Auditoría
              </NavLink>
            </nav>
          )}
          <div className="ml-auto flex items-center gap-3 text-sm">
            <span className="hidden text-slate-500 sm:inline">{usuario?.nombre}</span>
            <button className="btn-ghost" onClick={salir}>
              Salir
            </button>
          </div>
        </div>
      </header>
      <main className="mx-auto max-w-6xl px-4 py-6">
        <Outlet />
      </main>
    </div>
  )
}
