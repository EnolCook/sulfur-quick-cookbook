"""Build the mod in Release and pack a Thunderstore-ready zip into dist/.

    python scripts/package.py

The zip root holds manifest.json, README.md, CHANGELOG.md, icon.png and the plugin DLL,
which is what Thunderstore and Gale expect. Upload it on thunderstore.io (SULFUR community),
or import it in Gale (Import > Local mod) to test the exact package.
"""
import json
import re
import struct
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DIST = ROOT / "dist"
REQUIRED = ["manifest.json", "README.md", "CHANGELOG.md", "icon.png"]


def fail(msg):
    sys.exit("ERROR: " + msg)


def png_size(path):
    with open(path, "rb") as f:
        head = f.read(24)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        fail(f"{path} is not a PNG")
    return struct.unpack(">II", head[16:24])


def validate(mod_dir, ts):
    for name in REQUIRED:
        if not (ts / name).is_file():
            fail(f" missing thunderstore/{name}")
    m = json.loads((ts / "manifest.json").read_text(encoding="utf-8"))
    for key in ("name", "version_number", "website_url", "description", "dependencies"):
        if key not in m:
            fail(f" manifest has no '{key}'")
    if not re.fullmatch(r"[A-Za-z0-9_]+", m["name"]):
        fail(f" name may only use letters, digits and _")
    if not re.fullmatch(r"\d+\.\d+\.\d+", m["version_number"]):
        fail(f" version must be Major.Minor.Patch")
    if len(m["description"]) > 250:
        fail(f" description is {len(m['description'])} chars (max 250)")
    for dep in m["dependencies"]:
        if not re.fullmatch(r"[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+", dep):
            fail(f" bad dependency string '{dep}'")
    if png_size(ts / "icon.png") != (256, 256):
        fail(f" icon.png must be 256x256")
    if f"## {m['version_number']}" not in (ts / "CHANGELOG.md").read_text(encoding="utf-8"):
        fail(f" CHANGELOG.md has no '## {m['version_number']}' entry")
    return m


def build(mod_dir):
    proj = next(mod_dir.glob("*.csproj"))
    r = subprocess.run(["dotnet", "build", str(proj), "-c", "Release", "-nologo", "-v", "q"],
                       capture_output=True, text=True)
    if r.returncode != 0:
        print(r.stdout[-4000:], r.stderr[-2000:])
        fail(f"build failed for {mod_dir.name}")
    dll = mod_dir / "bin" / "Release" / f"{proj.stem}.dll"
    if not dll.is_file():
        fail(f"{dll} not found after build")
    return dll


def pack(mod_dir):
    ts = mod_dir / "thunderstore"
    m = validate(mod_dir, ts)
    dll = build(mod_dir)
    DIST.mkdir(exist_ok=True)
    out = DIST / f"{m['name']}-{m['version_number']}.zip"
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        for name in REQUIRED:
            z.write(ts / name, name)
        z.write(dll, dll.name)
    print(f"{out.relative_to(ROOT)}  ({out.stat().st_size // 1024} KB)")


if __name__ == "__main__":
    pack(ROOT)
