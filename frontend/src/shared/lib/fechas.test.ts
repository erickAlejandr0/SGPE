import { describe, expect, it } from 'vitest'
import { aInputLocal, rangoDeHoy } from './fechas'

describe('fechas', () => {
  it('aInputLocal convierte un ISO UTC a la hora local para datetime-local', () => {
    const local = new Date(2026, 4, 13, 14, 5)
    expect(aInputLocal(local.toISOString())).toBe('2026-05-13T14:05')
  })

  it('rangoDeHoy abarca el día local completo', () => {
    const { desde, hasta } = rangoDeHoy()
    const d = new Date(desde)
    expect([d.getHours(), d.getMinutes()]).toEqual([0, 0])
    expect(new Date(hasta).getTime()).toBeGreaterThan(Date.now() - 1)
    expect(new Date(hasta).getDate()).not.toBe(d.getDate())
  })
})
