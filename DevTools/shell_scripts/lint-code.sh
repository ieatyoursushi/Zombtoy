#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
status=0
logs="${ZOMBTOY_VALIDATION_DIR:-$PWD/Builds/Validation}/lint"
mkdir -p "$logs"
if command -v dotnet >/dev/null; then
  if [ ! -f Assembly-CSharp.csproj ]; then
    echo 'Unity projects missing. Generate project files in Unity to include game scripts.' >&2
  fi
  for project in Assembly-CSharp*.csproj Backend/*/*.csproj; do
    [ -f "$project" ] || continue
    echo "Checking $project"
    log="$logs/${project##*/}.log"
    if ! dotnet format "$project" --verify-no-changes --no-restore >"$log" 2>&1; then
      status=1
      echo "Failed. Full report in $log" >&2
      head -4 "$log" >&2
    fi
  done
else
  echo 'Install the .NET SDK to run C# checks.' >&2
  status=1
fi
legacy=Assets/Scripts/Server/zombtoy-backend
if [ -f "$legacy/package.json" ]; then
  cd "$legacy"
  if [ -x node_modules/.bin/eslint ] && { [ -f eslint.config.js ] || compgen -G '.eslintrc*' >/dev/null; }; then
    node_modules/.bin/eslint . --ext .ts,.js --quiet || status=1
  else
    echo 'Skipping legacy TypeScript. No local ESLint installation or configuration.'
  fi
fi
exit "$status"
