# Building

Requirements: .NET SDK 6+ and SULFUR installed. BepInEx is taken from a Gale profile.

```
dotnet build                     # Debug: also copies the DLL to <BepInEx>/plugins/QuickCookbook-dev
dotnet build -p:NoDeploy=true    # build only
python publish/package.py        # Release build + one package per mod site in dist/<site>/
```

Paths default to Steam's SULFUR folder and Gale's Default profile. Override them with `-p:SulfurDir=...` and `-p:BepInExDir=...`.

## Layout

The mod itself doesn't depend on any mod site:

- the code, with the version in `QuickCookbook.csproj` (`<Version>`), which also feeds the generated `PluginInfo` class;
- `README.md`, the mod page text. Blocks between `<!-- repo-only -->` and `<!-- /repo-only -->` only show on GitHub and are left out of packages;
- `CHANGELOG.md`, with a `## <version>` entry per release;
- `assets/icon.png` (256×256), rebuilt from the game's own sprites by `scripts/make_icons.py` (`pip install UnityPy pillow`).

`publish/<site>/` holds only what a site needs on top of that, and `publish/package.py` assembles the package:

- `publish/thunderstore/manifest.json`: package name, description (250 chars max), website and dependencies. The version is added when packing.

To add a site, create `publish/<site>/` and a `pack_<site>()` function in `publish/package.py`.

## Release

1. Bump `<Version>` in `QuickCookbook.csproj` and add the `CHANGELOG.md` entry.
2. `python publish/package.py`.
3. Test the exact package: Gale > Import > Local mod with `dist/thunderstore/*.zip` (remove the `-dev` folder first so the mod isn't loaded twice).
4. Upload it on the site.
