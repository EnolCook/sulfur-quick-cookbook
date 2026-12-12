using System.Collections.Generic;
using I2.Loc;

namespace QuickCookbook
{
    /// Tiny EN/FR string table that follows the game's language (falls back to English).
    internal static class L
    {
        private static bool French
        {
            get
            {
                var lang = LocalizationManager.CurrentLanguage ?? "";
                return lang.StartsWith("French") || lang.StartsWith("Fran");
            }
        }

        public static string Get(string key)
        {
            if (!Strings.TryGetValue(key, out var pair)) return key;
            return French && pair.fr != null ? pair.fr : pair.en;
        }

        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        private static readonly Dictionary<string, (string en, string fr)> Strings = new Dictionary<string, (string en, string fr)>
        {
            ["title"] = ("COOKBOOK", "RECETTES"),
            ["src.bag"] = ("Backpack", "Sac"),
            ["src.picked"] = ("Picked", "Choisis"),
            ["lbl.source"] = ("Ingredients", "Ingrédients"),
            ["lbl.show"] = ("Show", "Afficher"),
            ["lvl.all"] = ("All", "Toutes"),
            ["count"] = ("{0} recipes", "{0} recettes"),
            ["hover.counts"] = ("bag {0} · picked {1}", "sac {0} · choisis {1}"),
            ["lvl.ready"] = ("Ready", "Prêtes"),
            ["lvl.almost"] = ("1 missing", "1 manquant"),
            ["lvl.uses"] = ("Uses", "Utilise"),
            ["clear"] = ("Clear picked", "Vider la sélection"),
            ["hint.bag"] = ("Using your backpack. Click an ingredient to pick by hand.", "Ingrédients du sac. Clique un ingrédient pour choisir à la main."),
            ["hint.empty"] = ("Pick ingredients: left-click +1, right-click -1.", "Choisis des ingrédients : clic gauche +1, clic droit -1."),
            ["hint.picked"] = ("Hand-picked ingredients. Recipes you can really cook stay bright.", "Ingrédients choisis. Les recettes vraiment cuisinables restent claires."),
            ["tag.new"] = ("new", "nouveau"),
        };
    }
}
