import { api } from '@/shared/api/client'
import type { Caso, CasoDetalle, ElevarCasoInput } from './types'

export const casosApi = {
  elevar: (datos: ElevarCasoInput) => api.post<CasoDetalle>('/casos', datos),
  listar: () => api.get<Caso[]>('/casos'),
  obtener: (id: number) => api.get<CasoDetalle>(`/casos/${id}`),
  nota: (id: number, texto: string) => api.post<CasoDetalle>(`/casos/${id}/notas`, { texto }),
}
