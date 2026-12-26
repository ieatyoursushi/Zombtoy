"""Package the Unity Web release for a static Netlify site. Run from the repository root."""
import gzip
import json
from pathlib import Path
import shutil
import sys
import zipfile

source = Path(sys.argv[1]) if len(sys.argv) > 1 else Path("Builds/M77/WebGL")
out = source.parent / "Zombtoy-2.0-Netlify"
if not (source / "index.html").is_file():
    raise SystemExit("Supply a completed Unity WebGL build")
out.mkdir(exist_ok=True)
build = out / "Build"
build.mkdir(exist_ok=True)
headers = ["/", "  Cache-Control: no-cache", "/index.html", "  Cache-Control: no-cache"]
files = []
config = dict(companyName="DefaultCompany", productName="zombtoy", productVersion="2.0",
              streamingAssetsUrl="StreamingAssets", autoSyncPersistentDataPath=True)
for key, suffix, mime in [
        ("loaderUrl", ".loader.js", "application/javascript"),
        ("dataUrl", ".data", "application/octet-stream"),
        ("frameworkUrl", ".framework.js", "application/javascript"),
        ("codeUrl", ".wasm", "application/wasm")]:
    matches = [p for p in (source / "Build").iterdir()
               if p.name.endswith((suffix, suffix+".gz", suffix+".unityweb"))]
    if len(matches) != 1:
        raise SystemExit(f"Expected one {suffix} in {source}/Build, got {matches}")
    src = matches[0]
    rel = "Build/" + src.name
    config[key] = rel
    shutil.copyfile(src, out / rel)
    files.append(rel)
    headers.extend(["/"+rel, "  Content-Type: "+mime, "  Cache-Control: public, max-age=0, must-revalidate"])
    with src.open("rb") as f:
        compressed = f.read(2) == b"\x1f\x8b"
    if compressed:
        headers.append("  Content-Encoding: gzip")
    with (gzip.open if compressed else open)(src, "rb") as f:
        magic = f.read(16)
        if key=="codeUrl": assert magic.startswith(b"\0asm")
        if key=="dataUrl": assert magic.startswith(b"UnityWebData")
        while f.read(1<<20): pass  # also check the gzip trailer
for src in (source / "StreamingAssets").rglob("*"):
    if src.is_file() and not src.name.startswith("."):
        rel=src.relative_to(source).as_posix()
        (out / rel).parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(src,out/rel)
        files.append(rel)
loader = config.pop("loaderUrl")
page = Path("DevTools/web/index.html").read_text().replace("@@CONFIG@@",json.dumps(config)).replace("@@LOADER@@",loader)
(out/"index.html").write_text(page)
(out/"_headers").write_text("\n".join(headers)+"\n")
shutil.copyfile("Assets/Images/image.png",out/"arena.png")
files += ["index.html", "_headers", "arena.png"]
extra = {p.relative_to(out).as_posix() for p in out.rglob("*") if p.is_file()} - set(files)
if extra: raise SystemExit(f"Use a fresh destination. Unexpected files {extra}")
bundle=out.parent/(out.name+".zip")
with zipfile.ZipFile(bundle, "w", zipfile.ZIP_STORED) as archive:
    for name in files: archive.write(out/name, name)
with zipfile.ZipFile(bundle) as archive:
    assert archive.testzip() is None
print(bundle, bundle.stat().st_size, "bytes", len(files), "files")
