#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "${SCRIPT_DIR}/.." && pwd)"
ARTIFACT_DIR="${ROOT_DIR}/artifacts/release"

SKIP_CI=0
SKIP_SMOKE=0
SKIP_PERFORMANCE=0
SKIP_SECURITY=0
SKIP_EVIDENCE=0

BASE_URL="${BASE_URL:-http://localhost:5000}"
PROJECT_ID="${PROJECT_ID:-aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa}"
SMOKE_USER="${SMOKE_USER:-}"
SMOKE_PASS="${SMOKE_PASS:-}"
TOKEN="${TOKEN:-}"

usage() {
  cat <<'EOF'
Usage: scripts/release-checklist.sh [options]

Post-archive release validation checklist for sistema-planilla-ventas-multiproyectos.

Options:
  --skip-ci               Skip CI checks stage
  --skip-smoke            Skip smoke checks stage
  --skip-performance      Skip performance checks stage
  --skip-security         Skip security checks stage
  --skip-evidence         Skip evidence checksums stage
  --base-url URL          Base API URL (default: ${BASE_URL:-http://localhost:5000})
  --project-id UUID       Project ID for scoped smoke checks
  --smoke-user USER       Username for login smoke check
  --smoke-pass PASS       Password for login smoke check
  --token TOKEN           Bearer token for authenticated smoke checks
  -h, --help              Show this help text

Environment variables:
  BASE_URL, PROJECT_ID, SMOKE_USER, SMOKE_PASS, TOKEN

Artifacts:
  artifacts/release/ci.log
  artifacts/release/smoke.log
  artifacts/release/performance.log
  artifacts/release/security.log
  artifacts/release/evidence.log
  artifacts/release/release-evidence.sha256
EOF
}

log_stage() {
  local message="$1"
  printf '\n==> %s\n' "${message}"
}

run_logged() {
  local log_file="$1"
  shift

  {
    printf '$'
    for arg in "$@"; do
      printf ' %q' "${arg}"
    done
    printf '\n'
  } | tee -a "${log_file}"

  "$@" 2>&1 | tee -a "${log_file}"
}

parse_args() {
  while [[ $# -gt 0 ]]; do
    case "$1" in
      --skip-ci)
        SKIP_CI=1
        shift
        ;;
      --skip-smoke)
        SKIP_SMOKE=1
        shift
        ;;
      --skip-performance)
        SKIP_PERFORMANCE=1
        shift
        ;;
      --skip-security)
        SKIP_SECURITY=1
        shift
        ;;
      --skip-evidence)
        SKIP_EVIDENCE=1
        shift
        ;;
      --base-url)
        BASE_URL="$2"
        shift 2
        ;;
      --project-id)
        PROJECT_ID="$2"
        shift 2
        ;;
      --smoke-user)
        SMOKE_USER="$2"
        shift 2
        ;;
      --smoke-pass)
        SMOKE_PASS="$2"
        shift 2
        ;;
      --token)
        TOKEN="$2"
        shift 2
        ;;
      -h|--help)
        usage
        exit 0
        ;;
      *)
        printf 'Unknown argument: %s\n\n' "$1" >&2
        usage >&2
        exit 1
        ;;
    esac
  done
}

ensure_token_if_needed() {
  local smoke_log="$1"

  if [[ -n "${TOKEN}" ]]; then
    return
  fi

  if [[ -z "${SMOKE_USER}" || -z "${SMOKE_PASS}" ]]; then
    printf 'TOKEN is not set and smoke credentials are missing (use --smoke-user/--smoke-pass or TOKEN env).\n' >&2
    exit 1
  fi

  local login_payload
  login_payload="$(python3 -c 'import json, sys; print(json.dumps({"username": sys.argv[1], "password": sys.argv[2]}))' "${SMOKE_USER}" "${SMOKE_PASS}")"

  run_logged "${smoke_log}" curl --fail --silent --show-error \
    --header "Content-Type: application/json" \
    --request POST \
    --data "${login_payload}" \
    "${BASE_URL}/api/auth/login" \
    --output "${ARTIFACT_DIR}/smoke-login.json"

  TOKEN="$(python3 -c 'import json, sys; data = json.load(open(sys.argv[1], "r", encoding="utf-8")); print(data.get("accessToken") or data.get("AccessToken") or "")' "${ARTIFACT_DIR}/smoke-login.json")"

  if [[ -z "${TOKEN}" ]]; then
    printf 'Unable to parse access token from %s\n' "${ARTIFACT_DIR}/smoke-login.json" >&2
    exit 1
  fi
}

run_ci_checks() {
  local log_file="${ARTIFACT_DIR}/ci.log"
  : > "${log_file}"

  log_stage "1/5 CI checks"
  run_logged "${log_file}" dotnet restore "${ROOT_DIR}/backend/PlanillaMultiproyectos.slnx"
  run_logged "${log_file}" dotnet build "${ROOT_DIR}/backend/PlanillaMultiproyectos.slnx" --no-restore
  run_logged "${log_file}" dotnet test "${ROOT_DIR}/backend/tests/PlanillaVentas.Api.Tests/PlanillaVentas.Api.Tests.csproj" --no-build
  run_logged "${log_file}" npm install --prefix "${ROOT_DIR}/frontend"
  run_logged "${log_file}" npm run lint --prefix "${ROOT_DIR}/frontend"
  run_logged "${log_file}" npm run build --prefix "${ROOT_DIR}/frontend"
}

run_smoke_checks() {
  local log_file="${ARTIFACT_DIR}/smoke.log"
  : > "${log_file}"

  log_stage "2/5 Smoke checks"
  run_logged "${log_file}" curl --fail --silent --show-error \
    "${BASE_URL}/health" \
    --output "${ARTIFACT_DIR}/smoke-health.json"

  ensure_token_if_needed "${log_file}"

  if [[ -n "${SMOKE_USER}" && -n "${SMOKE_PASS}" ]]; then
    local login_payload
    login_payload="$(python3 -c 'import json, sys; print(json.dumps({"username": sys.argv[1], "password": sys.argv[2]}))' "${SMOKE_USER}" "${SMOKE_PASS}")"
    run_logged "${log_file}" curl --fail --silent --show-error \
      --header "Content-Type: application/json" \
      --request POST \
      --data "${login_payload}" \
      "${BASE_URL}/api/auth/login" \
      --output "${ARTIFACT_DIR}/smoke-login.json"
  else
    run_logged "${log_file}" curl --fail --silent --show-error \
      --header "Authorization: Bearer ${TOKEN}" \
      "${BASE_URL}/api/users/me" \
      --output "${ARTIFACT_DIR}/smoke-authenticated-user.json"
  fi

  run_logged "${log_file}" curl --fail --silent --show-error \
    --header "Authorization: Bearer ${TOKEN}" \
    "${BASE_URL}/api/reports/${PROJECT_ID}?page=1&pageSize=20" \
    --output "${ARTIFACT_DIR}/smoke-reports-list.json"

  run_logged "${log_file}" curl --fail --silent --show-error \
    --header "Authorization: Bearer ${TOKEN}" \
    "${BASE_URL}/api/reports/${PROJECT_ID}/export" \
    --output "${ARTIFACT_DIR}/smoke-reports-export.json"
}

run_performance_checks() {
  local log_file="${ARTIFACT_DIR}/performance.log"
  : > "${log_file}"

  log_stage "3/5 Performance checks"
  run_logged "${log_file}" dotnet test \
    "${ROOT_DIR}/backend/tests/PlanillaVentas.Api.Tests/PlanillaVentas.Api.Tests.csproj" \
    --filter "FullyQualifiedName~PerformanceGateFReadinessTests"
}

run_security_checks() {
  local log_file="${ARTIFACT_DIR}/security.log"
  : > "${log_file}"

  log_stage "4/5 Security checks"
  run_logged "${log_file}" dotnet list \
    "${ROOT_DIR}/backend/PlanillaMultiproyectos.slnx" \
    package \
    --vulnerable \
    --include-transitive
  run_logged "${log_file}" npm audit --prefix "${ROOT_DIR}/frontend"
}

run_evidence_checksums() {
  local log_file="${ARTIFACT_DIR}/evidence.log"
  local checksum_file="${ARTIFACT_DIR}/release-evidence.sha256"
  : > "${log_file}"

  log_stage "5/5 Evidence checksums generation"

  local files=()
  shopt -s nullglob
  files+=("${ARTIFACT_DIR}"/*.log)
  files+=("${ARTIFACT_DIR}"/smoke-*.json)
  shopt -u nullglob

  if [[ ${#files[@]} -eq 0 ]]; then
    printf 'No evidence files found under %s\n' "${ARTIFACT_DIR}" | tee -a "${log_file}"
    printf '' > "${checksum_file}"
    return
  fi

  run_logged "${log_file}" sha256sum "${files[@]}"
  sha256sum "${files[@]}" > "${checksum_file}"
  printf 'Wrote checksums to %s\n' "${checksum_file}" | tee -a "${log_file}"
}

main() {
  parse_args "$@"
  mkdir -p "${ARTIFACT_DIR}"

  if [[ "${SKIP_CI}" -eq 0 ]]; then
    run_ci_checks
  else
    log_stage "1/5 CI checks skipped"
  fi

  if [[ "${SKIP_SMOKE}" -eq 0 ]]; then
    run_smoke_checks
  else
    log_stage "2/5 Smoke checks skipped"
  fi

  if [[ "${SKIP_PERFORMANCE}" -eq 0 ]]; then
    run_performance_checks
  else
    log_stage "3/5 Performance checks skipped"
  fi

  if [[ "${SKIP_SECURITY}" -eq 0 ]]; then
    run_security_checks
  else
    log_stage "4/5 Security checks skipped"
  fi

  if [[ "${SKIP_EVIDENCE}" -eq 0 ]]; then
    run_evidence_checksums
  else
    log_stage "5/5 Evidence checksums generation skipped"
  fi

  printf '\nRelease checklist completed. Artifacts: %s\n' "${ARTIFACT_DIR}"
}

main "$@"
