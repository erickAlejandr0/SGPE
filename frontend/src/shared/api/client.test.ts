import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { api, ApiError, onUnauthorized, tokenStore } from './client'

const respuesta = (status: number, cuerpo?: unknown) =>
  new Response(cuerpo === undefined ? null : JSON.stringify(cuerpo), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })

describe('cliente HTTP', () => {
  const fetchMock = vi.fn()

  beforeEach(() => {
    vi.stubGlobal('fetch', fetchMock)
    tokenStore.clear()
    onUnauthorized.handler = () => {}
  })
  afterEach(() => {
    fetchMock.mockReset()
    vi.unstubAllGlobals()
  })

  it('envía el token Bearer y el cuerpo JSON', async () => {
    tokenStore.set('abc')
    fetchMock.mockResolvedValue(respuesta(200, { ok: true }))

    await api.post('/pacientes', { nombre: 'Ana' })

    const [url, init] = fetchMock.mock.calls[0]
    expect(url).toBe('/api/pacientes')
    expect(init.headers.Authorization).toBe('Bearer abc')
    expect(init.headers['Content-Type']).toBe('application/json')
    expect(init.body).toBe('{"nombre":"Ana"}')
  })

  it('devuelve undefined en 204', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }))
    await expect(api.del('/pacientes/1')).resolves.toBeUndefined()
  })

  it('usa el title del ProblemDetails como mensaje de error', async () => {
    fetchMock.mockResolvedValue(respuesta(409, { title: 'Ese horario se cruza con otra cita.' }))

    const error = (await api.post('/citas', {}).catch((e: unknown) => e)) as ApiError

    expect(error).toBeInstanceOf(ApiError)
    expect(error.status).toBe(409)
    expect(error.message).toBe('Ese horario se cruza con otra cita.')
  })

  it('prefiere el primer error de validación cuando existe', async () => {
    fetchMock.mockResolvedValue(respuesta(400, { title: 'One or more validation errors', errors: { Nombre: ['El nombre es obligatorio'] } }))
    await expect(api.post('/pacientes', {})).rejects.toThrow('El nombre es obligatorio')
  })

  it('traduce el 429 a un mensaje amigable', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 429 }))
    await expect(api.post('/auth/login', {})).rejects.toThrow('Demasiados intentos')
  })

  it('un 401 con token guardado dispara el cierre de sesión; sin token no', async () => {
    const handler = vi.fn()
    onUnauthorized.handler = handler
    fetchMock.mockResolvedValue(respuesta(401, { title: 'x' }))

    await api.get('/pacientes').catch(() => {})
    expect(handler).not.toHaveBeenCalled()

    tokenStore.set('vencido')
    await api.get('/pacientes').catch(() => {})
    expect(handler).toHaveBeenCalledTimes(1)
  })
})
