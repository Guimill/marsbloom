using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Lander terminal: sell treasures to the museum, buy museum tools, UN shop, catalogue.
    public class ShipMenu : MonoBehaviour
    {
        public enum Tab { Sell, Museum, UN, Water, Catalogue, Inventory, Suits }
        /// Where the menu was opened from: orders can only be placed at the lander terminal or through PIP's antenna.
        public enum Source { Ship, Pip, Remote }
        Source source;
        public static ShipMenu I;

        GameObject root;
        Transform tabs, content;
        Text header, balance, tsoTop, headTitle;
        Tab current;
        int openedFrame;

        public bool IsOpen => root && root.activeSelf;

        void Awake() => I = this;

        void Start()
        {
            // the lander's mainframe: same sci-fi codex as the journal, with the old TSO/ISPF terminal lines
            var canvas = HUD.CreateCanvas("ShipMenu", 10);
            root = canvas.gameObject;
            var win = root.transform;
            Codex.Backdrop(win);
            var (ht, hr) = Codex.Header(win, "TERMINAL DE BORD  <size=18><color=#ffffff88>//  MAINFRAME ONU-7</color></size>");
            headTitle = ht;
            balance = hr;

            var close = UI.Button(win, "X", UI.Red * 0.7f, Close, 22);
            ((RectTransform)close.transform).Place(new Vector2(1, 1), new Vector2(-20, -10), new Vector2(44, 44));

            tsoTop = Codex.TsoLine(win, "", 17);
            tsoTop.rectTransform.Place(new Vector2(0, 1), new Vector2(40, -76), new Vector2(1840, 24));
            header = UI.Label(win, "", 30, UI.Text, TextAnchor.UpperLeft, FontStyle.Bold);
            header.rectTransform.Place(new Vector2(0, 1), new Vector2(330, -108), new Vector2(1400, 42));
            var cmd = Codex.TsoLine(win, "COMMAND ===> <color=#ffffff>_</color>" + new string(' ', 60) + "SCROLL ===> CSR", 16);
            cmd.rectTransform.Place(new Vector2(0, 0), new Vector2(40, 22), new Vector2(1400, 24));
            var esc = UI.Label(win, "F3=FIN  [Échap] / [E] fermer", 15, Codex.Faint, TextAnchor.LowerRight);
            esc.font = Codex.Mono;
            esc.rectTransform.Place(new Vector2(1, 0), new Vector2(-40, 22), new Vector2(400, 24));

            var tr = UI.Rect("Tabs", win);
            tr.Place(new Vector2(0, 1), new Vector2(40, -120), new Vector2(260, 420));
            UI.VList(tr, 8);
            tabs = tr;

            var cr = UI.Rect("Content", win);
            cr.Stretch(330, 60, 40, 160);
            content = cr;

            root.SetActive(false);
        }

        public void Open(Tab tab) => Open(tab, Source.Ship);

        public void Open(Tab tab, Source from)
        {
            source = from;
            if (from == Source.Remote) tab = Tab.Catalogue;
            if (tab == Tab.UN || tab == Tab.Inventory) tab = Tab.Museum;           // one equipment shop for both payers
            if (from == Source.Pip && (tab == Tab.Sell || tab == Tab.Water)) tab = Tab.Museum;
            root.SetActive(true);
            UI.MenuOpen = true;
            UI.UpdateCursor();
            openedFrame = Time.frameCount;
            Show(tab);
        }

        public void Close()
        {
            root.SetActive(false);
            UI.MenuOpen = false;
            UI.UpdateCursor();
        }

        void Update()
        {
            if (UI.Paused || UI.Cinematic || UI.CheatOpen || UI.Title || (Journal.I && Journal.I.IsOpen)) return;
            if (!IsOpen)
            {
                return;
            }
            if (Time.frameCount != openedFrame && Input.GetKeyDown(KeyCode.E)) Close();
            var d = Game.I.Data;
            balance.text = $"{UI.Col(d.credits + " crédits", UI.Orange)}     {UI.Col(d.subsidies + " subventions", UI.Blue)}";
        }

        void Show(Tab tab)
        {
            // the same page again (after a purchase, a sale...): its lists stay scrolled where they were
            bool same = tab == current || (tab == Tab.UN && current == Tab.Museum);
            var oldScrolls = content.GetComponentsInChildren<ScrollRect>();
            var kept = new System.Collections.Generic.List<Vector2>();
            if (same) foreach (var sr in oldScrolls) kept.Add(sr.content ? sr.content.anchoredPosition : Vector2.zero);
            current = tab;
            foreach (Transform c in tabs) Destroy(c.gameObject);
            foreach (Transform c in content) Destroy(c.gameObject);
            if (tab == Tab.UN) tab = current = Tab.Museum;
            if (source == Source.Ship) TabButton("MUSÉE · VENDRE", Tab.Sell, UI.Orange);
            if (source != Source.Remote) TabButton("ÉQUIPEMENT", Tab.Museum, UI.Orange);
            if (source != Source.Remote) OrderTab();
            if (source == Source.Ship) TabButton("COMBINAISONS", Tab.Suits, new Color(0.45f, 0.95f, 0.85f));
            if (source == Source.Ship) TabButton("ERGOLS · EAU", Tab.Water, new Color(0.5f, 0.85f, 1f));
            if (source == Source.Ship && !Game.I.Data.endingSeen) OrbitTab();      // (no orbital scanner after the ending)
            // (the catalogue now lives in the journal, [Tab]; the machines in COMMANDE TERRE)

            switch (tab)
            {
                case Tab.Sell: BuildSell(); break;
                case Tab.Museum: BuildShop(); break;
                case Tab.Suits: BuildSuits(); break;
                case Tab.Catalogue: BuildCatalogue(); break;
                case Tab.Water: BuildWater(); break;
            }
            if (source == Source.Pip)
                header.text = "Antenne de PIP  <size=20><color=#ffffff99>· commandes livrées par capsule</color></size>";
            else if (source == Source.Remote)
                header.text = "Catalogue  <size=18><color=#ffffff99>· pour commander : terminal du vaisseau ou antenne de PIP</color></size>";
            headTitle.text = source == Source.Pip ? "ANTENNE DE PIP  <size=18><color=#ffffff88>//  LIAISON ORBITALE</color></size>"
                : source == Source.Remote ? "CATALOGUE  <size=18><color=#ffffff88>//  ACCÈS DISTANT</color></size>"
                : "TERMINAL DE BORD  <size=18><color=#ffffff88>//  MAINFRAME ONU-7</color></size>";
            string panel = tab switch
            {
                Tab.Sell => "MUSEE.VENTES", Tab.Museum => "EQUIPEMENT", Tab.UN => "EQUIPEMENT", Tab.Suits => "VESTIAIRE.COMBINAISONS",
                Tab.Water => "TRAITEMENT.ERGOLS", Tab.Inventory => "SOUTE.DEPLOIEMENT", _ => "CATALOGUE.TRESORS",
            };
            tsoTop.text = Codex.IspfLine($"MBLOOM.{panel}", $"SOL {Game.I.Data.sol:000}  ROW 0001 OF {GameDB.Items.Count:0000}", 150);
            if (kept.Count > 0) RestoreScroll(oldScrolls, kept);
        }

        /// Puts the new page's lists back where the old ones were scrolled (the old page is only destroyed at the
        /// end of the frame: its scroll views are skipped).
        void RestoreScroll(ScrollRect[] old, System.Collections.Generic.List<Vector2> kept)
        {
            Canvas.ForceUpdateCanvases();
            int i = 0;
            foreach (var sr in content.GetComponentsInChildren<ScrollRect>())
            {
                if (System.Array.IndexOf(old, sr) >= 0 || !sr.content) continue;
                if (i >= kept.Count) break;
                LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content);
                sr.StopMovement();
                sr.content.anchoredPosition = kept[i++];
            }
        }

        void TabButton(string label, Tab tab, Color c)
        {
            bool sel = tab == current;
            var b = UI.Button(tabs, "", sel ? Codex.Selected : Codex.Panel, () => Show(tab), 19);
            UI.Size(b, 260, 54);
            var t = b.GetComponentInChildren<Text>();
            t.text = label;
            t.alignment = TextAnchor.MiddleLeft;
            t.color = sel ? c : UI.Text;
            t.rectTransform.Stretch(24, 0, 8, 0);
            var acc = UI.Panel(b.transform, "Accent", c);
            acc.sprite = null;
            acc.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 54f));
            acc.enabled = sel;
        }

        /// "COMMANDE TERRE": a tab that opens the order centre (every machine, in the view over the base).
        void OrderTab()
        {
            var b = UI.Button(tabs, "", Codex.Panel, () =>
            {
                var back = current; var src = source;
                Close();
                DeployView.Open(null, src, back);
            }, 19);
            UI.Size(b, 260, 54);
            var t = b.GetComponentInChildren<Text>();
            t.text = "COMMANDE TERRE";
            t.alignment = TextAnchor.MiddleLeft;
            t.color = UI.Text;
            t.rectTransform.Stretch(24, 0, 8, 0);
            var acc = UI.Panel(b.transform, "Accent", UI.Green);
            acc.sprite = null;
            acc.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 54f));
        }

        /// "SCANNER ORBITAL": opens the orbital scanner (the whole planet, probes on the signals).
        void OrbitTab()
        {
            var b = UI.Button(tabs, "", Codex.Panel, () => { Close(); OrbitalScan.Open(); }, 19);
            UI.Size(b, 260, 54);
            var t = b.GetComponentInChildren<Text>();
            t.text = $"SCANNER ORBITAL  <size=15><color=#ffffff88>{Game.I.Data.orbitProbes}/{OrbitalScan.MaxProbes}</color></size>";
            t.alignment = TextAnchor.MiddleLeft;
            t.color = UI.Text;
            t.rectTransform.Stretch(24, 0, 8, 0);
            var acc = UI.Panel(b.transform, "Accent", new Color(1f, 0.8f, 0.3f));
            acc.sprite = null;
            acc.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 54f));
        }

        Transform Grid(Vector2 cell, int columns, string intro)
        {
            var wrap = UI.Rect("Wrap", content);
            wrap.Stretch();
            var t = UI.Label(wrap, intro, 19, Codex.Faint, TextAnchor.UpperLeft);
            t.rectTransform.anchorMin = new Vector2(0f, 1f); t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.pivot = new Vector2(0.5f, 1f);
            t.rectTransform.offsetMin = new Vector2(0f, -60f); t.rectTransform.offsetMax = Vector2.zero;
            var area = UI.Rect("ScrollArea", wrap);
            area.Stretch(0, 0, 0, 64);
            var g = Scroll(area);
            var grid = g.gameObject.AddComponent<GridLayoutGroup>();
            // responsive: the cards share the width actually available
            float avail = Mathf.Max(300f, ((RectTransform)content).rect.width - 16f);
            columns = Mathf.Max(1, Mathf.Min(columns, Mathf.FloorToInt((avail + 14f) / (cell.x * 0.85f + 14f))));
            cell.x = (avail - 14f * (columns - 1)) / columns;
            grid.cellSize = cell;
            grid.spacing = new Vector2(14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            return g;
        }

        static Image Card(Transform parent)
        {
            var c = Codex.Frame(parent, "Card");
            c.color = Codex.Card;
            return c;
        }

        /// Vertical scroll view filling `area`; returns the content transform (auto-sized).
        static RectTransform Scroll(RectTransform area)
        {
            var view = UI.Rect("Viewport", area);
            view.Stretch();
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);
            var content = UI.Rect("Content", view);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = area.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view;
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
            return content;
        }

        // ------------------------------------------------------------- sell

        void BuildSell()
        {
            header.text = "Musée de Mars — Département des trouvailles";
            var g = Grid(new Vector2(375, 130), 4,
                "Vends tes trésors au musée pour gagner des crédits. La <b>première donation</b> de chaque objet est payée <b>double</b> ! " +
                "Les objets restent dans ton catalogue même après la vente.");

            int total = 0;
            foreach (var t in GameDB.Treasures)
            {
                int n = Game.I.Owned(t.id);
                if (n <= 0) continue;
                total += n;
                var card = Card(g);
                Color rc = GameDB.RarityColor[(int)t.rarity];
                var stripe = UI.Panel(card.transform, "Stripe", rc);
                stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 130));
                // the find itself, in 3D (the same picture as in the catalogue)
                var picBox = UI.Rect("Pic", card.transform);
                picBox.Place(new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(108f, 108f));
                DeployView.Pic(picBox, Thumbs.Treasure(t), 2f);
                var name = UI.Label(card.transform, $"<b>{t.name}</b>  <size=16>x{n}</size>\n<size=15>{UI.Col(GameDB.RarityName[(int)t.rarity], rc)} · {GameDB.CategoryName[(int)t.category]}</size>",
                    18, UI.Text, TextAnchor.UpperLeft);
                name.rectTransform.Stretch(128, 50, 12, 10);
                bool first = Game.I.FirstDonation(t.id);
                int value = t.Value * (first ? 2 : 1);
                string id = t.id;
                var b = UI.Button(card.transform, first ? $"Donner  +{value}  (x2 !)" : $"Vendre  +{value}", first ? UI.Gold * 0.7f : UI.Orange * 0.7f,
                    () => { int v = Game.I.Sell(id); Game.I.Notify($"Musée : +{v} crédits", UI.Orange); Show(Tab.Sell); }, 18);
                ((RectTransform)b.transform).Place(new Vector2(1, 0), new Vector2(-10, 10), new Vector2(200, 38));
            }

            if (total == 0)
            {
                var e = UI.Label(g, "Aucun trésor dans ton sac.\nSuis le scanner et fouille les monticules lumineux !", 22, UI.Dim, TextAnchor.MiddleCenter);
                UI.Size(e, 375, 130);
            }
            else
            {
                var all = UI.Button(content, "Tout vendre", UI.Orange * 0.7f, () =>
                {
                    int sum = 0;
                    foreach (var t in GameDB.Treasures) while (Game.I.Owned(t.id) > 0) sum += Game.I.Sell(t.id);
                    Game.I.Notify($"Musée : +{sum} crédits", UI.Orange);
                    Show(Tab.Sell);
                }, 20);
                ((RectTransform)all.transform).Place(new Vector2(1, 0), Vector2.zero, new Vector2(240, 46));
            }
        }

        // ------------------------------------------------------------- shop

        /// One equipment shop for both payers (tools, upgrades, launches): the museum's (credits) then the UN's
        /// (subsidies). Machines are not here: they are ordered from COMMANDE TERRE.
        void BuildShop()
        {
            header.text = "Équipement  <size=20><color=#ffffff99>· Musée de Mars (crédits) et Nations unies (subventions)</color></size>";
            var wrap = UI.Rect("Wrap", content);
            wrap.Stretch();
            var intro = UI.Label(wrap, "Le musée finance des outils avec les crédits de tes ventes. " +
                $"Toutes les {Game.ReportInterval:0} s, l'ONU te verse des subventions selon l'O₂ et le N₂ produits. " +
                "Les machines se commandent dans l'onglet <b>COMMANDE TERRE</b>.", 19, Codex.Faint, TextAnchor.UpperLeft);
            intro.rectTransform.anchorMin = new Vector2(0f, 1f); intro.rectTransform.anchorMax = new Vector2(1f, 1f);
            intro.rectTransform.pivot = new Vector2(0.5f, 1f);
            intro.rectTransform.offsetMin = new Vector2(0f, -60f); intro.rectTransform.offsetMax = Vector2.zero;
            var area = UI.Rect("ScrollArea", wrap);
            area.Stretch(0, 0, 0, 64);
            var list = Scroll(area);
            UI.VList(list, 10);

            const float cardH = 200f, gap = 14f;
            float avail = Mathf.Max(300f, ((RectTransform)content).rect.width - 16f);
            int cols = Mathf.Max(1, Mathf.Min(3, Mathf.FloorToInt((avail + gap) / (505f * 0.85f + gap))));
            float cw = (avail - gap * (cols - 1)) / cols;

            for (int s = 0; s < 2; s++)
            {
                var cur = s == 0 ? Currency.Credits : Currency.Subsidies;
                var items = GameDB.Items.FindAll(d => d.currency == cur && !d.hidden && d.kind != ItemKind.Placeable);
                if (items.Count == 0) continue;
                var featured = s == 1 ? GameDB.Item(BubbleTurbine.Id) : null;        // the newest machine, ordered in COMMANDE TERRE
                Color accent = s == 0 ? UI.Orange : UI.Blue;
                var head = UI.Label(list, s == 0 ? $"MUSÉE · CRÉDITS   <size=16><color=#ffffff70>{Game.I.Data.credits} disponibles</color></size>"
                    : $"ONU · SUBVENTIONS   <size=16><color=#ffffff70>{Game.I.Data.subsidies} disponibles</color></size>", 22, accent, TextAnchor.LowerLeft, FontStyle.Bold);
                UI.Size(head, -1, 36);
                int rows = Mathf.CeilToInt((items.Count + (featured != null ? 1 : 0)) / (float)cols);
                var row = UI.Rect("Row", list);
                UI.Size(row, -1, rows * cardH + (rows - 1) * gap);
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(cw, cardH);
                grid.spacing = new Vector2(gap, gap);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;
                if (featured != null) OrderCard(row, featured, accent);
                foreach (var d in items) ShopCard(row, d, accent);
            }
        }

        // ---------------------------------------------------------- suits

        /// The suit locker: every suit with its picture and what it withstands; buy, then wear one.
        void BuildSuits()
        {
            var worn = Suits.Worn;
            header.text = $"Vestiaire  <size=20><color=#ffffff99>· tu portes : {worn.name}</color></size>";
            var wrap = UI.Rect("Wrap", content);
            wrap.Stretch();
            var intro = UI.Label(wrap, "La combinaison fabrique ton oxygène avec ses ergols. Plus il fait froid, chaud, poussiéreux ou toxique " +
                "au-delà de ce qu'elle supporte, plus elle en brûle. Dans une tempête, seule la cabine sas fermé protège.", 19, Codex.Faint, TextAnchor.UpperLeft);
            intro.rectTransform.anchorMin = new Vector2(0f, 1f); intro.rectTransform.anchorMax = new Vector2(1f, 1f);
            intro.rectTransform.pivot = new Vector2(0.5f, 1f);
            intro.rectTransform.offsetMin = new Vector2(0f, -60f); intro.rectTransform.offsetMax = Vector2.zero;
            var area = UI.Rect("ScrollArea", wrap);
            area.Stretch(0, 0, 0, 64);
            var list = Scroll(area);
            const float cardH = 300f, gap = 14f;
            float avail = Mathf.Max(300f, ((RectTransform)content).rect.width - 16f);
            int cols = Mathf.Max(1, Mathf.Min(3, Mathf.FloorToInt((avail + gap) / (470f + gap))));
            float cw = (avail - gap * (cols - 1)) / cols;
            var grid = list.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cw, cardH);
            grid.spacing = new Vector2(gap, gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = cols;
            foreach (var s in Suits.All) SuitCard(list, s, s == worn, cw);
        }

        void SuitCard(Transform parent, SuitSpec s, bool worn, float w)
        {
            var card = Card(parent);
            if (worn) { card.color = Codex.Selected; Codex.Brackets(card.transform, 18f); }
            var stripe = UI.Panel(card.transform, "Stripe", s.accent);
            stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 300));
            var picBox = UI.Rect("Pic", card.transform);
            picBox.Place(new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(150f, 280f));
            DeployView.Pic(picBox, Thumbs.Suit(s), 0f);
            float x0 = 170f, tw = w - x0 - 14f;
            var title = UI.Label(card.transform, $"<b>{s.name}</b>", 20, UI.Text, TextAnchor.UpperLeft);
            title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x0, -12f), new Vector2(tw, 50f));
            // what it withstands, as bars
            var rows = new (string label, float v, string val, Color c)[]
            {
                ("ERGOLS", s.tank / 4.5f, $"{s.tank:0.0} kg", new Color(1f, 0.78f, 0.45f)),
                ("FROID", Mathf.InverseLerp(-50f, -125f, s.cold), $"{s.cold:0} °C", new Color(0.5f, 0.8f, 1f)),
                ("CHALEUR", Mathf.InverseLerp(20f, 85f, s.heat), $"+{s.heat:0} °C", new Color(1f, 0.5f, 0.3f)),
                ("POUSSIÈRE", s.dust, $"{s.dust * 100f:0} %", new Color(0.85f, 0.65f, 0.45f)),
                ("GAZ", s.gas, $"{s.gas * 100f:0} %", new Color(0.6f, 1f, 0.5f)),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float y = -66f - i * 26f;
                var lb = UI.Label(card.transform, rows[i].label, 13, Codex.Faint, TextAnchor.MiddleLeft, FontStyle.Bold);
                lb.font = Codex.Mono;
                lb.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x0, y), new Vector2(90f, 20f));
                var bar = UI.Bar(card.transform, "Bar", new Color(1f, 1f, 1f, 0.08f), rows[i].c, out var fill);
                bar.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x0 + 92f, y - 7f), new Vector2(tw - 170f, 7f));
                UI.SetFill(fill, Mathf.Max(0.04f, rows[i].v));
                var vl = UI.Label(card.transform, rows[i].val, 13, UI.Text, TextAnchor.MiddleRight, FontStyle.Bold);
                vl.font = Codex.Mono;
                vl.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, y), new Vector2(70f, 20f));
            }
            var desc = UI.Label(card.transform, s.desc, 14, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft);
            desc.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x0, -200f), new Vector2(tw, 46f));

            bool owned = Suits.Owned(s.id);
            bool can = owned ? !worn : Suits.CanBuy(s, out _);
            Suits.CanBuy(s, out string reason);
            string label = worn ? "PORTÉE" : owned ? "ÉQUIPER" : $"Acheter  {s.price} {(s.currency == Currency.Credits ? "CR" : "SUBV")}";
            Color bc = worn ? Codex.Panel : owned ? UI.Green * 0.55f : (s.currency == Currency.Credits ? UI.Orange : UI.Blue) * 0.65f;
            var spec = s;
            var b = UI.Button(card.transform, label, bc, () =>
            {
                if (Suits.Owned(spec.id)) Suits.Wear(spec); else Suits.Buy(spec);
                Show(Tab.Suits);
            }, 18, can);
            ((RectTransform)b.transform).Place(new Vector2(1, 0), new Vector2(-12, 12), new Vector2(190, 40));
            if (!owned && reason != null)
            {
                var info = UI.Label(card.transform, UI.Col(reason, UI.Red), 14, UI.Red, TextAnchor.LowerLeft);
                info.rectTransform.Place(new Vector2(0f, 0f), new Vector2(x0, 16f), new Vector2(tw - 200f, 34f));
            }
        }

        /// The picture of what a shop item gives: the next launcher, the tool, the suit, the drone, the rover...
        /// (none for the launches: their show is the picture).
        static Texture2D EquipmentPic(ItemDef d)
        {
            int lvl = Game.I.Level(d.id);
            switch (d.id)
            {
                case "bubble_up": return Thumbs.Tool(ToolBelt.LauncherKey(Mathf.Min(lvl + 1, d.maxLevel)));
                case "bazooka": return Thumbs.Tool("tool_bubblebazooka");
                case "laser": return Thumbs.Tool("tool_laser");
                case "mining_tank": return Thumbs.Machine(GameDB.Item("fuel_tank"));
                case "vacuum_up": return Thumbs.Tool("tool_vacuum");
                case "seedgun": return Thumbs.Tool("tool_seedgun");
                case "excavator": return Thumbs.Tool("tool_icepick");
                case "scanner": case "sonar": return Thumbs.ForSlot(ToolBelt.ScanTool);
                case "drone": return Thumbs.Drone();
                case "suit": case "jetpack": case "jet_tank": case "headlamp": return Thumbs.Suit(Suits.Worn);
                case "rover_boost": return Thumbs.Machine(GameDB.Item(LunarRover.Id));
                case "fertiliser": return Thumbs.Machine(GameDB.Item("tree"));
                case "catalyst": return Thumbs.Machine(GameDB.Item("converter"));
                case "camp": return Thumbs.Capsule(1);
                default: return null;
            }
        }

        /// A machine shown among the equipment (the bubble wind turbine): it is ordered in COMMANDE TERRE, where its
        /// button goes, the machine already picked.
        void OrderCard(Transform parent, ItemDef d, Color accent)
        {
            var card = Card(parent);
            var stripe = UI.Panel(card.transform, "Stripe", d.color);
            stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 200));
            var box = UI.Rect("Pic", card.transform);
            box.Place(new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(150f, 150f));
            DeployView.Pic(box, Thumbs.Machine(d), 4f);
            const float x0 = 176f;
            var title = UI.Label(card.transform, $"<b>{d.name}</b>", 21, UI.Text, TextAnchor.UpperLeft);
            title.rectTransform.Stretch(x0, 160, 90, 12);
            var tag = UI.Label(card.transform, "NOUVEAU", 13, UI.Green, TextAnchor.UpperRight, FontStyle.Bold);
            tag.font = Codex.Mono;
            tag.rectTransform.Stretch(20, 160, 14, 14);
            int owned = Game.I.Level(d.id);
            string status = $"Machine livrée par capsule : COMMANDE TERRE{(owned > 0 ? $"  ·  {owned} commandée{(owned > 1 ? "s" : "")}" : "")}";
            var desc = UI.Label(card.transform, $"{d.desc}\n<size=15>{UI.Col(status, UI.Dim)}</size>", 16, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft);
            desc.rectTransform.Stretch(x0, 56, 14, 46);
            bool ok = d.requirement == null || d.requirement(Game.I);
            if (!ok)
            {
                var info = UI.Label(card.transform, UI.Col("Requis : " + d.requirementText, UI.Red), 15, UI.Red, TextAnchor.LowerLeft);
                info.rectTransform.Stretch(x0, 12, 230, 160);
            }
            var def = d;
            var b = UI.Button(card.transform, $"Commander  {Game.I.Price(d)}", accent * 0.65f, () =>
            {
                var back = current; var src = source;
                Close();
                DeployView.Open(def, src, back);
            }, 19, ok);
            ((RectTransform)b.transform).Place(new Vector2(1, 0), new Vector2(-12, 12), new Vector2(200, 42));
        }

        void ShopCard(Transform parent, ItemDef d, Color accent)
        {
            var card = Card(parent);
            var stripe = UI.Panel(card.transform, "Stripe", d.color);
            stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 200));
            int lvl = Game.I.Level(d.id);
            string status = d.kind switch
            {
                ItemKind.Nuke => lvl > 0 ? "DÉJÀ LANCÉE" : "Usage unique",
                ItemKind.Comet => d.id == "ammonia_asteroid" ? $"Astéroïdes déviés : {lvl}" : $"Comètes déviées : {lvl}/{d.maxLevel}",
                _ => $"Niveau {lvl}/{d.maxLevel}"
            };
            // the picture of what you buy (the tool, the suit, the drone...), the text beside it
            var pic = EquipmentPic(d);
            float x0 = 20f;
            if (pic)
            {
                var box = UI.Rect("Pic", card.transform);
                box.Place(new Vector2(0f, 1f), new Vector2(14f, -14f), new Vector2(150f, 150f));
                DeployView.Pic(box, pic, 4f);
                x0 = 176f;
            }
            var title = UI.Label(card.transform, $"<b>{d.name}</b>", 21, UI.Text, TextAnchor.UpperLeft);
            title.rectTransform.Stretch(x0, 160, 90, 12);
            var tag = UI.Label(card.transform, d.currency == Currency.Credits ? "MUSÉE" : "ONU", 13, accent, TextAnchor.UpperRight, FontStyle.Bold);
            tag.font = Codex.Mono;
            tag.rectTransform.Stretch(20, 160, 14, 14);
            var desc = UI.Label(card.transform, $"{d.desc}\n<size=15>{UI.Col(status, UI.Dim)}</size>", 16, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft);
            desc.rectTransform.Stretch(x0, 56, 14, 46);

            bool can = Game.I.CanBuy(d, out string reason);
            int price = Game.I.Price(d);
            var info = UI.Label(card.transform, Game.I.Maxed(d) ? "" : UI.Col(reason ?? "", UI.Red), 15, UI.Red, TextAnchor.LowerLeft);
            info.rectTransform.Stretch(x0, 12, 230, 160);
            var def = d;
            string label = Game.I.Maxed(d) ? "MAX" : $"{(d.kind == ItemKind.Nuke || d.kind == ItemKind.Comet ? "LANCER" : "Acheter")}  {price}";
            var b = UI.Button(card.transform, label, d.kind == ItemKind.Nuke ? UI.Red * 0.7f : d.kind == ItemKind.Comet ? UI.Blue * 0.7f : accent * 0.65f, () =>
            {
                if (Game.I.Buy(def))
                {
                    if (def.kind == ItemKind.Nuke || def.kind == ItemKind.Comet) Close();
                    else Show(current);
                }
            }, 19, can);
            ((RectTransform)b.transform).Place(new Vector2(1, 0), new Vector2(-12, 12), new Vector2(200, 42));
        }

        // ------------------------------------------------------------ water

        void BuildWater()
        {
            var g = Game.I;
            var d = g.Data;
            header.text = "Eau → ergols";
            var wrap = UI.Rect("Wrap", content);
            wrap.Stretch();
            UI.VList(wrap, 14);

            var info = UI.Label(wrap,
                $"Réservoir : {UI.Col(d.water.ToString("0") + " L d'eau", new Color(0.55f, 0.85f, 1f))}     →     " +
                $"Ergols : {UI.Col(d.hydrogen.ToString("0.0") + " kg", new Color(1f, 0.8f, 0.5f))}  <size=18><color=#ffffff88>(stockage illimité)</color></size>\n" +
                "<size=18><color=#ffffffcc>① Mine la glace (touche 2) : ta cuve de minage la garde, et se vide toute seule au vaisseau ou près d'un réservoir d'ergols   ② ici, l'<b>électrolyse</b> change l'eau en ergols (hydrogène)   " +
                "③ ta combinaison en fait ton oxygène (branche-la à la prise de la cabine pour la recharger) et les câbles que tu branches les portent aux machines : une machine ne tourne que branchée. " +
                $"Le vaisseau en produit aussi {Game.ShipErgolsPerSol:0.0} kg par sol, même pendant ton sommeil.</color></size>",
                22, UI.Text, TextAnchor.UpperLeft);
            UI.Size(info, -1, 96);

            void Row(string title, string desc, Color c, System.Action<float> act)
            {
                var card = Card(wrap);
                UI.Size(card, -1, 150);
                var stripe = UI.Panel(card.transform, "Stripe", c);
                stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 150));
                var t = UI.Label(card.transform, $"<b>{title}</b>\n<size=17><color=#ffffffcc>{desc}</color></size>", 22, UI.Text, TextAnchor.UpperLeft);
                t.rectTransform.Stretch(22, 60, 22, 14);
                var bar = UI.Rect("Buttons", card.transform);
                bar.Place(new Vector2(0, 0), new Vector2(22, 12), new Vector2(900, 44));
                UI.HList(bar, 12, TextAnchor.MiddleLeft);
                foreach (var amount in new[] { 10f, 50f, 200f, -1f })
                {
                    float a = amount;
                    bool can = d.water >= (a < 0 ? 0.5f : a);
                    var b = UI.Button(bar, a < 0 ? "Tout" : $"{a:0} L", c * 0.6f, () => { act(a < 0 ? d.water : a); Show(Tab.Water); }, 19, can);
                    UI.Size(b, 160, 44);
                }
            }

            Row("Fabriquer des ergols  (électrolyse)", $"10 L d'eau → 1,1 kg d'ergols (H₂) + 1,5 Pa d'O₂ relâché dans l'air.   PIP a besoin de {Rover.FuelCost:0.0} kg pour rouler.", new Color(0.5f, 0.85f, 1f), g.Electrolyse);
            Row("Vaporisation  →  vapeur d'eau", "10 L d'eau donnent 2 Pa de vapeur : plus d'humidité et d'effet de serre (la planète se réchauffe).", new Color(0.85f, 0.9f, 1f), g.Vaporise);
        }

        // -------------------------------------------------------- catalogue

        void BuildCatalogue()
        {
            header.text = $"Catalogue des trésors martiens — {Game.I.DiscoveredCount}/{GameDB.Treasures.Count}";
            var area = UI.Rect("ScrollArea", content);
            area.Stretch();
            var wrap = Scroll(area);
            UI.VList(wrap, 10);

            for (int cat = 0; cat < GameDB.CategoryName.Length; cat++)
            {
                if (!GameDB.HasCategory(cat)) continue;
                var t = UI.Label(wrap, GameDB.CategoryName[cat].ToUpper(), 22, GameDB.CategoryColor[cat], TextAnchor.MiddleLeft, FontStyle.Bold);
                UI.Size(t, -1, 30);
                // responsive grid: as many columns as fit, the row is as tall as its rows of cards
                int n = GameDB.Treasures.FindAll(x => (int)x.category == cat).Count;
                float avail = Mathf.Max(300f, ((RectTransform)content).rect.width - 16f);
                int cols = Mathf.Max(1, Mathf.FloorToInt((avail + 12f) / (240f + 12f)));
                float cw = (avail - 12f * (cols - 1)) / cols;
                int rows = Mathf.Max(1, Mathf.CeilToInt(n / (float)cols));
                var row = UI.Rect("Row", wrap);
                UI.Size(row, -1, rows * 200f + (rows - 1) * 12f);
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(cw, 200);
                grid.spacing = new Vector2(12, 12);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;

                foreach (var tr in GameDB.Treasures)
                {
                    if ((int)tr.category != cat) continue;
                    bool known = Game.I.IsDiscovered(tr.id);
                    Color rc = GameDB.RarityColor[(int)tr.rarity];
                    var card = UI.Panel(row, "Card", known ? UI.CardBg : new Color(0.06f, 0.05f, 0.05f, 0.95f));
                    var top = UI.Panel(card.transform, "Rarity", known ? rc : new Color(0.25f, 0.25f, 0.25f));
                    top.rectTransform.anchorMin = new Vector2(0f, 1f); top.rectTransform.anchorMax = new Vector2(1f, 1f);
                    top.rectTransform.pivot = new Vector2(0.5f, 1f);
                    top.rectTransform.offsetMin = new Vector2(0f, -6f); top.rectTransform.offsetMax = Vector2.zero;
                    string body = known
                        ? $"<b>{tr.name}</b>\n<size=14>{UI.Col(GameDB.RarityName[(int)tr.rarity], rc)}  ·  en sac : {Game.I.Owned(tr.id)}{(Game.I.FirstDonation(tr.id) ? "" : "  ·  exposé au musée")}</size>\n\n<size=15>{tr.desc}</size>"
                        : $"<b>???</b>\n<size=14>{UI.Col(GameDB.RarityName[(int)tr.rarity], rc * 0.7f)}</size>\n\n<size=15><i>Pas encore découvert.</i></size>";
                    var l = UI.Label(card.transform, body, 18, known ? UI.Text : UI.Dim, TextAnchor.UpperLeft);
                    l.rectTransform.Stretch(14, 10, 12, 16);
                }
            }
        }
    }

    /// Escape menu.
    public class PauseMenu : MonoBehaviour
    {
        GameObject root, box, options;
        Text newGameLabel;
        bool confirmNew;

        void Start()
        {
            var canvas = HUD.CreateCanvas("PauseMenu", 20);
            root = canvas.gameObject;
            var dim = UI.Panel(root.transform, "Dim", new Color(0, 0, 0, 0.6f));
            dim.rectTransform.Stretch();
            dim.sprite = null;
            var b = UI.Panel(root.transform, "Box", new Color(0.08f, 0.08f, 0.09f, 0.96f)).MissionFrame();
            box = b.gameObject;
            b.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520, 640));
            b.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            UI.VList(b.transform, 12, new RectOffset(40, 40, 32, 32));
            var t = UI.Label(b.transform, "PAUSE", 44, UI.Orange, TextAnchor.MiddleCenter, FontStyle.Bold);
            UI.Size(t, -1, 64);
            UI.Size(UI.Button(b.transform, "Reprendre", UI.Orange * 0.7f, () => SetPaused(false), 24), -1, 58);
            UI.Size(UI.Button(b.transform, "Sauvegarder", UI.Blue * 0.6f, () => { Game.I.Save(); Game.I.Notify("Partie sauvegardée", UI.Green); }, 24), -1, 58);
            UI.Size(UI.Button(b.transform, "Options", UI.Blue * 0.45f, () => ShowOptions(true), 24), -1, 58);
            var ng = UI.Button(b.transform, "Nouvelle partie", UI.Red * 0.6f, NewGame, 24);
            newGameLabel = ng.GetComponentInChildren<Text>();
            UI.Size(ng, -1, 58);
            UI.Size(UI.Button(b.transform, "Menu principal", new Color(0.3f, 0.26f, 0.27f), MainMenu, 24), -1, 58);
            UI.Size(UI.Button(b.transform, "Quitter le jeu", new Color(0.25f, 0.22f, 0.23f), Quit, 24), -1, 58);

            var o = UI.Panel(root.transform, "Options", new Color(0.08f, 0.08f, 0.09f, 0.97f)).MissionFrame();
            options = o.gameObject;
            o.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 900));
            o.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            UI.VList(o.transform, 10, new RectOffset(44, 44, 32, 32));
            var ot = UI.Label(o.transform, "Options", 40, UI.Orange, TextAnchor.MiddleLeft, FontStyle.Bold);
            UI.Size(ot, -1, 56);
            OptionsPanel.Build(o.transform);
            var sp = UI.Rect("Spacer", o.transform);
            UI.Size(sp, -1, 10).flexibleHeight = 1f;
            UI.Size(UI.Button(o.transform, "Retour", new Color(0.25f, 0.22f, 0.23f), () => ShowOptions(false), 24), -1, 56);
            options.SetActive(false);

            root.SetActive(false);
            UI.UpdateCursor();
        }

        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape) || UI.Cinematic || UI.Title || UI.DebugOpen || DeployView.Active) return;
            if ((Journal.I && Journal.I.IsOpen) || Journal.ClosedFrame == Time.frameCount) return;
            if (OrbitalScan.Active || OrbitalScan.ClosedFrame == Time.frameCount) return;      // its [Échap] goes back to the terminal
            if (UI.CheatOpen) return;
            if (ShipMenu.I && ShipMenu.I.IsOpen) { ShipMenu.I.Close(); return; }
            if (UI.Paused && options.activeSelf) { ShowOptions(false); return; }
            SetPaused(!UI.Paused);
        }

        void ShowOptions(bool on)
        {
            options.SetActive(on);
            box.SetActive(!on);
        }

        void SetPaused(bool p)
        {
            UI.Paused = p;
            root.SetActive(p);
            ShowOptions(false);
            confirmNew = false;
            newGameLabel.text = "Nouvelle partie";
            Time.timeScale = p ? 0f : 1f;
            UI.UpdateCursor();
        }

        void NewGame()
        {
            if (!confirmNew)
            {
                confirmNew = true;
                newGameLabel.text = "Tout effacer ? Clique encore";
                return;
            }
            Game.DeleteSave();
            if (Game.I) Destroy(Game.I);    // prevent the quit-save from rewriting the old game
            TitleScreen.AutoStart = true;   // straight into the landing cinematic
            Reload();
        }

        void MainMenu()
        {
            Game.I.Save();
            Reload();
        }

        static void Reload()
        {
            Time.timeScale = 1f;
            UI.Paused = UI.MenuOpen = false;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        void Quit()
        {
            Game.I.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
