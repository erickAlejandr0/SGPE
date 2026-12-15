import { Navigate, Outlet, Route, Routes } from 'react-router-dom'
import { useAuth } from '@/features/auth/AuthContext'
import LoginPage from '@/features/auth/LoginPage'
import CitasPage from '@/features/citas/CitasPage'
import DashboardPage from '@/features/dashboard/DashboardPage'
import PacientesPage from '@/features/pacientes/PacientesPage'
import Layout from '@/shared/components/Layout'

function Protegida() {
  const { usuario, cargando } = useAuth()
  if (cargando) return <p className="p-8 text-center text-slate-500">Cargando…</p>
  return usuario ? <Outlet /> : <Navigate to="/login" replace />
}

export default function App() {
  const { usuario } = useAuth()
  return (
    <Routes>
      <Route path="/login" element={usuario ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route element={<Protegida />}>
        <Route element={<Layout />}>
          <Route index element={<DashboardPage />} />
          <Route path="pacientes" element={<PacientesPage />} />
          <Route path="citas" element={<CitasPage />} />
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
