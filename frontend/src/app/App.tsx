import { Navigate, Outlet, Route, Routes } from 'react-router-dom'
import { useAuth } from '@/features/auth/AuthContext'
import CambiarPasswordPage from '@/features/auth/CambiarPasswordPage'
import LoginPage from '@/features/auth/LoginPage'
import AuditoriaPage from '@/features/admin/AuditoriaPage'
import CasoAdminPage from '@/features/admin/CasoAdminPage'
import CasosAdminPage from '@/features/admin/CasosAdminPage'
import PacientesAdminPage from '@/features/admin/PacientesAdminPage'
import PersonalPage from '@/features/admin/PersonalPage'
import ResumenAdminPage from '@/features/admin/ResumenAdminPage'
import CasoDetallePage from '@/features/casos/CasoDetallePage'
import MisCasosPage from '@/features/casos/MisCasosPage'
import CalendarioPage from '@/features/citas/CalendarioPage'
import CitasPage from '@/features/citas/CitasPage'
import DashboardPage from '@/features/dashboard/DashboardPage'
import PacienteFichaPage from '@/features/pacientes/PacienteFichaPage'
import PacientesPage from '@/features/pacientes/PacientesPage'
import Layout from '@/shared/components/Layout'

function Protegida() {
  const { usuario, cargando } = useAuth()
  if (cargando) return <p className="p-8 text-center text-slate-500">Cargando…</p>
  if (!usuario) return <Navigate to="/login" replace />
  // Con contraseña temporal no se puede usar nada más hasta cambiarla (el servidor también lo exige).
  if (usuario.debeCambiarPassword) return <CambiarPasswordPage />
  return <Outlet />
}

/** Área clínica: solo cuentas con rol de psicólogo. */
function SoloPsicologo() {
  const { esPsicologo } = useAuth()
  return esPsicologo ? <Outlet /> : <Navigate to="/admin" replace />
}

/** Área de administración: solo cuentas con rol de administración. */
function SoloAdmin() {
  const { esAdmin } = useAuth()
  return esAdmin ? <Outlet /> : <Navigate to="/" replace />
}

export default function App() {
  const { usuario } = useAuth()
  return (
    <Routes>
      <Route path="/login" element={usuario ? <Navigate to="/" replace /> : <LoginPage />} />
      <Route element={<Protegida />}>
        <Route element={<Layout />}>
          <Route element={<SoloPsicologo />}>
            <Route index element={<DashboardPage />} />
            <Route path="pacientes" element={<PacientesPage />} />
            <Route path="pacientes/:id" element={<PacienteFichaPage />} />
            <Route path="calendario" element={<CalendarioPage />} />
            <Route path="citas" element={<CitasPage />} />
            <Route path="casos" element={<MisCasosPage />} />
            <Route path="casos/:id" element={<CasoDetallePage />} />
          </Route>
          <Route path="admin" element={<SoloAdmin />}>
            <Route index element={<ResumenAdminPage />} />
            <Route path="casos" element={<CasosAdminPage />} />
            <Route path="casos/:id" element={<CasoAdminPage />} />
            <Route path="personal" element={<PersonalPage />} />
            <Route path="pacientes" element={<PacientesAdminPage />} />
            <Route path="auditoria" element={<AuditoriaPage />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
