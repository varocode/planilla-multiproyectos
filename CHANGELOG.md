# Changelog

## Unreleased

### Added
- Gate F readiness package for `sistema-planilla-ventas-multiproyectos`, including nominal performance harness documentation and archive handoff outputs.

### Changed
- Duplicate-check implementation in `SalesService` uses per-project in-memory indexes (`document`, `document|phone`, `phone|fullName`) to keep duplicate validation responsive at nominal 10k-row scale.
