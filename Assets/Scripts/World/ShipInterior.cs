using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Furnishes the walk-in cabin of the lander: collection shelves along the curved hull
    /// (one unit per treasure category), on-board terminal, lights, tanks, and a Mars hologram
    /// that turns from red to blue as the planet is terraformed.
    public class ShipInterior : MonoBehaviour
    {
        public static ShipInterior I;
        Transform root, player;
        readonly Dictionary<string, Transform> displays = new Dictionary<string, Transform>();
        readonly Dictionary<string, (Transform unit, Vector3 pos)> slots = new Dictionary<string, (Transform, Vector3)>();
        Transform holo;
        Renderer holoR;
        List<Renderer> leds;
        float ledTimer;
        MaterialPropertyBlock holoMpb;
        static Material textMat;
        bool wasInside;
        /// PIP's charging bay (Toy.PipDock): origin on the floor at the deck's front edge, +Z towards the hull.
        public static Transform PipBay { get; private set; }
        static Renderer pipBayBar;

        /// Where PIP rests in his bay (world), facing the panel.
        public static Vector3 PipRestPos => PipBay ? PipBay.TransformPoint(Toy.PipBayRest) : Vector3.zero;
        public static Quaternion PipRestRot => PipBay ? PipBay.rotation : Quaternion.identity;

        /// The bay's status bar: lit while PIP charges in it.
        public static void PipCharging(bool on) { if (pipBayBar) pipBayBar.enabled = on; }

        /// True while the player stands inside the hull.
        public bool Inside
        {
            get
            {
                if (!player || !root) return false;
                Vector3 d = player.position - root.position;
                return new Vector2(d.x, d.z).magnitude < Ship.Radius && d.y > Ship.FloorY - 0.6f && d.y < Ship.CeilingY;
            }
        }

        void Awake() => I = this;

        public void Build(Transform lander, Transform playerT)
        {
            root = lander;
            player = playerT;
            float y0 = Ship.FloorY;
            var dark = Art.Lit(new Color(0.14f, 0.14f, 0.17f), 0.65f, 0.6f);
            var trim = Art.Lit(new Color(0.9f, 0.45f, 0.2f), 0.4f);

            // lights: ceiling ring + central lamp
            Art.MeshObject("LightRing", root, Art.Torus, Art.Emissive(Color.white, new Color(2.4f, 2.3f, 2.1f)),
                Vector3.up * (Ship.CeilingY - 0.12f), new Vector3(4.8f, 0.4f, 4.8f));
            var l = new GameObject("CabinLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = Vector3.up * (Ship.CeilingY - 0.8f);
            l.type = LightType.Point; l.range = 12f; l.intensity = 3.4f; l.color = new Color(1f, 0.95f, 0.88f);

            // collection shelves: one unit per category that has treasures, spread over the back half (door at 180°)
            var cats = new System.Collections.Generic.List<int>();
            for (int c = 0; c < GameDB.CategoryName.Length; c++) if (GameDB.HasCategory(c)) cats.Add(c);
            for (int i = 0; i < cats.Count; i++)
                BuildUnit(cats[i], cats.Count > 1 ? Mathf.Lerp(262f, 420f, i / (cats.Count - 1f)) : 335f, dark);

            // terminal, right of the door when entering
            var tq = Quaternion.Euler(0f, 125f, 0f);
            var term = new GameObject("CabinTerminal").transform;
            term.SetParent(root, false);
            term.localPosition = tq * Vector3.forward * (Ship.Radius - 0.5f) + Vector3.up * y0;
            term.localRotation = tq * Quaternion.Euler(0f, 180f, 0f);
            // on-board computer: a sculpted mainframe (server bays, console, big screen), one interactable box
            term.localPosition = tq * Vector3.forward * (Ship.Radius - 0.62f) + Vector3.up * y0;
            leds = Toy.Mainframe(term);
            if (leds != null)
            {
                var box = term.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.1f, -0.02f);
                box.size = new Vector3(1.86f, 2.2f, 0.8f);
                term.gameObject.AddComponent<ShipTerminal>();
                var lamp = new GameObject("ScreenGlow").AddComponent<Light>();
                lamp.transform.SetParent(term, false);
                lamp.transform.localPosition = new Vector3(0f, 1.5f, 0.6f);
                lamp.type = LightType.Point; lamp.range = 3f; lamp.intensity = 1.2f; lamp.color = new Color(0.45f, 0.9f, 1f);
            }
            else
            {
                Art.Prim(PrimitiveType.Cube, "Desk", term, dark, new Vector3(0f, 0.5f, 0f), new Vector3(1.3f, 1f, 0.6f), true).AddComponent<ShipTerminal>();
                Art.Prim(PrimitiveType.Cube, "Screen", term, Art.Emissive(new Color(0.1f, 0.5f, 0.4f), new Color(0.4f, 3f, 2f)),
                    new Vector3(0f, 1.45f, -0.2f), new Vector3(1.2f, 0.75f, 0.05f), true, Quaternion.Euler(12f, 0f, 0f)).AddComponent<ShipTerminal>();
                Art.Prim(PrimitiveType.Cube, "Stripe", term, trim, new Vector3(0f, 1.01f, 0.25f), new Vector3(1.3f, 0.03f, 0.1f));
            }

            // upright sleeping station (ISS style), between the shelves and the computer: sleep until morning
            var pq = Quaternion.Euler(0f, 92f, 0f);
            var pod = new GameObject("SleepPod").transform;
            pod.SetParent(root, false);
            pod.localPosition = pq * Vector3.forward * (Ship.Radius - 0.42f) + Vector3.up * y0;
            pod.localRotation = pq;      // +Z to the hull, the opening faces the cabin
            Toy.SleepPod(pod);
            var pbox = pod.gameObject.AddComponent<BoxCollider>();
            pbox.center = new Vector3(0f, 1.25f, 0f);
            pbox.size = new Vector3(1.2f, 2.5f, 0.62f);
            pod.gameObject.AddComponent<SleepPod>();

            // PIP's charging bay, left of the door when entering: he waits there while the commander is aboard
            var bq = Quaternion.Euler(0f, 217f, 0f);
            PipBay = new GameObject("PipBay").transform;
            PipBay.SetParent(root, false);
            PipBay.localPosition = bq * Vector3.forward * (Ship.Radius - 1.3f) + Vector3.up * y0;
            PipBay.localRotation = bq;          // +Z to the hull
            pipBayBar = Toy.PipDock(PipBay);
            PipCharging(false);

            // the suit's socket, on the wall between the computer and the door (to refill the suit)
            SuitDock.CabinUnit(root, 152f, y0 + 1.15f);

            // Mars hologram in the middle of the cabin
            Art.Prim(PrimitiveType.Cylinder, "HoloBase", root, dark, Vector3.up * (y0 + 0.45f), new Vector3(0.9f, 0.45f, 0.9f), true);
            Art.Prim(PrimitiveType.Cylinder, "HoloEmitter", root, Art.Emissive(new Color(0.3f, 0.8f, 1f), new Color(0.6f, 2f, 3f)), Vector3.up * (y0 + 0.92f), new Vector3(0.7f, 0.02f, 0.7f));
            holo = Art.Prim(PrimitiveType.Sphere, "MarsHologram", root, Art.A.glowMaterial, Vector3.up * (y0 + 1.6f), Vector3.one * 0.7f).transform;
            holoR = holo.GetComponent<Renderer>();
            holoMpb = new MaterialPropertyBlock();
            Art.NoShadows(holo.gameObject);

            Game.I.Changed += Refresh;
            Refresh();
        }

        void BuildUnit(int cat, float angle, Material wood)
        {
            var q = Quaternion.Euler(0f, angle, 0f);
            var unit = new GameObject("Shelf_" + cat).transform;
            unit.SetParent(root, false);
            unit.localPosition = q * Vector3.forward * (Ship.Radius - 0.4f) + Vector3.up * Ship.FloorY;
            unit.localRotation = q;     // +Z points to the wall, so the cabin side is -Z
            const float width = 1.9f;
            // sculpted display case (same style as the mainframe), lit in the category's colour
            Toy.CabinShelf(unit);
            var glow = Art.Emissive(Color.white, GameDB.CategoryColor[cat] * 0.9f);
            for (int r = 0; r < 3; r++)
            {
                float y = 0.75f + r * 0.85f;
                Art.Prim(PrimitiveType.Cube, "Glow", unit, glow, new Vector3(0f, y + 0.035f, -0.255f), new Vector3(width, 0.012f, 0.015f));
                Box(unit, new Vector3(0f, y, 0.02f), new Vector3(width, 0.07f, 0.52f));
            }
            foreach (float sx in new[] { -1.01f, 1.01f }) Box(unit, new Vector3(sx, 1.68f, 0f), new Vector3(0.13f, 3.3f, 0.62f));
            Box(unit, new Vector3(0f, 1.68f, 0.27f), new Vector3(width, 3f, 0.06f));
            Box(unit, new Vector3(0f, 3.2f, 0f), new Vector3(2.16f, 0.3f, 0.64f));
            Label(unit, GameDB.CategoryName[cat].ToUpper(), new Vector3(0f, 3.2f, -0.33f), 0.011f, GameDB.CategoryColor[cat], TextAnchor.MiddleCenter);

            var items = GameDB.Treasures.FindAll(t => (int)t.category == cat);
            int cols = items.Count > 6 ? 3 : 2;   // 3 per board once a category outgrows 6 pieces
            for (int i = 0; i < items.Count && i < cols * 3; i++)
            {
                int row = i / cols, col = i % cols;
                float x = cols == 2 ? (col == 0 ? -0.45f : 0.45f) : (col - 1) * 0.6f;
                slots[items[i].id] = (unit, new Vector3(x, 0.78f + row * 0.85f, -0.03f));
            }
        }

        static void Box(Transform parent, Vector3 c, Vector3 size)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = c;
            go.AddComponent<BoxCollider>().size = size;
        }

        static Material TextMaterial
        {
            get
            {
                if (textMat) return textMat;
                textMat = new Material(Art.A.worldTextMaterial) { mainTexture = UI.Font.material.mainTexture };
                Font.textureRebuilt += f => { if (f == UI.Font && textMat) textMat.mainTexture = f.material.mainTexture; };
                return textMat;
            }
        }

        /// TextMesh reads correctly when looked at along its +Z axis, i.e. from the cabin side (-Z).
        static TextMesh Label(Transform parent, string text, Vector3 local, float size, Color c, TextAnchor anchor)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = UI.Font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = anchor;
            tm.color = c;
            return tm;
        }

        void Refresh()
        {
            foreach (var t in GameDB.Treasures)
            {
                if (!slots.TryGetValue(t.id, out var slot)) continue;
                bool known = Game.I.IsDiscovered(t.id);
                if (displays.TryGetValue(t.id, out var existing))
                {
                    if (known == (existing.name != "Unknown")) continue;
                    Destroy(existing.gameObject);
                    displays.Remove(t.id);
                }
                var holder = new GameObject(known ? t.id : "Unknown").transform;
                holder.SetParent(slot.unit, false);
                holder.localPosition = slot.pos;
                if (known)
                {
                    var pivot = new GameObject("Pivot").transform;
                    pivot.SetParent(holder, false);
                    pivot.gameObject.AddComponent<Spin>();
                    var art = ArtifactModel.Build(t, pivot);
                    var b = ModelFit.LocalBounds(pivot, art);
                    float s = 0.42f / Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.y, b.size.z));
                    art.localScale = Vector3.one * s;
                    art.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z) * s;
                    Label(holder, t.name, new Vector3(0f, -0.01f, -0.26f), 0.0055f, GameDB.RarityColor[(int)t.rarity], TextAnchor.UpperCenter);
                }
                else
                {
                    Art.Prim(PrimitiveType.Cube, "Mystery", holder, Art.Lit(new Color(0.1f, 0.1f, 0.12f), 0.8f), Vector3.up * 0.14f, Vector3.one * 0.16f, false, Quaternion.Euler(30, 45, 0));
                    Label(holder, "?", new Vector3(0f, 0.42f, -0.15f), 0.018f, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter);
                }
                displays[t.id] = holder;
            }
        }

        void Update()
        {
            bool inside = Inside;
            if (inside && !wasInside && !IntroSequence.Playing && Time.timeSinceLevelLoad > 5f)
                Game.I.Notify((L.En ? $"On board — {Game.I.DiscoveredCount}/{GameDB.Treasures.Count} treasures displayed on the shelves." : $"À bord — {Game.I.DiscoveredCount}/{GameDB.Treasures.Count} trésors exposés sur les étagères."), UI.Orange);
            wasInside = inside;

            // mainframe status lights: a few flicker at random, like disk activity
            if (leds != null && leds.Count > 0)
            {
                ledTimer -= Time.deltaTime;
                if (ledTimer <= 0f)
                {
                    ledTimer = 0.08f;
                    for (int k = 0; k < 3; k++)
                    {
                        var r = leds[Random.Range(0, leds.Count)];
                        r.enabled = !r.enabled || Random.value < 0.4f;
                    }
                }
            }

            if (!holo) return;
            holo.Rotate(0f, 15f * Time.deltaTime, 0f, Space.World);
            float tf = Game.I.TerraformIndex;
            Color c = Color.Lerp(new Color(1.6f, 0.55f, 0.25f), new Color(0.35f, 1.1f, 1.8f), Mathf.SmoothStep(0f, 1f, tf));
            holoMpb.SetColor("_Color", c * 0.45f * (0.85f + 0.15f * Mathf.Sin(Time.time * 3f)));
            holoR.SetPropertyBlock(holoMpb);
        }
    }

    public class Spin : MonoBehaviour
    {
        void Update() => transform.Rotate(0f, 25f * Time.deltaTime, 0f, Space.Self);
    }

    /// The upright sleeping station: [E] sleeps until the next morning (fade to black, the sol turns, the game is saved).
    public class SleepPod : MonoBehaviour, IInteractable
    {
        bool sleeping;
        static bool Night => Game.I.Data.dayTime < 0.25f || Game.I.Data.dayTime > 0.75f;
        public string Prompt => sleeping ? "" : (Night ? (L.En ? "[E] Sleep until morning" : "[E] Dormir jusqu'au matin") : (L.En ? "[E] Take a nap (until morning)" : "[E] Faire une sieste (jusqu'au matin)"))
            + (Game.I.Data.suitOnline ? (L.En ? $"  <color=#ffcc80>· the lander will produce about {Game.NightErgols(Mathf.Repeat(0.27f - Game.I.Data.dayTime, 1f)):0.0} kg of propellant</color>" : $"  <color=#ffcc80>· le vaisseau produira environ {Game.NightErgols(Mathf.Repeat(0.27f - Game.I.Data.dayTime, 1f)):0.0} kg d'ergols</color>") : "");
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            if (!sleeping) StartCoroutine(Sleep());
        }

        System.Collections.IEnumerator Sleep()
        {
            sleeping = true;
            var canvas = HUD.CreateCanvas("Sleep", 30);
            var black = UI.Panel(canvas.transform, "Black", new Color(0f, 0f, 0f, 0f));
            black.sprite = null;
            black.rectTransform.Stretch();
            var zz = UI.Label(canvas.transform, "", 40, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Bold);
            zz.rectTransform.Stretch();
            UI.MenuOpen = true;
            Sfx.Play(Sfx.Swish, 0.4f, 0f);
            for (float t = 0f; t < 1.2f; t += Time.unscaledDeltaTime) { black.color = new Color(0f, 0f, 0f, t / 1.2f); yield return null; }
            black.color = Color.black;
            var d = Game.I.Data;
            float slept = Mathf.Repeat(0.27f - d.dayTime, 1f);          // part of a sol spent asleep
            if (d.dayTime > 0.27f) d.sol++;
            d.dayTime = 0.27f;
            // the lander's ergols plant kept running all night
            float made = d.suitOnline ? Game.I.AddErgols(Game.NightErgols(slept)) : 0f;
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime) { zz.text = new string('z', 1 + (int)(t * 2f) % 3); yield return null; }
            zz.text = "";
            Game.I.Save();
            HudCard.Show(L.T("Nouveau sol", "New sol"), $"SOL {d.sol}",
                made > 0.05f ? L.T($"Bien dormi. Le vaisseau a produit {made:0.0} kg d'ergols cette nuit.", $"Slept well. The lander made {made:0.0} kg of propellant overnight.")
                             : L.T("Bien dormi.", "Slept well."), UI.Orange, Thumbs.Suit(Suits.Worn));
            Game.I.ShowBanner($"SOL {d.sol}", made > 0.05f
                ? (L.En ? $"Slept well. During the night, the lander produced {made:0.0} kg of propellant (reserve {d.hydrogen:0.0} kg)." : $"Bien dormi. Pendant la nuit, le vaisseau a produit {made:0.0} kg d'ergols (réserve {d.hydrogen:0.0} kg).")
                : d.suitOnline ? (L.En ? "Slept well. The lander's propellant reserves are full." : "Bien dormi. Les réserves d'ergols du vaisseau sont pleines.") : (L.En ? "Slept well. The sun is rising over Arcadia Planitia." : "Bien dormi. Le soleil se lève sur Arcadia Planitia."), UI.Orange);
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { black.color = new Color(0f, 0f, 0f, 1f - t / 1.5f); yield return null; }
            UI.MenuOpen = false;
            UI.UpdateCursor();
            Destroy(canvas.gameObject);
            sleeping = false;
        }
    }
}
