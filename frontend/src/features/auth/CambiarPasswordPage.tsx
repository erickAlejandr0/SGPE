import { useState, type FormEvent } from 'react'
import { Campo, ErrorMsg } from '@/shared/components/Modal'
import { useAuth } from './AuthContext'

export const MIN_PASSWORD = 10

/** Pantalla obligatoria al entrar con una contraseña temporal: hasta cambiarla no se puede usar nada más. */
export default function CambiarPasswordPage() {
  const { usuario, cambiarPassword, salir } = useAuth()
  const [actual, setActual] = useState('')
  const [nueva, setNueva] = useState('')
  const [repetir, setRepetir] = useState('')
  const [error, setError] = useState<unknown>(null)
  const [enviando, setEnviando] = useState(false)

  const enviar = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    if (nueva !== repetir) return setError(new Error('Las contraseñas nuevas no coinciden.'))
    if (nueva === actual) return setError(new Error('La nueva contraseña debe ser distinta de la temporal.'))
    setEnviando(true)
    try {
      await cambiarPassword(actual, nueva)
    } catch (err) {
      setError(err)
    } finally {
      setEnviando(false)
    }
  }

  return (
    <div className="flex min-h-screen items-center justify-center p-4">
      <form onSubmit={enviar} className="card w-full max-w-sm space-y-4 p-6">
        <div>
          <h1 className="text-xl font-bold text-brand-700">Cambia tu contraseña</h1>
          <p className="mt-1 text-sm text-slate-600">
            {usuario?.nombre}, entraste con una contraseña temporal. Elige una propia para continuar.
          </p>
        </div>

        <Campo label="Contraseña temporal">
          <input
            className="input"
            type="password"
            autoComplete="current-password"
            value={actual}
            onChange={(e) => setActual(e.target.value)}
            required
          />
        </Campo>
        <Campo label="Nueva contraseña">
          <input
            className="input"
            type="password"
            autoComplete="new-password"
            value={nueva}
            onChange={(e) => setNueva(e.target.value)}
            required
            minLength={MIN_PASSWORD}
          />
          <span className="text-xs text-slate-500">Mínimo {MIN_PASSWORD} caracteres.</span>
        </Campo>
        <Campo label="Repite la nueva contraseña">
          <input
            className="input"
            type="password"
            autoComplete="new-password"
            value={repetir}
            onChange={(e) => setRepetir(e.target.value)}
            required
          />
        </Campo>

        <ErrorMsg error={error} />
        <button className="btn-primary w-full" disabled={enviando}>
          {enviando ? 'Guardando…' : 'Guardar y continuar'}
        </button>
        <button type="button" className="w-full text-center text-sm text-slate-500 hover:underline" onClick={salir}>
          Salir
        </button>
      </form>
    </div>
  )
}
