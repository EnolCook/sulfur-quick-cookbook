using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Gameplay;
using UnityEngine;
using Object = UnityEngine.Object;

namespace QuickCookbook
{
    /// Every patch here falls back to the game's own code if anything goes wrong:
    /// the cooking station must keep working even if the cookbook can't.
    [HarmonyPatch(typeof(CraftingStation))]
    internal static class CraftingStationPatches
    {
        private static readonly HashSet<string> reported = new HashSet<string>();

        internal static void Report(string where, Exception e)
        {
            if (reported.Add(where + e.GetType().Name))
                Plugin.Log.LogError($"{where} failed, using the game's own behaviour instead: {e}");
        }

        /// Same as vanilla PopulateRecipesMenu, but unlearned cooking recipes can be listed too,
        /// and recipes pointing to items missing from the game are skipped.
        [HarmonyPrefix]
        [HarmonyPatch(nameof(CraftingStation.PopulateRecipesMenu))]
        private static bool PopulateRecipesMenu(CraftingStation __instance)
        {
            if (!Cookbook.IsCookingStation(__instance) || !Plugin.ShowUnlearned.Value)
                return true;
            try
            {
                var st = __instance;
                foreach (Transform t in st.craftInventory.RecipeScrollViewContent)
                    Object.Destroy(t.gameObject);

                st.recipesByProduct.Clear();
                foreach (var recipe in st.GetAvailableRecipes())
                {
                    if (!Cookbook.IsUsable(recipe)) continue;
                    st.recipesByProduct.TryAdd(recipe.createsItem, new List<RecipeData>());
                    var list = st.recipesByProduct[recipe.createsItem];
                    if (!list.Contains(recipe)) list.Add(recipe);
                }

                st.recipeListItems.Clear();
                foreach (var key in st.recipesByProduct.Keys)
                {
                    var item = Object.Instantiate(st.craftInventory.RecipeListItem, st.craftInventory.RecipeScrollViewContent)
                        .GetComponent<RecipeListItem>();
                    item.SetToProduct(Cookbook.Def(key), st);
                    st.recipeListItems.Add(item);
                }

                st.SetChosenProduct(st.lastShownProduct);
                st.craftInventory.RecipeMenusContainer.gameObject.SetActive(true);
                st.UpdateNothingFoundText();
                st.SyncHeaders();
                st.ToggleCraftable(st.ShowCraftable);
                return false;
            }
            catch (Exception e)
            {
                Report("Recipe list", e);
                return true;
            }
        }

        /// Vanilla shows "craftable from backpack" or "all". When the craftable filter is on,
        /// we apply the cookbook filter instead (default Backpack/Ready == vanilla behaviour)
        /// and sort the list best match first.
        [HarmonyPrefix]
        [HarmonyPatch(nameof(CraftingStation.UpdateVariantsCookableStatus))]
        private static bool UpdateVariantsCookableStatus(CraftingStation __instance, bool afterCrafting)
        {
            if (!Cookbook.IsCookingStation(__instance)) return true;
            try
            {
                Filter(__instance, afterCrafting);
                return false;
            }
            catch (Exception e)
            {
                Report("Recipe filter", e);
                return true;
            }
        }

        private static void Filter(CraftingStation st, bool afterCrafting)
        {
            Cookbook.SnapshotInventory();
            bool browseAll = !st.ShowCraftable || (Cookbook.Source == Source.Picked && Cookbook.Picked.Count == 0);

            var ranked = new List<(RecipeListItem item, int score, string name)>();
            foreach (var li in st.recipeListItems)
            {
                if (li == null) continue;
                li.Hide();
                if (li.Product == null || !st.recipesByProduct.TryGetValue(li.Product.id, out var recipes)) continue;

                int best = int.MaxValue;
                bool pass = browseAll;
                foreach (var r in recipes)
                {
                    if (!Cookbook.IsUsable(r)) continue;
                    var m = Cookbook.Evaluate(r);
                    best = Mathf.Min(best, Cookbook.Score(m));
                    if (!pass && Cookbook.Passes(m)) pass = true;
                }
                if (pass) ranked.Add((li, browseAll ? 0 : best, li.Product.LocalizedDisplayName ?? ""));
            }

            ranked.Sort((a, b) => a.score != b.score ? a.score.CompareTo(b.score)
                : string.Compare(a.name, b.name, StringComparison.CurrentCultureIgnoreCase));

            for (int i = 0; i < ranked.Count; i++)
            {
                var li = ranked[i].item;
                li.transform.SetSiblingIndex(i);
                li.Show();
                TagUnlearned(st, li);
            }

            foreach (var v in st.variants) if (v != null) v.UpdateCanCook();
            if (afterCrafting) st.SetLastChosenProduct();
            st.UpdateNothingFoundText();
            if (CookbookPanel.Instance != null) CookbookPanel.Instance.Refresh(ranked.Count);
        }

        private static void TagUnlearned(CraftingStation st, RecipeListItem li)
        {
            string tag = string.IsNullOrEmpty(Plugin.NewRecipeTag.Value) ? L.Get("tag.new") : Plugin.NewRecipeTag.Value;
            if (tag == "-" || li.productName == null) return;
            if (st.recipesByProduct[li.Product.id].Any(r => r.IsLearned)) return;
            li.productName.text = li.Product.LocalizedDisplayName +
                $" <size=70%><color=#FAA940>{tag}</color></size>";
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(CraftingStation.UIOnEnter))]
        private static void UIOnEnter(CraftingStation __instance)
        {
            try
            {
                if (!Cookbook.IsCookingStation(__instance))
                {
                    CookbookPanel.Close();
                    return;
                }
                CookbookPanel.Open(__instance);
                if (Plugin.DumpUi.Value) UiDump.RunOnce(__instance);
            }
            catch (Exception e)
            {
                Report("Cookbook panel", e);
                CookbookPanel.Discard();
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(CraftingStation.UIOnExit))]
        private static void UIOnExit(CraftingStation __instance)
        {
            CookbookPanel.Close();
        }
    }

    [HarmonyPatch(typeof(RecipeListItemVariant), nameof(RecipeListItemVariant.CookItem))]
    internal static class QuickCookPatch
    {
        /// Clicking a variant already cooks straight from the backpack into the backpack (vanilla).
        /// Vanilla never needed to teach the recipe there since only learned ones were listed.
        private static void Prefix(RecipeListItemVariant __instance, out bool __state)
        {
            __state = __instance.HasIngredients; // CookItem bails out silently when something vanished
        }

        private static void Postfix(RecipeListItemVariant __instance, bool __state)
        {
            try
            {
                var recipe = __instance.thisRecipe;
                if (!__state || !Plugin.LearnOnQuickCook.Value || recipe.IsLearned) return;
                recipe.Learn(); // fires onRecipeLearned -> the station rebuilds its list
                if (__instance.myStation != null) __instance.myStation.SetLastChosenProduct();
            }
            catch (Exception e)
            {
                CraftingStationPatches.Report("Learn on quick cook", e);
            }
        }
    }
}
