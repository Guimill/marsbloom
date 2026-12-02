using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Lander terminal: sell treasures to the museum, buy museum tools, UN shop, catalogue.
    public class ShipMenu : MonoBehaviour
    {
        public enum Tab { Sell, Museum, UN, Catalogue, Inventory, Suits }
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

        /// The language changed: the terminal rebuilt in the new one (closed).
        public void Relocalize()
        {
            if (IsOpen) Close();
            UI.Retire(root);
            Start();
        }

        void Start()
        {
            // the lander's mainframe: same sci-fi codex as the journal, with the old TSO/ISPF terminal lines
            var canvas = HUD.CreateCanvas("ShipMenu", 10);
            root = canvas.gameObject;
            var win = root.transform;
            Codex.Backdrop(win);
            var (ht, hr) = Codex.Header(win, (L.En ? "SHIP TERMINAL  <size=18><color=#ffffff88>//  MAINFRAME UN-7</color></size>" : "TERMINAL DE BORD  <size=18><color=#ffffff88>//  MAINFRAME ONU-7</color></size>"));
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
            var esc = UI.Label(win, (L.En ? "F3=END  [Esc] / [E] close" : "F3=FIN  [Échap] / [E] fermer"), 15, Codex.Faint, TextAnchor.LowerRight);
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
            if (from == Source.Pip && tab == Tab.Sell) tab = Tab.Museum;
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
            balance.text = $"{UI.Col(d.credits + L.T(" crédits", " credits"), UI.Orange)}     {UI.Col(d.subsidies + L.T(" subventions", " grants"), UI.Blue)}";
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
            if (source == Source.Ship) TabButton((L.En ? "MUSEUM · SELL" : "MUSÉE · VENDRE"), Tab.Sell, UI.Orange);
            if (source == Source.Ship) TabButton((L.En ? "SUITS" : "COMBINAISONS"), Tab.Suits, new Color(0.45f, 0.95f, 0.85f));
            if (source != Source.Remote) TabButton((L.En ? "EQUIPMENT" : "ÉQUIPEMENT"), Tab.Museum, UI.Orange);
            if (source != Source.Remote) OrderTab();
            if (source == Source.Ship && !Game.I.Data.endingSeen && !Demo.On) OrbitTab();      // (no orbital scanner after the ending, nor in the demo)
            // (the catalogue now lives in the journal, [Tab]; the machines in COMMANDE TERRE)

            switch (tab)
            {
                case Tab.Sell: BuildSell(); break;
                case Tab.Museum: BuildShop(); break;
                case Tab.Suits: BuildSuits(); break;
                case Tab.Catalogue: BuildCatalogue(); break;
            }
            if (source == Source.Pip)
                header.text = (L.En ? "PIP's antenna  <size=20><color=#ffffff99>· orders delivered by capsule</color></size>" : "Antenne de PIP  <size=20><color=#ffffff99>· commandes livrées par capsule</color></size>");
            else if (source == Source.Remote)
                header.text = (L.En ? "Catalogue  <size=18><color=#ffffff99>· to order: lander terminal or PIP's antenna</color></size>" : "Catalogue  <size=18><color=#ffffff99>· pour commander : terminal du vaisseau ou antenne de PIP</color></size>");
            headTitle.text = source == Source.Pip ? (L.En ? "PIP'S ANTENNA  <size=18><color=#ffffff88>//  ORBITAL LINK</color></size>" : "ANTENNE DE PIP  <size=18><color=#ffffff88>//  LIAISON ORBITALE</color></size>")
                : source == Source.Remote ? (L.En ? "CATALOGUE  <size=18><color=#ffffff88>//  REMOTE ACCESS</color></size>" : "CATALOGUE  <size=18><color=#ffffff88>//  ACCÈS DISTANT</color></size>")
                : (L.En ? "SHIP TERMINAL  <size=18><color=#ffffff88>//  MAINFRAME UN-7</color></size>" : "TERMINAL DE BORD  <size=18><color=#ffffff88>//  MAINFRAME ONU-7</color></size>");
            string panel = tab switch
            {
                Tab.Sell => L.T("MUSEE.VENTES", "MUSEUM.SALES"), Tab.Museum => (L.En ? "EQUIPMENT" : "EQUIPEMENT"), Tab.UN => (L.En ? "EQUIPMENT" : "EQUIPEMENT"),
                Tab.Suits => L.T("VESTIAIRE.COMBINAISONS", "LOCKER.SUITS"), Tab.Inventory => L.T("SOUTE.DEPLOIEMENT", "HOLD.DEPLOY"), _ => L.T("CATALOGUE.TRESORS", "CATALOGUE.TREASURES"),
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
            t.text = (L.En ? "EARTH ORDER" : "COMMANDE TERRE");
            t.alignment = TextAnchor.MiddleLeft;
            t.color = UI.Text;
            t.rectTransform.Stretch(24, 0, 8, 0);
            var acc = UI.Panel(b.transform, "Accent", UI.Green);
            acc.sprite = null;
            acc.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 54f));
        }

        /// "FRAPPE ORBITALE": opens the orbital strike command (scan the planet, flag the sources, bomb them).
        void OrbitTab()
        {
            var b = UI.Button(tabs, "", Codex.Panel, () => { Close(); OrbitalScan.Open(); }, 19);
            UI.Size(b, 260, 54);
            var t = b.GetComponentInChildren<Text>();
            t.text = (L.En ? $"ORBITAL STRIKE  <size=15><color=#ffffff88>{Game.I.Data.orbitBombs} bomb{(Game.I.Data.orbitBombs > 1 ? "s" : "")}</color></size>" : $"FRAPPE ORBITALE  <size=15><color=#ffffff88>{Game.I.Data.orbitBombs} bombe{(Game.I.Data.orbitBombs > 1 ? "s" : "")}</color></size>");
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
            ScrollHints.Add(sr);
            return content;
        }

        // ------------------------------------------------------------- sell

        void BuildSell()
        {
            header.text = (L.En ? "Mars Museum — Department of Finds" : "Musée de Mars — Département des trouvailles");
            var g = Grid(new Vector2(375, 130), 4,
                (L.En ? "Sell your treasures to the museum to earn credits. The <b>first donation</b> of each item pays <b>double</b>! " : "Vends tes trésors au musée pour gagner des crédits. La <b>première donation</b> de chaque objet est payée <b>double</b> ! ") +
                (L.En ? "Items stay in your catalogue even after they are sold." : "Les objets restent dans ton catalogue même après la vente."));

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
                    () => { int v = Game.I.Sell(id); Game.I.Notify((L.En ? $"Museum: +{v} credits" : $"Musée : +{v} crédits"), UI.Orange); Show(Tab.Sell); }, 18);
                ((RectTransform)b.transform).Place(new Vector2(1, 0), new Vector2(-10, 10), new Vector2(200, 38));
            }

            if (total == 0)
            {
                var e = UI.Label(g, (L.En ? "No treasure in your bag.\nFollow the scanner and dig up the glowing mounds!" : "Aucun trésor dans ton sac.\nSuis le scanner et fouille les monticules lumineux !"), 22, UI.Dim, TextAnchor.MiddleCenter);
                UI.Size(e, 375, 130);
            }
            else
            {
                var all = UI.Button(content, (L.En ? "Sell all" : "Tout vendre"), UI.Orange * 0.7f, () =>
                {
                    int sum = 0;
                    foreach (var t in GameDB.Treasures) while (Game.I.Owned(t.id) > 0) sum += Game.I.Sell(t.id);
                    Game.I.Notify((L.En ? $"Museum: +{sum} credits" : $"Musée : +{sum} crédits"), UI.Orange);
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
            header.text = (L.En ? "Equipment  <size=20><color=#ffffff99>· Mars Museum (credits) and Ultra-fizzy Nations (grants)</color></size>" : "Équipement  <size=20><color=#ffffff99>· Musée de Mars (crédits) et Nations Ultra-pétillantes (subventions)</color></size>");
            var wrap = UI.Rect("Wrap", content);
            wrap.Stretch();
            var intro = UI.Label(wrap, (L.En ? "The museum funds tools with the credits from your sales. " : "Le musée finance des outils avec les crédits de tes ventes. ") +
                (L.En ? $"Every {Game.ReportInterval:0} s, the UN pays you grants based on the O₂ and N₂ produced. " : $"Toutes les {Game.ReportInterval:0} s, l'ONU te verse des subventions selon l'O₂ et le N₂ produits. ") +
                (L.En ? "Machines are ordered in the <b>EARTH ORDER</b> tab." : "Les machines se commandent dans l'onglet <b>COMMANDE TERRE</b>."), 19, Codex.Faint, TextAnchor.UpperLeft);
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

            // the tools, one row each: a column per model, left to right; under the model in hand, its tunings
            var famHead = UI.Label(list, (L.En ? $"TOOLS · MUSEUM   <size=16><color=#ffffff70>{Game.I.Data.credits} credits available · each model and its tuning, the next model on the right</color></size>" : $"OUTILS · MUSÉE   <size=16><color=#ffffff70>{Game.I.Data.credits} crédits disponibles · chaque modèle et ses réglages, le modèle supérieur à droite</color></size>"), 22, UI.Orange, TextAnchor.LowerLeft, FontStyle.Bold);
            UI.Size(famHead, -1, 36);
            foreach (var fam in Families) FamilyRow(list, fam);

            for (int s = 0; s < 2; s++)
            {
                var cur = s == 0 ? Currency.Credits : Currency.Subsidies;
                var items = GameDB.Items.FindAll(d => d.currency == cur && !d.hidden && d.kind != ItemKind.Placeable && d.modOf == null && d.upgradeOf == null && !IsFamily(d.id));
                if (items.Count == 0) continue;
                Color accent = s == 0 ? UI.Orange : UI.Blue;
                var head = UI.Label(list, s == 0 ? (L.En ? $"MUSEUM · OTHER EQUIPMENT   <size=16><color=#ffffff70>{Game.I.Data.credits} available</color></size>" : $"MUSÉE · AUTRES ÉQUIPEMENTS   <size=16><color=#ffffff70>{Game.I.Data.credits} disponibles</color></size>")
                    : (L.En ? $"UN · GRANTS   <size=16><color=#ffffff70>{Game.I.Data.subsidies} available</color></size>" : $"ONU · SUBVENTIONS   <size=16><color=#ffffff70>{Game.I.Data.subsidies} disponibles</color></size>"), 22, accent, TextAnchor.LowerLeft, FontStyle.Bold);
                UI.Size(head, -1, 36);
                int rows = Mathf.CeilToInt(items.Count / (float)cols);
                var row = UI.Rect("Row", list);
                UI.Size(row, -1, rows * cardH + (rows - 1) * gap);
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(cw, cardH);
                grid.spacing = new Vector2(gap, gap);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;
                foreach (var d in items) ShopCard(row, d, accent);
            }

            // the machines one has installed: their output upgrades (UN grants)
            var upg = GameDB.Items.FindAll(d => d.upgradeOf != null && !d.hidden && Game.I.Data.machines.Exists(m => m.id == d.upgradeOf));
            var uhead = UI.Label(list, L.T($"MACHINES · AMÉLIORATIONS ONU   <size=16><color=#ffffff70>+25 % de production par cran · {Game.I.Data.subsidies} subventions disponibles</color></size>",
                                           $"MACHINES · UN UPGRADES   <size=16><color=#ffffff70>+25 % output per rank · {Game.I.Data.subsidies} grants available</color></size>"), 20, UI.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UI.Size(uhead, -1, 36);
            if (upg.Count == 0)
            {
                var none = UI.Label(list, L.T("Installe une machine pour pouvoir améliorer sa production.", "Install a machine to be able to upgrade its output."), 16, Codex.Faint, TextAnchor.MiddleLeft);
                UI.Size(none, -1, 30);
            }
            else
            {
                int urows = Mathf.CeilToInt(upg.Count / (float)cols);
                var urow = UI.Rect("Upgrades", list);
                UI.Size(urow, -1, urows * cardH + (urows - 1) * gap);
                var ugrid = urow.gameObject.AddComponent<GridLayoutGroup>();
                ugrid.cellSize = new Vector2(cw, cardH);
                ugrid.spacing = new Vector2(gap, gap);
                ugrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                ugrid.constraintCount = cols;
                foreach (var d in upg) ShopCard(urow, d, UI.Blue);
            }
        }

        // ---------------------------------------------------------- suits

        /// The suit locker: every suit with its picture and what it withstands; buy, then wear one.
        void BuildSuits()
        {
            var worn = Suits.Worn;
            header.text = (L.En ? $"Locker room  <size=20><color=#ffffff99>· you are wearing: {worn.name}</color></size>" : $"Vestiaire  <size=20><color=#ffffff99>· tu portes : {worn.name}</color></size>");
            var wrap = UI.Rect("Wrap", content);
            wrap.Stretch();
            var intro = UI.Label(wrap, (L.En ? "The suit makes your oxygen from its propellant. The colder, hotter, dustier or more toxic it gets " : "La combinaison fabrique ton oxygène avec ses ergols. Plus il fait froid, chaud, poussiéreux ou toxique ") +
                (L.En ? "beyond what it can take, the more it burns. In a storm, only the cabin with the hatch shut protects you." : "au-delà de ce qu'elle supporte, plus elle en brûle. Dans une tempête, seule la cabine sas fermé protège."), 19, Codex.Faint, TextAnchor.UpperLeft);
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
                ((L.En ? "PROPELLANT" : "ERGOLS"), s.tank / 4.5f, $"{s.tank:0.0} kg", new Color(1f, 0.78f, 0.45f)),
                ((L.En ? "COLD" : "FROID"), Mathf.InverseLerp(-50f, -125f, s.cold), $"{s.cold:0} °C", new Color(0.5f, 0.8f, 1f)),
                ((L.En ? "HEAT" : "CHALEUR"), Mathf.InverseLerp(20f, 85f, s.heat), $"+{s.heat:0} °C", new Color(1f, 0.5f, 0.3f)),
                ((L.En ? "DUST" : "POUSSIÈRE"), s.dust, $"{s.dust * 100f:0} %", new Color(0.85f, 0.65f, 0.45f)),
                ((L.En ? "GAS" : "GAZ"), s.gas, $"{s.gas * 100f:0} %", new Color(0.6f, 1f, 0.5f)),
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
            string label = worn ? (L.En ? "WORN" : "PORTÉE") : owned ? (L.En ? "EQUIP" : "ÉQUIPER") : (L.En ? $"Buy  {s.price} {(s.currency == Currency.Credits ? "CR" : "GRANTS")}" : $"Acheter  {s.price} {(s.currency == Currency.Credits ? "CR" : "SUBV")}");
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
            if (d.upgradeOf != null) return Thumbs.Machine(GameDB.Item(d.upgradeOf));
            switch (d.id)
            {
                case "bubble_up": return Thumbs.Tool(ToolBelt.LauncherKey(Mathf.Min(lvl + 1, d.maxLevel)));
                case "bazooka": return Thumbs.Tool("tool_bubblebazooka");
                case "laser": return Thumbs.Tool(ToolBelt.LaserKey(lvl + 1));
                case "mod_laser_power": case "mod_laser_reach": return Thumbs.Tool(ToolBelt.LaserKey(Game.I.Level("laser")));
                case "mod_bubble_rate": case "mod_bubble_power": return Thumbs.Tool(ToolBelt.LauncherKey(Game.I.Level("bubble_up")));
                case "mod_vacuum_power": case "mod_vacuum_reach": return Thumbs.Tool(ToolBelt.VacuumKey(Game.I.Level("vacuum_up")));
                case "mining_tank": return Thumbs.Machine(GameDB.Item("fuel_tank"));
                case "vacuum_up": return Thumbs.Tool(ToolBelt.VacuumKey(Mathf.Min(lvl + 1, d.maxLevel)));
                case "seedgun": return Thumbs.Tool("tool_seedgun");
                case "excavator": return Thumbs.Tool("tool_icepick");
                case "scanner": return Thumbs.ForSlot(ToolBelt.ScanTool);
                case "drone": return Thumbs.Drone();
                case "suit": case "jetpack": case "jet_tank": case "headlamp": return Thumbs.Suit(Suits.Worn);
                case "rover_boost": return Thumbs.Machine(GameDB.Item(LunarRover.Id));
                case "fertiliser": return Thumbs.Machine(GameDB.Item("tree"));
                case "catalyst": return Thumbs.Machine(GameDB.Item("converter"));
                default: return null;
            }
        }

        // ------------------------------------------------------------ tool families

        /// A tool line in the shop: its upgrade item (each level a new model), the tunings of the model in hand, and
        /// what each model is called.
        class Family
        {
            public string id, title;
            public System.Func<int, string> model;
            public System.Func<int, Texture2D> pic;
        }

        static Family[] Families => new Family[]
        {
            new Family { id = "bubble_up", title = (L.En ? "Bubble launcher" : "Lanceur de bulles"),
                model = l => l <= 0 ? "Baguette v1" : l == 1 ? (L.En ? "Double-barrelled pistol" : "Pistolet à deux coups") : l == 2 ? (L.En ? "4-barrel rotary gun" : "Mitrailleuse 4 canons") : l == 3 ? (L.En ? "6-barrel rotary gun" : "Mitrailleuse 6 canons")
                           : l == 4 ? (L.En ? "Reinforced 6-barrel rotary gun" : "Mitrailleuse 6 canons renforcée") : l == 5 ? (L.En ? "8-barrel rotary gun" : "Mitrailleuse 8 canons") : (L.En ? "Reinforced 8-barrel rotary gun" : "Mitrailleuse 8 canons renforcée"),
                pic = l => Thumbs.Tool(ToolBelt.LauncherKey(l)) },
            new Family { id = "laser", title = (L.En ? "Mining laser" : "Laser de minage"),
                model = l => l <= 0 ? (L.En ? "Ice pick" : "Pic à glace") : ToolBelt.LaserNames[Mathf.Clamp(l, 1, 5)],
                pic = l => Thumbs.Tool(l <= 0 ? "tool_icepick" : ToolBelt.LaserKey(l)) },
            new Family { id = "vacuum_up", title = (L.En ? "Atmospheric vacuum" : "Aspirateur atmosphérique"),
                model = l => l <= 0 ? (L.En ? "Standard vacuum" : "Aspirateur de série") : (L.En ? $"Turbine {(l == 1 ? "I" : l == 2 ? "II" : "III")}" : $"Turbine {(l == 1 ? "I" : l == 2 ? "II" : "III")}"),
                pic = l => Thumbs.Tool(ToolBelt.VacuumKey(l)) },
        };

        static bool IsFamily(string id) { foreach (var f in Families) if (f.id == id) return true; return false; }

        /// One tool line: a column per model (owned, in hand, the next one to buy, the ones after it locked);
        /// under the model in hand, its tunings.
        void FamilyRow(Transform list, Family fam)
        {
            var def = GameDB.Item(fam.id);
            if (def == null) return;
            var g = Game.I;
            int lvl = g.Level(fam.id);
            var mods = GameDB.Items.FindAll(d => d.modOf == fam.id && !d.hidden);
            const float tierH = 236f, modH = 112f, gap = 10f;
            float avail = Mathf.Max(600f, ((RectTransform)content).rect.width - 24f);
            float colW = Mathf.Min(214f, (avail - gap * def.maxLevel) / (def.maxLevel + 1));      // every model fits the width
            float rowH = 34f + tierH + (mods.Count > 0 ? gap + mods.Count * (modH + gap) : 0f);
            var row = UI.Rect("Family_" + fam.id, list);
            UI.Size(row, -1, rowH);
            var title = UI.Label(row, $"<b>{fam.title}</b>", 20, UI.Text, TextAnchor.UpperLeft);
            title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(900f, 30f));
            for (int k = 0; k <= def.maxLevel; k++)
            {
                float x = k * (colW + gap);
                bool owned = k < lvl, inHand = k == lvl, next = k == lvl + 1;
                var card = Card(row);
                card.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, -34f), new Vector2(colW, tierH));
                if (inHand) card.color = Codex.Selected;
                var box = UI.Rect("Pic", card.transform);
                box.Place(new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(110f, 110f));
                var pic = DeployView.Pic(box, fam.pic(k), 2f);
                if (!inHand && !owned && pic.texture) pic.color = new Color(1f, 1f, 1f, next ? 0.85f : 0.35f);
                var name = UI.Label(card.transform, $"<b>{fam.model(k)}</b>", 16, k > lvl + 1 ? Codex.Faint : UI.Text, TextAnchor.UpperCenter);
                name.rectTransform.Stretch(8f, 52f, 8f, 124f);
                string state = inHand ? UI.Col((L.En ? "IN HAND" : "EN MAIN"), UI.Green) : owned ? UI.Col((L.En ? "outdated" : "dépassé"), Codex.Faint)
                    : Demo.Beyond(fam.id, k) ? UI.Col(Demo.FullGame, UI.Gold) : next ? "" : UI.Col((L.En ? "after the previous model" : "après le modèle précédent"), Codex.Faint);
                var st = UI.Label(card.transform, state, 14, UI.Dim, TextAnchor.UpperCenter);
                st.rectTransform.Stretch(8f, 52f, 8f, 168f);
                if (next)
                {
                    bool can = g.CanBuy(def, out string why);
                    int price = g.Price(def);
                    var b = UI.Button(card.transform, (L.En ? $"Buy  {price}" : $"Acheter  {price}"), UI.Orange * 0.65f, () => { if (Game.I.Buy(def)) Show(current); }, 17, can);
                    ((RectTransform)b.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(colW - 20f, 38f));
                    if (!can && why != null) { var w = UI.Label(card.transform, UI.Col(why, UI.Red), 13, UI.Red, TextAnchor.LowerCenter); w.rectTransform.Stretch(8f, 50f, 8f, 150f); }
                }
                // the tunings of the model in hand, stacked under it
                if (!inHand) continue;
                for (int m = 0; m < mods.Count; m++)
                {
                    var md = mods[m];
                    int rank = g.Level(md.id);
                    var mc = Card(row);
                    mc.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, -34f - tierH - gap - m * (modH + gap)), new Vector2(colW, modH));
                    string dots = "";
                    for (int r = 0; r < md.maxLevel; r++) dots += r < rank ? "●" : "○";
                    var t = UI.Label(mc.transform, $"<b>{md.name.Substring(md.name.IndexOf('·') + 1).Trim()}</b>  {UI.Col(dots, UI.Orange)}", 16, UI.Text, TextAnchor.UpperLeft);
                    t.rectTransform.Stretch(10f, 56f, 10f, 8f);
                    var dd = UI.Label(mc.transform, UI.NoKeys(md.desc.Split('.')[0]) + ".", 13, UI.Dim, TextAnchor.UpperLeft);
                    dd.rectTransform.Stretch(10f, 44f, 10f, 30f);
                    bool maxed = g.Maxed(md);
                    bool canM = g.CanBuy(md, out _);
                    var mdef = md;
                    var mb = UI.Button(mc.transform, maxed ? (L.En ? "MAX" : "MAX") : (L.En ? $"Tune  {g.Price(md)}" : $"Régler  {g.Price(md)}"), UI.Orange * 0.5f, () => { if (Game.I.Buy(mdef)) Show(current); }, 15, canM && !maxed);
                    ((RectTransform)mb.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(colW - 20f, 32f));
                }
            }
        }

        void ShopCard(Transform parent, ItemDef d, Color accent)
        {
            var card = Card(parent);
            var stripe = UI.Panel(card.transform, "Stripe", d.color);
            stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(6, 200));
            int lvl = Game.I.Level(d.id);
            string status = d.kind switch
            {
                ItemKind.Nuke => lvl > 0 ? (L.En ? "ALREADY LAUNCHED" : "DÉJÀ LANCÉE") : (L.En ? "Single use" : "Usage unique"),
                ItemKind.Comet => d.id == "ammonia_asteroid" ? (L.En ? $"Asteroids diverted: {lvl}" : $"Astéroïdes déviés : {lvl}") : (L.En ? $"Comets diverted: {lvl}/{d.maxLevel}" : $"Comètes déviées : {lvl}/{d.maxLevel}"),
                _ => $"Niveau {lvl}/{d.maxLevel}"
            };
            if (d.id == OrbitalScan.BombId) status = (L.En ? $"In stock: {Game.I.Data.orbitBombs}" : $"En stock : {Game.I.Data.orbitBombs}");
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
            var tag = UI.Label(card.transform, d.currency == Currency.Credits ? (L.En ? "MUSEUM" : "MUSÉE") : (L.En ? "UN" : "ONU"), 13, accent, TextAnchor.UpperRight, FontStyle.Bold);
            tag.font = Codex.Mono;
            tag.rectTransform.Stretch(20, 160, 14, 14);
            var desc = UI.Label(card.transform, $"{UI.NoKeys(d.desc)}\n<size=15>{UI.Col(status, UI.Dim)}</size>", 16, new Color(1, 1, 1, 0.8f), TextAnchor.UpperLeft);
            desc.rectTransform.Stretch(x0, 56, 14, 46);

            bool can = Game.I.CanBuy(d, out string reason);
            int price = Game.I.Price(d);
            var info = UI.Label(card.transform, Game.I.Maxed(d) ? "" : UI.Col(reason ?? "", UI.Red), 15, UI.Red, TextAnchor.LowerLeft);
            info.rectTransform.Stretch(x0, 12, 230, 160);
            var def = d;
            string label = Game.I.Maxed(d) ? "MAX" : $"{(d.kind == ItemKind.Nuke || d.kind == ItemKind.Comet ? L.T("LANCER", "LAUNCH") : L.T("Acheter", "Buy"))}  {price}";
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

        // -------------------------------------------------------- catalogue

        void BuildCatalogue()
        {
            header.text = (L.En ? $"Catalogue of Martian treasures — {Game.I.DiscoveredCount}/{GameDB.Treasures.Count}" : $"Catalogue des trésors martiens — {Game.I.DiscoveredCount}/{GameDB.Treasures.Count}");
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
                        ? (L.En ? $"<b>{tr.name}</b>\n<size=14>{UI.Col(GameDB.RarityName[(int)tr.rarity], rc)}  ·  in bag: {Game.I.Owned(tr.id)}{(Game.I.FirstDonation(tr.id) ? "" : "  ·  on display at the museum")}</size>\n\n<size=15>{tr.desc}</size>" : $"<b>{tr.name}</b>\n<size=14>{UI.Col(GameDB.RarityName[(int)tr.rarity], rc)}  ·  en sac : {Game.I.Owned(tr.id)}{(Game.I.FirstDonation(tr.id) ? "" : "  ·  exposé au musée")}</size>\n\n<size=15>{tr.desc}</size>")
                        : (L.En ? $"<b>???</b>\n<size=14>{UI.Col(GameDB.RarityName[(int)tr.rarity], rc * 0.7f)}</size>\n\n<size=15><i>Not discovered yet.</i></size>" : $"<b>???</b>\n<size=14>{UI.Col(GameDB.RarityName[(int)tr.rarity], rc * 0.7f)}</size>\n\n<size=15><i>Pas encore découvert.</i></size>");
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
            UI.Size(UI.Button(b.transform, (L.En ? "Resume" : "Reprendre"), UI.Orange * 0.7f, () => SetPaused(false), 24), -1, 58);
            UI.Size(UI.Button(b.transform, (L.En ? "Save" : "Sauvegarder"), UI.Blue * 0.6f, () => { Game.I.Save(); Game.I.Notify((L.En ? "Game saved" : "Partie sauvegardée"), UI.Green); }, 24), -1, 58);
            UI.Size(UI.Button(b.transform, "Options", UI.Blue * 0.45f, () => ShowOptions(true), 24), -1, 58);
            var ng = UI.Button(b.transform, (L.En ? "New game" : "Nouvelle partie"), UI.Red * 0.6f, NewGame, 24);
            newGameLabel = ng.GetComponentInChildren<Text>();
            UI.Size(ng, -1, 58);
            UI.Size(UI.Button(b.transform, (L.En ? "Main menu" : "Menu principal"), new Color(0.3f, 0.26f, 0.27f), MainMenu, 24), -1, 58);
            UI.Size(UI.Button(b.transform, (L.En ? "Quit the game" : "Quitter le jeu"), new Color(0.25f, 0.22f, 0.23f), Quit, 24), -1, 58);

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
            UI.Size(UI.Button(o.transform, (L.En ? "Back" : "Retour"), new Color(0.25f, 0.22f, 0.23f), () => ShowOptions(false), 24), -1, 56);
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
            if (PipTalk.IsOpen) { PipTalk.Close(); return; }
            if (ShipMenu.I && ShipMenu.I.IsOpen) { ShipMenu.I.Close(); return; }
            if (UI.Paused && options.activeSelf) { ShowOptions(false); return; }
            SetPaused(!UI.Paused);
        }

        /// The language changed (from its own options): rebuilt in the new one, reopened where it was.
        public void Relocalize()
        {
            bool paused = UI.Paused, opts = options && options.activeSelf;
            UI.Retire(root);
            Start();
            if (paused) { root.SetActive(true); ShowOptions(opts); }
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
            newGameLabel.text = (L.En ? "New game" : "Nouvelle partie");
            Time.timeScale = p ? 0f : 1f;
            UI.UpdateCursor();
        }

        void NewGame()
        {
            if (!confirmNew)
            {
                confirmNew = true;
                newGameLabel.text = (L.En ? "Erase everything? Click again" : "Tout effacer ? Clique encore");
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
