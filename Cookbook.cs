using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Gameplay;

namespace QuickCookbook
{
    /// Where the "what I have" counts come from.
    internal enum Source { Inventory, Picked }

    /// How strict the recipe filter is.
    internal enum Level { Ready, Almost, Uses }

    internal struct Match
    {
        public int MissingUnits;
        public int MissingTypes;
        public int UsedTypes;
        public bool Ready => MissingUnits == 0;
    }

    /// Shared filter state + recipe maths. Pure logic, no UI.
    internal static class Cookbook
    {
        public static Source Source = Source.Inventory;
        public static Level Level = Level.Ready;
        public static readonly Dictionary<ItemId, int> Picked = new Dictionary<ItemId, int>();

        private static readonly Dictionary<ItemId, int> invSnapshot = new Dictionary<ItemId, int>();
        private static List<ItemId> ingredientCache;

        public static List<RecipeData> CookingRecipes =>
            StaticInstance<AsyncAssetLoading>.Instance.recipeDatabase.cookingRecipes;

        public static bool IsCookingStation(CraftingStation st) =>
            st != null && st.craftingType != CraftingType.Enchantments;

        /// The item behind an id, or null. The game's item database has empty slots (removed items)
        /// that some recipes still point to, and GetAsset() returns null for those.
        public static ItemDefinition Def(ItemId id)
        {
            if (!id.IsValid) return null;
            try { return id.GetAsset(); }
            catch { return null; }
        }

        public static string Name(ItemId id)
        {
            var d = Def(id);
            return d != null ? d.LocalizedDisplayName ?? d.name : "";
        }

        /// A recipe the cookbook can show and cook: craftable, and every item in it still exists.
        public static bool IsUsable(RecipeData r)
        {
            if (!r.canBeCrafted || r.itemsNeeded == null || Def(r.createsItem) == null) return false;
            foreach (var ing in r.itemsNeeded)
                if (Def(ing.item) == null) return false;
            return true;
        }

        /// Every distinct item used as an ingredient in a usable cooking recipe, sorted by localized name.
        public static List<ItemId> AllIngredients()
        {
            if (ingredientCache != null) return ingredientCache;
            var set = new HashSet<ItemId>();
            foreach (var r in CookingRecipes)
                if (IsUsable(r))
                    foreach (var ing in r.itemsNeeded)
                        set.Add(ing.item);
            var list = new List<ItemId>(set);
            var names = new Dictionary<ItemId, string>();
            foreach (var id in list) names[id] = Name(id);
            list.Sort((a, b) => string.Compare(names[a], names[b], System.StringComparison.CurrentCultureIgnoreCase));
            ingredientCache = list;
            return ingredientCache;
        }

        public static void InvalidateLocalization() => ingredientCache = null;

        /// Re-read the backpack (+ items already dropped in the station grid).
        public static void SnapshotInventory()
        {
            invSnapshot.Clear();
            var ui = StaticInstance<UIManager>.Instance;
            var bag = ui != null ? ui.PlayerBackpackGrid : null;
            if (bag == null) return;
            var station = ui.ServiceStationGrid;
            foreach (var id in AllIngredients())
            {
                int n = bag.ItemCount(id);
                if (station != null) n += station.ItemCount(id);
                if (n > 0) invSnapshot[id] = n;
            }
        }

        public static int InventoryCount(ItemId id) => invSnapshot.TryGetValue(id, out var n) ? n : 0;
        public static int PickedCount(ItemId id) => Picked.TryGetValue(id, out var n) ? n : 0;
        public static int Have(ItemId id) => Source == Source.Inventory ? InventoryCount(id) : PickedCount(id);

        public static void AddPicked(ItemId id, int delta)
        {
            int n = PickedCount(id) + delta;
            if (n <= 0) Picked.Remove(id); else Picked[id] = n;
        }

        public static Match Evaluate(RecipeData r)
        {
            var m = new Match();
            foreach (var ing in r.itemsNeeded)
            {
                int have = Have(ing.item);
                if (have > 0) m.UsedTypes++;
                if (have < ing.quantity)
                {
                    m.MissingTypes++;
                    m.MissingUnits += ing.quantity - have;
                }
            }
            return m;
        }

        public static bool Passes(Match m)
        {
            switch (Level)
            {
                case Level.Ready: return m.Ready;
                case Level.Almost: return m.MissingTypes <= 1;
                default: return m.UsedTypes > 0;
            }
        }

        /// Lower is better: cookable first, then closest, then most of my stuff used.
        public static int Score(Match m) => m.MissingUnits * 100 - m.UsedTypes;
    }
}
