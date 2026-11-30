using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Shared look of the sci-fi screens (journal, on-board mainframe): dark glass with scanlines, header bar,
    /// framed panels with corner brackets, and the old mainframe touch (TSO/ISPF lines in phosphor green,
    /// monospaced capitals, "COMMAND ===>" and "SCROLL ===> CSR").
    public static class Codex
    {
        public static readonly Color Glass = new Color(0.03f, 0.04f, 0.05f, 0.95f);
        public static readonly Color Panel = new Color(0.07f, 0.08f, 0.09f, 0.92f);
        public static readonly Color Card = new Color(0.08f, 0.09f, 0.1f, 0.95f);
        public static readonly Color Selected = new Color(0.24f, 0.12f, 0.05f, 0.95f);
        public static readonly Color Phosphor = new Color(0.45f, 1f, 0.55f);
        public static readonly Color Faint = new Color(1f, 1f, 1f, 0.45f);

        static Font mono;
        public static Font Mono => mono ? mono : (mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 18));

        static Texture2D scan;
        public static Texture2D Scanlines()
        {
            if (scan) return scan;
            scan = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            scan.SetPixels(new[] { new Color(1f, 0.6f, 0.3f, 0.035f), Color.clear, Color.clear, Color.clear });
            scan.Apply();
            return scan;
        }

        /// Full-screen dark glass + scanlines.
        public static void Backdrop(Transform root)
        {
            var bg = UI.Panel(root, "Glass", Glass);
            bg.sprite = null;
            bg.rectTransform.Stretch();
            var s = UI.Rect("Scanlines", root).gameObject.AddComponent<RawImage>();
            s.texture = Scanlines();
            s.uvRect = new Rect(0f, 0f, 1f, 270f);
            s.raycastTarget = false;
            s.rectTransform.Stretch();
        }

        /// Header bar across the top; returns (left title, right text).
        public static (Text left, Text right) Header(Transform root, string title)
        {
            var head = UI.Panel(root, "Header", new Color(0.09f, 0.06f, 0.04f, 0.96f));
            head.sprite = null;
            head.rectTransform.anchorMin = new Vector2(0f, 1f); head.rectTransform.anchorMax = new Vector2(1f, 1f);
            head.rectTransform.pivot = new Vector2(0.5f, 1f);
            head.rectTransform.offsetMin = new Vector2(0f, -64f); head.rectTransform.offsetMax = Vector2.zero;
            var line = UI.Panel(head.transform, "Line", UI.Orange);
            line.sprite = null;
            line.rectTransform.anchorMin = Vector2.zero; line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.offsetMin = Vector2.zero; line.rectTransform.offsetMax = new Vector2(0f, 2f);
            var l = UI.Label(head.transform, title, 26, UI.Orange, TextAnchor.MiddleLeft, FontStyle.Bold);
            l.rectTransform.Stretch(40f, 0f, 700f, 0f);
            var r = UI.Label(head.transform, "", 19, UI.Text, TextAnchor.MiddleRight);
            r.rectTransform.Stretch(700f, 0f, 100f, 0f);
            return (l, r);
        }

        /// A line of mainframe text (monospaced capitals, phosphor green).
        public static Text TsoLine(Transform parent, string text, int size = 16)
        {
            var t = UI.Label(parent, text, size, Phosphor, TextAnchor.MiddleLeft);
            t.font = Mono;
            return t;
        }

        /// Pads an ISPF title line with box-drawing dashes to `width` characters: "MUSÉE ─────── ROW 1 OF 8".
        public static string IspfLine(string left, string right, int width = 96)
        {
            int dashes = Mathf.Max(3, width - left.Length - right.Length - 2);
            return left.ToUpperInvariant() + " " + new string('─', dashes) + " " + right.ToUpperInvariant();
        }

        /// Framed panel: dark glass, thin amber border, bright corner brackets.
        public static Image Frame(Transform parent, string name)
        {
            var p = UI.Panel(parent, name, Panel);
            p.sprite = null;
            var o = p.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 0.55f, 0.2f, 0.25f);
            o.effectDistance = new Vector2(1f, -1f);
            Brackets(p.transform);
            return p;
        }

        public static void Brackets(Transform t, float len = 22f)
        {
            foreach (var (ax, ay) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
                for (int k = 0; k < 2; k++)
                {
                    var b = UI.Panel(t, "Bracket", UI.Orange);
                    b.sprite = null;
                    b.raycastTarget = false;
                    b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(ax, ay);
                    b.rectTransform.pivot = new Vector2(ax, ay);
                    b.rectTransform.sizeDelta = k == 0 ? new Vector2(len, 3f) : new Vector2(3f, len);
                    b.rectTransform.anchoredPosition = Vector2.zero;
                }
        }
    }
}
