#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/unity-batch.sh"
usage() { echo 'Usage: validate-arena.sh [checks|quick|jack|policies|full] [--reuse]'; }
suite=full
case "${1:-}" in
  -h|--help) usage; exit 0 ;;
  checks|quick|jack|policies|full) suite=$1; shift ;;
esac
reuse=false
if [[ ${1:-} == --reuse && $suite != checks ]]; then reuse=true; shift; fi
if [ "$#" -ne 0 ]; then usage >&2; exit 2; fi

out="$PWD/Builds/Arena"
probe="$out/Probe.app/Contents/MacOS/ZombtoyArenaProbe"
mkdir -p "$out"
if ! "$reuse"; then
  run_editor SpatialChecks.Run "$out/checks.log" '[Spatial] PASS' -nographics -quit
  grep -F '[Arena checks] PASS' "$out/checks.log"
  grep -F '[Progression] PASS' "$out/checks.log"
  if [ "$suite" = checks ]; then exit 0; fi
  # The isolated probe changes the app identity during builds.
  settings=ProjectSettings/ProjectSettings.asset
  backup=$(mktemp "$out/player-settings.XXXXXX")
  cp -p "$settings" "$backup"
  trap 'mv "$backup" "$settings"' EXIT
  run_editor ArenaProbeBuild.Build "$out/probe-build.log" 'Build Finished, Result: Success' -nographics -quit
  mv "$backup" "$settings"
  trap - EXIT
fi
if [ ! -x "$probe" ]; then echo 'Missing probe. Run again without --reuse.' >&2; exit 1; fi
unset ARENA_JACK ARENA_SPLIT ARENA_TRACE ARENA_SCREEN ARENA_POLICY ARENA_TRAVERSAL ARENA_SEED
run_probe() {
  local report=$1 log=${1%.*}.log
  shift
  echo "Testing ${report#"$out"/}"
  : > "$report"
  if ! ARENA_OUTPUT="$report" "$probe" -batchmode -nographics -logFile "$log" "$@" >/dev/null ||
      [ ! -s "$report" ]; then
    echo "Probe failed. See $log" >&2
    grep -Ei 'Exception:|FAIL|error' "$log" | cut -c1-220 | tail -10 >&2 || true
    return 1
  fi
  if [[ $report == *.txt ]]; then cat "$report"; echo; fi
}

if [[ $suite == jack || $suite == full ]]; then
  ARENA_JACK=1 ARENA_SEED=623 run_probe "$out/jack-open.txt"
  ARENA_JACK=1 ARENA_SEED=623 run_probe "$out/jack-cover.txt" -coverArena
  if [[ ${JACK_CAPTURE:-0} == 1 ]]; then
    mkdir -p "$out/views"
    echo "Capturing Jack in $out/views"
    ARENA_JACK=1 ARENA_SEED=623 ARENA_OUTPUT="$out/views/jack" "$probe" \
      -logFile "$out/views/jack.log" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 >/dev/null
    grep -F 'PASS Jack' "$out/views/jack"
    echo
  fi
  if [ "$suite" = jack ]; then exit 0; fi
fi
if [ "$suite" = quick ]; then
  ARENA_SEED=623 run_probe "$out/quick.json"
  exit 0
fi
run_policies() {
  local dir=$1 layout=$2 mode
  shift 2
  mkdir -p "$dir"
  echo "Testing progression in $layout"
  for mode in hybrid continuous waves adaptive; do
    if [ "$mode" = hybrid ]; then
      ARENA_POLICY=1 ARENA_SEED=623 run_probe "$dir/$mode.json" "$@"
    else
      ARENA_POLICY=1 ARENA_SEED=623 run_probe "$dir/$mode.json" "$@" -progression "$mode"
    fi
  done
  python3 - "$dir" "$layout" <<'PY'
import json, pathlib, sys
costs = {}
for key, expected in zip(("hybrid", "continuous", "waves", "adaptive"),
                         ("Hybrid", "Continuous", "NumberedWaves", "Adaptive")):
    report = json.loads((pathlib.Path(sys.argv[1]) / f"{key}.json").read_text())
    if (report["mode"], report["layout"], report["seed"]) != (expected, sys.argv[2], 623):
        raise SystemExit(f"Wrong mode, layout or seed for {key}")
    costs[key] = report["crowdedCost"]
    print(f'{expected:14} {report["accepted"]:3} arrivals, {report["peakThreat"]:3} peak threat')
if costs['adaptive'] >= costs['continuous']:
    raise SystemExit('Adaptive failed to reduce committed threat after injury')
PY
}
run_policies "$out/policies" MostlyOpen
run_policies "$out/cover/policies" DistributedCover -coverArena
if [ "$suite" = policies ]; then exit 0; fi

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
    ARENA_TRAVERSAL=1 run_probe "$dir/walk.txt" "$@"
  fi
  for seed in 623 18 1; do
    ARENA_SPLIT=1 ARENA_SEED="$seed" run_probe "$dir/split-$seed.txt" "$@"
  done
  ARENA_TRACE=1 ARENA_SEED=623 run_probe "$dir/trace.json" "$@"
  for seed in 623 624 625; do
    ARENA_SEED="$seed" run_probe "$dir/spatial-$seed.json" "$@"
    if [[ "$layout" == original ]]; then
      ARENA_SEED="$seed" run_probe "$dir/fixed-$seed.json" "$@" -fixedArena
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
