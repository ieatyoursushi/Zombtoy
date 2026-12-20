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
# Keep the original M6.4 output paths for comparison tools.
for layout in original open cover; do
  set --
  case "$layout" in
    original) set -- -originalArena; dir="$out" ;;
    open) dir="$out/open" ;;
    cover) set -- -coverArena; dir="$out/cover" ;;
  esac
  mkdir -p "$dir"
  if [[ "$layout" != original ]]; then
    ARENA_TRAVERSAL=1 ARENA_OUTPUT="$dir/walk.txt" \
      "$probe" -batchmode -nographics -logFile "$dir/walk.log" "$@"
    cat "$dir/walk.txt"
    echo
  fi
  for seed in 623 18 1; do
    ARENA_SPLIT=1 ARENA_SEED="$seed" ARENA_OUTPUT="$dir/split-$seed.txt" \
      "$probe" -batchmode -nographics -logFile "$dir/split-$seed.log" "$@"
    cat "$dir/split-$seed.txt"
    echo
  done
  ARENA_TRACE=1 ARENA_SEED=623 ARENA_OUTPUT="$dir/trace.json" \
    "$probe" -batchmode -nographics -logFile "$dir/trace.log" "$@"
  for seed in 623 624 625; do
    ARENA_SEED="$seed" ARENA_OUTPUT="$dir/spatial-$seed.json" \
      "$probe" -batchmode -nographics -logFile "$dir/spatial-$seed.log" "$@"
    if [[ "$layout" == original ]]; then
      ARENA_SEED="$seed" ARENA_OUTPUT="$dir/fixed-$seed.json" \
        "$probe" -batchmode -nographics -logFile "$dir/fixed-$seed.log" "$@" -fixedArena
    fi
  done
done
python3 - "$out" <<'PY'
import json, pathlib, sys
root = pathlib.Path(sys.argv[1])
areas = []
for folder, name in [("", "Original"), ("open", "MostlyOpen"), ("cover", "DistributedCover")]:
    for seed in (623, 624, 625):
        report = json.loads((root / folder / f"spatial-{seed}.json").read_text())
        area = report["area"]
        if report["layout"] != name or abs(area - (1853.76 if not folder else 3707.52)) > (0.1 if not folder else 185.376):
            raise SystemExit(f"Wrong layout or area: {name} {area}")
        if folder:
            areas.append(area)
        print(name, seed, round(area, 2), len(report["arrivals"]), report["medianMs"], report["p95Ms"])
if max(areas) - min(areas) > 185.376:
    raise SystemExit("Layouts differ by more than 5% of target")
PY
echo "Arena reports saved to $out"
