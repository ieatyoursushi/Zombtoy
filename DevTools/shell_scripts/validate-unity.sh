#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/unity-batch.sh"
if [ "$#" -gt 1 ]; then echo 'Usage: validate-unity.sh [assets|build]' >&2; exit 2; fi
case "${1:-assets}" in
  assets) method=ZombtoyValidation.ValidateProject ;;
  build) method=ZombtoyValidation.BuildMacSmokePlayer ;;
  -h|--help) echo 'Usage: validate-unity.sh [assets|build]'; exit 0 ;;
  *) echo 'Usage: validate-unity.sh [assets|build]' >&2; exit 2 ;;
esac
export ZOMBTOY_VALIDATION_DIR="${ZOMBTOY_VALIDATION_DIR:-/private/tmp/zombtoy-validation}"
mkdir -p "$ZOMBTOY_VALIDATION_DIR"
run_editor "$method" "$ZOMBTOY_VALIDATION_DIR/${1:-assets}.log" '[Validation] PASS:'
if [[ ${1:-assets} == build && $OSTYPE == darwin* ]]; then
  app="$ZOMBTOY_VALIDATION_DIR/Build/Zombtoy.app"
  if ! codesign --verify --deep --strict "$app" 2>/dev/null; then
    echo "Applying a local ad hoc signature to the smoke build."
    plugin="$app/Contents/PlugIns/unitypurchasing.bundle"
    if [ -d "$plugin" ]; then codesign --force --sign - "$plugin"; fi
    codesign --force --sign - "$app"
    codesign --verify --deep --strict "$app"
  fi
fi
