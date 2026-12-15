import type { ReactNode } from 'react'

export default function Modal({
  titulo,
  onClose,
  children,
  ancho = 'max-w-lg',
}: {
  titulo: string
  onClose: () => void
  children: ReactNode
  ancho?: string
}) {
  return (
    <div
      className="fixed inset-0 z-10 flex items-start justify-center overflow-y-auto bg-slate-900/40 p-4"
      onMouseDown={(e) => e.target === e.currentTarget && onClose()}
    >
      <div className={`card mt-10 w-full ${ancho} p-6`}>
        <h2 className="mb-4 text-lg font-semibold">{titulo}</h2>
        {children}
      </div>
    </div>
  )
}

export function Campo({ label, children }: { label: string; children: ReactNode }) {
  return (
    <label className="block text-sm">
      <span className="mb-1 block font-medium text-slate-700">{label}</span>
      {children}
    </label>
  )
}

export function ErrorMsg({ error }: { error: unknown }) {
  if (!error) return null
  return (
    <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">
      {error instanceof Error ? error.message : 'Ocurrió un error.'}
    </p>
  )
}
