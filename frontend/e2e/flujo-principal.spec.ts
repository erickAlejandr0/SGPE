import { expect, test, type Page } from '@playwright/test'

/** El menú tiene dos áreas (Consulta y Administración) con enlaces del mismo nombre: se acota por área. */
const consulta = (page: Page) => page.getByRole('navigation', { name: 'Consulta' })
const administracion = (page: Page) => page.getByRole('navigation', { name: 'Administración' })

async function entrar(page: Page, correo: string, clave: string) {
  await page.goto('/login')
  await page.getByLabel('Correo').fill(correo)
  await page.getByLabel('Contraseña').fill(clave)
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
}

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
  await consulta(page).getByRole('link', { name: 'Pacientes', exact: true }).click()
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
  await consulta(page).getByRole('link', { name: 'Calendario' }).click()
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
  await consulta(page).getByRole('link', { name: 'Pacientes', exact: true }).click()
  await page.getByRole('row', { name: new RegExp(nombre) }).getByRole('button', { name: 'Eliminar' }).click()
  await expect(page.getByRole('link', { name: completo })).toHaveCount(0)
})

test('expediente: borrador, firma, corrección con motivo, historial con comparación, verificación y anulación', async ({ page }) => {
  // Un paciente con expediente no se puede eliminar (a propósito), así que este nombre queda en la base:
  // la CI usa una base efímera; en local se limpia con `docker compose down -v`.
  const nombre = `Exp${Date.now()}`
  const completo = `${nombre} Perez`
  page.on('dialog', (d) => d.accept())

  await page.goto('/login')
  await page.getByLabel('Correo').fill('demo@sgpe.com')
  await page.getByLabel('Contraseña').fill('Demo1234!')
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()

  await consulta(page).getByRole('link', { name: 'Pacientes', exact: true }).click()
  await page.getByRole('button', { name: 'Nuevo paciente' }).click()
  await page.getByLabel('Nombre', { exact: true }).fill(nombre)
  await page.getByLabel('Apellido').fill('Perez')
  await page.getByRole('button', { name: 'Guardar' }).click()
  await page.getByRole('link', { name: completo }).click()

  // --- Nueva entrada: queda en borrador ---
  await expect(page.getByText('Aún no hay entradas en el expediente.')).toBeVisible()
  await page.getByRole('button', { name: 'Nueva entrada' }).click()
  await page.getByLabel('Título').fill('Primera sesión')
  await page.getByLabel('Contenido').fill('Paciente refiere ansiedad leve')
  await page.getByRole('button', { name: 'Guardar' }).click()
  const tarjeta = page.locator('article', { hasText: 'Primera sesión' })
  await expect(tarjeta.getByText('Borrador')).toBeVisible()

  // --- Firmar: ya no se edita en el sitio, solo se corrige con motivo ---
  await tarjeta.getByRole('button', { name: 'Firmar' }).click()
  await expect(tarjeta.getByText('Firmada')).toBeVisible()
  await expect(tarjeta.getByRole('button', { name: 'Editar' })).toHaveCount(0)

  await tarjeta.getByRole('button', { name: 'Corregir' }).click()
  await page.getByLabel('Contenido').fill('Paciente refiere ansiedad severa')
  await page.getByLabel('Motivo de la corrección').fill('Error de captura')
  await page.getByRole('button', { name: 'Guardar corrección' }).click()
  await expect(tarjeta.getByText('versión 2')).toBeVisible()
  await expect(tarjeta.getByText('Última corrección: Error de captura')).toBeVisible()

  // --- Historial: la versión 1 se conserva y la comparación resalta el cambio ---
  await tarjeta.getByRole('button', { name: 'Historial (2)' }).click()
  const diff = page.getByTestId('diff')
  await expect(diff.locator('[data-tipo="quitado"]')).toHaveText('leve')
  await expect(diff.locator('[data-tipo="agregado"]')).toHaveText('severa')
  await page.getByRole('button', { name: 'Verificar integridad' }).click()
  await expect(page.getByRole('status')).toContainText('Historial íntegro')
  await page.getByRole('button', { name: 'Cerrar' }).click()

  // --- Anular: no se borra, queda marcada ---
  await tarjeta.getByRole('button', { name: 'Anular', exact: true }).click()
  await page.getByLabel('Motivo de la anulación').fill('Prueba e2e')
  await page.getByRole('button', { name: 'Anular entrada' }).click()
  await expect(tarjeta.getByText('Anulada: Prueba e2e')).toBeVisible()
  await expect(tarjeta.getByRole('button', { name: 'Corregir' })).toHaveCount(0)

  // --- El paciente con expediente no se puede eliminar ---
  await consulta(page).getByRole('link', { name: 'Pacientes', exact: true }).click()
  await page.getByRole('row', { name: new RegExp(nombre) }).getByRole('button', { name: 'Eliminar' }).click()
  await expect(page.getByText(/tiene expediente clínico/)).toBeVisible()
})

test('rutas protegidas redirigen al login y el login incorrecto muestra error', async ({ page }) => {
  await page.goto('/pacientes')
  await expect(page).toHaveURL(/\/login$/)

  await page.getByLabel('Correo').fill('demo@sgpe.com')
  await page.getByLabel('Contraseña').fill('incorrecta')
  await page.getByRole('button', { name: 'Iniciar sesión' }).click()
  await expect(page.getByText('Correo o contraseña incorrectos.')).toBeVisible()
})

test('administración: la directora crea una psicóloga, esta eleva un caso, la directora lo cierra y luego le quita el acceso', async ({ browser }) => {
  const sufijo = Date.now()
  const nombrePsicologa = `Dra. Prueba${sufijo}`
  const correo = `prueba${sufijo}@sgpe.test`
  const paciente = `Caso${sufijo}`
  const claveNueva = 'MiClavePropia-2026'

  // --- La directora (demo: psicóloga + administradora) crea la cuenta ---
  const directora = await (await browser.newContext()).newPage()
  directora.on('dialog', (d) => d.accept())
  await entrar(directora, 'demo@sgpe.com', 'Demo1234!')
  await expect(consulta(directora)).toBeVisible()
  await expect(administracion(directora)).toBeVisible()

  await administracion(directora).getByRole('link', { name: 'Personal' }).click()
  await directora.getByRole('button', { name: 'Nueva cuenta' }).click()
  await directora.getByLabel('Nombre completo').fill(nombrePsicologa)
  await directora.getByLabel('Correo').fill(correo)
  await directora.getByRole('button', { name: 'Crear cuenta' }).click()

  // La contraseña temporal se muestra una sola vez.
  const temporal = (await directora.getByTestId('password-temporal').textContent())!.trim()
  expect(temporal).toHaveLength(16)
  await directora.getByRole('button', { name: 'Listo, ya la anoté' }).click()
  await expect(directora.getByTestId('password-temporal')).toHaveCount(0)
  await expect(directora.getByRole('row', { name: new RegExp(correo) })).toContainText('Clave temporal')

  // --- La psicóloga entra con la temporal y está obligada a cambiarla ---
  const psicologa = await (await browser.newContext()).newPage()
  await entrar(psicologa, correo, temporal)
  await expect(psicologa.getByRole('heading', { name: 'Cambia tu contraseña' })).toBeVisible()
  await psicologa.getByLabel('Contraseña temporal').fill(temporal)
  await psicologa.getByLabel(/^Nueva contraseña/).fill(claveNueva)
  await psicologa.getByLabel('Repite la nueva contraseña').fill(claveNueva)
  await psicologa.getByRole('button', { name: 'Guardar y continuar' }).click()
  await expect(psicologa.getByRole('heading', { name: 'Resumen' })).toBeVisible()
  // Una psicóloga no tiene área de administración ni puede entrar por URL.
  await expect(administracion(psicologa)).toHaveCount(0)
  await psicologa.goto('/admin/personal')
  await expect(psicologa.getByRole('heading', { name: 'Resumen' })).toBeVisible()

  // --- Crea un paciente y eleva un caso a la dirección ---
  await consulta(psicologa).getByRole('link', { name: 'Pacientes', exact: true }).click()
  await psicologa.getByRole('button', { name: 'Nuevo paciente' }).click()
  await psicologa.getByLabel('Nombre', { exact: true }).fill(paciente)
  await psicologa.getByLabel('Apellido').fill('Soto')
  await psicologa.getByRole('button', { name: 'Guardar' }).click()
  await psicologa.getByRole('link', { name: `${paciente} Soto` }).click()
  await psicologa.getByRole('button', { name: 'Elevar caso' }).click()
  await expect(psicologa.getByText(/datos clínicos se conversan en persona/)).toBeVisible()
  await psicologa.getByLabel(/^Urgencia/).selectOption('Alta')
  await psicologa.getByLabel(/Asunto/).fill(`Reunión sobre ${paciente}`)
  await psicologa.getByRole('button', { name: 'Elevar a la dirección' }).click()
  await expect(psicologa.getByRole('heading', { name: `Reunión sobre ${paciente}` })).toBeVisible()
  await expect(psicologa.getByText('Caso elevado')).toBeVisible()

  // --- La directora lo ve, programa reunión y lo cierra ---
  await administracion(directora).getByRole('link', { name: 'Casos' }).click()
  await directora.getByRole('link', { name: new RegExp(`Reunión sobre ${paciente}`) }).click()
  await expect(directora.getByText('Visto por la dirección')).toBeVisible()
  await directora.getByRole('button', { name: 'Programar reunión' }).click()
  await directora.getByRole('button', { name: 'Programar', exact: true }).click()
  await expect(directora.getByText('Reunión programada').first()).toBeVisible()
  await directora.getByRole('button', { name: 'Cerrar caso' }).click()
  await directora.getByLabel('Resultado').selectOption('Derivado')
  await directora.getByRole('button', { name: 'Cerrar caso' }).last().click()
  await expect(directora.getByText('Resultado:')).toBeVisible()

  // --- La psicóloga ve la trazabilidad completa ---
  await psicologa.reload()
  await expect(psicologa.getByText('Visto por la dirección')).toBeVisible()
  await expect(psicologa.getByText('Caso cerrado')).toBeVisible()

  // --- La auditoría muestra lo ocurrido, sin contenido clínico ---
  await administracion(directora).getByRole('link', { name: 'Auditoría' }).click()
  await directora.getByLabel('Acción').fill('elevar_caso')
  await expect(directora.getByRole('cell', { name: 'elevar_caso' }).first()).toBeVisible()

  // --- La directora desactiva la cuenta: el acceso se corta de inmediato ---
  await administracion(directora).getByRole('link', { name: 'Personal' }).click()
  await directora.getByRole('row', { name: new RegExp(correo) }).getByRole('button', { name: 'Desactivar' }).click()
  await expect(directora.getByRole('row', { name: new RegExp(correo) })).toContainText('Desactivada')
  await psicologa.reload()
  await expect(psicologa).toHaveURL(/\/login$/)
  await entrar(psicologa, correo, claveNueva)
  await expect(psicologa.getByText(/desactivada/)).toBeVisible()
})
