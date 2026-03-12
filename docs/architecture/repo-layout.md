# Convenciones de Layout Inicial

## Backend

- `backend/src/PlanillaVentas.Api/`
  - Entrypoint HTTP y composicion de dependencias.
  - Carpetas `Modules/` para boundaries funcionales.
  - `Shared/Contracts` y `Shared/Rbac` para contratos comunes y politicas.
- `backend/src/PlanillaVentas.Application/`
  - Casos de uso y orquestacion de reglas (sin infraestructura concreta).
- `backend/src/PlanillaVentas.Domain/`
  - Modelo de negocio puro y reglas invariantes.
- `backend/src/PlanillaVentas.Infrastructure/`
  - Adaptadores de persistencia e integraciones externas.
  - `Persistence/Migrations` reservado para migraciones SQL/EF.

## Frontend

- `frontend/src/app/` bootstrap y configuracion global.
- `frontend/src/modules/*` slices por dominio (ventas, verificacion, reportes, dashboard).
- `frontend/src/shared/` utilidades UI y contratos compartidos.

## Entorno local

- `docker-compose.yml` incluye solo PostgreSQL para baseline de desarrollo.
- Archivos `.env.example` documentan variables minimas requeridas.
