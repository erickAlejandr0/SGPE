import { useState, type FormEvent } from 'react'
import { Campo, ErrorMsg } from '@/shared/components/Modal'
import { useAuth } from './AuthContext'

export default function LoginPage() {
  const { login } = useAuth()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<unknown>(null)
  const [enviando, setEnviando] = useState(false)

  const enviar = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      await login(email, password)
    } catch (err) {
      setError(err)
    } finally {
      setEnviando(false)
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center p-4">
      <form onSubmit={enviar} className="card w-full max-w-sm space-y-4 p-6">
        <div className="text-center">
          <h1 className="text-2xl font-bold text-brand-700">SGPE</h1>
          <p className="text-sm text-slate-500">Sistema de gestión de pacientes</p>
        </div>

        <Campo label="Correo">
          <input className="input" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required />
        </Campo>
        <Campo label="Contraseña">
          <input
            className="input"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            required
          />
        </Campo>

        <ErrorMsg error={error} />
        <button className="btn-primary w-full" disabled={enviando}>
          {enviando ? 'Un momento…' : 'Iniciar sesión'}
        </button>
        <p className="text-center text-xs text-slate-500">
          ¿No tienes cuenta? La dirección crea las cuentas del personal.
        </p>
      </form>
    </div>
  )
}
