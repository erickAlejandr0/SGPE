/** Utilidades puras del calendario semanal (semana de lunes a domingo, hora local). */

export const sumarDias = (f: Date, n: number) => {
  const d = new Date(f)
  d.setDate(d.getDate() + n)
  return d
}

/** Lunes 00:00 de la semana que contiene la fecha dada. */
export const inicioDeSemana = (f: Date) => {
  const d = new Date(f)
  d.setHours(0, 0, 0, 0)
  return sumarDias(d, -((d.getDay() + 6) % 7))
}

export const diasDeSemana = (lunes: Date) => Array.from({ length: 7 }, (_, i) => sumarDias(lunes, i))

export const mismoDia = (a: Date, b: Date) => a.toDateString() === b.toDateString()

export interface Bloque {
  top: number
  height: number
}

/** Posición vertical (px) de una cita dentro de la rejilla; null si cae fuera del horario visible. */
export function bloqueDeCita(
  inicioIso: string,
  duracionMin: number,
  horaIni: number,
  horaFin: number,
  pxPorMin: number,
): Bloque | null {
  const i = new Date(inicioIso)
  const min = i.getHours() * 60 + i.getMinutes()
  const ini = Math.max(min, horaIni * 60)
  const fin = Math.min(min + duracionMin, horaFin * 60)
  if (fin <= ini) return null
  return { top: (ini - horaIni * 60) * pxPorMin, height: Math.max((fin - ini) * pxPorMin, 18) }
}

/** Fecha/hora (redondeada hacia abajo a `pasoMin`) que corresponde a un clic a `offsetPx` del inicio de la rejilla. */
export function fechaDesdeOffset(dia: Date, offsetPx: number, horaIni: number, pxPorMin: number, pasoMin = 30) {
  const minutos = Math.floor(offsetPx / pxPorMin / pasoMin) * pasoMin + horaIni * 60
  const d = new Date(dia)
  d.setHours(0, 0, 0, 0)
  d.setMinutes(minutos)
  return d
}

export const edadDesde = (fechaNacimiento: string, hoy = new Date()) => {
  const n = new Date(`${fechaNacimiento}T00:00:00`)
  let edad = hoy.getFullYear() - n.getFullYear()
  if (hoy.getMonth() < n.getMonth() || (hoy.getMonth() === n.getMonth() && hoy.getDate() < n.getDate())) edad--
  return edad
}
