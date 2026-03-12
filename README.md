# Sistema Planilla Ventas Multiproyectos

Scaffold inicial para MVP con arquitectura de monolito modular en backend y SPA React en frontend.

## Stack seleccionado (Batch 0)

- Backend: ASP.NET Core Web API (`backend/`)
- Base de datos: PostgreSQL (via `docker-compose.yml`)
- Frontend: React + Vite (`frontend/`)

## Layout del repositorio

- `backend/` solucion .NET y proyectos por capa (Api/Application/Domain/Infrastructure)
- `frontend/` aplicacion React con estructura por modulos
- `docs/architecture/` convenciones y notas de arquitectura
- `PRD — Sistema de Planilla de Ventas Multiproyectos.md` documento funcional fuente

## Quickstart local (sin build)

1. Levantar PostgreSQL:

   ```bash
   cp .env.example .env
   docker compose up -d postgres
   ```

2. Configurar backend:

   ```bash
   cp backend/.env.example backend/.env
   dotnet run --project backend/src/PlanillaVentas.Api/PlanillaVentas.Api.csproj
   ```

3. Configurar frontend:

   ```bash
   cp frontend/.env.example frontend/.env
   cd frontend
   npm install
   npm run dev
   ```

## Convenciones base

- Dependencias de capas hacia adentro: `Api -> Application -> Domain` y `Api -> Infrastructure -> (Application, Domain)`
- Configuracion por entorno via variables (`backend/.env`, `frontend/.env`)
- Modulos de negocio previstos: `auth`, `users`, `projects`, `sales`, `verification`, `reports`, `audit`

## Release checklist

- Ejecutar `scripts/release-checklist.sh` para validar CI, smoke, performance, seguridad y generar checksums de evidencia en `artifacts/release/`.
- Ver opciones disponibles con `scripts/release-checklist.sh --help`.
