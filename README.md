<img src="thunderstore/icon.png" width="128" align="right" alt="Quick Cookbook icon">

# Quick Cookbook

A [BepInEx](https://github.com/BepInEx/BepInEx) mod for [SULFUR](https://store.steampowered.com/app/2124120/) that turns the cooking station into a full cookbook: every recipe, filters by backpack or hand-picked ingredients, best matches first, and one-click quick cook. It uses the game's own UI.

The player-facing description, settings and credits are in [thunderstore/README.md](thunderstore/README.md), which is also the mod page on Thunderstore.

## Install

With a mod manager (Gale, r2modman), install it from Thunderstore. To install by hand, put `QuickCookbook.dll` in `BepInEx/plugins/` on top of BepInExPack 5.4.2305.

## Build

Requirements: .NET SDK 6+ and SULFUR installed. BepInEx is taken from a Gale profile.

```
dotnet build                     # Debug: also copies the DLL to <BepInEx>/plugins/Quick_Cookbook-dev
dotnet build -p:NoDeploy=true    # build only
python scripts/package.py        # Release build + Thunderstore zip in dist/
```

Paths default to Steam's SULFUR folder and Gale's Default profile. Override them with `-p:SulfurDir=...` and `-p:BepInExDir=...`.

- The version lives in `thunderstore/manifest.json` only. The build feeds it to the assembly and to the generated `PluginInfo` class.
- `scripts/make_icons.py` rebuilds the icon from the game's own sprites (`pip install UnityPy pillow`).

Technical notes: [docs/NOTES.md](docs/NOTES.md).

## License

MIT. Unofficial fan mod, not affiliated with Perfect Random. Game names and art belong to their owners.
