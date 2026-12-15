import { describe, expect, it } from 'vitest'
import { diffPalabras } from './diff'

const reconstruir = (t: ReturnType<typeof diffPalabras>, lado: 'antes' | 'despues') =>
  t.filter((x) => x.tipo === 'igual' || x.tipo === (lado === 'antes' ? 'quitado' : 'agregado')).map((x) => x.texto).join('')

describe('diffPalabras', () => {
  it('textos iguales dan un solo trozo sin cambios', () => {
    expect(diffPalabras('hola mundo', 'hola mundo')).toEqual([{ tipo: 'igual', texto: 'hola mundo' }])
  })

  it('marca la palabra cambiada como quitada y agregada', () => {
    const r = diffPalabras('Paciente refiere ansiedad leve', 'Paciente refiere ansiedad severa')

    expect(r.find((t) => t.tipo === 'quitado')?.texto).toBe('leve')
    expect(r.find((t) => t.tipo === 'agregado')?.texto).toBe('severa')
    expect(r[0]).toEqual({ tipo: 'igual', texto: 'Paciente refiere ansiedad ' })
  })

  it('siempre se puede reconstruir el texto original y el nuevo a partir del resultado', () => {
    const antes = 'Primera sesión.\nSe explora el motivo de consulta y los antecedentes familiares.'
    const despues = 'Primera sesión.\nSe explora el motivo de consulta, antecedentes y red de apoyo.'
    const r = diffPalabras(antes, despues)

    expect(reconstruir(r, 'antes')).toBe(antes)
    expect(reconstruir(r, 'despues')).toBe(despues)
  })

  it('maneja textos vacíos', () => {
    expect(diffPalabras('', 'nuevo')).toEqual([{ tipo: 'agregado', texto: 'nuevo' }])
    expect(diffPalabras('viejo', '')).toEqual([{ tipo: 'quitado', texto: 'viejo' }])
    expect(diffPalabras('', '')).toEqual([])
  })
})
