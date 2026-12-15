# SGPE · Sistema de Gestión de Pacientes

Aplicación full-stack para psicólogos: pacientes, citas, calendario semanal y historial de sesiones.

**Funcionalidades:** login con JWT (las cuentas las crea la dirección) · resumen del día · CRUD de pacientes con ficha e historial de sesiones ·
agenda de citas con **detección de choques de horario** · **calendario semanal** (clic para agendar, clic para editar) · notas de sesión.

| Capa | Tecnología |
|---|---|
| Frontend | React + TypeScript + Vite, React Router, TanStack Query, Tailwind |
| Backend | ASP.NET Core (.NET 10), arquitectura en capas, JWT, BCrypt |
| Base de datos | PostgreSQL con **Entity Framework Core** (migraciones Code First) |
| Despliegue | Docker en Render (gratis) + PostgreSQL en Neon (gratis) |

## Estructura del monorepo

```
├── backend/
│   ├── src/
│   │   ├── Sgpe.Domain/          entidades
│   │   ├── Sgpe.Application/     casos de uso, DTOs, interfaces
│   │   ├── Sgpe.Infrastructure/  EF Core, migraciones, JWT, BCrypt
│   │   └── Sgpe.Api/             controllers, middleware, Program.cs
│   ├── tests/Sgpe.Application.Tests/   unitarias (SQLite en memoria)
│   ├── tests/Sgpe.Api.Tests/           integración (API real + PostgreSQL en Testcontainers)
│   ├── Sgpe.slnx
│   └── Directory.Packages.props  versiones centralizadas
├── frontend/                     SPA React (features/ + shared/) · Vitest · e2e/ (Playwright)
├── docs/ARQUITECTURA.md          diagramas y decisiones
├── .github/workflows/ci.yml      build + tests + lint
├── Dockerfile                    imagen única (API + frontend)
├── docker-compose.yml            PostgreSQL local
└── render.yaml                   blueprint de despliegue
```

Detalle de la arquitectura en [docs/ARQUITECTURA.md](docs/ARQUITECTURA.md).

## Desarrollo local

Requisitos: .NET 10 SDK, Node 22+, Docker.

```bash
docker compose up -d                                          # PostgreSQL en localhost:5432
dotnet run --project backend/src/Sgpe.Api --launch-profile http   # API en http://localhost:5224
cd frontend && npm install && npm run dev                     # Web en http://localhost:5173
```

En desarrollo se crea el usuario demo: `demo@sgpe.com` / `Demo1234!`.

### Pruebas
| Nivel | Comando | Requiere |
|---|---|---|
| Backend unitarias + integración | `dotnet test backend/Sgpe.slnx` | Docker (las de integración levantan PostgreSQL con Testcontainers) |
| Frontend (Vitest + Testing Library) | `cd frontend && npm test` | — |
| End-to-end (Playwright) | `docker compose --profile full up -d --build` y luego `cd frontend && npm run e2e` | Docker, `npx playwright install chromium` la primera vez |

`docker compose --profile full up` levanta PostgreSQL y la app completa en <http://localhost:8080>.
El CI de GitHub ejecuta los tres niveles, además del lint y el build.

### Migraciones (EF Core)
Se aplican solas al arrancar. Tras cambiar una entidad:

```bash
cd backend && dotnet tool restore
cd src/Sgpe.Infrastructure
dotnet ef migrations add NombreDelCambio -o Persistence/Migrations
```

## Despliegue gratis (≈10 minutos)

### 1. Base de datos en Neon
1. Entra a <https://neon.tech> con tu cuenta de GitHub y crea un proyecto.
2. Copia la **connection string** (`postgresql://usuario:clave@ep-xxxx.neon.tech/neondb?sslmode=require`).

### 2. API + frontend en Render
1. Sube este repo a GitHub.
2. En <https://render.com> → **New → Blueprint** y elige el repo (lee `render.yaml`).
3. Cuando pida `DATABASE_URL`, pega la connection string de Neon.
4. Espera el primer build (~5 min). Tu app queda en `https://sgpe.onrender.com` (o similar).

Las tablas se crean solas en el primer arranque.

### Cosas a saber
- **El plan gratis de Render duerme** el servicio tras ~15 min sin tráfico; la primera visita tarda 30–50 s.
- `Seed__Demo=true` crea el usuario demo (`demo@sgpe.com` / `Demo1234!`) con datos de ejemplo. Para uso real, ponlo en `false` en Render → Environment y borra ese usuario.
- **Cuentas y roles**: no hay registro público. La directora crea las cuentas desde *Administración → Personal* y entrega la contraseña temporal (se muestra una sola vez; al entrar, la persona debe cambiarla). Los roles se suman (`Psicologo`, `Admin`): la directora es psicóloga (tiene sus propios pacientes) y además administradora.
- `Admin__Email` y `Admin__Password` (≥ 10 caracteres, siempre juntas) crean la cuenta inicial de la directora al arrancar, **solo si ese correo no existe**; nunca promueven una cuenta existente. Quedan marcadas para cambiar la contraseña en el primer acceso. Pon ambas en Render → Environment **antes** de publicar la versión sin registro; las cuentas ya creadas siguen funcionando. `Admin__Nombre` es opcional.
- `Jwt__Key` la genera Render; no la compartas ni la subas al repo.
- `Expedientes__Key` (≥ 32 caracteres) cifra el contenido de los expedientes. Render la genera con el Blueprint; si creaste el servicio a mano, agrégala en Environment. **Guárdala en un lugar seguro y no la cambies**: sin ella no se puede leer lo ya guardado.
- No guardes datos reales de pacientes en este despliegue gratuito sin revisar los requisitos legales de privacidad (datos de salud).

## API

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/auth/login` | Devuelve JWT (5 intentos fallidos bloquean la cuenta 15 min) |
| POST | `/api/auth/cambiar-password` | Obligatorio con contraseña temporal; devuelve un JWT nuevo |
| GET | `/api/auth/me` | Usuario actual, roles y si debe cambiar la contraseña |
| GET/POST | `/api/pacientes` | Listar (`?q=`, `?soloActivos=`) / crear |
| GET/PUT/DELETE | `/api/pacientes/{id}` | |
| GET/POST | `/api/citas` | Listar (`?desde=&hasta=&pacienteId=`) / crear |
| GET/PUT/DELETE | `/api/citas/{id}` | |
| GET | `/api/pacientes/{id}/expediente` | Entradas del expediente (versión vigente de cada una) |
| POST | `/api/pacientes/{id}/expediente/entradas` | Crear entrada (queda en borrador) |
| GET/PUT | `/api/entradas/{id}` | Leer / editar borrador, o corregir una firmada (versión nueva, con `motivo`) |
| POST | `/api/entradas/{id}/firmar` · `/anular` | Firmar el borrador / anular con motivo |
| GET | `/api/entradas/{id}/versiones` · `/versiones/{n}` | Historial completo |
| POST | `/api/entradas/{id}/versiones/{n}/restaurar` | Crea una versión nueva con el contenido de la versión `n` |
| GET | `/api/entradas/{id}/verificar` | Comprueba que el historial no fue alterado |
| GET | `/api/resumen` | Datos del dashboard |
| POST/GET | `/api/casos` · `/api/casos/{id}` · `/api/casos/{id}/notas` | El psicólogo eleva casos de sus pacientes a la dirección y sigue su trazabilidad |
| GET | `/health` | Healthcheck |

**Administración** (rol `Admin`, solo lectura salvo la gestión de personal y casos; **nunca contenido clínico**):

| Método | Ruta | Descripción |
|---|---|---|
| GET/POST | `/api/admin/personal` | Listar / crear cuenta (devuelve la contraseña temporal una vez) |
| PUT | `/api/admin/personal/{id}` · `/{id}/roles` | Editar datos / cambiar roles |
| PATCH | `/api/admin/personal/{id}/activo` | Activar o desactivar (corta el acceso al instante) |
| POST | `/api/admin/personal/{id}/restablecer-password` | Nueva contraseña temporal |
| GET | `/api/admin/personal/{id}/historial` | Cambios de la cuenta |
| GET | `/api/admin/casos` · `/{id}` | Casos elevados (`?estado=&urgencia=&psicologoId=`); abrir uno deja constancia de «visto» |
| POST | `/api/admin/casos/{id}/reunion` · `/estado` · `/cerrar` · `/notas` | Gestión del caso (con `revision` para evitar pisadas) |
| GET | `/api/admin/resumen` · `/pacientes` · `/auditoria` | Cifras globales, pacientes (sin datos clínicos) y auditoría paginada por clave |

Cada psicólogo solo accede a sus propios pacientes, citas y expedientes. Las escrituras del expediente llevan `revisionBase` (la revisión que el cliente vio); si cambió, responde 409. No existe borrado de entradas: se anulan.
