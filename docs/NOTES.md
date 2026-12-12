# Technical notes

## How the game cooks

- Recipes come from `AsyncAssetLoading.recipeDatabase` (`RecipeDatabase`). It has `cookingRecipes` and `enchantmentRecipes`, both lists of `RecipeData`. Each recipe has `createsItem`, `quantityCreated` and `itemsNeeded`, an explicit list of `ItemId` + quantity. The game data has no "Any …" ingredient groups: the wiki rebuilds those, the game just keeps several recipe variants per dish.
- `CraftingStation` (cooking type) already shows a product list with a "craftable only" toggle. Clicking a variant runs `RecipeListItemVariant.CookItem`, which takes the ingredients from the backpack and puts the dish in the backpack. Vanilla only lists **learned** recipes (`PlayerProgress` / `SulfurSaveState.KNOWN_RECIPES`). Recipes are learned by cooking them in the grid or from `Manual_Recipe_*` items.

## What the mod patches

| Patch | Why |
|---|---|
| `CraftingStation.PopulateRecipesMenu` (prefix, replaces) | Same as vanilla but can include unlearned recipes. A full replacement because `RecipeData.IsLearned` is tiny and may be inlined, so patching it is unreliable. |
| `CraftingStation.UpdateVariantsCookableStatus` (prefix, replaces) | When "craftable only" is on, applies the cookbook filter (source × level) and sorts by score. The default Backpack + Ready matches vanilla. |
| `CraftingStation.UIOnEnter` / `UIOnExit` (postfix) | Open and close the side panel. |
| `RecipeListItemVariant.CookItem` (prefix + postfix) | Teaches an unlearned recipe after a successful quick cook. |

The panel (`CookbookPanel`) lives under `CraftInventory.RecipeMenusContainer`, so it hides with the vanilla recipe menus. It refreshes on `ItemGrid.onContentsChanged` of the backpack, debounced to `LateUpdate`. Its colours are sampled from the game's `ItemDescriptionPanel` sprite. The `BorderSlicedNarrow` sprite is looked up at runtime.

`Debug/DumpCraftUiOnce` writes the cooking UI hierarchy and a screenshot to `BepInEx/QuickCookbook-dump/`, which helps place the panel.

## Ideas

Gamepad navigation in the panel, text search, highlighting the missing ingredient in "1 missing" mode.
