"""Update the compact map data after validate-arena.sh and the Unity plan captures."""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
rooms = []
for folder in ("", "open", "cover"):
    trial = root / "Builds/Arena" / folder
    report = json.loads((trial / "trace.json").read_text())
    trace = json.loads((trial / "trace.json.trace").read_text())
    mesh = [round(p[k], 3) for p in trace["triangles"] for k in ("x", "z")]
    assert len(mesh) == 6 * report["connectedTriangles"]
    points = [[round(a["position"][k], 2) for k in ("x", "z")] for a in report["arrivals"]]
    rooms.append(dict(area=report["area"], mesh=mesh, points=points))

target = root / "docs/architecture/m65/survey.js"
target.write_text("const survey = " + json.dumps(rooms, separators=(",", ":")) + ";\n")
