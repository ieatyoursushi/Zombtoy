#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "${BASH_SOURCE[0]}")/unity-batch.sh"
out="$PWD/Builds/Testing"
probe="$out/Probe.app/Contents/MacOS/ZombtoyTestingProbe"
mkdir -p "$out"
case "${1:-}" in
  '')
    if [ -e Temp/UnityLockfile ]; then echo "Close this checkout's Editor first." >&2; exit 1; fi
    settings=ProjectSettings/ProjectSettings.asset
    backup=$(mktemp "$out/player-settings.XXXXXX")
    cp -p "$settings" "$backup"
    trap 'mv "$backup" "$settings"' EXIT
    run_editor ArenaProbeBuild.BuildTesting "$out/build.log" 'Build Finished, Result: Success' -nographics -quit
    mv "$backup" "$settings"
    trap - EXIT ;;
  --reuse) ;;
  *) echo 'Usage: ./zt testing [--reuse]' >&2; exit 2 ;;
esac
if [ ! -x "$probe" ]; then echo "Build the probe with ./zt testing" >&2; exit 1; fi
export TESTING_OUTPUT="$out"
run_test() {
  local name=$1
  shift
  echo "Testing $name · $TESTING_OUTPUT"
  if ! "$probe" -logFile "$TESTING_OUTPUT/$name.log" "$@" >/dev/null; then
    grep -E 'Exception:|Error:|failed' "$TESTING_OUTPUT/$name.log" | tail -10 | cut -c1-200 >&2 || true
    exit 1
  fi
}
unset TESTING_RESTART TESTING_GLOW TESTING_PAIR
for variant in instant glow; do
  export TESTING_OUTPUT="$out/$variant"
  mkdir -p "$TESTING_OUTPUT"
  if [ "$variant" = glow ]; then export TESTING_GLOW=1; fi
  run_test matrix -batchmode -screen-width 640 -screen-height 360
  grep -F '[Full room]' "$TESTING_OUTPUT/matrix.log"
  grep -F '[Game Testing] PASS 8' "$TESTING_OUTPUT/matrix.log"
  # Keep the full menu/replay series. Only its first opening has no scene
  # history. Reproduce the other seven under the same fresh-start condition.
  for pair in 1 2 3 4 5 6 7; do
    export TESTING_OUTPUT="$out/$variant/$pair"
    mkdir -p "$TESTING_OUTPUT"
    TESTING_PAIR="$pair" run_test opening -batchmode -screen-width 640 -screen-height 360
  done
done
unset TESTING_GLOW
export TESTING_OUTPUT="$out"
TESTING_RESTART=1 run_test restart -batchmode -nographics
grep -F PASS "$out/restart.txt"
python3 - "$out" <<'PY'
import json, pathlib, sys
root = pathlib.Path(sys.argv[1])
def load(variant):
    folder = root / variant
    samples, traces = [], []
    for index in range(8):
        case = folder / str(index) if index else folder
        log = case / ('opening.log' if index else 'matrix.log')
        records = (case / 'report.jsonl').read_text().splitlines()
        series = [line for line in log.read_text().splitlines() if line.startswith('[Pair]')]
        if len(records) != (1 if index else 8) or len(series) != len(records):
            raise SystemExit(f'Incomplete series in {case}')
        expected = 2 * index + (variant == 'glow')
        if not series[0].startswith(f'[Pair] {expected} '):
            raise SystemExit(f'Wrong trial in {log}')
        samples.append(json.loads(records[0]))
        traces.append(series[0].split(' ', 2)[2])
    return samples, traces
a, paths = load('instant')
b, pairs = load('glow')
for i, (instant, glow) in enumerate(zip(a,b)):
    print(instant['mode'], instant['layout'], instant['arrivals'], glow['effects'], 'pulses')
    if instant['effects'] or glow['effects'] != glow['arrivals']:
        raise SystemExit('Unexpected entrance effect count for pair ' + str(i))
    if paths[i] != pairs[i]:
        raise SystemExit('Different arrival positions or timing for pair ' + str(i))
    for key in ('mode', 'layout', 'seed', 'arrivals', 'peakLiveThreat', 'firstAttackSeconds', 'firstDamageSeconds'):
        if instant[key] != glow[key]:
            raise SystemExit('Difference in ' + key + ' for pair ' + str(i))
PY
if [ "${TESTING_CAPTURE:-0}" = 1 ]; then
  export TESTING_OUTPUT="$out/screens"
  mkdir -p "$TESTING_OUTPUT"
  run_test capture -screen-fullscreen 0 -screen-width 1280 -screen-height 720
  grep -F '[Game Testing] PASS 2' "$TESTING_OUTPUT/capture.log"
fi
