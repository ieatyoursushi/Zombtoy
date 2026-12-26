#!/usr/bin/env bash
set -euo pipefail
source "$(dirname "$0")/unity-batch.sh"
dest=Builds/Beta20
mkdir -p "$dest"
if [ -e Temp/UnityLockfile ]; then
    # Use the existing Editor without closing any open scene or forcing a save.
    state=$(unity command --project-path "$PWD" editor status)
    if ! grep -q '^playMode: stopped' <<< "$state" || ! grep -q '^sceneDirty: false' <<< "$state"; then
        echo "Save open scene edits and leave Play Mode before exporting." >&2
        exit 1
    fi
    queue=$(unity command --project-path "$PWD" build run --target WebGL --confirm true --output-path "$dest/WebGL")
    echo "$queue"
    id=$(awk '/^buildId:/ {print $2}' <<< "$queue")
    test -n "$id"
    python3 - "$id" "$dest" <<'END_REPORT'
import json, pathlib, sys, time
build_id, folder = sys.argv[1:]
report = pathlib.Path('Temp/pipeline_build_report.json')
for _ in range(1800):
    try:
        data = json.loads(report.read_text())
    except (FileNotFoundError, json.JSONDecodeError):
        data = {}
    if data.get('buildId') == build_id and data.get('status') in ('completed','failed','cancelled'):
        (pathlib.Path(folder)/'build-report.json').write_text(json.dumps(data,indent=2))
        if data.get('result') != 'Succeeded' or data.get('platform') != 'WebGL':
            raise SystemExit(str(data.get('errors') or data.get('result')))
        print('WebGL export finished',data.get('totalSizeBytes'),'bytes')
        break
    time.sleep(1)
else:
    raise SystemExit('No final Unity build report for '+build_id)
END_REPORT
else
    run_editor WebBeta.Build "$PWD/$dest/build.log" '[Beta] WebGL ready' -quit -buildTarget WebGL
fi
python3 DevTools/web/package_webgl.py "$dest/WebGL"
