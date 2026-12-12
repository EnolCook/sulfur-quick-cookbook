<!-- repo-only -->
<p align="center"><img src="assets/icon.png" width="160" alt="Quick Cookbook icon"></p>
<!-- /repo-only -->

# Quick Cookbook

Turns the cooking station into a full cookbook, right inside the game's own cooking menu. No alt-tab to the wiki, no overlay window.

## Features

- **Every recipe in the station list.** Vanilla only lists recipes you have already learned. Quick Cookbook lists all cooking recipes and tags the ones you don't know yet with **new**. You can turn this off if you prefer to discover them yourself.
- **Cookbook panel** right of the cooking grid:
  - **Backpack**: looks at what you are carrying right now.
  - **Picked**: an ingredient grid (what you have comes first) where you choose ingredients by hand (left-click +1, right-click -1). Use it to plan what to loot, or to see what a single ingredient is good for.
  - **All** / **Ready** / **1 missing** / **Uses**: every recipe, what you can cook now, what is one ingredient away, or every recipe that uses your ingredients.
  - Best matches come first, with a count of the recipes shown.
  - Hover an ingredient to see its name and how many you carry or have picked.
- **Quick cook.** Click a cookable recipe variant: the ingredients are taken from your backpack and the dish lands in your backpack. No dragging items into the grid, no Cook then Retrieve.
- **Learning stays consistent.** Quick cooking a recipe you didn't know teaches it, exactly like cooking it by hand does.
- The panel uses the game's font and colours, follows the game language (English and French for now) and refreshes as your backpack changes.

With the defaults (Backpack + Ready), the recipe list behaves like vanilla, except that it also includes unlearned recipes. Pick **All** (or untick the station's "craftable only" toggle) to browse everything.

## Configuration

`BepInEx/config/enol.sulfur.quickcookbook.cfg` (or Gale's config editor):

| Setting | Default | |
|---|---|---|
| Recipes / ShowUnlearnedRecipes | `true` | List recipes you have not learned yet. |
| Recipes / LearnOnQuickCook | `true` | Quick cooking an unknown recipe teaches it. |
| Recipes / UnlearnedTag | *(empty)* | Tag next to unknown recipes. Empty = "new" in the game language, `-` = no tag. |
| Panel / OffsetX, OffsetY | `0`, `0` | Nudge the panel if another mod or a different resolution puts something in its way. |
| Debug / DumpCraftUiOnce | `false` | Writes the cooking UI layout and a screenshot to `BepInEx/QuickCookbook-dump` (for bug reports). |

## Install

With a mod manager (Gale, r2modman…), install it from the mod's page. By hand: put `QuickCookbook.dll` in `BepInEx/plugins/` on top of BepInEx 5 (BepInExPack 5.4.2305).

## Compatibility

- Standalone, no other mod required. Made to sit alongside other mods, including [Improvised Ammo](https://github.com/EnolCook/sulfur-improvised-ammo).
- Only touches cooking stations. Enchanting stations are left alone.
- Mouse only for the panel for now; gamepad navigation of the vanilla list still works.

## Credits

Inspired by [SULFUR Interactive Cookbook](https://github.com/SnailMango/sulfur-interactive-cookbook) by SnailMango, an external overlay app. This mod reads the recipes from the game itself and doesn't use the app's code or data.

Unofficial fan mod, not affiliated with Perfect Random.

<!-- repo-only -->
## Building

See [docs/BUILDING.md](docs/BUILDING.md). Technical notes: [docs/NOTES.md](docs/NOTES.md).

## License

MIT. Unofficial fan mod, not affiliated with Perfect Random. Game names and art belong to their owners.
<!-- /repo-only -->
