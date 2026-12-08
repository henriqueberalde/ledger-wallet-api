#!/usr/bin/env bash
# PostToolUse (Write|Edit|MultiEdit). Checks the edited .cs file against the constitution.
# Exit 2 sends the findings back to the agent so it fixes them right away.
set -euo pipefail

path=$(jq -r '.tool_input.file_path // empty')
[[ "$path" == *.cs && -f "$path" ]] || exit 0
[[ "$path" == */Migrations/* ]] && exit 0

root=$(realpath -m -- "${CLAUDE_PROJECT_DIR:-$PWD}")
rel=${path#"$root"/}
problems=()

check() {
  local pattern=$1 msg=$2 hits
  hits=$(grep -nE -- "$pattern" "$path" | head -5) || return 0
  problems+=("- $msg"$'\n'"$hits")
}

check 'DateTime(Offset)?\.(Utc)?Now|DateTime\.Today' "Read time through the injected TimeProvider (Principle VI)."
check 'catch[[:space:]]*(\([^)]*\))?[[:space:]]*\{[[:space:]]*\}' "Empty catch swallows exceptions (Principle IV)."
check 'NotImplementedException|\b(TODO|FIXME|HACK)\b' "Stub or TODO left in place (Principle IV)."

case "$rel" in
  src/*)
    check '\b(double|float)\b' "Floating point in production code; money must be decimal (Principle I). Ignore only if this is provably not money."
    ;;&
  src/Wallet.Domain/*)
    check '^using[[:space:]]+(Microsoft\.(EntityFrameworkCore|AspNetCore)|Npgsql|System\.Net\.Http)' "Domain must not reference frameworks or I/O (Principle II)."
    ;;
  tests/*)
    check 'UseInMemoryDatabase|UseSqlite|(Mock|Substitute\.For)<[A-Za-z]*DbContext>' "Persistence tests must use real PostgreSQL via Testcontainers (Principle III)."
    check 'Thread\.Sleep|Task\.Delay\(' "Use FakeTimeProvider instead of real waiting (Principle III)."
    ;;
esac

if ((${#problems[@]})); then
  printf 'Constitution check failed for %s:\n' "$rel" >&2
  printf '%s\n' "${problems[@]}" >&2
  exit 2
fi
exit 0
