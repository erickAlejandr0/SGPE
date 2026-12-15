export interface Trozo {
  tipo: 'igual' | 'agregado' | 'quitado'
  texto: string
}

/** Divide en palabras conservando los espacios, para poder reconstruir el texto exacto. */
const tokens = (s: string) => s.split(/(\s+)/).filter((t) => t !== '')

/** Comparación palabra por palabra (LCS) entre dos versiones de un texto. */
export function diffPalabras(antes: string, despues: string): Trozo[] {
  const a = tokens(antes)
  const b = tokens(despues)

  // Se recorta lo común al inicio y al final para que la tabla sea pequeña en ediciones puntuales.
  let ini = 0
  while (ini < a.length && ini < b.length && a[ini] === b[ini]) ini++
  let finA = a.length
  let finB = b.length
  while (finA > ini && finB > ini && a[finA - 1] === b[finB - 1]) {
    finA--
    finB--
  }
  const ma = a.slice(ini, finA)
  const mb = b.slice(ini, finB)

  const n = ma.length
  const m = mb.length
  const lcs = Array.from({ length: n + 1 }, () => new Uint32Array(m + 1))
  for (let i = n - 1; i >= 0; i--)
    for (let j = m - 1; j >= 0; j--)
      lcs[i][j] = ma[i] === mb[j] ? lcs[i + 1][j + 1] + 1 : Math.max(lcs[i + 1][j], lcs[i][j + 1])

  const trozos: Trozo[] = []
  const push = (tipo: Trozo['tipo'], texto: string) => {
    const ult = trozos[trozos.length - 1]
    if (ult && ult.tipo === tipo) ult.texto += texto
    else trozos.push({ tipo, texto })
  }

  if (ini) push('igual', a.slice(0, ini).join(''))
  let i = 0
  let j = 0
  while (i < n || j < m) {
    if (i < n && j < m && ma[i] === mb[j]) {
      push('igual', ma[i])
      i++
      j++
    } else if (j < m && (i === n || lcs[i][j + 1] >= lcs[i + 1][j])) {
      push('agregado', mb[j++])
    } else {
      push('quitado', ma[i++])
    }
  }
  if (finA < a.length) push('igual', a.slice(finA).join(''))
  return trozos
}
