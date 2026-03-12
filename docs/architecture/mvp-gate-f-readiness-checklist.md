# Gate F MVP Readiness Checklist

## Scope

This checklist covers final readiness hardening for `sistema-planilla-ventas-multiproyectos` before final verify and archive.

## Performance harness definition (GF.1)

- Duplicate check nominal threshold: `< 500 ms` with seeded dataset (`10,000` rows).
- Export projection nominal threshold: `< 5 s` with seeded dataset (`10,000` rows).
- Harness implementation: `backend/tests/PlanillaVentas.Api.Tests/PerformanceGateFReadinessTests.cs`.
- Dataset strategy: deterministic in-memory seed generated through canonical `CreateSaleRequest` contract.

## Minimal optimization pass (GF.1)

- Duplicate detection in `SalesService` moved from linear scan to per-project in-memory indexes:
  - `document`
  - `document|phone`
  - `phone|fullName`
- Index counters are updated on sale create and correction flow to preserve duplicate correctness and OQ-03 lifecycle behavior.
- Existing RBAC/scope contracts are unchanged.

## Release readiness checklist (GF.2, GF.3)

- [x] Critical authorization patterns preserved (`ApiError` + RBAC + project scope).
- [x] Audit append-only behavior preserved with deterministic ordering.
- [x] Sensitive reporting/export contracts remain stable.
- [x] Performance harness added for nominal thresholds.
- [x] Minimal duplicate-check optimization applied.
- [ ] Run final `sdd-verify` pass for Gate F using latest artifacts.
- [x] Promote changelog + operations handoff for archive handover.
  - Changelog: `CHANGELOG.md`
  - Operations handoff: `docs/operations/mvp-gate-f-operations-handoff.md`
