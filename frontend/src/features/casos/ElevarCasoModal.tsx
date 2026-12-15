import { useState, type FormEvent } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import Modal, { Campo, ErrorMsg } from '@/shared/components/Modal'
import { casosApi } from './api'
import { AVISO_NO_CLINICO, AVISO_NO_EMERGENCIAS, MOTIVOS, URGENCIAS } from './etiquetas'
import type { Motivo, Urgencia } from './types'

export const MAX_ASUNTO = 200

export default function ElevarCasoModal({
  pacienteId,
  pacienteNombre,
  onClose,
}: {
  pacienteId: number
  pacienteNombre: string
  onClose: () => void
}) {
  const qc = useQueryClient()
  const navegar = useNavigate()
  const [motivo, setMotivo] = useState<Motivo>('NecesitaDerivacion')
  const [urgencia, setUrgencia] = useState<Urgencia>('Media')
  const [asunto, setAsunto] = useState('')

  const elevar = useMutation({
    mutationFn: () => casosApi.elevar({ pacienteId, motivo, urgencia, asunto }),
    onSuccess: (r) => {
      qc.invalidateQueries({ queryKey: ['casos'] })
      onClose()
      navegar(`/casos/${r.caso.id}`)
    },
  })

  const enviar = (e: FormEvent) => {
    e.preventDefault()
    elevar.mutate()
  }

  return (
    <Modal titulo={`Elevar caso: ${pacienteNombre}`} onClose={onClose}>
      <form onSubmit={enviar} className="space-y-4">
        <p className="rounded-lg bg-sky-50 px-3 py-2 text-sm text-sky-900">{AVISO_NO_CLINICO}</p>

        <Campo label="Motivo">
          <select className="input" value={motivo} onChange={(e) => setMotivo(e.target.value as Motivo)}>
            {MOTIVOS.map((m) => (
              <option key={m.valor} value={m.valor}>
                {m.etiqueta}
              </option>
            ))}
          </select>
        </Campo>
        <Campo label="Urgencia">
          <select className="input" value={urgencia} onChange={(e) => setUrgencia(e.target.value as Urgencia)}>
            {URGENCIAS.map((u) => (
              <option key={u.valor} value={u.valor}>
                {u.etiqueta}
              </option>
            ))}
          </select>
          <span className="text-xs text-slate-500">{URGENCIAS.find((u) => u.valor === urgencia)?.ayuda}</span>
        </Campo>
        <Campo label="Asunto (administrativo)">
          <input
            className="input"
            value={asunto}
            onChange={(e) => setAsunto(e.target.value)}
            maxLength={MAX_ASUNTO}
            minLength={3}
            required
            placeholder="Ej.: Solicito reunión para coordinar una derivación"
          />
          <span className="text-xs text-slate-500">
            {asunto.length}/{MAX_ASUNTO} · Sin datos clínicos.
          </span>
        </Campo>

        {urgencia === 'Inmediata' && (
          <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-800">{AVISO_NO_EMERGENCIAS}</p>
        )}

        <ErrorMsg error={elevar.error} />
        <div className="flex justify-end gap-2">
          <button type="button" className="btn-ghost" onClick={onClose}>
            Cancelar
          </button>
          <button className="btn-primary" disabled={elevar.isPending}>
            Elevar a la dirección
          </button>
        </div>
      </form>
    </Modal>
  )
}
