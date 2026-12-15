import { screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { renderConProveedores } from '@/test/utils'
import Layout from './Layout'

const auth = vi.hoisted(() => ({ valor: {} as Record<string, unknown> }))
vi.mock('@/features/auth/AuthContext', () => ({ useAuth: () => auth.valor }))

const base = { usuario: { nombre: 'Cuenta' }, salir: vi.fn() }

describe('Layout: menú según los roles', () => {
  it('un psicólogo ve solo su área clínica', () => {
    auth.valor = { ...base, esPsicologo: true, esAdmin: false }
    renderConProveedores(<Layout />)

    expect(screen.getByRole('navigation', { name: 'Consulta' })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Mis casos' })).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Administración' })).not.toBeInTheDocument()
  })

  it('la directora (psicóloga y administradora) ve ambas áreas', () => {
    auth.valor = { ...base, esPsicologo: true, esAdmin: true }
    renderConProveedores(<Layout />)

    expect(screen.getByRole('navigation', { name: 'Consulta' })).toBeInTheDocument()
    const admin = screen.getByRole('navigation', { name: 'Administración' })
    for (const nombre of ['Resumen', 'Casos', 'Personal', 'Pacientes', 'Auditoría'])
      expect(admin).toHaveTextContent(nombre)
  })

  it('una cuenta solo administradora no ve el área clínica', () => {
    auth.valor = { ...base, esPsicologo: false, esAdmin: true }
    renderConProveedores(<Layout />)

    expect(screen.queryByRole('navigation', { name: 'Consulta' })).not.toBeInTheDocument()
    expect(screen.getByRole('navigation', { name: 'Administración' })).toBeInTheDocument()
  })
})
