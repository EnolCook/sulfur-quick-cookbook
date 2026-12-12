using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QuickCookbook
{
    /// Side panel added to the cooking station: pick the source (backpack / hand-picked ingredients),
    /// the strictness (ready / one missing / uses), and an ingredient picker grid.
    /// The recipe list itself stays the game's own list, filtered and sorted by our patches.
    internal class CookbookPanel : MonoBehaviour
    {
        public static CookbookPanel Instance;

        // Palette sampled from the game's ItemDescriptionPanel / BorderSlicedNarrow / item paper sprites.
        private static readonly Color Yellow = SulfurConstants.COLOR_SulfurYellow;
        private static readonly Color Orange = new Color32(255, 174, 66, 255);
        private static readonly Color Slate = new Color32(46, 68, 76, 242);
        private static readonly Color SlateDark = new Color32(33, 50, 56, 235);
        private static readonly Color Cream = new Color32(236, 222, 192, 255);
        private static readonly Color Ink = new Color32(24, 19, 16, 255);
        private static readonly Color TextIdle = Cream;
        private static readonly Color TabIdle = SlateDark;
        private static readonly Color TabOn = Orange;
        private static readonly Color CellIdle = SlateDark;
        private static readonly Color CellPicked = new Color32(255, 174, 66, 90);

        /// Game sprites looked up by name once loaded (null-safe: we fall back to flat colours).
        private static readonly System.Collections.Generic.Dictionary<string, Sprite> spriteCache = new System.Collections.Generic.Dictionary<string, Sprite>();
        internal static Sprite GameSprite(string name)
        {
            if (spriteCache.TryGetValue(name, out var cached) && cached != null) return cached;
            foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>())
                if (sp.name == name) { spriteCache[name] = sp; return sp; }
            return null;
        }

        internal static void Skin(Image img, Color color, string sprite = "BorderSlicedNarrow")
        {
            img.color = color;
            var sp = GameSprite(sprite);
            if (sp == null) return;
            img.sprite = sp;
            img.type = Image.Type.Sliced;
        }

        private CraftingStation station;
        private TMP_FontAsset font;

        private readonly List<PickerCell> cells = new List<PickerCell>();
        private Tab srcInventory, srcPicked, lvlReady, lvlAlmost, lvlUses;
        private TextMeshProUGUI hint;
        private ItemGrid watchedBag;
        private bool dirty;

        // ---------------------------------------------------------------- lifecycle

        public static void Open(CraftingStation st)
        {
            var container = st.craftInventory.RecipeMenusContainer;
            if (Instance == null || Instance.transform.parent != container)
            {
                if (Instance != null) Destroy(Instance.gameObject);
                Instance = Build(st.craftInventory);
            }
            Instance.station = st;
            Instance.gameObject.SetActive(true);
            Instance.Watch(true);
            Instance.Refresh();
        }

        public static void Close()
        {
            if (Instance == null) return;
            Instance.Watch(false);
            Instance.station = null;
            HideTooltip();
        }

        private void Watch(bool on)
        {
            if (watchedBag != null) watchedBag.onContentsChanged -= MarkDirty;
            watchedBag = null;
            if (!on) return;
            watchedBag = StaticInstance<UIManager>.Instance.PlayerBackpackGrid;
            if (watchedBag != null) watchedBag.onContentsChanged += MarkDirty;
        }

        private void MarkDirty() => dirty = true;

        private void LateUpdate()
        {
            // Debounced: cooking consumes several items in a row, refresh once afterwards.
            if (!dirty || station == null) return;
            dirty = false;
            station.UpdateVariantsCookableStatus();
        }

        private void OnDestroy()
        {
            Watch(false);
            if (Instance == this) Instance = null;
        }

        // ---------------------------------------------------------------- state -> visuals

        public void Refresh()
        {
            srcInventory.Set(Cookbook.Source == Source.Inventory);
            srcPicked.Set(Cookbook.Source == Source.Picked);
            bool filtering = station != null && station.ShowCraftable;
            lvlReady.Set(filtering && Cookbook.Level == Level.Ready);
            lvlAlmost.Set(filtering && Cookbook.Level == Level.Almost);
            lvlUses.Set(filtering && Cookbook.Level == Level.Uses);

            hint.text = Cookbook.Source == Source.Inventory
                ? L.Get("hint.bag")
                : Cookbook.Picked.Count == 0
                    ? L.Get("hint.empty")
                    : L.Get("hint.picked");

            foreach (var c in cells) c.Refresh();
        }

        private void Requery()
        {
            if (station == null) return;
            if (!station.ShowCraftable) station.ToggleCraftable(true); // also requeries
            else station.UpdateVariantsCookableStatus();
        }

        private void OnSource(Source s)
        {
            Cookbook.Source = s;
            Requery();
        }

        private void OnLevel(Level l)
        {
            Cookbook.Level = l;
            Requery();
        }

        internal void OnCellClicked(ItemId id, PointerEventData.InputButton button)
        {
            if (button == PointerEventData.InputButton.Left)
            {
                Cookbook.Source = Source.Picked;
                Cookbook.AddPicked(id, 1);
            }
            else if (button == PointerEventData.InputButton.Right)
            {
                Cookbook.AddPicked(id, -1);
            }
            Requery();
        }

        private void OnClear()
        {
            Cookbook.Picked.Clear();
            Requery();
        }

        internal static void ShowTooltip(ItemId id)
        {
            var desc = StaticInstance<UIManager>.Instance.InventoryUI.itemDescription;
            if (desc == null) return;
            desc.Setup(id.GetAsset());
            desc.gameObject.SetActive(true);
        }

        internal static void HideTooltip()
        {
            var ui = StaticInstance<UIManager>.Instance;
            var desc = ui != null && ui.InventoryUI != null ? ui.InventoryUI.itemDescription : null;
            if (desc != null) desc.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- construction

        private static CookbookPanel Build(CraftInventory ci)
        {
            var go = new GameObject("QuickCookbookPanel", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(ci.RecipeMenusContainer, false);
            var p = go.AddComponent<CookbookPanel>();
            p.GrabGameStyle(ci);

            bool left = Plugin.PanelOnLeft.Value;
            rt.anchorMin = new Vector2(left ? 0f : 1f, 0f);
            rt.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rt.pivot = new Vector2(left ? 1f : 0f, 1f);
            rt.sizeDelta = new Vector2(Plugin.PanelWidth.Value, 0f);
            rt.anchoredPosition = new Vector2((left ? -12f : 12f) + Plugin.PanelOffsetX.Value, Plugin.PanelOffsetY.Value);

            p.MakePanelImage(go);
            var vl = go.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(12, 12, 10, 12);
            vl.spacing = 6;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            var title = p.Text(rt, L.Get("title"), 22, Yellow, TextAlignmentOptions.Left);
            Fixed(title.gameObject, 28);

            var row1 = p.Row(rt, 30);
            p.srcInventory = p.MakeTab(row1, L.Get("src.bag"), () => p.OnSource(Source.Inventory));
            p.srcPicked = p.MakeTab(row1, L.Get("src.picked"), () => p.OnSource(Source.Picked));

            var row2 = p.Row(rt, 30);
            p.lvlReady = p.MakeTab(row2, L.Get("lvl.ready"), () => p.OnLevel(Level.Ready));
            p.lvlAlmost = p.MakeTab(row2, L.Get("lvl.almost"), () => p.OnLevel(Level.Almost));
            p.lvlUses = p.MakeTab(row2, L.Get("lvl.uses"), () => p.OnLevel(Level.Uses));

            p.hint = p.Text(rt, "", 14, TextIdle, TextAlignmentOptions.TopLeft);
            p.hint.textWrappingMode = TextWrappingModes.Normal;
            Fixed(p.hint.gameObject, 36);

            p.BuildPicker(rt);

            var row3 = p.Row(rt, 30);
            p.MakeTab(row3, L.Get("clear"), p.OnClear);
            return p;
        }

        private void GrabGameStyle(CraftInventory ci)
        {
            var label = ci.FilterCraftableLabel != null ? ci.FilterCraftableLabel : ci.GetComponentInChildren<TextMeshProUGUI>(true);
            font = label != null ? label.font : TMP_Settings.defaultFontAsset;
        }

        private void MakePanelImage(GameObject go)
        {
            var img = go.AddComponent<Image>();
            img.color = Slate;
            var edge = new GameObject("Edge", typeof(RectTransform));
            edge.transform.SetParent(go.transform, false);
            Stretch((RectTransform)edge.transform, 0f);
            edge.AddComponent<LayoutElement>().ignoreLayout = true;
            var edgeImg = edge.AddComponent<Image>();
            edgeImg.raycastTarget = false;
            Skin(edgeImg, Orange);
            if (edgeImg.sprite == null) edgeImg.enabled = false;
        }

        private void BuildPicker(RectTransform parent)
        {
            var scrollGo = new GameObject("Picker", typeof(RectTransform));
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.SetParent(parent, false);
            scrollGo.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var bg = scrollGo.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.18f);

            var viewport = new GameObject("Viewport", typeof(RectTransform));
            var vpRt = (RectTransform)viewport.transform;
            vpRt.SetParent(scrollRt, false);
            Stretch(vpRt, 4f);
            viewport.AddComponent<RectMask2D>();

            var content = new GameObject("Content", typeof(RectTransform));
            var cRt = (RectTransform)content.transform;
            cRt.SetParent(vpRt, false);
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;
            var grid = content.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(52f, 52f);
            grid.spacing = new Vector2(4f, 4f);
            grid.padding = new RectOffset(2, 2, 2, 2);
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.viewport = vpRt;
            scroll.content = cRt;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            foreach (var id in Cookbook.AllIngredients())
                cells.Add(PickerCell.Create(this, cRt, id));
        }

        // ---------------------------------------------------------------- tiny UI kit

        private TextMeshProUGUI Text(Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private RectTransform Row(Transform parent, float height)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hl = go.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 4;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = true;
            Fixed(go, height);
            return (RectTransform)go.transform;
        }

        private Tab MakeTab(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Tab_" + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = TabIdle;
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(onClick);
            var t = Text(go.transform, label, 16, TextIdle, TextAlignmentOptions.Center);
            Stretch((RectTransform)t.transform, 0f);
            return new Tab { Bg = img, Label = t };
        }

        internal TMP_FontAsset Font => font;

        internal static void Fixed(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0f;
        }

        internal static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private class Tab
        {
            public Image Bg;
            public TextMeshProUGUI Label;

            public void Set(bool on)
            {
                Bg.color = on ? TabOn : TabIdle;
                Label.color = on ? Ink : TextIdle;
            }
        }

        internal static Color CellColor(bool picked) => picked ? CellPicked : CellIdle;
    }

    internal class PickerCell : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private CookbookPanel panel;
        private ItemId id;
        private Image bg;
        private Image icon;
        private TextMeshProUGUI count;

        public static PickerCell Create(CookbookPanel panel, Transform parent, ItemId id)
        {
            var def = id.GetAsset();
            var go = new GameObject("Ing_" + def.name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<PickerCell>();
            c.panel = panel;
            c.id = id;
            c.bg = go.AddComponent<Image>();

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(go.transform, false);
            CookbookPanel.Stretch((RectTransform)iconGo.transform, 4f);
            c.icon = iconGo.AddComponent<Image>();
            c.icon.sprite = def.artwork;
            c.icon.preserveAspect = true;
            c.icon.raycastTarget = false;

            var countGo = new GameObject("Count", typeof(RectTransform));
            countGo.transform.SetParent(go.transform, false);
            CookbookPanel.Stretch((RectTransform)countGo.transform, 3f);
            c.count = countGo.AddComponent<TextMeshProUGUI>();
            c.count.font = panel.Font;
            c.count.fontSize = 15;
            c.count.alignment = TextAlignmentOptions.BottomRight;
            c.count.color = Color.white;
            c.count.raycastTarget = false;
            return c;
        }

        public void Refresh()
        {
            int inv = Cookbook.InventoryCount(id);
            bool pickedMode = Cookbook.Source == Source.Picked;
            int shown = pickedMode ? Cookbook.PickedCount(id) : inv;

            bg.color = CookbookPanel.CellColor(pickedMode && shown > 0);
            icon.color = new Color(1f, 1f, 1f, shown > 0 ? 1f : 0.3f);
            count.text = shown > 0 ? shown.ToString() : "";
        }

        public void OnPointerClick(PointerEventData e) => panel.OnCellClicked(id, e.button);
        public void OnPointerEnter(PointerEventData e) => CookbookPanel.ShowTooltip(id);
        public void OnPointerExit(PointerEventData e) => CookbookPanel.HideTooltip();
    }
}
