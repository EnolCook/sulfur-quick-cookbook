"""Build the mod in Release and pack it for each mod site.

    python publish/package.py                 # every site that has a folder in publish/
    python publish/package.py thunderstore    # one site

The mod itself is site-neutral: version in the .csproj, README.md, CHANGELOG.md, assets/icon.png.
Each publish/<site>/ folder only holds what that site needs on top (Thunderstore: manifest.json).
Packages land in dist/<site>/. To add a site, add publish/<site>/ and a pack_<site>() function here.
"""
import json
import re
import struct
import subprocess
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PUBLISH = ROOT / "publish"
DIST = ROOT / "dist"


def fail(msg):
    sys.exit("ERROR: " + msg)


def png_size(path):
    with open(path, "rb") as f:
        head = f.read(24)
    if head[:8] != b"\x89PNG\r\n\x1a\n":
        fail(f"{path} is not a PNG")
    return struct.unpack(">II", head[16:24])


class Mod:
    """What every site gets: the built DLL, the version, the readme, the changelog and the icon."""

    def __init__(self):
        self.proj = next(ROOT.glob("*.csproj"))
        m = re.search(r"<Version>(\d+\.\d+\.\d+)</Version>", self.proj.read_text(encoding="utf-8"))
        if not m:
            fail(f"{self.proj.name} has no <Version>Major.Minor.Patch</Version>")
        self.version = m.group(1)
        self.icon = ROOT / "assets" / "icon.png"
        self.changelog = (ROOT / "CHANGELOG.md").read_text(encoding="utf-8")
        if f"## {self.version}" not in self.changelog:
            fail(f"CHANGELOG.md has no '## {self.version}' entry")
        if not self.icon.is_file():
            fail("assets/icon.png is missing")
        self.dll = None

    def readme(self):
        """README.md without the parts only meant for the repository page."""
        text = (ROOT / "README.md").read_text(encoding="utf-8")
        text = re.sub(r"<!-- repo-only -->.*?<!-- /repo-only -->\n*", "", text, flags=re.S)
        return text

    def build(self):
        r = subprocess.run(["dotnet", "build", str(self.proj), "-c", "Release", "-nologo", "-v", "q"],
                           capture_output=True, text=True)
        if r.returncode != 0:
            print(r.stdout[-4000:], r.stderr[-2000:])
            fail("build failed")
        self.dll = ROOT / "bin" / "Release" / f"{self.proj.stem}.dll"
        if not self.dll.is_file():
            fail(f"{self.dll} not found after build")


def pack_thunderstore(mod, site_dir):
    """Zip root: manifest.json, README.md, CHANGELOG.md, icon.png and the DLL (what Thunderstore and Gale expect)."""
    m = json.loads((site_dir / "manifest.json").read_text(encoding="utf-8"))
    m = {"name": m["name"], "version_number": mod.version, **{k: v for k, v in m.items() if k != "name"}}
    for key in ("website_url", "description", "dependencies"):
        if key not in m:
            fail(f"thunderstore: manifest has no '{key}'")
    if not re.fullmatch(r"[A-Za-z0-9_]+", m["name"]):
        fail("thunderstore: name may only use letters, digits and _")
    if len(m["description"]) > 250:
        fail(f"thunderstore: description is {len(m['description'])} chars (max 250)")
    for dep in m["dependencies"]:
        if not re.fullmatch(r"[A-Za-z0-9_]+-[A-Za-z0-9_]+-\d+\.\d+\.\d+", dep):
            fail(f"thunderstore: bad dependency string '{dep}'")
    if png_size(mod.icon) != (256, 256):
        fail("thunderstore: icon must be 256x256")

    out = DIST / "thunderstore" / f"{m['name']}-{mod.version}.zip"
    out.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
        z.writestr("manifest.json", json.dumps(m, indent=2) + "\n")
        z.writestr("README.md", mod.readme())
        z.writestr("CHANGELOG.md", mod.changelog)
        z.write(mod.icon, "icon.png")
        # BepInEx layout from the Thunderstore wiki ("packaging your mods"): the plugin goes in plugins/,
        # which the mod manager installs to BepInEx/plugins/<Team>-<Package>/.
        z.write(mod.dll, "plugins/" + mod.dll.name)
    return out


SITES = {"thunderstore": pack_thunderstore}


if __name__ == "__main__":
    wanted = sys.argv[1:] or sorted(p.name for p in PUBLISH.iterdir() if p.is_dir())
    for site in wanted:
        if site not in SITES or not (PUBLISH / site).is_dir():
            fail(f"unknown site '{site}' (known: {', '.join(SITES)})")
    mod = Mod()
    mod.build()
    for site in wanted:
        out = SITES[site](mod, PUBLISH / site)
        print(f"{out.relative_to(ROOT)}  ({out.stat().st_size // 1024} KB)")
