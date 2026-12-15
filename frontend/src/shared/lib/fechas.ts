export const fmtFecha = (iso: string) =>
  new Date(iso).toLocaleString('es', { dateStyle: 'medium', timeStyle: 'short' })

/** ISO (UTC) -> valor para <input type="datetime-local"> en hora local. */
export const aInputLocal = (iso: string) => {
  const d = new Date(iso)
  d.setMinutes(d.getMinutes() - d.getTimezoneOffset())
  return d.toISOString().slice(0, 16)
}

/** Inicio y fin del día actual del navegador, en ISO UTC. */
export const rangoDeHoy = () => {
  const desde = new Date()
  desde.setHours(0, 0, 0, 0)
  const hasta = new Date(desde)
  hasta.setDate(hasta.getDate() + 1)
  return { desde: desde.toISOString(), hasta: hasta.toISOString() }
}
