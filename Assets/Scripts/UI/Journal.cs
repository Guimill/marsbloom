using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The explorer's personal terminal ([Tab] last page, [M] map, [J] missions): a sci-fi codex in the mission palette (orange,
    /// bronze, the cyan of the screens) - dark glass with scanlines, a header bar, a vertical navigation on the
    /// left, framed panels with corner brackets. Tabs: map, missions, anomalies, contracts, atmosphere.
    /// (The previous paper notebook is kept in Docs/Legacy/Journal_v1.cs.)
    public class Journal : MonoBehaviour
    {
        public static Journal I;
        public Transform player;
        public bool IsOpen => root && root.activeSelf;

        enum Tab { Map, Missions, Contracts, Atmosphere, Catalogue, Lexicon, Achievements }
        static string[] TabNames => new[] { (L.En ? "MAP" : "CARTE"), "MISSIONS", (L.En ? "CONTRACTS" : "CONTRATS"), (L.En ? "ATMOSPHERE" : "ATMOSPHÈRE"), "CATALOGUE", (L.En ? "LEXICON" : "LEXIQUE"), L.T("SUCCÈS", "ACHIEVEMENTS") };
        static readonly string[] TabKeys = { "[M]", "[J]", "", "", "", "", "" };
        Tab lastTab = Tab.Missions;
        string selectedTreasure, selectedLex;
        Tab tab;
        GameObject root;
        RectTransform content;
        Text headerRight, footer;
        readonly List<(Image bg, Image accent, Text label)> nav = new List<(Image, Image, Text)>();
        Texture2D mapTex;
        RectTransform mapRect, playerArrow;
        const float MapSize = 820f;
        int selectedMission = -1;

        // palette
        static readonly Color Glass = new Color(0.03f, 0.04f, 0.05f, 0.94f);
        static readonly Color PanelC = new Color(0.07f, 0.08f, 0.09f, 0.9f);
        static readonly Color Line = new Color(1f, 0.55f, 0.2f, 0.55f);
        static readonly Color Amber = UI.Orange;
        static readonly Color Cyan = UI.Blue;
        static readonly Color Faint = new Color(1f, 1f, 1f, 0.45f);

        void Awake() => I = this;

        /// The language changed: the logbook rebuilt in the new one (closed).
        public void Relocalize()
        {
            if (IsOpen) Close();
            UI.Retire(root);
            nav.Clear();
            Start();
        }

        void Start()
        {
            var canvas = HUD.CreateCanvas("Journal", 12);
            root = canvas.gameObject;

            var bg = UI.Panel(root.transform, "Glass", Glass);
            bg.sprite = null;
            bg.rectTransform.Stretch();
            var scan = UI.Rect("Scanlines", root.transform).gameObject.AddComponent<RawImage>();
            scan.texture = Scanlines();
            scan.uvRect = new Rect(0f, 0f, 1f, Screen.height / 4f);
            scan.raycastTarget = false;
            scan.rectTransform.Stretch();

            // header bar
            var head = UI.Panel(root.transform, "Header", new Color(0.09f, 0.06f, 0.04f, 0.95f));
            head.sprite = null;
            head.rectTransform.Place(new Vector2(0f, 1f), Vector2.zero, new Vector2(0f, 64f));
            head.rectTransform.anchorMax = new Vector2(1f, 1f);
            HLine(head.transform, 0f, Amber, 2f, true);
            var title = UI.Label(head.transform, (L.En ? "MARS BLOOM  <size=18><color=#ffffff88>//  COMMANDER'S PERSONAL TERMINAL</color></size>" : "MARS BLOOM  <size=18><color=#ffffff88>//  TERMINAL PERSONNEL DU COMMANDANT</color></size>"), 26, Amber, TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.Stretch(40f, 0f, 600f, 0f);
            headerRight = UI.Label(head.transform, "", 18, UI.Text, TextAnchor.MiddleRight);
            headerRight.rectTransform.Stretch(600f, 0f, 40f, 0f);

            // navigation
            var navR = UI.Rect("Nav", root.transform);
            navR.Place(new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(270f, 560f));
            UI.VList(navR, 8f);
            for (int i = 0; i < TabNames.Length; i++)
            {
                var t = (Tab)i;
                var b = UI.Button(navR, "", PanelC, () => Show(t), 20);
                UI.Size(b, 270, 58);
                var img = b.GetComponent<Image>();
                var lbl = b.GetComponentInChildren<Text>();
                lbl.text = $"{TabNames[i]}  <size=14><color=#ffffff66>{TabKeys[i]}</color></size>";
                lbl.alignment = TextAnchor.MiddleLeft;
                lbl.rectTransform.Stretch(26f, 0f, 8f, 0f);
                var acc = UI.Panel(b.transform, "Accent", Amber);
                acc.sprite = null;
                acc.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 58f));
                acc.rectTransform.pivot = new Vector2(0f, 0.5f);
                nav.Add((img, acc, lbl));
            }

            footer = UI.Label(root.transform, "", 15, Faint, TextAnchor.LowerLeft);
            footer.rectTransform.Place(new Vector2(0f, 0f), new Vector2(40f, 24f), new Vector2(900f, 22f));
            var esc = UI.Label(root.transform, (L.En ? "[Esc] close" : "[Échap] fermer"), 16, Faint, TextAnchor.LowerRight);
            esc.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-40f, 24f), new Vector2(300f, 22f));

            content = UI.Rect("Content", root.transform);
            content.Stretch(340f, 60f, 40f, 96f);
            root.SetActive(false);
        }

        void Update()
        {
            if (IsOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Tab) || (Input.GetKeyDown(KeyCode.M) && tab == Tab.Map) || (Input.GetKeyDown(KeyCode.J) && tab == Tab.Missions)) { Close(); return; }
                if (Input.GetKeyDown(KeyCode.M)) Show(Tab.Map);
                else if (Input.GetKeyDown(KeyCode.J)) Show(Tab.Missions);
                if (tab == Tab.Map) UpdateArrow();
                var d = Game.I.Data;
                headerRight.text = $"SOL {d.sol}   <color=#ffffff55>·</color>   ARCADIA PLANITIA   <color=#ffffff55>·</color>   " +
                                   UI.Col((L.En ? $"UN LINK {(Mathf.Repeat(Time.time, 1.6f) < 1.2f ? "●" : "○")}" : $"LIAISON ONU {(Mathf.Repeat(Time.time, 1.6f) < 1.2f ? "●" : "○")}"), Cyan);
                return;
            }
            if (UI.Blocking) return;
            if (Input.GetKeyDown(KeyCode.M)) Open(Tab.Map);
            else if (Input.GetKeyDown(KeyCode.J)) Open(Tab.Missions);
            else if (Input.GetKeyDown(KeyCode.Tab)) Open(lastTab);       // [Tab]: the journal, on the last page read
        }

        public void OpenTab(int t) => Open((Tab)t);

        void Open(Tab t)
        {
            root.SetActive(true);
            UI.MenuOpen = true;
            UI.UpdateCursor();
            Sfx.Play(Sfx.Click, 0.5f);
            selectedMission = -1;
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
            if (t != tab) Sfx.Play(Sfx.Click, 0.25f, 0.2f);
            tab = t;
            lastTab = t;
            for (int i = 0; i < nav.Count; i++)
            {
                bool sel = i == (int)t;
                nav[i].bg.color = sel ? new Color(0.24f, 0.12f, 0.05f, 0.95f) : PanelC;
                nav[i].accent.enabled = sel;
                nav[i].label.color = sel ? Amber : UI.Text;
            }
            foreach (Transform c in content) Destroy(c.gameObject);
            mapRect = playerArrow = null;
            switch (t)
            {
                case Tab.Map: BuildMap(); break;
                case Tab.Missions: BuildMissions(); break;
                case Tab.Contracts: BuildContracts(); break;
                case Tab.Catalogue: BuildCatalogue(); break;
                case Tab.Lexicon: BuildLexicon(); break;
                case Tab.Achievements: BuildAchievements(); break;
                default: BuildAtmosphere(); break;
            }
            footer.text = t switch
            {
                Tab.Map => (L.En ? "Topographic map · orbital surveys · places confirmed on the ground" : "Carte topographique · relevés orbitaux · lieux confirmés au sol"),
                Tab.Missions => (L.En ? "UN mission orders · click a mission for its sheet" : "Ordres de mission de l'ONU · clique une mission pour sa fiche"),
                Tab.Contracts => (L.En ? "Open contracts from the museum and the UN" : "Contrats ouverts du musée et de l'ONU"),
                Tab.Catalogue => (L.En ? "Martian treasures discovered · click a piece for its sheet · sold at the lander terminal" : "Trésors martiens découverts · clique une pièce pour sa fiche · vente au terminal du vaisseau"),
                Tab.Achievements => L.T("Succès du commandant · les secrets ne se révèlent qu'une fois trouvés", "The commander's achievements · secrets only show once found"),
                Tab.Lexicon => (L.En ? "Tools, machines, propellant network and capsules · click a sheet · orders at the terminal (EARTH ORDER)" : "Outils, machines, réseau d'ergols et capsules · clique une fiche · commandes au terminal (COMMANDE TERRE)"),
                _ => (L.En ? "Helmet atmospheric sensors" : "Capteurs atmosphériques du casque"),
            };
        }

        // ----------------------------------------------------------- frames

        /// A framed panel: dark glass, thin amber border, bright corner brackets, optional title strip.
        static RectTransform Frame(Transform parent, string title, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var p = UI.Panel(parent, "Frame", PanelC);
            p.sprite = null;
            var r = p.rectTransform;
            r.Place(anchor, pos, size);
            var o = p.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(1f, 0.55f, 0.2f, 0.25f);
            o.effectDistance = new Vector2(1f, -1f);
            foreach (var (ax, ay) in new[] { (0f, 0f), (1f, 0f), (0f, 1f), (1f, 1f) })
            {
                for (int k = 0; k < 2; k++)
                {
                    var b = UI.Panel(p.transform, "Bracket", Amber);
                    b.sprite = null;
                    b.raycastTarget = false;
                    b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(ax, ay);
                    b.rectTransform.pivot = new Vector2(ax, ay);
                    b.rectTransform.sizeDelta = k == 0 ? new Vector2(26f, 3f) : new Vector2(3f, 26f);
                    b.rectTransform.anchoredPosition = Vector2.zero;
                }
            }
            if (!string.IsNullOrEmpty(title))
            {
                var t = UI.Label(p.transform, title, 18, Amber, TextAnchor.UpperLeft, FontStyle.Bold);
                t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(22f, -14f), new Vector2(size.x - 44f, 26f));
                HLine(p.transform, -44f, Line, 1f, false, 22f);
            }
            return r;
        }

        static void HLine(Transform parent, float y, Color c, float h, bool bottom, float inset = 0f)
        {
            var l = UI.Panel(parent, "Line", c);
            l.sprite = null;
            l.raycastTarget = false;
            var r = l.rectTransform;
            r.anchorMin = new Vector2(0f, bottom ? 0f : 1f);
            r.anchorMax = new Vector2(1f, bottom ? 0f : 1f);
            r.pivot = new Vector2(0.5f, bottom ? 0f : 1f);
            r.offsetMin = new Vector2(inset, bottom ? 0f : y - h);
            r.offsetMax = new Vector2(-inset, bottom ? h : y);
        }

        static Text Txt(Transform parent, string s, int size, Color c, Vector2 pos, Vector2 box, TextAnchor a = TextAnchor.UpperLeft, FontStyle st = FontStyle.Normal)
        {
            var t = UI.Label(parent, s, size, c, a, st);
            t.rectTransform.Place(new Vector2(0f, 1f), pos, box);
            return t;
        }

        static void Meter(Transform parent, string label, string value, float fill, Color c, float y, float width)
        {
            Txt(parent, label, 17, Faint, new Vector2(24f, y), new Vector2(260f, 24f));
            Txt(parent, value, 19, c, new Vector2(24f, y), new Vector2(width - 48f, 24f), TextAnchor.UpperRight, FontStyle.Bold);
            var back = UI.Bar(parent, "Meter", new Color(1f, 1f, 1f, 0.07f), c, out var f);
            back.rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, y - 30f), new Vector2(width - 48f, 6f));
            UI.SetFill(f, fill);
            // tick marks every 10 %
            for (int i = 1; i < 10; i++)
            {
                var tk = UI.Panel(back.transform, "Tick", new Color(0f, 0f, 0f, 0.5f));
                tk.sprite = null;
                tk.rectTransform.Place(new Vector2(i / 10f, 0f), Vector2.zero, new Vector2(2f, 6f));
            }
        }

        // ------------------------------------------------------------- map

        void BuildMap()
        {
            var frame = Frame(content, (L.En ? "TOPOGRAPHIC SURVEY  ·  900 × 900 m" : "RELEVÉ TOPOGRAPHIQUE  ·  900 × 900 m"), new Vector2(0f, 1f), Vector2.zero, new Vector2(MapSize + 44f, MapSize + 70f));
            if (!mapTex) mapTex = MapTexture;
            var img = UI.Rect("Map", frame).gameObject.AddComponent<RawImage>();
            img.texture = mapTex;
            img.color = new Color(1f, 0.95f, 0.9f, 0.95f);
            mapRect = img.rectTransform;
            mapRect.Place(new Vector2(0f, 1f), new Vector2(22f, -54f), new Vector2(MapSize, MapSize));

            var d = Game.I.Data;
            foreach (var p in Places.All)
                if (p.Discovered) Icon(p.pos, p.Icon, p.Color, p.kind == PlaceKind.Wreck ? 18 : 24, p.name);
            if (EventDirector.I && EventDirector.I.Signal) Icon(EventDirector.I.Signal.transform.position, "✦", UI.Gold, 26, (L.En ? "Ancient signal" : "Signal ancien"));
            var target = Objectives.CurrentTarget;
            if (target.HasValue) Icon(target.Value, "★", UI.Gold, 26, (L.En ? "Objective" : "Objectif"));
            playerArrow = Icon(player.position, "▲", Color.white, 30, null).rectTransform;
            UpdateArrow();

            int found = 0, total = 0;
            foreach (var p in Places.All) if (p.kind != PlaceKind.Ship) { total++; if (p.Discovered) found++; }
            var side = Frame(content, (L.En ? $"CONFIRMED PLACES  {found}/{total}" : $"LIEUX CONFIRMÉS  {found}/{total}"), new Vector2(0f, 1f), new Vector2(MapSize + 70f, 0f), new Vector2(560f, MapSize + 70f));
            var sb = new System.Text.StringBuilder();
            foreach (var p in Places.All)
            {
                if (p.kind == PlaceKind.Ship || !p.Discovered) continue;
                sb.Append($"{UI.Col(p.Icon, p.Color)}   {p.name}   <color=#ffffff60>{p.Distance(player.position):0} m</color>\n");
            }
            if (found < total) sb.Append((L.En ? $"\n<color=#ffffff60><i>{total - found} unidentified signature(s). The heights, the rifts and the storm still hide a lot.</i></color>\n" : $"\n<color=#ffffff60><i>{total - found} signature(s) non identifiée(s). Les hauteurs, les failles et la tempête cachent encore beaucoup.</i></color>\n"));
            Txt(side, sb.ToString(), 18, UI.Text, new Vector2(24f, -60f), new Vector2(512f, 640f));
            Txt(side, (L.En ? $"{UI.Col("▲", Color.white)} you    {UI.Col("★", UI.Gold)} objective    {UI.Col("✦", UI.Gold)} signal" : $"{UI.Col("▲", Color.white)} toi    {UI.Col("★", UI.Gold)} objectif    {UI.Col("✦", UI.Gold)} signal"),
                16, Faint, new Vector2(24f, -(MapSize + 20f)), new Vector2(520f, 24f));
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

        // ---------------------------------------------------------- missions

        /// Left: every mission order (done / current / locked); right: the selected order's file.
        void BuildMissions()
        {
            var g = Game.I;
            var d = g.Data;
            int cur = d.objective;
            int n = Objectives.Steps.Count;
            int sel = selectedMission >= 0 ? selectedMission : Mathf.Min(cur, n - 1);

            var listF = Frame(content, (L.En ? $"MISSION ORDERS  ·  {Mathf.Min(cur, n)}/{n}" : $"ORDRES DE MISSION  ·  {Mathf.Min(cur, n)}/{n}"), new Vector2(0f, 1f), Vector2.zero, new Vector2(560f, 890f));
            var area = UI.Rect("Area", listF);
            area.Stretch(16f, 16f, 16f, 56f);
            var list = ScrollIn(area);
            for (int i = 0; i < n; i++)
            {
                int idx = i;
                bool done = i < cur, now = i == cur, known = i <= cur + 1;
                var s = Objectives.Steps[i];
                string mark = done ? UI.Col("✔", UI.Green) : now ? UI.Col("▶", Amber) : UI.Col("◇", Faint);
                string name = known ? s.title : (L.En ? "Data locked" : "Données verrouillées");
                var b = UI.Button(list, "", i == sel ? new Color(0.24f, 0.12f, 0.05f, 0.95f) : new Color(1f, 1f, 1f, 0.03f),
                    () => { selectedMission = idx; Show(Tab.Missions); }, 18, known);
                UI.Size(b, -1, 46);
                var lbl = b.GetComponentInChildren<Text>();
                lbl.alignment = TextAnchor.MiddleLeft;
                lbl.rectTransform.Stretch(14f, 0f, 10f, 0f);
                lbl.text = $"<size=13><color=#ffffff55>{i + 1:00}</color></size>   {mark}   {(now ? "<b>" + name + "</b>" : name)}";
                lbl.color = known ? (done ? new Color(1f, 1f, 1f, 0.6f) : UI.Text) : new Color(1f, 1f, 1f, 0.3f);
            }

            // ---- the mission file
            var s2 = Objectives.Steps[Mathf.Clamp(sel, 0, n - 1)];
            bool isDone = sel < cur, isNow = sel == cur;
            var file = Frame(content, (L.En ? $"MISSION SHEET  ·  No. {sel + 1:00}" : $"FICHE DE MISSION  ·  N° {sel + 1:00}"), new Vector2(0f, 1f), new Vector2(590f, 0f), new Vector2(820f, 600f));
            Txt(file, isDone ? UI.Col((L.En ? "COMPLETED" : "ACCOMPLIE"), UI.Green) + (sel < d.objectiveSols.Count ? (L.En ? $"  <color=#ffffff60>· sol {d.objectiveSols[sel]}</color>" : $"  <color=#ffffff60>· sol {d.objectiveSols[sel]}</color>") : "")
                             : isNow ? UI.Col((L.En ? "IN PROGRESS" : "EN COURS"), Amber) : UI.Col((L.En ? "UPCOMING" : "À VENIR"), Faint), 16, UI.Text, new Vector2(24f, -62f), new Vector2(760f, 22f), TextAnchor.UpperLeft, FontStyle.Bold);
            Txt(file, s2.title, 34, UI.Text, new Vector2(24f, -92f), new Vector2(770f, 50f), TextAnchor.UpperLeft, FontStyle.Bold);
            Txt(file, UI.NoKeys(s2.hint), 20, new Color(1f, 1f, 1f, 0.85f), new Vector2(24f, -150f), new Vector2(770f, 170f));
            float y = -340f;
            if (isNow && s2.progress != null)
            {
                Txt(file, (L.En ? "PROGRESS" : "PROGRESSION"), 15, Faint, new Vector2(24f, y), new Vector2(300f, 22f), TextAnchor.UpperLeft, FontStyle.Bold);
                Txt(file, s2.progress(g), 22, Amber, new Vector2(24f, y - 24f), new Vector2(770f, 30f), TextAnchor.UpperLeft, FontStyle.Bold);
                y -= 70f;
            }
            var target = isNow ? Objectives.CurrentTarget : null;
            if (target.HasValue && player)
            {
                float dist = Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(target.Value.x, target.Value.z));
                Txt(file, (L.En ? "MARKER" : "REPÈRE"), 15, Faint, new Vector2(24f, y), new Vector2(300f, 22f), TextAnchor.UpperLeft, FontStyle.Bold);
                Txt(file, (L.En ? $"{UI.Col("★", UI.Gold)}  {dist:0} m away  <size=16><color=#ffffff60>(compass, minimap)</color></size>" : $"{UI.Col("★", UI.Gold)}  à {dist:0} m  <size=16><color=#ffffff60>(boussole, minimap)</color></size>"), 20, UI.Text, new Vector2(24f, y - 24f), new Vector2(770f, 30f));
                y -= 70f;
            }
            if (s2.reward > 0)
            {
                Txt(file, (L.En ? "REWARD" : "RÉCOMPENSE"), 15, Faint, new Vector2(24f, y), new Vector2(300f, 22f), TextAnchor.UpperLeft, FontStyle.Bold);
                Txt(file, UI.Col(L.En ? $"+{s2.reward} grants" : $"+{s2.reward} subventions", Cyan), 20, UI.Text, new Vector2(24f, y - 24f), new Vector2(770f, 30f));
            }

            // ---- PIP's transmission
            var com = Frame(content, "TRANSMISSION  ·  PIP", new Vector2(0f, 1f), new Vector2(590f, -630f), new Vector2(820f, 260f));
            var face = UI.Panel(com, "Pip", new Color(0.05f, 0.18f, 0.2f, 1f));
            face.sprite = null;
            face.rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, -64f), new Vector2(120f, 120f));
            var eyes = UI.Label(face.transform, "◉ ◉", 34, Cyan, TextAnchor.MiddleCenter, FontStyle.Bold);
            eyes.rectTransform.Stretch();
            Txt(com, "“" + PipNote(d) + "”", 20, UI.Text, new Vector2(170f, -64f), new Vector2(620f, 170f));
        }

        /// Every achievement: the earned ones with their name, line and sol; the steps' still to come masked with
        /// their quest number; the secret ones only "???" (nothing hidden is named before it is found).
        void BuildAchievements()
        {
            var d = Game.I.Data;
            var all = Achievements.All;
            var listF = Frame(content, L.T($"SUCCÈS  ·  {Achievements.Unlocked}/{all.Count}", $"ACHIEVEMENTS  ·  {Achievements.Unlocked}/{all.Count}"),
                new Vector2(0f, 1f), Vector2.zero, new Vector2(1410f, 890f));
            var area = UI.Rect("Area", listF);
            area.Stretch(16f, 16f, 16f, 56f);
            var list = ScrollIn(area);
            Color violet = new Color(0.75f, 0.55f, 1f);
            for (int i = 0; i < all.Count; i++)
            {
                var a = all[i];
                int k = d.achievements.IndexOf(a.id);
                bool got = k >= 0, secret = a.step < 0;
                var row = UI.Panel(list, "Ach", got ? new Color(0.24f, 0.12f, 0.05f, 0.7f) : new Color(1f, 1f, 1f, 0.03f));
                row.sprite = null;
                row.raycastTarget = false;
                UI.Size(row, -1, 58);
                string mark = got ? UI.Col("★", secret ? violet : UI.Gold) : UI.Col("☆", Faint);
                string name = got ? $"<b>{a.name}</b>" : "???";
                string tag = secret ? UI.Col(L.T("SECRET", "SECRET"), got ? violet : new Color(violet.r, violet.g, violet.b, 0.45f))
                                    : $"<color=#ffffff55>{L.T("QUÊTE", "QUEST")} {a.step + 1:00}</color>";
                var top = UI.Label(row.transform, $"{mark}   {name}   <size=13>{tag}</size>", 20, got ? UI.Text : new Color(1f, 1f, 1f, 0.35f), TextAnchor.UpperLeft);
                top.rectTransform.Stretch(16f, 4f, 200f, 28f);
                var line = UI.Label(row.transform, got ? a.desc : secret ? L.T("Un secret de Mars. Il faut le trouver.", "A Martian secret. You have to find it.")
                                                          : L.T("Se débloque en terminant la quête.", "Unlocks when the quest is done."),
                    15, got ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.3f), TextAnchor.UpperLeft);
                line.rectTransform.Stretch(52f, 32f, 200f, 4f);
                var when = UI.Label(row.transform, got && k < d.achievementSols.Count ? $"SOL {d.achievementSols[k]}" : "", 15, Faint, TextAnchor.MiddleRight, FontStyle.Bold);
                when.rectTransform.Stretch(1000f, 0f, 20f, 0f);
            }
        }

        static string PipNote(SaveData d)
        {
            if (!d.roverGreeted) return "…bip ?";
            if (!d.steamDelivered) return (L.En ? "I'll wait for you at the foot of the ramp. Water, commander, water!" : "Je t'attends au pied de la rampe. De l'eau, commandant, de l'eau !");
            if (!d.roverFueled) return L.T($"Un petit plein ? {Rover.FuelCost:0.0} kg d'ergols (bouton orange ERGOLS, à la station d'eau), puis un câble de la prise d'ergols branché sur moi, et je te suis !",
                                           $"Fill me up? {Rover.FuelCost:0.0} kg of propellant (orange PROPELLANT button, at the water station), then a cable from the propellant inlet plugged into me, and I'll follow you!");
            if (Rover.I && Rover.I.Dry) return L.T("À sec ! Je t'attends au vaisseau : un câble de la prise d'ergols branché sur moi, et je repars.",
                                                   "Dry! I'm waiting at the lander: a cable from the propellant inlet plugged into me, and I'm off again.");
            if (Objectives.Current == null) return (L.En ? "We did it. Beep. I think I have some dust in my lens." : "On a réussi. Bip. Je crois que j'ai une poussière dans l'objectif.");
            return (L.En ? "I follow you everywhere. Press [R] facing me to order through my antenna. Beep!" : "Je te suis partout. Appuie sur [R] face à moi pour commander via mon antenne. Bip !");
        }

        // ---------------------------------------------------------- catalogue

        /// Left: every treasure, by category (cards framed in their rarity colour, the unknown ones masked);
        /// right: the selected piece's file.
        void BuildCatalogue()
        {
            var g = Game.I;
            const float listW = 990f, cardH = 178f, gap = 10f;
            var listF = Frame(content, (L.En ? $"TREASURE CATALOGUE  ·  {g.DiscoveredCount}/{GameDB.Treasures.Count}" : $"CATALOGUE DES TRÉSORS  ·  {g.DiscoveredCount}/{GameDB.Treasures.Count}"), new Vector2(0f, 1f), Vector2.zero, new Vector2(listW, 890f));
            var area = UI.Rect("Area", listF);
            area.Stretch(16f, 16f, 16f, 56f);
            var list = ScrollIn(area);
            float avail = listW - 32f - 14f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((avail + gap) / (165f + gap)));
            float cw = (avail - gap * (cols - 1)) / cols;
            if (selectedTreasure == null)
            {
                var firstKnown = GameDB.Treasures.Find(x => g.IsDiscovered(x.id));
                selectedTreasure = firstKnown != null ? firstKnown.id : GameDB.Treasures[0].id;
            }
            for (int cat = 0; cat < GameDB.CategoryName.Length; cat++)
            {
                var items = GameDB.Treasures.FindAll(x => (int)x.category == cat);
                if (items.Count == 0) continue;
                int found = items.FindAll(x => g.IsDiscovered(x.id)).Count;
                var head = UI.Label(list, $"{GameDB.CategoryName[cat].ToUpper()}   <size=15><color=#ffffff70>{found}/{items.Count}</color></size>", 19,
                    GameDB.CategoryColor[cat], TextAnchor.LowerLeft, FontStyle.Bold);
                UI.Size(head, -1, 34);
                int rows = Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)cols));
                var row = UI.Rect("Row", list);
                UI.Size(row, -1, rows * cardH + (rows - 1) * gap);
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(cw, cardH);
                grid.spacing = new Vector2(gap, gap);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;
                foreach (var tr in items)
                {
                    // a picture of the piece, its name under it; an undiscovered piece is only a dark silhouette
                    bool known = g.IsDiscovered(tr.id);
                    Color rc = GameDB.RarityColor[(int)tr.rarity];
                    string id = tr.id;
                    bool sel = id == selectedTreasure;
                    var b = UI.Button(row, "", sel ? Codex.Selected : known ? new Color(0.08f, 0.09f, 0.1f, 0.95f) : new Color(1f, 1f, 1f, 0.03f),
                        () => { selectedTreasure = id; Show(Tab.Catalogue); }, 14);
                    if (sel) Codex.Brackets(b.transform, 16f);
                    var bar = UI.Panel(b.transform, "Rarity", known ? rc : new Color(0.3f, 0.3f, 0.3f));
                    bar.sprite = null;
                    bar.raycastTarget = false;
                    bar.rectTransform.anchorMin = new Vector2(0f, 1f); bar.rectTransform.anchorMax = new Vector2(1f, 1f);
                    bar.rectTransform.pivot = new Vector2(0.5f, 1f);
                    bar.rectTransform.offsetMin = new Vector2(0f, -3f); bar.rectTransform.offsetMax = Vector2.zero;
                    var picArea = UI.Rect("PicArea", b.transform);
                    picArea.Stretch(8f, 30f, 8f, 8f);
                    var pic = DeployView.Pic(picArea, known ? Thumbs.Treasure(tr) : Thumbs.Silhouette(tr), 0f);
                    if (!known && pic.texture) pic.color = new Color(0.32f, 0.34f, 0.37f, 0.9f);
                    var lbl = b.GetComponentInChildren<Text>();
                    lbl.alignment = TextAnchor.LowerCenter;
                    lbl.fontStyle = known ? FontStyle.Bold : FontStyle.Normal;
                    lbl.rectTransform.Stretch(6f, 6f, 6f, 6f);
                    lbl.text = known ? tr.name : "???";
                    lbl.color = known ? UI.Text : Faint;
                    lbl.transform.SetAsLastSibling();
                }
            }

            // ---- the selected piece's file: a big picture, the name, a few lines
            var t = GameDB.Treasures.Find(x => x.id == selectedTreasure) ?? GameDB.Treasures[0];
            bool k = g.IsDiscovered(t.id);
            Color rcol = GameDB.RarityColor[(int)t.rarity];
            const float fw = 520f;
            var file = Frame(content, (L.En ? "PIECE SHEET" : "FICHE DE LA PIÈCE"), new Vector2(0f, 1f), new Vector2(listW + 30f, 0f), new Vector2(fw, 890f));
            var big = UI.Rect("BigPicture", file.transform);
            big.Place(new Vector2(0f, 1f), new Vector2(24f, -56f), new Vector2(fw - 48f, 380f));
            var glow = UI.Panel(big, "Glow", new Color(rcol.r, rcol.g, rcol.b, k ? 0.07f : 0.02f));
            glow.sprite = null;
            glow.raycastTarget = false;
            glow.rectTransform.Stretch();
            var bp = DeployView.Pic(big, k ? Thumbs.Treasure(t) : Thumbs.Silhouette(t), 10f);
            if (!k && bp.texture) bp.color = new Color(0.32f, 0.34f, 0.37f, 0.9f);
            Txt(file, UI.Col(GameDB.CategoryName[(int)t.category].ToUpper(), GameDB.CategoryColor[(int)t.category]) + "   " + UI.Col(GameDB.RarityName[(int)t.rarity].ToUpper(), rcol),
                15, UI.Text, new Vector2(24f, -452f), new Vector2(fw - 48f, 22f), TextAnchor.UpperLeft, FontStyle.Bold);
            Txt(file, k ? t.name : (L.En ? "Unknown piece" : "Pièce inconnue"), 30, UI.Text, new Vector2(24f, -478f), new Vector2(fw - 48f, 44f), TextAnchor.UpperLeft, FontStyle.Bold);
            Txt(file, k ? t.desc : (L.En ? "Not discovered yet." : "Pas encore découverte."), 18,
                new Color(1f, 1f, 1f, 0.8f), new Vector2(24f, -528f), new Vector2(fw - 48f, 200f));
            if (k)
            {
                Txt(file, (L.En ? $"IN BAG  <color=#ffffff>{g.Owned(t.id)}</color>        VALUE  <color=#ffffff>{t.Value}</color>" : $"EN SAC  <color=#ffffff>{g.Owned(t.id)}</color>        VALEUR  <color=#ffffff>{t.Value}</color>"), 16, Faint,
                    new Vector2(24f, -760f), new Vector2(fw - 48f, 24f), TextAnchor.UpperLeft, FontStyle.Bold).font = Codex.Mono;
                Txt(file, g.FirstDonation(t.id) ? UI.Col((L.En ? $"First donation to the museum pays double: {t.Value * 2} credits" : $"Premier don au musée payé double : {t.Value * 2} crédits"), UI.Gold) : UI.Col((L.En ? "On display at the museum" : "Exposée au musée"), Cyan),
                    17, UI.Text, new Vector2(24f, -792f), new Vector2(fw - 48f, 50f));
            }
        }

        // ------------------------------------------------------------ lexicon

        /// Every tool, machine, network part and capsule: pictures on the left, the selected one's file on the right
        /// (big picture, presentation, figures).
        void BuildLexicon()
        {
            const float listW = 990f, cardH = 178f, gap = 10f;
            var entries = Lexicon.Known;
            var listF = Frame(content, (L.En ? $"LEXICON  ·  {entries.Count} ENTRIES" : $"LEXIQUE  ·  {entries.Count} FICHES"), new Vector2(0f, 1f), Vector2.zero, new Vector2(listW, 890f));
            var area = UI.Rect("Area", listF);
            area.Stretch(16f, 16f, 16f, 56f);
            var list = ScrollIn(area);
            float avail = listW - 32f - 14f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((avail + gap) / (165f + gap)));
            float cw = (avail - gap * (cols - 1)) / cols;
            if (entries.Count == 0)
            {
                var none = UI.Label(list, (L.En ? "No entries yet: they are added as you discover tools, suits and machines." : "Aucune fiche pour l'instant : elles s'ajoutent à mesure que tu découvres outils, combinaisons et machines."), 18, UI.Dim, TextAnchor.UpperLeft, FontStyle.Italic);
                UI.Size(none, avail, 80f);
                return;
            }
            if (selectedLex == null || entries.Find(x => x.id == selectedLex) == null) selectedLex = entries[0].id;

            for (int gi = 0; gi < Lexicon.Groups.Length; gi++)
            {
                var items = entries.FindAll(x => x.group == Lexicon.Groups[gi]);
                if (items.Count == 0) continue;
                var head = UI.Label(list, $"{Lexicon.Groups[gi]}   <size=15><color=#ffffff70>{items.Count}</color></size>", 19, Lexicon.GroupColors[gi], TextAnchor.LowerLeft, FontStyle.Bold);
                UI.Size(head, -1, 34);
                int rows = Mathf.Max(1, Mathf.CeilToInt(items.Count / (float)cols));
                var row = UI.Rect("Row", list);
                UI.Size(row, -1, rows * cardH + (rows - 1) * gap);
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(cw, cardH);
                grid.spacing = new Vector2(gap, gap);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;
                foreach (var e in items)
                {
                    string id = e.id;
                    bool sel = id == selectedLex, own = e.owned();
                    var b = UI.Button(row, "", sel ? Codex.Selected : new Color(0.08f, 0.09f, 0.1f, 0.95f), () => { selectedLex = id; Show(Tab.Lexicon); }, 14);
                    if (sel) Codex.Brackets(b.transform, 16f);
                    var bar = UI.Panel(b.transform, "Colour", e.color);
                    bar.sprite = null;
                    bar.raycastTarget = false;
                    bar.rectTransform.anchorMin = new Vector2(0f, 1f); bar.rectTransform.anchorMax = new Vector2(1f, 1f);
                    bar.rectTransform.pivot = new Vector2(0.5f, 1f);
                    bar.rectTransform.offsetMin = new Vector2(0f, -3f); bar.rectTransform.offsetMax = Vector2.zero;
                    var picArea = UI.Rect("PicArea", b.transform);
                    picArea.Stretch(8f, 30f, 8f, 8f);
                    var pic = DeployView.Pic(picArea, e.pic(), 0f);
                    if (!own && pic.texture) pic.color = new Color(0.62f, 0.64f, 0.68f, 0.85f);
                    var lbl = b.GetComponentInChildren<Text>();
                    lbl.alignment = TextAnchor.LowerCenter;
                    lbl.rectTransform.Stretch(6f, 6f, 6f, 6f);
                    lbl.text = e.name;
                    lbl.color = own ? UI.Text : new Color(1f, 1f, 1f, 0.7f);
                    lbl.transform.SetAsLastSibling();
                }
            }

            // ---- the selected file
            var en = entries.Find(x => x.id == selectedLex) ?? entries[0];
            const float fw = 520f;
            var file = Frame(content, (L.En ? "TECHNICAL SHEET" : "FICHE TECHNIQUE"), new Vector2(0f, 1f), new Vector2(listW + 30f, 0f), new Vector2(fw, 890f));
            var big = UI.Rect("BigPicture", file.transform);
            big.Place(new Vector2(0f, 1f), new Vector2(24f, -56f), new Vector2(fw - 48f, 290f));
            var glow = UI.Panel(big, "Glow", new Color(en.color.r, en.color.g, en.color.b, 0.07f));
            glow.sprite = null;
            glow.raycastTarget = false;
            glow.rectTransform.Stretch();
            DeployView.Pic(big, en.pic(), 8f);
            int gIdx = System.Array.IndexOf(Lexicon.Groups, en.group);
            Txt(file, UI.Col(en.group, gIdx >= 0 ? Lexicon.GroupColors[gIdx] : Amber) + (en.owned() ? "   " + UI.Col(en.id.StartsWith("tool:") ? (L.En ? "OWNED" : "POSSÉDÉ") : en.id.StartsWith("machine:") ? (L.En ? "INSTALLED" : "INSTALLÉ") : (L.En ? "IN SERVICE" : "EN SERVICE"), Cyan) : ""),
                15, UI.Text, new Vector2(24f, -360f), new Vector2(fw - 48f, 22f), TextAnchor.UpperLeft, FontStyle.Bold);
            Txt(file, en.name, 28, UI.Text, new Vector2(24f, -384f), new Vector2(fw - 48f, 40f), TextAnchor.UpperLeft, FontStyle.Bold);
            Txt(file, UI.NoKeys(en.lore), 17, new Color(1f, 1f, 1f, 0.8f), new Vector2(24f, -430f), new Vector2(fw - 48f, 196f));
            HLine(file.transform, -640f, Line, 1f, false, 22f);
            float y = -652f;
            foreach (var (label, value) in en.stats())
            {
                Txt(file, label, 14, Faint, new Vector2(24f, y), new Vector2(130f, 24f), TextAnchor.UpperLeft, FontStyle.Bold).font = Codex.Mono;
                Txt(file, value, 16, UI.Text, new Vector2(156f, y - 1f), new Vector2(fw - 180f, 40f), TextAnchor.UpperLeft);
                y -= value.Length > 40 ? 44f : 28f;
                if (y < -872f) break;
            }
        }

        // ---------------------------------------------------------- contracts

        void BuildContracts()
        {
            var d = Game.I.Data;
            var f = Frame(content, (L.En ? $"OPEN CONTRACTS  ·  {d.contracts.Count}" : $"CONTRATS OUVERTS  ·  {d.contracts.Count}"), new Vector2(0f, 1f), Vector2.zero, new Vector2(1000f, 600f));
            float y = -66f;
            if (d.contracts.Count == 0) Txt(f, (L.En ? "<i>New contracts are on their way…</i>" : "<i>De nouveaux contrats arrivent…</i>"), 20, Faint, new Vector2(24f, y), new Vector2(940f, 30f));
            foreach (var c in d.contracts)
            {
                var col = c.currency == Currency.Credits ? Amber : Cyan;
                var strip = UI.Panel(f, "Strip", col);
                strip.sprite = null;
                strip.rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, y), new Vector2(5f, 70f));
                Txt(f, c.currency == Currency.Credits ? (L.En ? "MUSEUM" : "MUSÉE") : (L.En ? "UN" : "ONU"), 14, col, new Vector2(42f, y), new Vector2(200f, 20f), TextAnchor.UpperLeft, FontStyle.Bold);
                Txt(f, Contracts.Describe(c), 20, UI.Text, new Vector2(42f, y - 22f), new Vector2(930f, 50f));
                y -= 92f;
            }
        }

        // -------------------------------------------------------- atmosphere

        void BuildAtmosphere()
        {
            var g = Game.I;
            var d = g.Data;
            var f = Frame(content, (L.En ? "ATMOSPHERIC ANALYSIS" : "ANALYSE ATMOSPHÉRIQUE"), new Vector2(0f, 1f), Vector2.zero, new Vector2(820f, 760f));
            float o2 = g.Pct(d.o2), n2 = g.Pct(d.n2), co2 = g.Pct(d.co2);
            float y = -70f;
            Meter(f, (L.En ? "Terraforming" : "Terraformation"), $"{g.TerraformIndex * 100f:0.0} %", g.TerraformIndex, UI.Gold, y, 820f); y -= 74f;
            Meter(f, (L.En ? "Oxygen O₂" : "Oxygène O₂"), $"{o2:0.00} %  <size=15><color=#ffffff70>/ {GameDB.WinO2:0} %</color></size>", o2 / GameDB.WinO2, new Color(0.5f, 0.85f, 1f), y, 820f); y -= 74f;
            Meter(f, (L.En ? "Nitrogen N₂" : "Azote N₂"), $"{n2:0.0} %  <size=15><color=#ffffff70>/ {GameDB.WinN2:0} %</color></size>", n2 / GameDB.WinN2, new Color(0.85f, 0.75f, 1f), y, 820f); y -= 74f;
            Meter(f, (L.En ? "Carbon dioxide CO₂" : "Dioxyde de carbone CO₂"), $"{co2:0.0} %", co2 / 100f, new Color(1f, 0.6f, 0.4f), y, 820f); y -= 74f;
            Meter(f, (L.En ? "Humidity" : "Humidité"), $"{g.Humidity:0.0} %  <size=15><color=#ffffff70>/ {GameDB.WinHumidity:0} %</color></size>", g.Humidity / GameDB.WinHumidity, new Color(0.55f, 0.85f, 1f), y, 820f); y -= 74f;
            float temp = g.TemperatureC;
            // not a goal: how cold it is on average, a risk for the suit that eases as the air changes
            Meter(f, (L.En ? "Average temperature (risk: cold)" : "Température moyenne (risque : froid)"),
                $"{temp:0.0} °C  <size=15><color=#ffffff70>{L.T("baisse avec l'atmosphère", "eases with the atmosphere")}</color></size>", Mathf.InverseLerp(-63f, 6f, temp),
                temp >= 0f ? UI.Green : temp > -30f ? UI.Gold : UI.Blue, y, 820f); y -= 74f;
            Txt(f, (L.En ? "Pressure" : "Pression"), 17, Faint, new Vector2(24f, y), new Vector2(300f, 24f));
            Txt(f, $"{g.PressureKPa:0.000} kPa", 19, UI.Text, new Vector2(24f, y), new Vector2(772f, 24f), TextAnchor.UpperRight, FontStyle.Bold);

            var res = Frame(content, (L.En ? "BASE RESERVES" : "RÉSERVES DE LA BASE"), new Vector2(0f, 1f), new Vector2(850f, 0f), new Vector2(570f, 300f));
            Txt(res, (L.En ? $"Water   {UI.Col(d.water.ToString("0") + " L", new Color(0.55f, 0.85f, 1f))}" : $"Eau   {UI.Col(d.water.ToString("0") + " L", new Color(0.55f, 0.85f, 1f))}"), 22, UI.Text, new Vector2(24f, -70f), new Vector2(520f, 32f));
            Txt(res, (L.En ? $"Propellant   {UI.Col(d.hydrogen.ToString("0.0") + " / " + g.ErgolCapacity.ToString("0") + " kg", new Color(1f, 0.8f, 0.5f))}" : $"Ergols   {UI.Col(d.hydrogen.ToString("0.0") + " / " + g.ErgolCapacity.ToString("0") + " kg", new Color(1f, 0.8f, 0.5f))}"), 22, UI.Text, new Vector2(24f, -110f), new Vector2(520f, 32f));
            Txt(res, (L.En ? $"Museum credits   {UI.Col(d.credits.ToString(), Amber)}" : $"Crédits du musée   {UI.Col(d.credits.ToString(), Amber)}"), 22, UI.Text, new Vector2(24f, -150f), new Vector2(520f, 32f));
            Txt(res, (L.En ? $"UN grants   {UI.Col(d.subsidies.ToString(), Cyan)}" : $"Subventions ONU   {UI.Col(d.subsidies.ToString(), Cyan)}"), 22, UI.Text, new Vector2(24f, -190f), new Vector2(520f, 32f));
            Txt(res, (L.En ? $"Next report to the UN in {Mathf.CeilToInt(d.reportTimer)} s" : $"Prochain rapport à l'ONU dans {Mathf.CeilToInt(d.reportTimer)} s"), 16, Faint, new Vector2(24f, -240f), new Vector2(520f, 24f));
        }

        // ------------------------------------------------------------- helpers

        static RectTransform ScrollIn(RectTransform view)
        {
            var sr = view.gameObject.AddComponent<ScrollRect>();
            var bg = view.gameObject.AddComponent<Image>(); bg.color = new Color(0f, 0f, 0f, 0.001f);
            view.gameObject.AddComponent<RectMask2D>();
            var list = UI.Rect("List", view);
            list.anchorMin = new Vector2(0f, 1f); list.anchorMax = new Vector2(1f, 1f); list.pivot = new Vector2(0.5f, 1f);
            list.offsetMin = list.offsetMax = Vector2.zero;
            UI.VList(list, 6f, new RectOffset(0, 0, 0, 12));
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.content = list; sr.viewport = view; sr.horizontal = false; sr.scrollSensitivity = 40f; sr.movementType = ScrollRect.MovementType.Clamped;
            ScrollHints.Add(sr);
            return list;
        }

        static Texture2D scanTex;
        static Texture2D Scanlines()
        {
            if (scanTex) return scanTex;
            scanTex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            scanTex.SetPixels(new[] { new Color(1f, 0.6f, 0.3f, 0.035f), Color.clear, Color.clear, Color.clear });
            scanTex.Apply();
            return scanTex;
        }
    }
}
