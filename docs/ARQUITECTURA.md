# Arquitectura

## Vista general

```mermaid
flowchart LR
    U[Navegador] -->|HTML/JS estático| API
    U -->|/api · JWT| API
    subgraph Render["Render (un solo servicio Docker)"]
        API[Sgpe.Api<br/>ASP.NET Core + wwwroot]
    end
    API --> DB[(PostgreSQL · Neon)]
```

En producción hay **un solo despliegue**: la API sirve la SPA compilada y expone `/api`. En desarrollo,
Vite (`:5173`) reenvía `/api` a la API (`:5224`) con un proxy, por eso no se necesita CORS.

## Backend: arquitectura en capas (Clean Architecture)

```mermaid
flowchart TD
    Api[Sgpe.Api<br/>controllers · middleware · Program] --> App
    Api --> Infra
    Infra[Sgpe.Infrastructure<br/>EF Core · migraciones · JWT · BCrypt] --> App
    App[Sgpe.Application<br/>servicios · DTOs · interfaces] --> Dom
    Dom[Sgpe.Domain<br/>entidades]
```

La dependencia siempre apunta hacia adentro: el dominio no conoce a nadie.

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `Sgpe.Domain` | Entidades (`Psicologo`, `Paciente`, `Cita`) | nada |
| `Sgpe.Application` | Casos de uso (`AuthService`, `PacienteService`, `CitaService`, `ResumenService`), DTOs con validación, excepciones de negocio, puertos (`IAppDbContext`, `IPasswordHasher`, `ITokenService`) | Domain |
| `Sgpe.Infrastructure` | Implementa los puertos: `AppDbContext` (EF Core + Npgsql), configuraciones por entidad, migraciones, BCrypt, emisión de JWT | Application |
| `Sgpe.Api` | Composition root: controladores delgados, autenticación JWT, rate limiting, manejo global de errores, hosting del frontend | Application, Infrastructure |
| `Sgpe.Application.Tests` | Pruebas xUnit de servicios sobre SQLite en memoria | — |
| `Sgpe.Api.Tests` | Pruebas de integración: la API real contra PostgreSQL efímero (Testcontainers) | Api |

### Decisiones
- **Controladores delgados**: solo traducen HTTP ↔ servicio. Las reglas viven en `Application`.
- **Errores**: los servicios lanzan `NotFoundException`, `ConflictException`, `BusinessRuleException` o `UnauthorizedAppException`; `GlobalExceptionHandler` los convierte en `ProblemDetails` (404/409/400/401).
- **Multi-tenant por psicólogo**: cada método de servicio recibe el `psicologoId` del JWT y filtra por él, de modo que un psicólogo nunca ve datos de otro.
- **Choques de horario**: `CitaService` rechaza (409) una cita no cancelada que se traslape con otra del mismo psicólogo; las canceladas no bloquean y las consecutivas sin traslape se permiten.
- **Expediente clínico con versiones inmutables** (`ExpedienteService`): una entrada nace en *Borrador* (se edita en el sitio), al *Firmarla* se congela y cada corrección agrega una versión nueva con motivo obligatorio. Las versiones solo se agregan: restaurar crea una versión nueva y no existe el borrado (se *anula* con motivo). Un paciente con expediente no se puede eliminar, solo desactivar.
- **Integridad y privacidad del expediente**: el contenido se cifra en reposo (AES-256-GCM, `Expedientes:Key`) y cada versión lleva un HMAC-SHA256 encadenado con el de la anterior, de modo que `GET /api/entradas/{id}/verificar` detecta contenido alterado, motivos reescritos o versiones borradas directamente en la base de datos. Las lecturas se registran en `AccesosExpediente`. La concurrencia es optimista: `Revision` es token de concurrencia y el cliente la devuelve como `revisionBase`.
- **Fechas**: las citas se guardan y viajan en UTC; el navegador las muestra en su zona horaria.
- **Paquetes**: versiones centralizadas en `backend/Directory.Packages.props`.
- **Migraciones**: viven en `Infrastructure/Persistence/Migrations` y se aplican al arrancar.

## Frontend: organización por *features*

```
frontend/src/
├── app/            enrutado y rutas protegidas
├── features/
│   ├── auth/       AuthContext, LoginPage, api, types
│   ├── expediente/ ExpedientePanel, EntradaFormModal, VersionesModal, diff.ts, api, types
│   ├── pacientes/  PacientesPage, PacienteFichaPage, PacienteFormModal, api, types
│   ├── citas/      CitasPage, CalendarioPage, CitaFormModal, api, types
│   └── dashboard/  DashboardPage, api, types
└── shared/
    ├── api/        cliente HTTP (token, errores, 401)
    ├── components/ Layout, Modal
    └── lib/        fechas y utilidades puras del calendario (semana.ts)
```

Cada feature agrupa su pantalla, sus llamadas a la API y sus tipos. Las features pueden usar `shared/`,
y solo `citas`/`dashboard` dependen de otra feature (pacientes y citas) de forma explícita.
El alias `@/` apunta a `src/`.

## Estrategia de pruebas

| Nivel | Herramienta | Qué cubre |
|---|---|---|
| Unitarias (backend) | xUnit + SQLite en memoria | Reglas de negocio de los servicios: aislamiento entre psicólogos, choques de horario, cascada, resumen, expediente (firma, versiones, restauración, cadena de hashes, cifrado) |
| Integración (backend) | xUnit + `WebApplicationFactory` + Testcontainers | HTTP real: autenticación, códigos de estado, serialización, migraciones sobre PostgreSQL |
| Unitarias (frontend) | Vitest + Testing Library | Cliente HTTP, utilidades del calendario, formularios y páginas con la API simulada |
| End-to-end | Playwright | Flujo completo en el navegador contra la app dockerizada |
