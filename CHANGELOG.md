# Changelog

## 0.2.1

The ingredient picker lists what you have first: in Backpack mode the ingredients you carry, in Picked mode your picks then what you carry. The rest follows in alphabetical order.

## 0.2.0

- Fixed: the cookbook panel could fail to build (the game keeps a few recipes that point to removed items), which left a dead, half-drawn box in the middle of the screen and filled the log with errors. Recipes with missing items are now skipped, and every cookbook patch falls back to the game's own behaviour if something goes wrong.
- The panel now sits in the free space right of the cooking grid, sized to fit, in the station's own style (yellow lines and headers, filled active buttons).
- New "All" filter next to Ready / 1 missing / Uses, and a recipe counter.
- Hovering an ingredient shows its name and how many you carry / have picked.
- Removed the Panel / OnLeft and Width settings (placement is automatic now).

## 0.1.0

First release. All cooking recipes in the station list, cookbook panel (backpack or hand-picked ingredients, ready / one missing / uses), sorted results, one-click quick cook that also teaches unknown recipes, English and French.
