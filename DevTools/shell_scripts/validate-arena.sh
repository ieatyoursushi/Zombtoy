#!/bin/bash
# macOS, Unity 6.3, standalone CLI. Use a closed checkout.
set -euo pipefail
cd "$(dirname "$0")/../.."
out="$PWD/Builds/Arena"
cli="${UNITY_CLI:-unity}"
mkdir -p "$out"
if [[ -e Temp/UnityLockfile ]]; then
  echo "Use a closed worktree for batch checks." >&2
  exit 1
fi
run_editor() {
  "$cli" run . --timeout 900 --no-tail --log-file "$out/$1.log" -- -nographics -executeMethod "$2"
}
run_editor checks SpatialChecks.Run
# Probe compilation temporarily sets a separate app identity. Preserve even
# the serialization of the original settings across Unity's automatic upgrade.
settings=ProjectSettings/ProjectSettings.asset
backup="$(mktemp "$out/player-settings.XXXXXX")"
cp -p "$settings" "$backup"
restore_settings() {
  mv "$backup" "$settings"
}
trap restore_settings EXIT
run_editor probe-build ArenaProbeBuild.Build
restore_settings
trap - EXIT
probe="$out/Probe.app/Contents/MacOS/ZombtoyArenaProbe"
for seed in 623 18 1; do
  ARENA_SPLIT=1 ARENA_SEED="$seed" ARENA_OUTPUT="$out/split-$seed.txt" \
    "$probe" -batchmode -nographics -logFile "$out/split-$seed.log"
  cat "$out/split-$seed.txt"
  echo
done
ARENA_TRACE=1 ARENA_SEED=623 ARENA_OUTPUT="$out/trace.json" \
  "$probe" -batchmode -nographics -logFile "$out/trace.log"
for seed in 623 624 625; do
  for mode in fixed spatial; do
    set --
    if [[ "$mode" == fixed ]]; then set -- -fixedArena; fi
    ARENA_SPLIT=0 ARENA_SEED="$seed" ARENA_OUTPUT="$out/$mode-$seed.json" \
      "$probe" -batchmode -nographics -logFile "$out/$mode-$seed.log" "$@"
  done
done
echo "Arena reports saved to $out"
