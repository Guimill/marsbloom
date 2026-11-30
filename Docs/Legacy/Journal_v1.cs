using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The explorer's notebook: [M] map, [J] mission logbook & anomalies.
    public class Journal : MonoBehaviour
    {
        public static Journal I;
        public Transform player;
        public bool IsOpen => root && root.activeSelf;

        enum Tab { Map, Objectives, Anomalies }
        Tab tab;
        GameObject root;
        RectTransform content;
        readonly List<Button> tabButtons = new List<Button>();
        Texture2D mapTex;
        RectTransform mapRect, playerArrow;
        const float MapSize = 880f;

        void Awake() => I = this;

        void Start()
        {
            var canvas = HUD.CreateCanvas("Journal", 12);
            root = canvas.gameObject;
            var dim = UI.Panel(root.transform, "Dim", new Color(0.03f, 0.02f, 0.03f, 0.93f));
            dim.sprite = null;
            dim.rectTransform.Stretch();

            var tabs = UI.Rect("Tabs", root.transform).Place(new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(900f, 54f));
            UI.HList(tabs, 14f);
            string[] names = { "Carte  [M]", "Carnet de bord  [J]", "Anomalies" };
            for (int i = 0; i < 3; i++)
            {
                var t = (Tab)i;
                var b = UI.Button(tabs, names[i], new Color(0.25f, 0.22f, 0.23f), () => Show(t), 22);
                UI.Size(b, 280, 50);
                tabButtons.Add(b);
            }
            var hint = UI.Label(root.transform, "[Échap] fermer", 16, UI.Dim, TextAnchor.MiddleRight);
            hint.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30f, -36f), new Vector2(300f, 30f));

            content = UI.Rect("Content", root.transform);
            content.Stretch(40f, 30f, 40f, 96f);
            root.SetActive(false);
        }

        void Update()
        {
            if (IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || (Input.GetKeyDown(KeyCode.M) && tab == Tab.Map) || (Input.GetKeyDown(KeyCode.J) && tab != Tab.Map)) { Close(); return; }
                if (Input.GetKeyDown(KeyCode.M)) Show(Tab.Map);
                else if (Input.GetKeyDown(KeyCode.J)) Show(Tab.Objectives);
                if (tab == Tab.Map) UpdateArrow();
                return;
            }
            if (UI.Blocking) return;
            if (Input.GetKeyDown(KeyCode.M)) Open(Tab.Map);
            else if (Input.GetKeyDown(KeyCode.J)) Open(Tab.Objectives);
        }

        public void OpenTab(int t) => Open((Tab)t);

        void Open(Tab t)
        {
            root.SetActive(true);
            UI.MenuOpen = true;
            UI.UpdateCursor();
            Sfx.Play(Sfx.Click, 0.5f);
            Show(t);
        }

        public static int ClosedFrame = -1;

        public void Close()
        {
            ClosedFrame = Time.frameCount;
            root.SetActive(false);
            UI.MenuOpen = false;
            UI.UpdateCursor();
        }

        void Show(Tab t)
        {
            tab = t;
            for (int i = 0; i < tabButtons.Count; i++)
                tabButtons[i].GetComponent<Image>().color = i == (int)t ? UI.Orange * 0.75f : new Color(0.25f, 0.22f, 0.23f);
            foreach (Transform c in content) Destroy(c.gameObject);
            mapRect = playerArrow = null;
            switch (t)
            {
                case Tab.Map: BuildMap(); break;
                case Tab.Objectives: BuildObjectives(); break;
                default: BuildAnomalies(); break;
            }
        }

        // ------------------------------------------------------------- map

        void BuildMap()
        {
            if (!mapTex) mapTex = MapTexture;
            var img = UI.Rect("Map", content).gameObject.AddComponent<RawImage>();
            img.texture = mapTex;
            mapRect = img.rectTransform;
            mapRect.Place(new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(MapSize, MapSize));
            var frame = img.gameObject.AddComponent<Outline>();
            frame.effectColor = new Color(1f, 0.62f, 0.3f, 0.5f);
            frame.effectDistance = new Vector2(2f, -2f);

            var d = Game.I.Data;
            foreach (var p in Places.All)
                if (p.Discovered) Icon(p.pos, p.Icon, p.Color, p.kind == PlaceKind.Wreck ? 18 : 24, p.name);
            for (int i = 0; i < d.beacons.Count; i++) Icon(d.beacons[i], "●", Beacons.ColorOf(i), 22, $"Balise {i + 1}");
            if (EventDirector.I && EventDirector.I.Signal) Icon(EventDirector.I.Signal.transform.position, "✦", UI.Gold, 26, "Signal ancien");
            var target = Objectives.CurrentTarget;
            if (target.HasValue) Icon(target.Value, "★", UI.Gold, 26, "Objectif");
            playerArrow = Icon(player.position, "▲", Color.white, 30, null).rectTransform;
            UpdateArrow();

            // right column: legend and discovered places
            var side = UI.Rect("Side", content);
            side.anchorMin = new Vector2(0f, 0f); side.anchorMax = new Vector2(1f, 1f);
            side.offsetMin = new Vector2(MapSize + 70f, 0f); side.offsetMax = Vector2.zero;
            UI.VList(side, 6f);
            int found = 0, total = 0;
            foreach (var p in Places.All) if (p.kind != PlaceKind.Ship) { total++; if (p.Discovered) found++; }
            var h = UI.Label(side, $"LIEUX DÉCOUVERTS  {found}/{total}", 24, UI.Orange, TextAnchor.MiddleLeft, FontStyle.Bold);
            UI.Size(h, -1, 40);
            var sb = new System.Text.StringBuilder();
            foreach (var p in Places.All)
            {
                if (p.kind == PlaceKind.Ship) continue;
                float dist = p.Distance(player.position);
                if (p.Discovered) sb.Append($"{UI.Col(p.Icon, p.Color)}  {p.name}  <color=#ffffff70>{dist:0} m</color>\n");
            }
            if (found < total) sb.Append($"\n<color=#ffffff70><i>{total - found} lieu(x) encore inconnu(s). Les hauteurs, les failles et les ruines valent le détour.</i></color>\n");
            sb.Append($"\n{UI.Col("▲", Color.white)} toi   {UI.Col("★", UI.Gold)} objectif   {UI.Col("●", Beacons.ColorOf(0))} balises [B]   {UI.Col("✦", UI.Gold)} signal");
            var list = UI.Label(side, sb.ToString(), 18, UI.Text, TextAnchor.UpperLeft);
            UI.Size(list, -1, 760);
        }

        Text Icon(Vector3 world, string glyph, Color c, int size, string label)
        {
            var t = UI.Label(mapRect, glyph, size, c, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.sizeDelta = new Vector2(40f, 40f);
            t.rectTransform.anchoredPosition = ToMap(world);
            if (label != null)
            {
                var l = UI.Label(t.transform, label, 14, new Color(c.r, c.g, c.b, 0.9f), TextAnchor.MiddleLeft);
                l.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(240f, 20f));
                l.rectTransform.pivot = new Vector2(0f, 0.5f);
            }
            return t;
        }

        static Vector2 ToMap(Vector3 w) => new Vector2(w.x / WorldBuilder.Size * MapSize, w.z / WorldBuilder.Size * MapSize);

        void UpdateArrow()
        {
            if (!playerArrow || !player) return;
            playerArrow.anchoredPosition = ToMap(player.position);
            var cam = Settings.GameCamera ? Settings.GameCamera.transform : player;
            playerArrow.localEulerAngles = new Vector3(0f, 0f, -cam.eulerAngles.y);
        }

        static Texture2D cachedMap;
        /// Shared relief map (journal map and minimap), rendered once per session.
        public static Texture2D MapTexture => cachedMap ? cachedMap : (cachedMap = RenderMap(512));

        /// Shaded relief of the terrain, in dusty Martian colours, with a faint 100 m grid.
        static Texture2D RenderMap(int res)
        {
            var td = World.I.Builder.Terrain.terrainData;
            var tex = new Texture2D(res, res, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[res * res];
            float min = float.MaxValue, max = float.MinValue;
            var hs = new float[res * res];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float h = td.GetInterpolatedHeight(x / (res - 1f), y / (res - 1f));
                    hs[y * res + x] = h;
                    min = Mathf.Min(min, h); max = Mathf.Max(max, h);
                }
            Vector3 light = new Vector3(-1f, 1.6f, 1f).normalized;
            Color low = new Color(0.32f, 0.15f, 0.09f), mid = new Color(0.66f, 0.36f, 0.2f), high = new Color(0.86f, 0.64f, 0.44f);
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    var n = td.GetInterpolatedNormal(x / (res - 1f), y / (res - 1f));
                    float k = Mathf.InverseLerp(min, max, hs[y * res + x]);
                    Color c = k < 0.5f ? Color.Lerp(low, mid, k * 2f) : Color.Lerp(mid, high, (k - 0.5f) * 2f);
                    c *= 0.5f + 0.75f * Mathf.Clamp01(Vector3.Dot(n, light));
                    float wx = x / (res - 1f) * WorldBuilder.Size, wz = y / (res - 1f) * WorldBuilder.Size;
                    if (Mathf.Repeat(wx, 100f) < 2.4f || Mathf.Repeat(wz, 100f) < 2.4f) c = Color.Lerp(c, Color.black, 0.25f);
                    c.a = 1f;
                    px[y * res + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------ logbook

        static readonly Color Paper = new Color(0.93f, 0.9f, 0.82f, 1f);
        static readonly Color PaperDark = new Color(0.86f, 0.82f, 0.72f, 1f);
        static readonly Color Ink = new Color(0.2f, 0.14f, 0.1f, 1f);
        static readonly Color InkSoft = new Color(0.2f, 0.14f, 0.1f, 0.6f);
        static readonly Color Stamp = new Color(0.9f, 0.42f, 0.1f, 1f);

        /// The mission logbook: a leather-bound two-page notebook. Left page: the current mission brief;
        /// right page: the log of every step, dated by sol.
        void BuildObjectives()
        {
            var g = Game.I;
            var d = g.Data;
            int cur = d.objective;

            var cover = UI.Panel(content, "Cover", new Color(0.22f, 0.14f, 0.09f, 1f));
            cover.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1520f, 880f));
            cover.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var co = cover.gameObject.AddComponent<Outline>();
            co.effectColor = UI.Bronze; co.effectDistance = new Vector2(3f, -3f);

            var left = Page(cover.transform, -1);
            var right = Page(cover.transform, 1);
            var spine = UI.Panel(cover.transform, "Spine", new Color(0.12f, 0.08f, 0.05f, 1f));
            spine.sprite = null;
            spine.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 840f));
            spine.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            var ribbon = UI.Panel(cover.transform, "Ribbon", Stamp);
            ribbon.sprite = null;
            ribbon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(520f, 12f), new Vector2(22f, 120f));
            ribbon.rectTransform.pivot = new Vector2(0.5f, 1f);

            // ---- left page: current mission
            var head = UI.Label(left, "CARNET DE BORD", 34, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(44f, -34f), new Vector2(600f, 46f));
            var sub = UI.Label(left, $"Mission Mars Bloom · Nations unies          <b>Sol {d.sol}</b>", 18, InkSoft, TextAnchor.UpperLeft);
            sub.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, -80f), new Vector2(620f, 26f));
            Rule(left, -112f);

            var step = Objectives.Current;
            if (step != null)
            {
                var tag = UI.Label(left, $"MISSION EN COURS  ·  N° {cur + 1:00} / {Objectives.Steps.Count}", 17, Stamp, TextAnchor.UpperLeft, FontStyle.Bold);
                tag.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, -134f), new Vector2(620f, 24f));
                var title = UI.Label(left, step.title, 32, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
                title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, -164f), new Vector2(620f, 90f));
                var brief = UI.Label(left, step.hint, 21, Ink, TextAnchor.UpperLeft);
                brief.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, -262f), new Vector2(610f, 150f));

                float y = -428f;
                if (step.progress != null)
                {
                    var pl = UI.Label(left, "Progression   " + step.progress(g), 19, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
                    pl.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, y), new Vector2(620f, 26f));
                    y -= 34f;
                }
                var target = Objectives.CurrentTarget;
                if (target.HasValue && player)
                {
                    float dist = Vector3.Distance(new Vector3(player.position.x, 0f, player.position.z), new Vector3(target.Value.x, 0f, target.Value.z));
                    var tl = UI.Label(left, $"Repère  ★  à {dist:0} m  <size=16>(boussole et minimap)</size>", 19, Ink, TextAnchor.UpperLeft);
                    tl.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, y), new Vector2(620f, 26f));
                    y -= 34f;
                }
                if (step.reward > 0)
                {
                    var rw = UI.Label(left, $"Récompense   +{step.reward} subventions de l'ONU", 19, InkSoft, TextAnchor.UpperLeft);
                    rw.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, y), new Vector2(620f, 26f));
                }
            }
            else
            {
                var done = UI.Label(left, "Toutes les missions sont accomplies.\nMars respire.", 30, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
                done.rectTransform.Place(new Vector2(0f, 1f), new Vector2(46f, -150f), new Vector2(620f, 120f));
            }

            // PIP's sticky note
            var note = UI.Panel(left, "PipNote", new Color(1f, 0.83f, 0.6f, 1f));
            note.rectTransform.Place(new Vector2(0f, 0f), new Vector2(46f, 40f), new Vector2(620f, 150f));
            note.rectTransform.localEulerAngles = new Vector3(0f, 0f, 1.2f);
            note.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.25f);
            var nt = UI.Label(note.transform, "<b>Note de PIP</b>\n" + PipNote(d), 18, Ink, TextAnchor.UpperLeft);
            nt.rectTransform.Stretch(20f, 12f, 20f, 12f);

            // ---- right page: the log
            var rh = UI.Label(right, "JOURNAL DES MISSIONS", 26, Ink, TextAnchor.UpperLeft, FontStyle.Bold);
            rh.rectTransform.Place(new Vector2(0f, 1f), new Vector2(44f, -38f), new Vector2(600f, 40f));
            var count = UI.Label(right, $"{Mathf.Min(cur, Objectives.Steps.Count)} / {Objectives.Steps.Count} accomplies", 18, InkSoft, TextAnchor.UpperRight);
            count.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-44f, -44f), new Vector2(300f, 26f));
            Rule(right, -112f);

            var area = UI.Rect("LogArea", right);
            area.Stretch(36f, 30f, 30f, 126f);
            ScrollIn(area, out var list);
            for (int i = 0; i < Objectives.Steps.Count; i++)
            {
                var s = Objectives.Steps[i];
                var row = UI.Rect("Entry", list);
                UI.Size(row, -1, i == cur ? 70 : 40);
                string sol = i < d.objectiveSols.Count ? $"Sol {d.objectiveSols[i]}" : (i < cur ? "Sol —" : "");
                Color c = i < cur ? InkSoft : i == cur ? Ink : new Color(Ink.r, Ink.g, Ink.b, 0.35f);
                var when = UI.Label(row, sol, 16, InkSoft, TextAnchor.UpperLeft);
                when.rectTransform.Place(new Vector2(0f, 1f), new Vector2(6f, -8f), new Vector2(80f, 24f));
                string mark = i < cur ? "✔" : i == cur ? "▶" : "○";
                string text = i <= cur + 1 ? s.title : "· · ·";
                var tl = UI.Label(row, $"{mark}  {(i == cur ? "<b>" + text + "</b>" : text)}", i == cur ? 22 : 19, c, TextAnchor.UpperLeft);
                tl.rectTransform.Place(new Vector2(0f, 1f), new Vector2(88f, -6f), new Vector2(440f, i == cur ? 64 : 34));
                if (i < cur)
                {
                    var st = UI.Label(row, "ACCOMPLIE", 14, Stamp, TextAnchor.MiddleCenter, FontStyle.Bold);
                    st.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, -6f), new Vector2(110f, 24f));
                    st.rectTransform.localEulerAngles = new Vector3(0f, 0f, -6f);
                    var so = st.gameObject.AddComponent<Outline>();
                    so.effectColor = new Color(Stamp.r, Stamp.g, Stamp.b, 0.5f);
                }
                else if (i == cur)
                {
                    var hl = UI.Panel(row, "Highlight", new Color(1f, 0.6f, 0.25f, 0.18f));
                    hl.rectTransform.Stretch(80f, 0f, 0f, 0f);
                    hl.transform.SetAsFirstSibling();
                    if (s.progress != null)
                    {
                        var pr = UI.Label(row, s.progress(g), 15, Stamp, TextAnchor.LowerRight, FontStyle.Bold);
                        pr.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-14f, 6f), new Vector2(200f, 22f));
                    }
                }
            }
        }

        static string PipNote(SaveData d)
        {
            if (!d.roverGreeted) return "…bip ?";
            if (!d.steamDelivered) return "Je t'attends au pied de la rampe. De l'eau, commandant, de l'eau !";
            if (!d.roverFueled) return $"Un petit plein ? {Rover.FuelCost:0.0} kg d'ergols et je te suis. Mon antenne peut commander du matériel !";
            if (Objectives.Current == null) return "On a réussi. Bip. Je crois que j'ai une poussière dans l'objectif.";
            return "Je te suis partout. Appuie sur [R] face à moi pour commander via mon antenne. Bip !";
        }

        RectTransform Page(Transform cover, int side)
        {
            var p = UI.Panel(cover, side < 0 ? "LeftPage" : "RightPage", Paper);
            p.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(side * 372f, 0f), new Vector2(730f, 836f));
            p.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            // faint ruled lines
            for (float y = -150f; y > -800f; y -= 42f)
            {
                var l = UI.Panel(p.transform, "Line", new Color(0.55f, 0.45f, 0.35f, 0.08f));
                l.sprite = null;
                l.raycastTarget = false;
                l.rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, y), new Vector2(670f, 2f));
            }
            // darker edge towards the spine
            var shade = UI.Panel(p.transform, "Gutter", PaperDark);
            shade.sprite = null;
            shade.raycastTarget = false;
            shade.rectTransform.Place(new Vector2(side < 0 ? 1f : 0f, 0.5f), Vector2.zero, new Vector2(18f, 836f));
            shade.rectTransform.pivot = new Vector2(side < 0 ? 1f : 0f, 0.5f);
            return p.rectTransform;
        }

        static void Rule(RectTransform page, float y)
        {
            var r = UI.Panel(page, "Rule", UI.Bronze);
            r.sprite = null;
            r.rectTransform.Place(new Vector2(0f, 1f), new Vector2(44f, y), new Vector2(640f, 3f));
        }

        static void ScrollIn(RectTransform view, out RectTransform list)
        {
            var sr = view.gameObject.AddComponent<ScrollRect>();
            var bg = view.gameObject.AddComponent<Image>(); bg.color = new Color(0f, 0f, 0f, 0.001f);
            view.gameObject.AddComponent<RectMask2D>();
            list = UI.Rect("List", view);
            list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f); list.pivot = new Vector2(0.5f, 1f);
            list.offsetMin = list.offsetMax = Vector2.zero;
            UI.VList(list, 2f, new RectOffset(0, 0, 0, 12));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = list; sr.viewport = view; sr.horizontal = false; sr.scrollSensitivity = 40f; sr.movementType = ScrollRect.MovementType.Clamped;
        }

        // ------------------------------------------------------- anomalies

        void BuildAnomalies()
        {
            var scroll = Scroll(out var list);
            var head = UI.Label(list, $"ANOMALIES  {Clues.Count}/{Clues.All.Count}", 28, new Color(0.45f, 1f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Bold);
            UI.Size(head, -1, 50);
            var intro = UI.Label(list, "<i>Tout ce qui ne colle pas. Observations sur le terrain, glyphes des obélisques, analyses du musée.</i>", 17, UI.Dim, TextAnchor.UpperLeft);
            UI.Size(intro, -1, 34);
            foreach (var c in Clues.All)
            {
                bool has = Clues.Has(c.id);
                var card = UI.Panel(list, "Clue", has ? new Color(0.1f, 0.14f, 0.12f, 0.95f) : new Color(0.08f, 0.07f, 0.08f, 0.9f));
                UI.VList(card.transform, 4f, new RectOffset(18, 18, 10, 12));
                var t = UI.Label(card.transform, has ? $"<b>{c.title}</b>   <size=14><color=#ffffff70>{c.source}</color></size>" : $"<color=#ffffff50>???   <size=14>{c.source}</size></color>",
                    20, has ? new Color(0.6f, 1f, 0.8f) : UI.Dim, TextAnchor.UpperLeft);
                if (has) UI.Label(card.transform, c.text, 17, UI.Text, TextAnchor.UpperLeft);
            }
        }

        RectTransform Scroll(out RectTransform list)
        {
            var view = UI.Rect("Scroll", content);
            view.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 900f));
            view.pivot = new Vector2(0.5f, 0.5f);
            var sr = view.gameObject.AddComponent<ScrollRect>();
            var bg = view.gameObject.AddComponent<Image>(); bg.color = new Color(0f, 0f, 0f, 0.01f);
            view.gameObject.AddComponent<RectMask2D>();
            list = UI.Rect("List", view);
            list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f); list.pivot = new Vector2(0.5f, 1f);
            list.offsetMin = list.offsetMax = Vector2.zero;
            UI.VList(list, 8f, new RectOffset(10, 10, 6, 20));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = list; sr.viewport = view; sr.horizontal = false; sr.scrollSensitivity = 40f; sr.movementType = ScrollRect.MovementType.Clamped;
            return view;
        }
    }
}
