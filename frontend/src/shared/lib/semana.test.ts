import { describe, expect, it } from 'vitest'
import { bloqueDeCita, diasDeSemana, edadDesde, fechaDesdeOffset, inicioDeSemana, mismoDia, sumarDias } from './semana'

describe('semana', () => {
  it('inicioDeSemana devuelve el lunes 00:00 (miércoles y domingo incluidos)', () => {
    const miercoles = new Date(2026, 4, 13, 15, 30) // mié 13 may 2026
    const domingo = new Date(2026, 4, 17, 23, 59)
    const lunes = inicioDeSemana(miercoles)

    expect(lunes.getDay()).toBe(1)
    expect(lunes.getDate()).toBe(11)
    expect([lunes.getHours(), lunes.getMinutes()]).toEqual([0, 0])
    expect(inicioDeSemana(domingo).getDate()).toBe(11)
    expect(inicioDeSemana(lunes).getTime()).toBe(lunes.getTime())
  })

  it('diasDeSemana devuelve 7 días consecutivos desde el lunes', () => {
    const dias = diasDeSemana(new Date(2026, 4, 11))
    expect(dias).toHaveLength(7)
    expect(dias[6].getDate()).toBe(17)
    expect(mismoDia(dias[2], new Date(2026, 4, 13, 9))).toBe(true)
  })

  it('sumarDias cruza el cambio de mes sin mutar la fecha original', () => {
    const f = new Date(2026, 0, 30)
    expect(sumarDias(f, 3).getMonth()).toBe(1)
    expect(f.getDate()).toBe(30)
  })

  it('bloqueDeCita posiciona la cita según la hora y recorta lo que sale del horario', () => {
    const px = 1
    const cita = (h: number, m = 0) => new Date(2026, 4, 11, h, m).toISOString()

    expect(bloqueDeCita(cita(9), 60, 7, 21, px)).toEqual({ top: 120, height: 60 })
    expect(bloqueDeCita(cita(6), 90, 7, 21, px)).toEqual({ top: 0, height: 30 }) // empieza antes de las 7
    expect(bloqueDeCita(cita(20, 30), 120, 7, 21, px)).toEqual({ top: 810, height: 30 }) // termina después de las 21
    expect(bloqueDeCita(cita(22), 50, 7, 21, px)).toBeNull()
    expect(bloqueDeCita(cita(8), 5, 7, 21, px)?.height).toBe(18) // altura mínima legible
  })

  it('fechaDesdeOffset redondea hacia abajo a bloques de 30 min', () => {
    const dia = new Date(2026, 4, 13)
    const d = fechaDesdeOffset(dia, 100, 7, 1) // 100 min después de las 07:00 => 08:30
    expect([d.getDate(), d.getHours(), d.getMinutes()]).toEqual([13, 8, 30])
  })

  it('edadDesde respeta si ya cumplió años este año', () => {
    const hoy = new Date(2026, 4, 13)
    expect(edadDesde('1994-05-13', hoy)).toBe(32)
    expect(edadDesde('1994-05-14', hoy)).toBe(31)
  })
})
