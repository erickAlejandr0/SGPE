import { api } from '@/shared/api/client'
import { rangoDeHoy } from '@/shared/lib/fechas'
import type { Resumen } from './types'

export const resumenApi = {
  // "Hoy" se calcula con la zona horaria del navegador.
  obtener: () => {
    const { desde, hasta } = rangoDeHoy()
    return api.get<Resumen>(`/resumen?desde=${desde}&hasta=${hasta}`)
  },
}
