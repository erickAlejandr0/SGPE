import { expect, test } from '@playwright/test'

test('login, paciente, historial, choque de horario, calendario y limpieza', async ({ page }) => {
  const nombre = `E2E${Date.now()}`
  const completo = `${nombre} Lopez`
  page.on('dialog', (d) => d.accept()) // confirm() de eliminar

  // --- Login con el usuario demo ---
  await page.goto('/')
  await expect(page).toHaveURL(/\/login$/)
  await page.getByLabel('Correo').fill('demo@sgpe.com')
  await page.getByLabel('Contraseña').fill('Demo1234!')
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page.getByRole('heading', { name: 'Resumen' })).toBeVisible()

  // --- Crear paciente ---
  await page.getByRole('link', { name: 'Pacientes' }).click()
  await page.getByRole('button', { name: 'Nuevo paciente' }).click()
  await page.getByLabel('Nombre', { exact: true }).fill(nombre)
  await page.getByLabel('Apellido').fill('Lopez')
  await page.getByLabel('Motivo de consulta').fill('Prueba automatizada')
  await page.getByRole('button', { name: 'Guardar' }).click()
  await expect(page.getByRole('link', { name: completo })).toBeVisible()

  // --- Ficha: historial vacío, nueva cita y choque de horario ---
  await page.getByRole('link', { name: completo }).click()
  await expect(page.getByRole('heading', { name: completo })).toBeVisible()
  await expect(page.getByText('Aún no hay citas para este paciente.')).toBeVisible()

  const agendar = async (inicio: string, notas?: string) => {
    await page.getByRole('button', { name: 'Nueva cita' }).click()
    await page.getByLabel('Inicio').fill(inicio)
    if (notas) await page.getByLabel('Notas de sesión').fill(notas)
    await page.getByRole('button', { name: 'Guardar' }).click()
  }

  await agendar('2031-03-15T10:00', 'Primera sesión e2e')
  await expect(page.getByText('Primera sesión e2e')).toBeVisible()
  await expect(page.getByText('Programada')).toBeVisible()

  await agendar('2031-03-15T10:30') // se traslapa con la anterior (50 min)
  await expect(page.getByText(/se cruza con otra cita/)).toBeVisible()
  await page.getByRole('button', { name: 'Cancelar' }).click()

  // --- Calendario: agendar con clic en un espacio libre y borrar desde el bloque ---
  await page.getByRole('link', { name: 'Calendario' }).click()
  await expect(page.getByRole('heading', { name: 'Calendario' })).toBeVisible()
  await page.getByTestId('dia').nth(6).click({ position: { x: 20, y: 5 } }) // domingo, 07:00
  await expect(page.getByRole('heading', { name: 'Nueva cita' })).toBeVisible()
  await page.getByLabel('Paciente').selectOption({ label: completo })
  await page.getByRole('button', { name: 'Guardar' }).click()

  const bloque = page.getByTestId('dia').nth(6).getByRole('button', { name: new RegExp(nombre) })
  await expect(bloque).toBeVisible()
  await bloque.click()
  await page.getByRole('button', { name: 'Eliminar' }).click()
  await expect(bloque).toHaveCount(0)

  // --- Limpieza: eliminar el paciente (borra sus citas en cascada) ---
  await page.getByRole('link', { name: 'Pacientes' }).click()
  await page.getByRole('row', { name: new RegExp(nombre) }).getByRole('button', { name: 'Eliminar' }).click()
  await expect(page.getByRole('link', { name: completo })).toHaveCount(0)
})

test('rutas protegidas redirigen al login y el login incorrecto muestra error', async ({ page }) => {
  await page.goto('/pacientes')
  await expect(page).toHaveURL(/\/login$/)

  await page.getByLabel('Correo').fill('demo@sgpe.com')
  await page.getByLabel('Contraseña').fill('incorrecta')
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page.getByText('Correo o contraseña incorrectos.')).toBeVisible()
})
