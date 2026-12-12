using System.Collections;
using System.IO;
using System.Text;
using BepInEx;
using PerfectRandom.Sulfur.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QuickCookbook
{
    /// Dev helper: writes the cooking UI hierarchy (rects, sprites, fonts) and a screenshot,
    /// so the panel can be laid out against the real game UI.
    internal static class UiDump
    {
        private static bool done;

        public static void RunOnce(CraftingStation st)
        {
            if (done || CookbookPanel.Instance == null) return;
            done = true;
            CookbookPanel.Instance.StartCoroutine(Run(st));
        }

        private static IEnumerator Run(CraftingStation st)
        {
            yield return new WaitForSecondsRealtime(0.75f);
            var dir = Path.Combine(Paths.BepInExRootPath, "QuickCookbook-dump");
            Directory.CreateDirectory(dir);

            var sb = new StringBuilder();
            var craftRoot = st.inventoryUI.TransformCraftInventory;
            sb.AppendLine($"Screen {Screen.width}x{Screen.height}");
            sb.AppendLine("== Path to root ==");
            for (var t = craftRoot; t != null; t = t.parent)
            {
                sb.Append(Describe(t)).AppendLine();
                if (t.parent != null)
                    foreach (Transform sib in t.parent)
                        if (sib != t) sb.Append("    sibling: ").Append(sib.name).Append(sib.gameObject.activeSelf ? "" : " (off)").AppendLine();
            }
            sb.AppendLine();
            sb.AppendLine("== Craft inventory subtree ==");
            Walk(craftRoot, 0, sb);

            File.WriteAllText(Path.Combine(dir, "craft-ui.txt"), sb.ToString());
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "craft-ui.png"));
            Plugin.Log.LogInfo("UI dump written to " + dir);
        }

        private static void Walk(Transform t, int depth, StringBuilder sb)
        {
            sb.Append(' ', depth * 2).Append(Describe(t)).AppendLine();
            if (depth > 14) return;
            foreach (Transform c in t) Walk(c, depth + 1, sb);
        }

        private static string Describe(Transform t)
        {
            var sb = new StringBuilder();
            sb.Append(t.name);
            if (!t.gameObject.activeSelf) sb.Append(" [off]");
            if (t is RectTransform rt)
            {
                var r = rt.rect;
                sb.Append($" rect=({r.width:0}x{r.height:0}) aMin={rt.anchorMin} aMax={rt.anchorMax} piv={rt.pivot} pos={rt.anchoredPosition}");
            }
            foreach (var c in t.GetComponents<Component>())
            {
                if (c == null || c is Transform) continue;
                sb.Append(" | ").Append(c.GetType().Name);
                switch (c)
                {
                    case Image img:
                        sb.Append($"(sprite={(img.sprite ? img.sprite.name : "-")} type={img.type} color={img.color})");
                        break;
                    case TextMeshProUGUI tmp:
                        sb.Append($"(font={(tmp.font ? tmp.font.name : "-")} size={tmp.fontSize} color={tmp.color} text=\"{Trim(tmp.text)}\")");
                        break;
                }
            }
            return sb.ToString();
        }

        private static string Trim(string s) => string.IsNullOrEmpty(s) ? "" : (s.Length > 40 ? s.Substring(0, 40) + "…" : s).Replace("\n", " ");
    }
}
