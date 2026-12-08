#!/usr/bin/env bash
# PreToolUse (Write|Edit|MultiEdit), all agents.
# Constitution: migrations are immutable once committed. New, uncommitted ones may still be edited.
set -euo pipefail

path=$(jq -r '.tool_input.file_path // empty')
[[ "$path" == */Migrations/*.cs ]] || exit 0
[[ "$path" == *ModelSnapshot.cs ]] && exit 0   # EF regenerates this one

if git -C "${CLAUDE_PROJECT_DIR:-$PWD}" ls-files --error-unmatch -- "$path" &>/dev/null; then
  echo "Blocked: $path is a committed migration and migrations are immutable. Create a new one with 'dotnet ef migrations add <Name>'." >&2
  exit 2
fi
exit 0
