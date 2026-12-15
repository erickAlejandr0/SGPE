import { useState, type FormEvent } from 'react'
import { ErrorMsg } from '@/shared/components/Modal'

/** Agrega una nota a la línea de tiempo (nunca datos clínicos). */
export default function NotaForm({
  onEnviar,
  error,
  pendiente,
}: {
  onEnviar: (texto: string) => Promise<unknown>
  error: unknown
  pendiente: boolean
}) {
  const [texto, setTexto] = useState('')
  const enviar = async (e: FormEvent) => {
    e.preventDefault()
    await onEnviar(texto)
    setTexto('')
  }
  return (
    <form onSubmit={enviar} className="space-y-2">
      <label className="block text-sm font-medium text-slate-700" htmlFor="nota-caso">
        Agregar una nota
      </label>
      <textarea
        id="nota-caso"
        className="input min-h-20"
        value={texto}
        onChange={(e) => setTexto(e.target.value)}
        maxLength={1000}
        required
        placeholder="Seguimiento administrativo. Sin datos clínicos."
      />
      <ErrorMsg error={error} />
      <div className="flex justify-end">
        <button className="btn-primary" disabled={pendiente || texto.trim() === ''}>
          Agregar nota
        </button>
      </div>
    </form>
  )
}
