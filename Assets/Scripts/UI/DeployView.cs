using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// "COMMANDE TERRE": the order centre for every machine (ship terminal or PIP's antenna). The view rises
    /// above the base; on the left the whole catalogue of machines (museum credits and UN subsidies), on the
    /// right the file of the one picked. It follows the cursor on the ground as a ghost (green = ok, red = not
    /// here) and a click orders it there: paid then, a delivery capsule comes down from orbit to that spot
    /// (CapsuleDrop). The view stays open, so several machines can be ordered in a row and watched landing;
    /// [Échap] goes back to the terminal. Only on the clear ground (not in the dust storm).
    public class DeployView : MonoBehaviour
    {
        public static DeployView I;
        public static bool Active => I && I.active;
        static string lastId;

        bool active, leaving;
        float blend;
        Camera cam;
        Transform camParent;
        Vector3 camLocalPos, fromPos;
        Quaternion camLocalRot, fromRot;
        CameraFx shake;
        ShipMenu.Source source;
        ShipMenu.Tab backTab;

        Vector3 focus;
        float dist = 70f, viewYaw, pitch = 56f;
        ItemDef def;
        GameObject ghost;
        string ghostId;
        float ghostYaw;
        bool valid;
        Vector3 ghostPos;
        MaterialPropertyBlock mpb;
        string flash;
        float flashUntil;

        GameObject canvas;
        Text status, title;
        // the selected machine's file
        Text fileName, fileEffect, fileDesc, filePrice, fileCount, capsuleName, approaching;
        RawImage machinePic, capsulePic;
        Image fileGlow;

        /// One card of the catalogue.
        class Card
        {
            public ItemDef d;
            public Image bg;
            public RawImage pic;
            public Text price, name;
            public GameObject sel;
        }
        readonly List<Card> cards = new List<Card>();
        readonly List<ItemDef> machines = new List<ItemDef>();

        static readonly Color CardBg = new Color(0.08f, 0.09f, 0.1f, 0.95f);
        static readonly Color CardLocked = new Color(1f, 1f, 1f, 0.03f);

        /// Opens the order centre, with `d` picked (null: the last one picked, or the first that can be ordered).
        public static void Open(ItemDef d, ShipMenu.Source from, ShipMenu.Tab back)
        {
            if (!I) I = new GameObject("DeployView").AddComponent<DeployView>();
            I.Begin(d, from, back);
        }

        /// The language changed: the screen thrown away (rebuilt in the new one when next opened).
        public static void Relocalize()
        {
            if (!I || Active) return;
            if (I.canvas) Destroy(I.canvas);
            Destroy(I.gameObject);
            I = null;
        }

        static bool Orderable(ItemDef d) => d != null && d.kind == ItemKind.Placeable && !d.hidden && Discoveries.Known(d);      // no blueprint yet: not listed

        // ------------------------------------------------------------------ building the screen

        void Build()
        {
            foreach (var g in Groups)
                foreach (var d in GameDB.Items) if (Orderable(d) && g.has(d)) machines.Add(d);

            var c = HUD.CreateCanvas("DeployView", 15);
            canvas = c.gameObject;
            var root = canvas.transform;
            var (_, r) = Codex.Header(root, (L.En ? "EARTH ORDER  <size=18><color=#ffffff88>//  DELIVERY BY ORBITAL CAPSULE</color></size>" : "COMMANDE TERRE  <size=18><color=#ffffff88>//  LIVRAISON PAR CAPSULE ORBITALE</color></size>"));
            title = r;

            BuildCatalogue(root);
            BuildBalances(root);
            BuildFile(root);
            BuildPreview();

            status = UI.Label(root, "", 21, UI.Text, TextAnchor.LowerCenter, FontStyle.Bold);
            status.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(860f, 30f));
            status.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            var keys = Codex.TsoLine(root, "", 16);           // (no key help: the players find out)
            keys.alignment = TextAnchor.MiddleCenter;
            keys.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1500f, 24f));
            mpb = new MaterialPropertyBlock();
        }

        /// The catalogue's sections: the museum's machines, the UN's, and the ergols network (UN).
        static readonly (string title, Color color, System.Func<ItemDef, bool> has)[] Groups =
        {
            ((L.En ? "MUSEUM  ·  CREDITS" : "MUSÉE  ·  CRÉDITS"), UI.Orange, d => d.currency == Currency.Credits && !d.network),
            ((L.En ? "UN  ·  GRANTS" : "ONU  ·  SUBVENTIONS"), UI.Blue, d => d.currency == Currency.Subsidies && !d.network),
            ((L.En ? "PROPELLANT NETWORK  ·  UN" : "RÉSEAU D'ERGOLS  ·  ONU"), new Color(1f, 0.78f, 0.45f), d => d.network),
        };

        /// Bottom left: the two balances, big, and the ergols reserve.
        void BuildBalances(Transform root)
        {
            var frame = Codex.Frame(root, "Balances");
            frame.rectTransform.Place(new Vector2(0f, 0f), new Vector2(30f, 58f), new Vector2(470f, 168f));
            var head = Codex.TsoLine(frame.transform, (L.En ? "ACCOUNTS ─── AVAILABLE BALANCES" : "COMPTES ─── SOLDES DISPONIBLES"), 15);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(438f, 24f));
            for (int i = 0; i < 2; i++)
            {
                var lbl = UI.Label(frame.transform, i == 0 ? (L.En ? "MUSEUM\nCREDITS" : "CRÉDITS\nMUSÉE") : L.T("SUBVENTIONS\nONU", "UN\nGRANTS"), 14, Codex.Faint, TextAnchor.UpperLeft, FontStyle.Bold);
                lbl.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f + i * 226f, -42f), new Vector2(210f, 36f));
                var val = UI.Label(frame.transform, "", 46, i == 0 ? UI.Orange : UI.Blue, TextAnchor.UpperLeft, FontStyle.Bold);
                val.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f + i * 226f, -76f), new Vector2(214f, 56f));
                if (i == 0) balCredits = val; else balSubsidies = val;
            }
            balErgols = Codex.TsoLine(frame.transform, "", 14);
            balErgols.rectTransform.Place(new Vector2(0f, 0f), new Vector2(18f, 8f), new Vector2(438f, 20f));
            balErgols.color = new Color(1f, 0.8f, 0.5f);
        }
        Text balCredits, balSubsidies, balErgols;

        /// Left: every machine, a picture per card, grouped by who pays for it.
        void BuildCatalogue(Transform root)
        {
            const float w = 470f, h = 754f, gap = 8f, cardH = 140f;
            var frame = Codex.Frame(root, "Catalogue");
            frame.rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, -94f), new Vector2(w, h));
            var head = Codex.TsoLine(frame.transform, (L.En ? "CATALOGUE ─── MACHINES" : "CATALOGUE ─── MACHINES"), 15);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(w - 32f, 24f));

            var area = UI.Rect("Area", frame.transform);
            area.Stretch(14f, 14f, 14f, 42f);
            var list = Scroll(area);
            UI.VList(list, 6f);
            float avail = w - 28f;
            const int cols = 3;
            float cw = (avail - gap * (cols - 1)) / cols;

            foreach (var gr in Groups)
            {
                var group = machines.FindAll(x => gr.has(x));
                if (group.Count == 0) continue;
                var lbl = UI.Label(list, gr.title, 18, gr.color, TextAnchor.LowerLeft, FontStyle.Bold);
                UI.Size(lbl, -1, 30);
                int rows = Mathf.CeilToInt(group.Count / (float)cols);
                var row = UI.Rect("Row", list);
                UI.Size(row, -1, rows * cardH + (rows - 1) * gap);
                var grid = row.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(cw, cardH);
                grid.spacing = new Vector2(gap, gap);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;
                foreach (var d in group) cards.Add(MakeCard(row, d));
            }
        }

        Card MakeCard(Transform parent, ItemDef d)
        {
            var k = new Card { d = d };
            var def0 = d;
            var b = UI.Button(parent, "", CardBg, () => Select(def0, false), 13);     // (the button clicks already)
            k.bg = b.GetComponent<Image>();
            var bar = UI.Panel(b.transform, "Colour", d.color);
            bar.sprite = null;
            bar.raycastTarget = false;
            bar.rectTransform.anchorMin = new Vector2(0f, 1f); bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.offsetMin = new Vector2(0f, -3f); bar.rectTransform.offsetMax = Vector2.zero;
            var picArea = UI.Rect("PicArea", b.transform);
            picArea.Stretch(6f, 34f, 6f, 22f);
            k.pic = Pic(picArea, Thumbs.Machine(d), 0f);
            k.price = UI.Label(b.transform, "", 13, UI.Orange, TextAnchor.UpperRight, FontStyle.Bold);
            k.price.font = Codex.Mono;
            k.price.raycastTarget = false;
            k.price.rectTransform.Stretch(6f, 0f, 7f, 6f);
            k.name = b.GetComponentInChildren<Text>();
            k.name.text = d.name;
            k.name.fontStyle = FontStyle.Bold;
            k.name.alignment = TextAnchor.LowerCenter;
            k.name.rectTransform.Stretch(5f, 5f, 5f, 5f);
            k.name.transform.SetAsLastSibling();
            var sel = UI.Rect("Selected", b.transform);
            sel.Stretch();
            Codex.Brackets(sel, 16f);
            k.sel = sel.gameObject;
            return k;
        }

        /// Right: the file of the machine picked, and the capsule that brings it.
        void BuildFile(Transform root)
        {
            const float w = 350f;
            var frame = Codex.Frame(root, "File");
            frame.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30f, -94f), new Vector2(w, 790f));
            var ft = frame.transform;
            var head = Codex.TsoLine(ft, (L.En ? "SHEET ─── ORDER" : "FICHE ─── COMMANDE"), 15);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(w - 32f, 24f));

            var big = UI.Rect("BigPicture", ft);
            big.Place(new Vector2(0f, 1f), new Vector2(16f, -40f), new Vector2(w - 32f, 240f));
            fileGlow = UI.Panel(big, "Glow", Color.clear);
            fileGlow.sprite = null;
            fileGlow.raycastTarget = false;
            fileGlow.rectTransform.Stretch();
            machinePic = Pic(big, null, 8f);

            fileName = Line(ft, 23, UI.Text, -288f, 58f, FontStyle.Bold);
            fileEffect = Line(ft, 17, UI.Text, -348f, 24f, FontStyle.Bold);
            fileDesc = Line(ft, 15, new Color(1f, 1f, 1f, 0.72f), -376f, 80f, FontStyle.Normal);
            filePrice = Line(ft, 18, UI.Orange, -462f, 26f, FontStyle.Bold);
            filePrice.font = Codex.Mono;
            fileCount = Line(ft, 14, Codex.Faint, -490f, 22f, FontStyle.Bold);
            fileCount.font = Codex.Mono;

            var sep = UI.Panel(ft, "Sep", new Color(1f, 0.55f, 0.2f, 0.3f));
            sep.sprite = null;
            sep.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -522f), new Vector2(w - 32f, 1f));
            var cp = UI.Rect("CapsulePic", ft);
            cp.Place(new Vector2(0f, 1f), new Vector2(16f, -534f), new Vector2(150f, 190f));
            capsulePic = Pic(cp, null, 0f);
            capsuleName = Codex.TsoLine(ft, "", 15);
            capsuleName.alignment = TextAnchor.UpperLeft;
            capsuleName.rectTransform.Place(new Vector2(0f, 1f), new Vector2(176f, -560f), new Vector2(w - 192f, 70f));
            approaching = Codex.TsoLine(ft, "", 15);
            approaching.alignment = TextAnchor.UpperLeft;
            approaching.color = UI.Blue;
            approaching.rectTransform.Place(new Vector2(0f, 1f), new Vector2(176f, -640f), new Vector2(w - 192f, 60f));
        }

        static Text Line(Transform parent, int size, Color c, float y, float h, FontStyle style)
        {
            var t = UI.Label(parent, "", size, c, TextAnchor.UpperLeft, style);
            t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, y), new Vector2(314f, h));
            t.raycastTarget = false;
            return t;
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

        /// A 3D picture filling `parent` (with a margin), kept square.
        public static RawImage Pic(Transform parent, Texture tex, float pad)
        {
            var box = UI.Rect("PictureBox", parent);
            box.Stretch(pad, pad, pad, pad);
            var img = UI.Rect("Picture", box).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            img.color = tex ? Color.white : new Color(1f, 1f, 1f, 0f);
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 1f;
            return img;
        }

        public static string EffectText(ItemDef d)
        {
            switch (d.id)
            {
                case "cable_relay": return L.En ? $"Cables: reach {FuelNetwork.Range:0} m" : $"Câbles : portée {FuelNetwork.Range:0} m";
                case "ghg_factory": return L.T($"+N₂ : {d.rate} Pa/s · +O₂ : {d.rate * Machine.GasWorksO2:0.###} Pa/s", $"+N₂: {d.rate} Pa/s · +O₂: {d.rate * Machine.GasWorksO2:0.###} Pa/s") + (d.fuel > 0f ? L.T($"  ·  ergols {d.fuel * EventDirector.SolLength:0.0} kg/sol", $"  ·  propellant {d.fuel * EventDirector.SolLength:0.0} kg/sol") : "");
                case "fuel_tank": return L.T("+40 kg de stockage d'ergols · vidage de la cuve · relaie les câbles", "+40 kg propellant storage · tank drop-off · relays cables");
                case "fuel_station": return L.T("Plein de la combinaison : 1,2 kg/s", "Suit refuelling: 1.2 kg/s");
                case LunarRover.Id: return (L.En ? $"Vehicle: {LunarRover.MaxSpeed:0} m/s · {LunarRover.MaxFuel:0} kg of propellant" : $"Véhicule : {LunarRover.MaxSpeed:0} m/s · {LunarRover.MaxFuel:0} kg d'ergols");
                case BubbleTurbine.Id: return (L.En ? $"Giant bubbles: +O₂ {d.rate * BubbleTurbine.O2PerN2:0.####} · +N₂ {d.rate} Pa/s · no cable, no propellant" : $"Bulles géantes : +O₂ {d.rate * BubbleTurbine.O2PerN2:0.####} · +N₂ {d.rate} Pa/s · ni câble ni ergols");
            }
            string s = d.effect switch
            {
                MachineEffect.ConvertCO2toO2 => $"CO₂ → O₂ : {d.rate} Pa/s",
                MachineEffect.AddN2 => $"+N₂ : {d.rate} Pa/s",
                MachineEffect.AddHeat => $"+{d.rate * 60f:0.##} °C/min",
                MachineEffect.AddWater => $"+{d.rate} L/s d'eau",
                MachineEffect.AddH2O => $"+H₂O : {d.rate} Pa/s",
                _ => $"+O₂ : {d.rate} Pa/s"
            };
            if (d.fuel > 0f) s += (L.En ? $"  ·  propellant {d.fuel * EventDirector.SolLength:0.0} kg/sol" : $"  ·  ergols {d.fuel * EventDirector.SolLength:0.0} kg/sol");
            return s;
        }

        // ---------------------------------------------------------- cable preview

        LineRenderer link, ring;

        void BuildPreview()
        {
            link = Line("CablePreview", new Color(1f, 0.62f, 0.25f), 0.22f);
            ring = Line("RangeRing", new Color(0.45f, 0.95f, 0.85f), 0.3f);
            ring.loop = true;
        }

        LineRenderer Line(string name, Color c, float w)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = Toy.Glow(c, 2.2f);
            lr.widthMultiplier = w;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.useWorldSpace = true;
            lr.enabled = false;
            return lr;
        }

        /// The cable this part would get (to the nearest relaying point within range) and, for a network part, the
        /// reach of its own cables. Returns a hint for the status line ("" when nothing to say).
        string Preview(bool shown)
        {
            link.enabled = ring.enabled = false;
            if (!shown || !FuelNetwork.Uses(def)) return "";
            var b = World.I.Builder;
            if (def.network)
            {
                const int n = 72;
                ring.positionCount = n;
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n;
                    Vector3 p = ghostPos + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * FuelNetwork.Range;
                    ring.SetPosition(i, b.Ground(p.x, p.z) + Vector3.up * 0.4f);
                }
                ring.enabled = true;
            }
            if (!FuelNetwork.Reach(ghostPos, out var at))
                return (L.En ? $"Too far from the network: nothing plugged in within {FuelNetwork.Range:0} m (put a cable relay in between)" : $"Trop loin du réseau : rien de branché à moins de {FuelNetwork.Range:0} m (pose un relais de câble entre les deux)");
            float len = Vector2.Distance(new Vector2(ghostPos.x, ghostPos.z), new Vector2(at.x, at.z));
            int m = Mathf.Clamp(Mathf.CeilToInt(len / 1.5f), 2, 40);
            link.positionCount = m + 1;
            for (int i = 0; i <= m; i++)
            {
                Vector3 p = Vector3.Lerp(ghostPos, at, i / (float)m);
                link.SetPosition(i, b.Ground(p.x, p.z) + Vector3.up * 0.35f);
            }
            link.enabled = true;
            return UI.Col((L.En ? $"Plug it into the network yourself once delivered  ·  {len:0} m cable possible" : $"À brancher toi-même au réseau une fois livrée  ·  câble de {len:0} m possible"), new Color(1f, 0.78f, 0.45f));
        }

        // ------------------------------------------------------------------ open / pick / close

        void Begin(ItemDef d, ShipMenu.Source from, ShipMenu.Tab back)
        {
            // a blueprint recovered since the screen was built: built again, with the new machine in it
            int known = 0;
            foreach (var gr in Groups)
                foreach (var x in GameDB.Items) if (Orderable(x) && gr.has(x)) known++;
            if (canvas && known != machines.Count)
            {
                Destroy(canvas);
                canvas = null;
                machines.Clear();
                cards.Clear();
            }
            if (!canvas) Build();
            cam = Settings.GameCamera ? Settings.GameCamera : Camera.main;
            if (!cam || machines.Count == 0) return;
            if (!Orderable(d)) d = machines.Find(x => x.id == lastId) ?? machines.Find(x => Game.I.CanBuy(x, out _) || CapsuleDrop.Prepaid(x.id) > 0) ?? machines[0];
            source = from;
            backTab = back;
            active = true;
            leaving = false;
            blend = 0f;
            flash = null;
            canvas.SetActive(true);
            UI.MenuOpen = true;
            UI.UpdateCursor();
            Select(d, false);

            camParent = cam.transform.parent;
            camLocalPos = cam.transform.localPosition;
            camLocalRot = cam.transform.localRotation;
            fromPos = cam.transform.position;
            fromRot = cam.transform.rotation;
            shake = cam.GetComponent<CameraFx>();
            if (shake) shake.enabled = false;
            cam.transform.SetParent(null, true);

            viewYaw = cam.transform.eulerAngles.y;
            Vector3 p = cam.transform.position + Quaternion.Euler(0f, viewYaw, 0f) * new Vector3(0f, 0f, 30f);
            focus = World.I.Builder.Ground(p.x, p.z);
            dist = 70f;
            Sfx.Play(Sfx.Whoosh, 0.4f, 0.1f);
        }

        void Select(ItemDef d, bool sound = true)
        {
            if (d == null) return;
            if (sound && d != def) Sfx.Play(Sfx.Click, 0.3f, 0.1f);
            def = d;
            lastId = d.id;
            int v = CapsuleDrop.SizeFor(d);
            machinePic.texture = Thumbs.Machine(d);
            machinePic.color = machinePic.texture ? Color.white : Color.clear;
            capsulePic.texture = Thumbs.Capsule(v);
            capsulePic.color = capsulePic.texture ? Color.white : Color.clear;
            fileName.text = d.name;
            fileEffect.text = EffectText(d);
            fileEffect.color = d.color;
            fileDesc.text = UI.NoKeys(d.desc);
            fileGlow.color = new Color(d.color.r, d.color.g, d.color.b, 0.07f);
            var spec = Toy.Capsules[v];
            capsuleName.text = (L.En ? $"CAPSULE\n{spec.name.ToUpperInvariant()}\n<color=#ffffff70>{spec.H:0.#} M · {spec.petals} PETALS</color>" : $"CAPSULE\n{spec.name.ToUpperInvariant()}\n<color=#ffffff70>{spec.H:0.#} M · {spec.petals} PÉTALES</color>");
        }

        void Step(int dir)
        {
            int i = Mathf.Max(0, machines.IndexOf(def));
            Select(machines[(i + dir + machines.Count) % machines.Count]);
        }

        void End()
        {
            leaving = true;
            SetGhost(null);
            if (link) link.enabled = ring.enabled = false;
            canvas.SetActive(false);
            fromPos = cam.transform.position;
            fromRot = cam.transform.rotation;
            blend = 1f;
            Sfx.Play(Sfx.Whoosh, 0.3f, 0.1f);
        }

        void Finish()
        {
            active = leaving = false;
            cam.transform.SetParent(camParent, false);
            cam.transform.localPosition = camLocalPos;
            cam.transform.localRotation = camLocalRot;
            if (shake) shake.enabled = true;
            UI.MenuOpen = false;
            UI.UpdateCursor();
            if (ShipMenu.I) ShipMenu.I.Open(backTab, source);
        }

        Vector3 ViewPos => focus + Quaternion.Euler(pitch, viewYaw, 0f) * new Vector3(0f, 0f, -dist);
        Quaternion ViewRot => Quaternion.Euler(pitch, viewYaw, 0f);

        static bool OverUi => UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        void LateUpdate()
        {
            if (!active || !cam) return;
            float dt = Time.unscaledDeltaTime;
            if (leaving)
            {
                // back down to the helmet
                blend = Mathf.MoveTowards(blend, 0f, dt * 1.6f);
                float e = blend * blend * (3f - 2f * blend);
                Vector3 home = camParent ? camParent.TransformPoint(camLocalPos) : fromPos;
                Quaternion homeRot = camParent ? camParent.rotation * camLocalRot : fromRot;
                cam.transform.SetPositionAndRotation(Vector3.Lerp(home, fromPos, e), Quaternion.Slerp(homeRot, fromRot, e));
                if (blend <= 0f) Finish();
                return;
            }

            if (UI.Paused) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { End(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) Step(Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1);
            Controls(dt);

            blend = Mathf.MoveTowards(blend, 1f, dt * 1.1f);
            float k = blend * blend * (3f - 2f * blend);
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, ViewPos, k), Quaternion.Slerp(fromRot, ViewRot, k));

            Refresh();
            bool prepaid = CapsuleDrop.Prepaid(def.id) > 0;
            if (blend >= 1f) Ghost(prepaid);
            else if (ghost) ghost.SetActive(false);
        }

        /// Prices, balances, what can be ordered: kept up to date while the view is open (subsidies keep coming in).
        void Refresh()
        {
            var g = Game.I;
            title.text = $"SOL {g.Data.sol:000}   <color=#ffffff55>·</color>   " + UI.Col((L.En ? $"EARTH LINK {(Mathf.Repeat(Time.unscaledTime, 1.6f) < 1.2f ? "●" : "○")}" : $"LIAISON TERRE {(Mathf.Repeat(Time.unscaledTime, 1.6f) < 1.2f ? "●" : "○")}"), UI.Blue);
            balCredits.text = g.Data.credits.ToString();
            balSubsidies.text = g.Data.subsidies.ToString();
            balErgols.text = (L.En ? $"PROPELLANT  {g.Data.hydrogen:0.0} KG     NETWORK  {FuelNetwork.ConnectedCount("cable_relay")} RELAYS" : $"ERGOLS  {g.Data.hydrogen:0.0} KG     RÉSEAU  {FuelNetwork.ConnectedCount("cable_relay")} RELAIS");
            foreach (var c in cards)
            {
                var d = c.d;
                int paid = CapsuleDrop.Prepaid(d.id);
                bool can = g.CanBuy(d, out string reason);
                bool locked = paid == 0 && !g.Maxed(d) && !d.requirement(g);
                bool sel = d == def;
                Color cur = d.currency == Currency.Credits ? UI.Orange : UI.Blue;
                c.price.text = paid > 0 ? (L.En ? $"PAID ×{paid}" : $"PAYÉE ×{paid}") : g.Maxed(d) ? "MAX" : locked ? (L.En ? "LOCKED" : "VERROUILLÉ") : $"{g.Price(d)} {(d.currency == Currency.Credits ? "CR" : L.T("SUBV", "GRANTS"))}";
                c.price.color = paid > 0 ? UI.Green : locked || g.Maxed(d) ? Codex.Faint : can ? cur : UI.Red;
                c.bg.color = sel ? Codex.Selected : locked ? CardLocked : CardBg;
                if (c.pic.texture) c.pic.color = locked ? new Color(0.4f, 0.42f, 0.45f, 0.75f) : Color.white;
                c.name.color = locked ? Codex.Faint : UI.Text;
                c.sel.SetActive(sel);
            }

            // the file of the one picked
            int p = CapsuleDrop.Prepaid(def.id);
            bool ok = g.CanBuy(def, out string why);
            filePrice.text = p > 0 ? (L.En ? $"ALREADY PAID ×{p}" : $"DÉJÀ PAYÉE ×{p}") : g.Maxed(def) ? (L.En ? "MAXIMUM REACHED" : "MAXIMUM ATTEINT")
                : $"{g.Price(def)} {(def.currency == Currency.Credits ? L.T("CRÉDITS", "CREDITS") : L.T("SUBVENTIONS", "GRANTS"))}";
            filePrice.color = p > 0 ? UI.Green : ok ? (def.currency == Currency.Credits ? UI.Orange : UI.Blue) : UI.Red;
            fileCount.text = p > 0 || ok ? (L.En ? $"DELIVERED: {g.Level(def.id)}" : $"LIVRÉES : {g.Level(def.id)}") : UI.Col((why ?? "").ToUpperInvariant(), UI.Red);
            int n = CapsuleDrop.Approaching;
            approaching.text = n > 0 ? (L.En ? $"{n} CAPSULE{(n > 1 ? "S" : "")}\nINBOUND" : $"{n} CAPSULE{(n > 1 ? "S" : "")}\nEN APPROCHE") : "";
        }

        void Controls(float dt)
        {
            // pan with ZQSD / WASD / arrows, faster when zoomed out
            Vector3 fwd = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.forward, right = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.right;
            var move = right * Input.GetAxisRaw("Horizontal") + fwd * Input.GetAxisRaw("Vertical");
            focus += Vector3.ClampMagnitude(move, 1f) * dist * 0.9f * dt;
            if (Input.GetMouseButton(1)) viewYaw += Input.GetAxis("Mouse X") * 3f;
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && !OverUi) dist = Mathf.Clamp(dist * (wheel > 0 ? 0.88f : 1.14f), 25f, 320f);

            // the whole map can be reached (plugging a far machine in is the commander's business)
            var c = World.I.Builder.ShipPos;
            Vector3 off = focus - c;
            off.y = 0f;
            // and never past the edge of the map: neither the point looked at nor the camera, set back from it
            const float edge = 25f;
            float lo = edge, hi = WorldBuilder.Size - edge;
            float fx = Mathf.Clamp(c.x + off.x, lo, hi), fz = Mathf.Clamp(c.z + off.z, lo, hi);
            Vector3 back = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.back * (dist * Mathf.Cos(pitch * Mathf.Deg2Rad));
            float cx = fx + back.x, cz = fz + back.z;
            if (cx < lo) fx += lo - cx; else if (cx > hi) fx -= cx - hi;
            if (cz < lo) fz += lo - cz; else if (cz > hi) fz -= cz - hi;
            focus = World.I.Builder.Ground(fx, fz);
            if (Input.GetKeyDown(KeyCode.R)) { ghostYaw += 45f; Sfx.Play(Sfx.Click, 0.3f, 0.1f); }
        }

        // ---------------------------------------------------------- the ghost

        void SetGhost(string id)
        {
            if (ghostId == id) return;
            if (ghost) Destroy(ghost);
            ghost = null;
            ghostId = id;
            if (id == null) return;
            ghost = Machine.BuildModel(GameDB.Item(id), null, out _, out _);
            ghost.name = "DeployGhost";
            foreach (var c in ghost.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
            foreach (var p in ghost.GetComponentsInChildren<ParticleSystem>()) p.gameObject.SetActive(false);
            foreach (var l in ghost.GetComponentsInChildren<Light>()) l.enabled = false;
            foreach (var r in ghost.GetComponentsInChildren<Renderer>(true)) if (Thumbs.IsFx(r)) r.gameObject.SetActive(false);   // no 200 m sunbeam ghost
            foreach (var r in ghost.GetComponentsInChildren<Renderer>())
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = Art.A.bubbleMaterial;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            Art.SetLayer(ghost, 2);
        }

        void Ghost(bool prepaid)
        {
            SetGhost(def.id);
            valid = false;
            string why;
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            bool canPay = prepaid || Game.I.CanBuy(def, out _);
            string payWhy = "";
            if (!canPay) { Game.I.CanBuy(def, out payWhy); payWhy ??= (L.En ? "Insufficient funds" : "Fonds insuffisants"); }
            if (!OverUi && Physics.Raycast(ray, out var hit, 1000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider is TerrainCollider)
            {
                ghost.SetActive(true);
                ghostPos = hit.point;
                bool plant = def.id == "tree" || def.id == "sprout";
                ghost.transform.SetPositionAndRotation(ghostPos, plant ? Quaternion.Euler(0f, viewYaw + ghostYaw, 0f) : Machine.OnGround(ghostPos, viewYaw + ghostYaw));
                float room = Toy.Capsules[CapsuleDrop.SizeFor(def)].R * 1.5f;      // the capsule's legs and open petals
                bool flat = hit.normal.y > 0.85f;
                bool farFromShip = Vector3.Distance(ghostPos, World.I.Builder.ShipPos) > 13f + room;
                bool clear = true;                                           // (anywhere: even in the dust wall)
                bool noCapsule = CapsuleDrop.SpotFree(ghostPos, room);
                bool free = true;
                foreach (var c in Physics.OverlapSphere(ghostPos + Vector3.up, Mathf.Max(1.6f, room), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (c.GetComponentInParent<Machine>() || c.GetComponentInParent<DigSite>() || c.GetComponentInParent<IceRock>()) { free = false; break; }
                valid = canPay && flat && farFromShip && clear && free && noCapsule;
                why = !canPay ? payWhy : !clear ? (L.En ? "Dust storm: the capsule can't land in it" : "Tempête de poussière : la capsule ne peut pas s'y poser") : !flat ? (L.En ? "Ground too steep" : "Terrain trop pentu")
                    : !farFromShip ? (L.En ? "Too close to the lander" : "Trop près du vaisseau") : !noCapsule ? (L.En ? "A capsule is already landing here" : "Une capsule arrive déjà ici") : !free ? (L.En ? "Spot taken" : "Emplacement occupé") : "";
            }
            else
            {
                ghost.SetActive(false);
                why = payWhy;
            }
            string net = Preview(ghost.activeSelf);
            if (flash != null && Time.unscaledTime < flashUntil) status.text = UI.Col(flash, UI.Green);
            else if (why != "") status.text = UI.Col(why, UI.Red);
            else status.text = net.StartsWith("<") ? net : net == "" ? "" : UI.Col(net, UI.Orange);
            mpb.SetColor("_Tint", valid ? new Color(0.5f, 1f, 0.6f, 1f) : new Color(1f, 0.4f, 0.4f, 1f));
            foreach (var r in ghost.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(mpb);

            if (valid && Input.GetMouseButtonDown(0))
            {
                // paid now (or taken from an order already paid), the capsule leaves orbit; the view stays
                // open so the next machine can be ordered straight away
                if (!prepaid)
                {
                    if (!Game.I.Buy(def)) return;
                    SaveData.Add(Game.I.Data.stock, def.id, 1);         // paid, in flight (removed at touchdown)
                }
                else Sfx.Play(Sfx.Buy);
                CapsuleDrop.Launch(def, ghostPos, Mathf.Repeat(viewYaw + ghostYaw, 360f));
                Game.I.Notify((L.En ? $"Order sent to Earth: {def.name}. Capsule inbound!" : $"Commande transmise à la Terre : {def.name}. Capsule en approche !"), def.currency == Currency.Credits ? UI.Orange : UI.Blue);
                Game.I.Save();
                flash = (L.En ? $"{def.name}: capsule inbound  —  you can order the next one" : $"{def.name} : capsule en approche  —  tu peux commander la suite");
                flashUntil = Time.unscaledTime + 3f;
            }
        }
    }
}
