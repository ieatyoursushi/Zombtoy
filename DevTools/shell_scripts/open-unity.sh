#!/usr/bin/env bash
# Always open the checkout containing this script, even when called from another worktree.
set -euo pipefail
PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
VERSION="$(awk '/^m_EditorVersion:/ {print $2}' "$PROJECT_DIR/ProjectSettings/ProjectVersion.txt")"
EDITOR_PATH="${UNITY_EDITOR_PATH:-/Applications/Unity/Hub/Editor/$VERSION/Unity.app/Contents/MacOS/Unity}"
if [[ ! -x "$EDITOR_PATH" ]]; then
  printf 'Install Unity %s or set UNITY_EDITOR_PATH to its executable.\n' "$VERSION" >&2
  exit 1
fi
printf 'Opening %s with %s\n' "$PROJECT_DIR" "$EDITOR_PATH"
exec "$EDITOR_PATH" -projectPath "$PROJECT_DIR"
