# PRD — Sistema de Planilla de Ventas Multiproyecto

> **Un sistema. Múltiples proyectos. Control total sobre cada venta.**
> 

**Nombre del producto:** SalesOps MultiProject

**Versión:** 1.0.0-draft

**Estado:** Draft

**Fecha:** 2026-03-11

**Tipo de operación:** Telemercadeo outbound — aplicación web interna

---

## 1. Problema

La operación de ventas hoy funciona sobre Excel, archivos dispersos y controles manuales. El resultado es predecible:

**Registrar una venta es fácil. Hacerlo bien, sin errores, sin duplicados, con trazabilidad completa y visible para toda la operación — eso es donde todo falla.**

Los síntomas concretos:

- Ventas duplicadas: misma cédula o teléfono registrados dos veces en el mismo proyecto.
- Errores de digitación sin validación automática.
- Sin historial: nadie sabe quién editó qué ni cuándo.
- Reportes manuales que tardan horas en consolidarse.
- Cada proyecto vive en su propio archivo, sin vista unificada.
- Supervisores sin visibilidad en tiempo real del desempeño de su equipo.
- Ventas rechazadas sin observación clara, lo que obliga al agente a adivinar qué corregir.
- Imposible medir conversión, productividad ni rendimiento de forma confiable.

La consecuencia: decisiones operativas basadas en datos incompletos, inconsistentes o directamente incorrectos.

---

## 2. Visión

**Una plataforma centralizada, rápida y confiable para gestionar la planilla de ventas de una operación comercial multiproyecto.**

Cada campaña tiene sus propias reglas, formularios, equipos y métricas. El sistema las maneja todas desde un mismo lugar — sin fragmentar la operación, sin duplicar herramientas, sin perder trazabilidad.

**Antes:** Excel por proyecto, controles manuales, reportes que nadie confía.

**Después:** Un sistema con roles claros, flujo de validación definido, dashboard en tiempo real y exportación con un clic.

---

## 3. Usuarios del Sistema

| Rol | Quién es | Qué necesita |
| --- | --- | --- |
| **Administrador** | Responsable global del sistema | Control total: crear proyectos, usuarios, ver toda la operación |
| **Supervisor** | Coordina agentes y metas | Visibilidad del equipo en tiempo real, reportes de producción |
| **Agente** | Registra ventas | Formulario rápido, simple, con feedback inmediato de validación |
| **Verificador** | Valida calidad de ventas | Flujo claro de revisión, acceso a todas las ventas pendientes con contexto completo |

---

## 4. Plataformas Objetivo

| Entorno | Soporte | Prioridad |
| --- | --- | --- |
| Red interna / local | Principal | P0 |
| Navegadores de escritorio modernos (Chrome, Edge, Firefox) | Requerido | P0 |
| Dispositivos móviles | Fuera de alcance MVP | — |

---

## 5. Alcance del MVP

### 5.1 Incluido

- Autenticación con usuario y contraseña
- Gestión de usuarios y roles (4 roles)
- Gestión de proyectos (crear, editar, activar/inactivar)
- Registro de ventas con validaciones en tiempo real
- Flujo completo de verificación (Aprobar / Rechazar / Corregir)
- Estados de venta con trazabilidad
- Búsqueda y filtros avanzados
- Dashboard operativo con KPIs básicos
- Reportes filtrables con exportación a Excel
- Historial de cambios por venta
- Soporte simultáneo para 10+ proyectos activos

### 5.2 Fuera del MVP

| Fuera de alcance | Motivo |
| --- | --- |
| Generación automática de PDFs | Complejidad diferida |
| Integración bancaria o con sistemas externos | Fase 2+ |
| Workflow multinivel de aprobaciones complejas | Fase 2+ |
| Configurador visual de formularios por proyecto | Fase 2+ |
| BI avanzado / analítica predictiva | Fase 3+ |
| Aplicación móvil nativa | Fuera de alcance |
| Automatización por WhatsApp o email | Fuera de alcance |
| Motor de comisiones multinivel | Fuera de alcance |

---

## 6. Flujo General del Negocio

```
1. Admin crea proyecto + usuarios + asignaciones de equipo
2. Agente inicia sesión → selecciona proyecto → abre formulario
3. Sistema valida en tiempo real:
   - Campos obligatorios
   - Formato cédula / teléfono
   - Proyecto activo
   - Reglas de duplicidad del proyecto
4. Venta guardada → Estado: PENDIENTE
5. Verificador revisa → APRUEBA o RECHAZA (observación obligatoria)
6a. Aprobada → Estado: APROBADA (inmutable para agentes)
6b. Rechazada → Agente ve observación → Corrige → Reenvía → Estado: CORREGIDA / PENDIENTE
7. Supervisor / Admin consultan producción, estados y métricas
8. Reportes filtrables y exportables a Excel en cualquier momento
```

---

## 7. Estados de Venta

```
PENDIENTE ──────► APROBADA
    │
    └──────────► RECHAZADA ──► CORREGIDA ──► PENDIENTE (vuelve al flujo)
    
CUALQUIER ESTADO ──► ANULADA (solo Admin, con motivo obligatorio)
```

| Estado | Descripción | Quién lo asigna |
| --- | --- | --- |
| `Pendiente` | Registrada, esperando revisión | Sistema (al crear) |
| `Aprobada` | Validada correctamente | Verificador / Admin |
| `Rechazada` | Observada por errores o inconsistencias | Verificador / Admin |
| `Corregida` | Modificada por el agente tras rechazo | Sistema (al guardar corrección) |
| `Anulada` | Invalidada por motivo administrativo | Solo Admin |

---

## 8. Módulos Principales

| Módulo | Descripción |
| --- | --- |
| **Autenticación** | Login, sesiones, control de acceso por rol |
| **Usuarios** | CRUD de usuarios, asignación de roles y proyectos |
| **Proyectos** | Administración de campañas, reglas de duplicidad, equipos asignados |
| **Ventas** | Registro, edición (dentro de permisos), seguimiento de estados |
| **Verificación** | Flujo de revisión: aprobar, rechazar, observar |
| **Dashboard** | KPIs y métricas operativas en tiempo real |
| **Reportes** | Consulta filtrable y exportación a Excel |
| **Auditoría** | Log de todas las acciones del sistema, historial por venta |
| **Configuración** | Parámetros operativos, reglas de negocio por proyecto |

---

## 9. Matriz de Roles y Permisos

| Acción | Admin | Supervisor | Agente | Verificador |
| --- | --- | --- | --- | --- |
| Iniciar sesión | ✓ | ✓ | ✓ | ✓ |
| Crear / editar usuarios | ✓ | — | — | — |
| Crear / editar proyectos | ✓ | — | — | — |
| Asignar agentes a proyectos | ✓ | — | — | — |
| Registrar ventas | — | — | ✓ | — |
| Ver ventas (propias) | — | — | ✓ | — |
| Ver ventas de su equipo | — | ✓ | — | — |
| Ver todas las ventas | ✓ | — | — | — |
| Aprobar / rechazar ventas | ✓ | — | — | ✓ |
| Corregir venta rechazada | — | — | ✓ | — |
| Anular ventas | ✓ | — | — | — |
| Ver dashboard operativo | ✓ | ✓ | — | — |
| Exportar reportes | ✓ | ✓ | — | — |
| Ver auditoría completa | ✓ | — | — | — |

---

## 10. Módulo de Autenticación

### Funcionalidades

- Login con usuario (correo o username) y contraseña
- Sesiones con expiración configurable
- Bloqueo tras N intentos fallidos
- Logout explícito
- Redirección al módulo correspondiente según rol al iniciar sesión

### Seguridad

- Contraseñas hasheadas (bcrypt o similar)
- Tokens de sesión seguros (JWT u otro mecanismo)
- No exponer información sobre si el usuario existe en mensajes de error

---

## 11. Módulo de Usuarios

### Funcionalidades

- CRUD completo de usuarios
- Asignación de rol (Admin, Supervisor, Agente, Verificador)
- Activar / inactivar usuarios sin eliminarlos
- Asignación de agentes a supervisores
- Asignación de agentes a proyectos

### Restricciones

- Solo Admin puede crear, editar o inactivar usuarios
- Un usuario inactivo no puede iniciar sesión
- Un usuario puede estar asignado a múltiples proyectos

---

## 12. Módulo de Proyectos

### Funcionalidades

- CRUD de proyectos (nombre, descripción, fecha de inicio/fin, estado)
- Activar / inactivar proyectos
- Configuración de reglas de duplicidad por proyecto (qué campos definen duplicado)
- Asignación de equipos al proyecto

### Reglas de Duplicidad

Cada proyecto define qué combinación de campos activa el bloqueo por duplicado. Ejemplos:

- Solo cédula
- Cédula + teléfono
- Teléfono + nombre

El sistema bloquea el guardado de una venta si ya existe otra en el mismo proyecto con la misma combinación de valores.

---

## 13. Módulo de Ventas

### Formulario de Registro

Campos base comunes a todos los proyectos:

| Campo | Tipo | Validación |
| --- | --- | --- |
| Proyecto | Selector | Requerido, solo proyectos activos asignados al agente |
| Nombre completo | Texto | Requerido, mínimo 3 caracteres |
| Cédula | Texto | Formato válido (configurable por país), único según reglas del proyecto |
| Teléfono | Texto | Formato válido, único según reglas del proyecto |
| Correo electrónico | Email | Formato válido, no requerido |
| Fecha de venta | Fecha | Requerida, no futura |
| Observaciones del agente | Texto largo | Opcional |

### Validaciones en Tiempo Real

- Formato de cédula mientras el usuario escribe
- Formato de teléfono mientras el usuario escribe
- Verificación de duplicidad al salir del campo (onBlur o similar)
- Indicación visual clara: campo inválido, duplicado detectado, campo correcto

### Flujo de Edición

- El agente puede editar su propia venta solo si está en estado `Pendiente` o `Rechazada`
- Una venta `Aprobada` o `Anulada` es inmutable para el agente
- Toda edición genera un registro en el historial

---

## 14. Módulo de Verificación

### Vista del Verificador

- Lista de ventas en estado `Pendiente` y `Corregida` (prioridad en la vista)
- Filtros por proyecto, agente, fecha
- Acceso al detalle completo de la venta antes de decidir

### Acciones del Verificador

| Acción | Descripción | Restricción |
| --- | --- | --- |
| Aprobar | Cambia estado a `Aprobada` | Irreversible sin Admin |
| Rechazar | Cambia estado a `Rechazada` | Requiere observación obligatoria |

### Flujo de Corrección (Agente)

- El agente recibe notificación visual de rechazo al acceder al sistema
- Ve la observación del verificador en la venta rechazada
- Edita los campos necesarios y reenvía
- Estado cambia a `Corregida` → vuelve al flujo de verificación

---

## 15. Dashboard Operativo

### KPIs Visibles por Rol

**Admin y Supervisor:**

- Total de ventas hoy / esta semana / este mes
- Ventas por estado (Pendiente, Aprobada, Rechazada, Corregida, Anulada)
- Ventas por proyecto
- Ventas por agente (Supervisor: solo su equipo)
- Tasa de aprobación (aprobadas / total verificadas)
- Tasa de rechazo
- Ventas duplicadas bloqueadas

### Características

- Actualización en tiempo real (polling o websocket)
- Filtro por rango de fechas
- Filtro por proyecto
- Vista tabular y visual (barras, totales)

---

## 16. Módulo de Reportes

### Filtros Disponibles

- Proyecto
- Agente
- Estado de venta
- Rango de fechas
- Verificador que aprobó/rechazó

### Exportación

- Formato: .xlsx
- Incluye todos los campos visibles en pantalla
- Nombre del archivo: `reporte_{proyecto}_{fecha}.xlsx`
- Solo accesible para Admin y Supervisor

---

## 17. Módulo de Auditoría

### Eventos Registrados

- Creación de venta
- Edición de cualquier campo
- Cambio de estado
- Aprobación / Rechazo con observación
- Anulación con motivo
- Creación/edición de usuarios
- Creación/edición de proyectos

### Visualización

- Historial cronológico por venta
- Log global de auditoría (solo Admin)
- Campos: timestamp, usuario, acción, valores anteriores/nuevos (si aplica)

---

## 18. Requisitos No Funcionales

| ID | Requisito | Detalle |
| --- | --- | --- |
| RNF-01 | Tiempo de respuesta < 2s para operaciones estándar | En condiciones normales de red local |
| RNF-02 | Soporte concurrente mínimo de 50 usuarios simultáneos | Sin degradación notable |
| RNF-03 | Disponibilidad > 99% en horario operativo | Lunes a sábado, 7am–9pm |
| RNF-04 | Datos persistentes con backups diarios | Mínimo una copia de seguridad por día |
| RNF-05 | Acceso por rol sin filtración de datos entre roles | Validación en backend, no solo frontend |
| RNF-06 | Logs de auditoría completos e inalterables | Sin posibilidad de edición posterior |
| RNF-07 | Contraseñas almacenadas con hashing seguro | bcrypt o equivalente |
| RNF-08 | Sesiones con expiración configurable | Default: 8 horas |
| RNF-09 | Exportación de reportes < 5 segundos para conjuntos de hasta 10,000 registros | Requerido |
| RNF-10 | Validación de duplicidad < 500ms | Respuesta en tiempo real durante digitación |
| RNF-11 | Código fuente documentado y con cobertura mínima de pruebas en módulos críticos | Ventas, verificación, roles |
| RNF-12 | Compatible con navegadores modernos de escritorio | Chrome, Edge, Firefox |
| RNF-13 | Funciona en entorno local o red interna | Requerido |
| RNF-14 | Exportación a .xlsx consistente y descargable | Requerido |

---

## 19. Requisitos UX/UI

| ID | Requisito |
| --- | --- |
| UX-01 | Interfaz clara y rápida para digitación intensiva diaria |
| UX-02 | Formularios organizados por secciones lógicas |
| UX-03 | Errores de validación visibles e inmediatos (no al submit) |
| UX-04 | Estados de venta identificables con badges/colores diferenciados |
| UX-05 | Navegación adaptada al rol (el agente no ve lo que no usa) |
| UX-06 | Dashboard legible sin sobrecarga visual |
| UX-07 | Filtros visibles y persistentes durante la sesión |
| UX-08 | Acceso inmediato a ventas pendientes para verificadores (vista priorizada) |
| UX-09 | Búsqueda rápida en tablas de ventas |
| UX-10 | Feedback claro cuando una venta es bloqueada por duplicidad |

---

## 20. Arquitectura a Alto Nivel

```
Frontend Web
(interfaz por rol: agente, verificador, supervisor, admin)
          │ HTTP / REST o similar
Backend API
Lógica de negocio, validaciones, control de acceso por rol
Flujo de estados, reglas de duplicidad, auditoría
          │
Base de Datos Centralizada
Ventas, usuarios, proyectos, logs, historial
```

Los detalles técnicos (stack, ORM, estructura de tablas, estrategia de caché) vivirán en `ARCHITECTURE.md`.

---

## 21. Fases de Lanzamiento

| Fase | Contenido | Objetivo |
| --- | --- | --- |
| **Fase 1** | Autenticación, usuarios, roles, proyectos | Base del sistema operativa |
| **Fase 2** | Registro de ventas + validaciones + duplicidad | Flujo de captura funcional |
| **Fase 3** | Verificación, estados, rechazo, corrección | Ciclo completo de venta |
| **Fase 4** | Dashboard, reportes, exportación | Visibilidad operativa completa |
| **Fase 5** | Optimización, extensiones por proyecto, mejoras UX | Estabilización y crecimiento |

---

## 22. Criterios de Aceptación del MVP

| ID | Criterio | Resultado esperado |
| --- | --- | --- |
| AC-01 | Admin crea usuario y proyecto | Usuario activo y proyecto disponible para ventas |
| AC-02 | Agente registra venta correctamente | Venta en estado `Pendiente` con trazabilidad completa |
| AC-03 | Sistema bloquea duplicado | Mensaje claro, venta no guardada |
| AC-04 | Verificador aprueba una venta | Estado cambia a `Aprobada`, inmutable para agentes |
| AC-05 | Verificador rechaza con observación | Estado `Rechazada`, observación visible para el agente |
| AC-06 | Agente corrige venta rechazada | Estado actualizado, flujo de re-verificación activo |
| AC-07 | Supervisor consulta su equipo | Solo ve ventas de sus agentes asignados |
| AC-08 | Admin consulta toda la operación | Vista global sin restricciones |
| AC-09 | Dashboard muestra KPIs actualizados | Datos en tiempo real, sin inconsistencias |
| AC-10 | Reporte filtrado exportado a Excel | Archivo descargable, consistente con vista en pantalla |
| AC-11 | Toda venta tiene trazabilidad completa | Creador, fecha, verificador, historial de estados |
| AC-12 | Sistema soporta múltiples proyectos activos | Sin degradación de rendimiento ni mezcla de datos |

---

## 23. Métricas de Éxito

| ID | Métrica | Meta inicial |
| --- | --- | --- |
| MET-01 | Reducción del uso de Excel para registro de ventas | > 80% |
| MET-02 | Reducción de ventas duplicadas | > 90% |
| MET-03 | Tiempo promedio de registro por venta | < 2 min |
| MET-04 | Tiempo de generación de reportes | < 5 seg |
| MET-05 | Trazabilidad completa por venta | 100% |
| MET-06 | Adopción operativa (usuarios activos / usuarios esperados) | > 85% |
| MET-07 | Uso diario de dashboard por supervisores y admins | > 90% del uso esperado |

---

## 24. Riesgos

| ID | Riesgo | Impacto | Mitigación |
| --- | --- | --- | --- |
| R-01 | Cambios frecuentes en reglas de validación por proyecto | Alto | Configuración flexible de duplicidad por proyecto, sin hardcoding |
| R-02 | Usuarios resistentes al cambio desde Excel | Alto | UX simple, onboarding guiado, implementación por fases |
| R-03 | Mala calidad de datos históricos en Excel | Medio | No migrar datos sin limpieza previa validada por Operaciones |
| R-04 | Permisos mal definidos en producción | Alto | Pruebas exhaustivas por rol antes de go-live |
| R-05 | Formularios muy distintos por proyecto en futuro | Medio | Modelo de campos extensible desde el diseño inicial |
| R-06 | Saturación operativa en horarios pico | Medio | Índices correctos, paginación, optimización de queries |
| R-07 | Rechazo del cambio por parte de agentes | Medio | Implementación gradual, involucrando a un agente piloto en UAT |

---

## 25. Dependencias

| ID | Dependencia | Tipo | Responsable |
| --- | --- | --- | --- |
| DEP-01 | Listado de proyectos iniciales con reglas de duplicidad | Negocio | Operaciones |
| DEP-02 | Listado de usuarios, roles y estructura de equipos | Negocio | Administración |
| DEP-03 | Definición de supervisores y sus equipos asignados | Negocio | Supervisión |
| DEP-04 | Reglas de duplicidad exactas por cada proyecto | Negocio | Operaciones |
| DEP-05 | Infraestructura local o de red interna disponible | Técnica | IT / DevOps |
| DEP-06 | Navegadores compatibles en estaciones de trabajo | Técnica | IT |
| DEP-07 | Política de acceso a reportes sensibles aprobada | Negocio | Gerencia |

---

## 26. Supuestos

| ID | Supuesto |
| --- | --- |
| ASM-01 | La operación iniciará en entorno local o de red interna, sin acceso a internet requerido |
| ASM-02 | Los usuarios trabajarán exclusivamente desde navegadores de escritorio |
| ASM-03 | Cada venta pertenece a exactamente un proyecto |
| ASM-04 | Cada venta tiene exactamente un agente responsable |
| ASM-05 | La validación de ventas será realizada por verificadores humanos designados |
| ASM-06 | La empresa operará múltiples proyectos de forma simultánea desde el primer día |

---

## 27. Preguntas Abiertas

| ID | Pregunta | Impacto |
| --- | --- | --- |
| OQ-01 | ¿Todos los proyectos usarán el mismo formulario base o habrá campos adicionales por proyecto? | Alto — define si se necesita configurador de formularios en MVP o puede diferirse |
| OQ-02 | ¿Cuál es la combinación exacta de campos que define duplicidad en cada proyecto inicial? | Alto — necesario antes de desarrollar el módulo de ventas |
| OQ-03 | ¿Las ventas corregidas vuelven a estado `Pendiente` o tendrán un estado `Corregida` propio? | Medio — afecta el flujo de verificación y los filtros del verificador |
| OQ-04 | ¿Qué roles pueden exportar reportes con datos sensibles (cédulas, teléfonos)? | Alto — requisito de seguridad y privacidad |
| OQ-05 | ¿Se necesitan metas por agente desde el MVP o es suficiente con fase 2+? | Medio — afecta el modelo de datos y el dashboard |
| OQ-06 | ¿Se requiere auditoría campo a campo (qué valor cambió de X a Y) o es suficiente con registro de eventos? | Medio — impacta la complejidad del módulo de auditoría |

---

## 28. Mejoras Futuras (fuera de alcance v1)

Estas mejoras NO son requisitos del MVP pero deben ser consideradas en las decisiones de arquitectura:

| ID | Mejora |
| --- | --- |
| FUT-01 | Generación de PDF por venta o lote |
| FUT-02 | Configurador visual de formularios por proyecto |
| FUT-03 | Motor de metas e incentivos automatizados |
| FUT-04 | Dashboard avanzado con tendencias y proyecciones |
| FUT-05 | Alertas operativas por umbral (ej. ventas por debajo de meta) |
| FUT-06 | Integración con entidades externas (bancos, CRMs) |
| FUT-07 | Módulo de reactivación de clientes por proyecto |
| FUT-08 | Archivado automático mensual con histórico consultable |
| FUT-09 | Gestión de rotación histórica de vendedores |
| FUT-10 | App móvil para supervisores (solo consulta) |

---

## 29. Declaración Final

El Sistema de Planilla de Ventas Multiproyecto debe convertirse en la plataforma operativa central para registrar, validar, supervisar y analizar ventas de múltiples campañas dentro de una misma empresa.

Su objetivo no es solo digitalizar Excel: es eliminar la ambigüedad, la duplicidad y la opacidad de la operación actual, reemplazándola con flujos claros, roles definidos, trazabilidad completa y datos en los que toda la organización pueda confiar.