using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace QuickCookbook
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> ShowUnlearned;
        internal static ConfigEntry<bool> LearnOnQuickCook;
        internal static ConfigEntry<string> NewRecipeTag;
        internal static ConfigEntry<bool> PanelOnLeft;
        internal static ConfigEntry<float> PanelWidth;
        internal static ConfigEntry<float> PanelOffsetX;
        internal static ConfigEntry<float> PanelOffsetY;
        internal static ConfigEntry<bool> DumpUi;

        private void Awake()
        {
            Log = Logger;

            ShowUnlearned = Config.Bind("Recipes", "ShowUnlearnedRecipes", true,
                "List every cooking recipe in the station, not only the ones you have learned (like the external Interactive Cookbook).");
            LearnOnQuickCook = Config.Bind("Recipes", "LearnOnQuickCook", true,
                "Cooking an unlearned recipe from the list teaches it, exactly like cooking it by hand in the grid does.");
            NewRecipeTag = Config.Bind("Recipes", "UnlearnedTag", "",
                "Small tag shown next to recipes you have not learned yet. Empty = default (\"new\", follows the game language), \"-\" = no tag.");

            PanelOnLeft = Config.Bind("Panel", "OnLeft", true, "Place the cookbook panel on the left of the recipe list (false = right).");
            PanelWidth = Config.Bind("Panel", "Width", 300f, "Panel width in UI units.");
            PanelOffsetX = Config.Bind("Panel", "OffsetX", 0f, "Extra horizontal offset.");
            PanelOffsetY = Config.Bind("Panel", "OffsetY", 0f, "Extra vertical offset.");

            DumpUi = Config.Bind("Debug", "DumpCraftUiOnce", false,
                "Write the cooking UI hierarchy and a screenshot to BepInEx/QuickCookbook-dump the first time a station opens.");

            new Harmony(PluginInfo.Guid).PatchAll(typeof(Plugin).Assembly);
            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded");
        }
    }
}
