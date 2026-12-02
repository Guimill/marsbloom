using System;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Runtime UGUI factory + shared palette + cursor/menu state.
    public static class UI
    {
        /// Throws a built screen away at once (hidden and renamed now, destroyed at the end of the frame), so that
        /// the one rebuilt in its place is the only one found by name.
        public static void Retire(GameObject go)
        {
            if (!go) return;
            go.name += "_old";
            go.SetActive(false);
            UnityEngine.Object.Destroy(go);
        }

        // Mission palette: white, orange, bronze, cyan (everything that belongs to the lander and the UN mission).
        public static readonly Color Orange = new Color(1f, 0.55f, 0.2f);
        public static readonly Color Blue = new Color(0.35f, 0.88f, 0.95f);     // cyan
        public static readonly Color Gold = new Color(0.9f, 0.66f, 0.4f);       // bronze
        public static readonly Color Red = new Color(1f, 0.4f, 0.35f);
        public static readonly Color Green = new Color(0.45f, 0.95f, 0.85f);   // success, leaning cyan
        public static readonly Color Text = new Color(0.96f, 0.94f, 0.9f);
        public static readonly Color Dim = new Color(1f, 1f, 1f, 0.6f);
        public static readonly Color PanelBg = new Color(0.06f, 0.06f, 0.07f, 0.74f);
        public static readonly Color CardBg = new Color(0.13f, 0.12f, 0.12f, 0.93f);
        public static readonly Color Bronze = new Color(0.78f, 0.52f, 0.28f);
        public static readonly Color White = new Color(0.95f, 0.95f, 0.93f);

        public static Font Font;
        public static Sprite Rounded;

        public static bool MenuOpen;
        public static bool Paused;
        public static bool Cinematic;
        public static bool CheatOpen;
        public static bool Title;
        public static bool DebugOpen;     // title screen up: the world is frozen behind it
        public static bool Blocking => MenuOpen || Paused || Cinematic || CheatOpen || Title || DebugOpen;

        public static void UpdateCursor()
        {
            bool free = MenuOpen || Paused || CheatOpen || Title || DebugOpen;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// Places a rect by anchor (0..1), pivot and pixel offset/size.
        public static RectTransform Place(this RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        public static RectTransform Stretch(this RectTransform r, float l = 0, float b = 0, float rr = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-rr, -t);
            return r;
        }

        public static Image Panel(Transform parent, string name, Color c)
        {
            var r = Rect(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = c;
            return img;
        }

        /// Mission styling for a panel: thin orange bar along the top and a bronze outline.
        public static Image MissionFrame(this Image panel)
        {
            var o = panel.gameObject.GetComponent<Outline>() ?? panel.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(Bronze.r, Bronze.g, Bronze.b, 0.55f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            var bar = Panel(panel.transform, "MissionBar", Orange);
            bar.sprite = null;
            bar.raycastTarget = false;
            var r = bar.rectTransform;
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f); r.pivot = new Vector2(0.5f, 1f);
            r.offsetMin = new Vector2(6f, -3f); r.offsetMax = new Vector2(-6f, 0f);
            var le = bar.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.ignoreLayout = true;
            return panel;
        }

        public static Image Bar(Transform parent, string name, Color bg, Color fill, out RectTransform fillRect)
        {
            var back = Panel(parent, name, bg);
            var f = Panel(back.transform, "Fill", fill);
            fillRect = f.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            return back;
        }

        public static void SetFill(RectTransform fill, float v) => fill.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor a = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal, bool shadow = true)
        {
            var r = Rect("Text", parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = c;
            t.alignment = a;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            r.gameObject.AddComponent<FitText>();     // never spills out of its box: shrinks to fit
            if (shadow)
            {
                var s = r.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.6f);
                s.effectDistance = new Vector2(1.5f, -1.5f);
            }
            return t;
        }

        public static Button Button(Transform parent, string label, Color bg, Action onClick, int size = 22, bool interactable = true)
        {
            var img = Panel(parent, "Button", bg);
            var b = img.gameObject.AddComponent<Button>();
            var cols = b.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            cols.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            cols.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            cols.colorMultiplier = 1.3f;
            b.colors = cols;
            b.interactable = interactable;
            if (onClick != null) b.onClick.AddListener(() => { Sfx.Play(Sfx.Click, 0.6f); onClick(); });
            var t = Label(img.transform, label, size, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Stretch(8, 4, 8, 4);
            return b;
        }

        public static LayoutElement Size(Component c, float w = -1, float h = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (!le) le = c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) le.preferredWidth = w;
            if (h >= 0) le.preferredHeight = h;
            return le;
        }

        public static VerticalLayoutGroup VList(Transform t, float spacing, RectOffset pad = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            var v = t.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = pad ?? new RectOffset(0, 0, 0, 0);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HList(Transform t, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var h = t.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        /// A little keyboard key: a dark rim under a light top, its letter in the middle (width from the label).
        public static RectTransform KeyCap(Transform parent, string key, float h = 30f)
        {
            float w = Mathf.Max(h, key.Length * h * 0.36f + 14f);
            var cap = Panel(parent, "Key_" + key, new Color(0.32f, 0.3f, 0.28f, 0.95f));
            cap.raycastTarget = false;
            Size(cap, w, h);
            cap.rectTransform.sizeDelta = new Vector2(w, h);
            var top = Panel(cap.transform, "Top", new Color(0.95f, 0.93f, 0.88f));
            top.raycastTarget = false;
            top.rectTransform.Stretch(2f, 4f, 2f, 1f);
            var t = Label(top.transform, key, Mathf.RoundToInt(h * 0.5f), new Color(0.16f, 0.14f, 0.13f), TextAnchor.MiddleCenter, FontStyle.Bold, false);
            t.font = Codex.Mono;
            t.rectTransform.Stretch();
            return cap.rectTransform;
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        public static string Col(string s, Color c) => $"<color=#{Hex(c)}>{s}</color>";

        // ---- no key hints: the players find out which key does what by themselves. Every shown text goes through
        // NoKeys, which strips the key tokens ("[E]", "[clic gauche maintenu]", "(touche 2)", "ZQSD") and tidies up.
        static readonly System.Text.RegularExpressions.Regex[] keyBits =
        {
            new System.Text.RegularExpressions.Regex(@"\s*\((?:[^()]*?,\s*)?touches?\s+[^)]*\)"),
            new System.Text.RegularExpressions.Regex(@",?\s*touches?\s+\d+"),
            new System.Text.RegularExpressions.Regex(@"\s*\[[^\]\n]{1,28}\]"),
            new System.Text.RegularExpressions.Regex(@"\s*\bZQSD(?:\s*/\s*WASD)?\b"),
        };
        static readonly System.Text.RegularExpressions.Regex sepRun = new System.Text.RegularExpressions.Regex(@"(?:\s*·\s*){2,}");
        static readonly System.Text.RegularExpressions.Regex sepEnds = new System.Text.RegularExpressions.Regex(@"^\s*·\s*|\s*[·—:]\s*$");
        static readonly System.Text.RegularExpressions.Regex dashSep = new System.Text.RegularExpressions.Regex(@"\s*—\s*·\s*");
        static readonly System.Text.RegularExpressions.Regex spaces = new System.Text.RegularExpressions.Regex(@"[ ]{2,}");
        static readonly System.Text.RegularExpressions.Regex beforePunct = new System.Text.RegularExpressions.Regex(@" +([,.;!?)])");

        public static string NoKeys(string s)
        {
            if (string.IsNullOrEmpty(s) || (s.IndexOf('[') < 0 && s.IndexOf("touche", StringComparison.Ordinal) < 0 && s.IndexOf("ZQSD", StringComparison.Ordinal) < 0)) return s;
            foreach (var r in keyBits) s = r.Replace(s, "");
            s = dashSep.Replace(s, " — ");
            s = sepRun.Replace(s, " · ");
            s = s.Replace("()", "");
            s = spaces.Replace(s, " ");
            s = beforePunct.Replace(s, "$1");
            s = s.Replace(" · ", "   ·   ");
            var lines = s.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = sepEnds.Replace(lines[i], "");
            return string.Join("\n", lines).Trim();
        }
    }
}
