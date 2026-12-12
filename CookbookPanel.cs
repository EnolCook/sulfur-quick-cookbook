using System;
using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Items;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace QuickCookbook
{
    /// Cookbook panel added to the cooking station, in the free space right of the cooking grid
    /// (under the variants list). Source (backpack / picked), filter (all / ready / 1 missing / uses)
    /// and an ingredient picker. The recipe list itself stays the game's own list, filtered and sorted
    /// by our patches; clicking a variant there cooks it (vanilla quick cook).
    ///
    /// Look: the station's own style. No slate box: dark veil, thin yellow lines, yellow headers,
    /// yellow-filled active buttons with dark text like the game's Cook button.
    internal class CookbookPanel : MonoBehaviour
    {
        public static CookbookPanel Instance;
        private const string ObjectName = "QuickCookbookPanel";

        internal static readonly Color Yellow = SulfurConstants.COLOR_SulfurYellow;
        internal static readonly Color Line = new Color(0.86f, 0.61f, 0.22f, 1f);   // the station's dividers
        internal static readonly Color Cream = new Color32(236, 222, 192, 255);
        internal static readonly Color Ink = new Color32(28, 34, 36, 255);
        internal static readonly Color Veil = new Color(0.05f, 0.07f, 0.08f, 0.62f);

        private CraftingStation station;
        private TMP_FontAsset font;
        private RectTransform rt;
        private GridLayoutGroup pickerGrid;
        private ScrollRect pickerScroll;

        private readonly List<PickerCell> cells = new List<PickerCell>();
        private UiButton srcBag, srcPicked, lvlAll, lvlReady, lvlAlmost, lvlUses, clear;
        private TextMeshProUGUI countText, hint;
        private ItemGrid watchedBag;
        private bool dirty;
        private int shownCount = -1;
        private ItemId hovered;
        private int placeTimer;

        // ---------------------------------------------------------------- lifecycle

        public static void Open(CraftingStation st)
        {
            var container = st.craftInventory.RecipeMenusContainer;
            if (Instance == null || Instance.transform.parent != container)
            {
                Discard();
                Instance = Build(st.craftInventory);
            }
            foreach (Transform t in container) // leftovers from an older build that failed half way
                if (t.name == ObjectName && t != Instance.transform) Destroy(t.gameObject);

            Instance.transform.SetAsLastSibling(); // drawn over the station's own widgets
            Instance.station = st;
            Instance.hovered = ItemId.None;
            Instance.gameObject.SetActive(true);
            Instance.Watch(true);
            Instance.Place();
            st.UpdateVariantsCookableStatus(); // filters the list and refreshes the panel
        }

        public static void Close()
        {
            if (Instance == null) return;
            Instance.Watch(false);
            Instance.station = null;
            Instance.gameObject.SetActive(false);
        }

        public static void Discard()
        {
            if (Instance != null) Destroy(Instance.gameObject);
            Instance = null;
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
            if (station == null) return;
            if (++placeTimer >= 30) Place(); // the station moves its grid around when it opens
            if (!dirty) return;
            // Debounced: cooking consumes several items in a row, refresh once afterwards.
            dirty = false;
            station.UpdateVariantsCookableStatus();
        }

        private void OnDestroy()
        {
            Watch(false);
            if (Instance == this) Instance = null;
        }

        // ---------------------------------------------------------------- placement

        /// Right of the cooking grid, from the lower divider down to the bottom of the screen,
        /// up to the right end of the divider. Falls back to the left side if the grid leaves more room there.
        private void Place()
        {
            placeTimer = 0;
            var container = (RectTransform)transform.parent;
            if (container == null) return;

            float left = -274f, right = 466f, top = 78f;
            var divider = container.Find("Divider (2)") as RectTransform;
            if (divider != null && Bounds(divider, container, out var dMin, out var dMax))
            {
                left = dMin.x; right = dMax.x; top = dMin.y - 14f;
            }

            float gridLeft = -110f, gridRight = 110f;
            var grid = StaticInstance<UIManager>.Instance != null ? StaticInstance<UIManager>.Instance.ServiceStationGrid : null;
            if (grid != null && grid.gameObject.activeInHierarchy && Bounds((RectTransform)grid.transform, container, out var gMin, out var gMax)
                && gMax.x - gMin.x > 60f && gMax.x - gMin.x < 420f && gMin.x > left - 50f && gMax.x < right + 50f)
            {
                gridLeft = gMin.x; gridRight = gMax.x;
            }

            float bottom = top - 420f;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas != null && Bounds((RectTransform)canvas.rootCanvas.transform, container, out var cMin, out _))
                bottom = cMin.y + 28f;

            const float gap = 28f;
            float rightRoom = right - (gridRight + gap);
            float leftRoom = (gridLeft - gap) - left;
            bool useRight = rightRoom >= leftRoom;
            float x = useRight ? gridRight + gap : left;
            float w = Mathf.Max(useRight ? rightRoom : leftRoom, 240f);
            float h = Mathf.Clamp(top - bottom, 240f, 470f);

            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x + Plugin.PanelOffsetX.Value, top + Plugin.PanelOffsetY.Value);

            // As many 52-unit cells per row as fit.
            float inner = w - 2 * Pad - 12f;
            int cols = Mathf.Max(3, Mathf.FloorToInt((inner + CellGap) / (CellSize + CellGap)));
            pickerGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            pickerGrid.constraintCount = cols;
        }

        private static bool Bounds(RectTransform target, RectTransform space, out Vector2 min, out Vector2 max)
        {
            min = max = Vector2.zero;
            if (target == null) return false;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            foreach (var c in corners)
            {
                Vector2 p = space.InverseTransformPoint(c);
                min = Vector2.Min(min, p);
                max = Vector2.Max(max, p);
            }
            return true;
        }

        // ---------------------------------------------------------------- state -> visuals

        public void Refresh(int shown = -1)
        {
            if (shown >= 0) shownCount = shown;
            bool filtering = station != null && station.ShowCraftable;

            srcBag.SetOn(Cookbook.Source == Source.Inventory);
            srcPicked.SetOn(Cookbook.Source == Source.Picked);
            lvlAll.SetOn(!filtering);
            lvlReady.SetOn(filtering && Cookbook.Level == Level.Ready);
            lvlAlmost.SetOn(filtering && Cookbook.Level == Level.Almost);
            lvlUses.SetOn(filtering && Cookbook.Level == Level.Uses);
            clear.gameObject.SetActive(Cookbook.Picked.Count > 0);

            countText.text = shownCount >= 0 ? L.Format("count", shownCount) : "";
            foreach (var c in cells) c.Refresh();
            SortCells();
            RefreshHint();
        }

        /// What you have first (picked, then backpack), the rest after; alphabetical inside each group
        /// (cells is kept in alphabetical order, the sort is stable).
        private void SortCells()
        {
            var order = new List<PickerCell>(cells.Count);
            for (int rank = 0; rank < 3; rank++)
                foreach (var c in cells)
                    if (Rank(c.Id) == rank) order.Add(c);
            bool moved = false;
            for (int i = 0; i < order.Count; i++)
            {
                if (order[i].transform.GetSiblingIndex() == i) continue;
                order[i].transform.SetSiblingIndex(i);
                moved = true;
            }
            if (moved && pickerScroll != null) pickerScroll.verticalNormalizedPosition = 1f;
        }

        private static int Rank(ItemId id)
        {
            if (Cookbook.Source == Source.Picked && Cookbook.PickedCount(id) > 0) return 0;
            return Cookbook.InventoryCount(id) > 0 ? 1 : 2;
        }

        private void RefreshHint()
        {
            if (hovered.IsValid)
            {
                int inv = Cookbook.InventoryCount(hovered), picked = Cookbook.PickedCount(hovered);
                hint.text = $"<color=#{ColorUtility.ToHtmlStringRGB(Yellow)}>{Cookbook.Name(hovered)}</color>  " +
                            L.Format("hover.counts", inv, picked);
                return;
            }
            hint.text = Cookbook.Source == Source.Inventory ? L.Get("hint.bag")
                : Cookbook.Picked.Count == 0 ? L.Get("hint.empty")
                : L.Get("hint.picked");
        }

        internal void SetHovered(ItemId id)
        {
            hovered = id;
            RefreshHint();
        }

        private void Requery()
        {
            if (station == null) return;
            if (!station.ShowCraftable && Cookbook.Source == Source.Picked && Cookbook.Picked.Count > 0)
                station.ToggleCraftable(true); // picking ingredients only makes sense with a filter on
            else
                station.UpdateVariantsCookableStatus();
        }

        private void OnSource(Source s)
        {
            Cookbook.Source = s;
            Requery();
        }

        private void OnLevel(Level? l)
        {
            if (station == null) return;
            if (l == null)
            {
                station.ToggleCraftable(false);
                return;
            }
            Cookbook.Level = l.Value;
            if (!station.ShowCraftable) station.ToggleCraftable(true);
            else station.UpdateVariantsCookableStatus();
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
            Click();
            Requery();
        }

        private void OnClear()
        {
            Cookbook.Picked.Clear();
            Requery();
        }

        internal static void Click()
        {
            try { StaticInstance<SoundBankUI>.Instance.PlayClip(UISounds.UI_SelectClick); }
            catch { /* sound is optional */ }
        }

        // ---------------------------------------------------------------- construction

        private const float Pad = 14f;
        private const float CellSize = 52f;
        private const float CellGap = 6f;

        private static CookbookPanel Build(CraftInventory ci)
        {
            var go = new GameObject(ObjectName, typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.SetParent(ci.RecipeMenusContainer, false);
                var p = go.AddComponent<CookbookPanel>();
                p.rt = rt;
                var label = ci.FilterCraftableLabel != null ? ci.FilterCraftableLabel : ci.GetComponentInChildren<TextMeshProUGUI>(true);
                p.font = label != null ? label.font : TMP_Settings.defaultFontAsset;

                var bg = go.AddComponent<Image>();
                bg.color = Veil;
                Frame(rt, Line, 1f);

                var vl = go.AddComponent<VerticalLayoutGroup>();
                vl.padding = new RectOffset((int)Pad, (int)Pad, 10, (int)Pad);
                vl.spacing = 7;
                vl.childControlWidth = vl.childControlHeight = true;
                vl.childForceExpandWidth = true;
                vl.childForceExpandHeight = false;

                // Header: title + how many recipes the list shows.
                var head = p.Row(rt, 30, 6);
                var title = p.Text(head, L.Get("title"), 24, Yellow, TextAlignmentOptions.Left);
                Flex(title.gameObject, 1f);
                p.countText = p.Text(head, "", 15, Cream, TextAlignmentOptions.Right);
                Flex(p.countText.gameObject, 1f);
                p.Divider(rt);

                p.Caption(rt, L.Get("lbl.source"));
                var row1 = p.Row(rt, 30, 6);
                p.srcBag = p.Button(row1, L.Get("src.bag"), () => p.OnSource(Source.Inventory));
                p.srcPicked = p.Button(row1, L.Get("src.picked"), () => p.OnSource(Source.Picked));

                p.Caption(rt, L.Get("lbl.show"));
                var row2 = p.Row(rt, 30, 6);
                p.lvlAll = p.Button(row2, L.Get("lvl.all"), () => p.OnLevel(null));
                p.lvlReady = p.Button(row2, L.Get("lvl.ready"), () => p.OnLevel(Level.Ready));
                p.lvlAlmost = p.Button(row2, L.Get("lvl.almost"), () => p.OnLevel(Level.Almost));
                p.lvlUses = p.Button(row2, L.Get("lvl.uses"), () => p.OnLevel(Level.Uses));

                p.BuildPicker(rt);

                var foot = p.Row(rt, 40, 6);
                foot.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                p.hint = p.Text(foot, "", 15, Cream, TextAlignmentOptions.Left);
                p.hint.textWrappingMode = TextWrappingModes.Normal;
                p.hint.overflowMode = TextOverflowModes.Ellipsis;
                Flex(p.hint.gameObject, 1f);
                p.clear = p.Button(foot, L.Get("clear"), p.OnClear);
                var le = p.clear.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 96f;
                le.flexibleWidth = 0f;
                return p;
            }
            catch
            {
                Destroy(go);
                throw;
            }
        }

        private void BuildPicker(RectTransform parent)
        {
            var scrollGo = new GameObject("Picker", typeof(RectTransform));
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.SetParent(parent, false);
            var le = scrollGo.AddComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.minHeight = CellSize + 8f;
            var bg = scrollGo.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.22f);

            var viewport = new GameObject("Viewport", typeof(RectTransform));
            var vpRt = (RectTransform)viewport.transform;
            vpRt.SetParent(scrollRt, false);
            Stretch(vpRt, 3f);
            vpRt.offsetMax = new Vector2(-10f, -3f); // room for the scrollbar
            viewport.AddComponent<RectMask2D>();
            var vpImg = viewport.AddComponent<Image>(); // catches the wheel between cells
            vpImg.color = new Color(0f, 0f, 0f, 0f);

            var content = new GameObject("Content", typeof(RectTransform));
            var cRt = (RectTransform)content.transform;
            cRt.SetParent(vpRt, false);
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;
            pickerGrid = content.AddComponent<GridLayoutGroup>();
            pickerGrid.cellSize = new Vector2(CellSize, CellSize);
            pickerGrid.spacing = new Vector2(CellGap, CellGap);
            pickerGrid.padding = new RectOffset(3, 3, 3, 3);
            pickerGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            pickerGrid.constraintCount = 5;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Thin scrollbar in the station's yellow.
            var barGo = new GameObject("Scrollbar", typeof(RectTransform));
            var barRt = (RectTransform)barGo.transform;
            barRt.SetParent(scrollRt, false);
            barRt.anchorMin = new Vector2(1f, 0f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(1f, 0.5f);
            barRt.sizeDelta = new Vector2(5f, -8f);
            barRt.anchoredPosition = new Vector2(-2f, 0f);
            var track = barGo.AddComponent<Image>();
            track.color = new Color(Line.r, Line.g, Line.b, 0.15f);
            var handleGo = new GameObject("Handle", typeof(RectTransform));
            var handleRt = (RectTransform)handleGo.transform;
            handleRt.SetParent(barRt, false);
            Stretch(handleRt, 0f);
            var handle = handleGo.AddComponent<Image>();
            handle.color = Line;
            var bar = barGo.AddComponent<Scrollbar>();
            bar.handleRect = handleRt;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };

            pickerScroll = scrollGo.AddComponent<ScrollRect>();
            pickerScroll.viewport = vpRt;
            pickerScroll.content = cRt;
            pickerScroll.horizontal = false;
            pickerScroll.movementType = ScrollRect.MovementType.Clamped;
            pickerScroll.scrollSensitivity = 40f;
            pickerScroll.verticalScrollbar = bar;
            pickerScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            foreach (var id in Cookbook.AllIngredients())
            {
                var def = Cookbook.Def(id);
                if (def == null) continue;
                cells.Add(PickerCell.Create(this, cRt, id, def));
            }
        }

        // ---------------------------------------------------------------- tiny UI kit

        internal TMP_FontAsset Font => font;

        internal TextMeshProUGUI Text(Transform parent, string text, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.richText = true;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        private void Caption(Transform parent, string text)
        {
            var t = Text(parent, text.ToUpperInvariant(), 13, new Color(Cream.r, Cream.g, Cream.b, 0.7f), TextAlignmentOptions.BottomLeft);
            Fixed(t.gameObject, 16);
        }

        private void Divider(Transform parent)
        {
            var go = new GameObject("Divider", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = Line;
            img.raycastTarget = false;
            Fixed(go, 1);
        }

        private RectTransform Row(Transform parent, float height, float spacing)
        {
            var go = new GameObject("Row", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hl = go.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = true;
            hl.childAlignment = TextAnchor.MiddleLeft;
            Fixed(go, height);
            return (RectTransform)go.transform;
        }

        private UiButton Button(Transform parent, string label, Action onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<UiButton>();
            b.Bg = go.AddComponent<Image>();
            b.Frame = Frame((RectTransform)go.transform, Line, 1f);
            b.Label = Text(go.transform, label, 16, Yellow, TextAlignmentOptions.Center);
            b.Label.enableAutoSizing = true;
            b.Label.fontSizeMin = 11;
            b.Label.fontSizeMax = 16;
            Stretch((RectTransform)b.Label.transform, 3f);
            b.OnClick = onClick;
            b.Apply();
            return b;
        }

        /// A 1-unit outline made of four lines (no sprite needed).
        internal static Image[] Frame(RectTransform parent, Color color, float width)
        {
            var lines = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Frame", typeof(RectTransform));
                var r = (RectTransform)go.transform;
                r.SetParent(parent, false);
                go.AddComponent<LayoutElement>().ignoreLayout = true;
                bool horizontal = i < 2;
                r.anchorMin = horizontal ? new Vector2(0f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 0f);
                r.anchorMax = horizontal ? new Vector2(1f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 1f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = horizontal ? new Vector2(0f, width) : new Vector2(width, 0f);
                r.anchoredPosition = Vector2.zero;
                var img = go.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
                lines[i] = img;
            }
            return lines;
        }

        internal static void Fixed(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            le.flexibleHeight = 0f;
        }

        private static void Flex(GameObject go, float w)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.flexibleWidth = w;
        }

        internal static void Stretch(RectTransform r, float inset)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
        }
    }

    /// Station-style button: yellow outline and text; filled yellow with dark text when active.
    internal class UiButton : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Image Bg;
        public Image[] Frame;
        public TextMeshProUGUI Label;
        public Action OnClick;
        private bool on, hover;

        public void SetOn(bool value)
        {
            if (on == value) return;
            on = value;
            Apply();
        }

        public void Apply()
        {
            var y = CookbookPanel.Yellow;
            Bg.color = on ? y : hover ? new Color(y.r, y.g, y.b, 0.18f) : new Color(0f, 0f, 0f, 0.01f);
            Label.color = on ? CookbookPanel.Ink : y;
            foreach (var f in Frame) f.color = new Color(y.r, y.g, y.b, on || hover ? 1f : 0.55f);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            CookbookPanel.Click();
            OnClick?.Invoke();
        }

        public void OnPointerEnter(PointerEventData e) { hover = true; Apply(); }
        public void OnPointerExit(PointerEventData e) { hover = false; Apply(); }
    }

    /// One ingredient in the picker: icon, count (backpack or picked), left-click +1, right-click -1.
    internal class PickerCell : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private CookbookPanel panel;
        private ItemId id;
        public ItemId Id => id;
        private Image bg;
        private Image[] frame;
        private Image icon;
        private TextMeshProUGUI count;
        private bool hover;

        public static PickerCell Create(CookbookPanel panel, Transform parent, ItemId id, ItemDefinition def)
        {
            var go = new GameObject("Ing_" + def.name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<PickerCell>();
            c.panel = panel;
            c.id = id;
            c.bg = go.AddComponent<Image>();
            c.frame = CookbookPanel.Frame((RectTransform)go.transform, CookbookPanel.Line, 1f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(go.transform, false);
            CookbookPanel.Stretch((RectTransform)iconGo.transform, 5f);
            c.icon = iconGo.AddComponent<Image>();
            c.icon.sprite = def.artwork;
            c.icon.preserveAspect = true;
            c.icon.raycastTarget = false;
            if (c.icon.sprite == null) c.icon.enabled = false;

            c.count = panel.Text(go.transform, "", 15, Color.white, TextAlignmentOptions.BottomRight);
            CookbookPanel.Stretch((RectTransform)c.count.transform, 3f);
            c.count.fontStyle = FontStyles.Bold;
            c.count.outlineWidth = 0.25f;
            c.count.outlineColor = new Color32(0, 0, 0, 255);
            return c;
        }

        public void Refresh()
        {
            int inv = Cookbook.InventoryCount(id);
            int picked = Cookbook.PickedCount(id);
            bool pickedMode = Cookbook.Source == Source.Picked;
            int shown = pickedMode ? picked : inv;
            var y = CookbookPanel.Yellow;

            bg.color = pickedMode && picked > 0 ? new Color(y.r, y.g, y.b, 0.35f)
                : hover ? new Color(y.r, y.g, y.b, 0.15f)
                : new Color(0f, 0f, 0f, 0.25f);
            foreach (var f in frame) f.color = new Color(y.r, y.g, y.b, hover || (pickedMode && picked > 0) ? 1f : 0.35f);
            icon.color = new Color(1f, 1f, 1f, shown > 0 || hover ? 1f : 0.35f);
            count.text = shown > 0 ? shown.ToString() : "";
        }

        public void OnPointerClick(PointerEventData e) => panel.OnCellClicked(id, e.button);

        public void OnPointerEnter(PointerEventData e)
        {
            hover = true;
            Refresh();
            panel.SetHovered(id);
        }

        public void OnPointerExit(PointerEventData e)
        {
            hover = false;
            Refresh();
            panel.SetHovered(ItemId.None);
        }
    }
}
