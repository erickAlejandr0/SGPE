# SGPE · Sistema de Gestión de Pacientes

Aplicación full-stack para psicólogos: pacientes, citas, calendario semanal y historial de sesiones.

**Funcionalidades:** login/registro con JWT · resumen del día · CRUD de pacientes con ficha e historial de sesiones ·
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
- `Jwt__Key` la genera Render; no la compartas ni la subas al repo.
- No guardes datos reales de pacientes en este despliegue gratuito sin revisar los requisitos legales de privacidad (datos de salud).

## API

| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/auth/register` · `/api/auth/login` | Devuelve JWT |
| GET | `/api/auth/me` | Usuario actual |
| GET/POST | `/api/pacientes` | Listar (`?q=`, `?soloActivos=`) / crear |
| GET/PUT/DELETE | `/api/pacientes/{id}` | |
| GET/POST | `/api/citas` | Listar (`?desde=&hasta=&pacienteId=`) / crear |
| GET/PUT/DELETE | `/api/citas/{id}` | |
| GET | `/api/resumen` | Datos del dashboard |
| GET | `/health` | Healthcheck |

Cada psicólogo solo accede a sus propios pacientes y citas.
