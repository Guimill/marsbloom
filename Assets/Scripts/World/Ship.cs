using UnityEngine;

namespace MarsBloom
{
    /// The cable actions a target offers right now, each with its key: the HUD shows them as key caps above the
    /// prompt. Cables are the one place where the keys are shown: [E] takes and plugs, [R] unplugs and lets go.
    public interface ICableKeys
    {
        void CableKeys(System.Collections.Generic.List<(string key, string label)> keys);
    }

    /// Anything the player can aim at and press E on.
    public interface IInteractable
    {
        string Prompt { get; }
        bool HoldToUse { get; }        // true: hold E (progress), false: press once
        float HoldDuration { get; }
        void Interact();
    }

    /// Optional: a target where a quick [E] does one thing and [E] held (HoldToUse) another. A plugged machine: a quick
    /// press takes a cable from it, held it pulls its own cable out.
    public interface ITapInteractable
    {
        bool CanTap { get; }
        void Tap();
    }

    /// Optional second action on the same target, on [R] (e.g. PIP: talk on E, order / refuel on R).
    public interface ISecondaryInteractable
    {
        void Secondary();
    }

    public class ShipTerminal : MonoBehaviour, IInteractable
    {
        public string Prompt => (L.En ? "[E] Ship terminal — museum, equipment, Earth order" : "[E] Terminal de bord — musée, équipement, commande Terre");
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact()
        {
            Sfx.PlayKeys(0.4f);                          // clack-clack-clack on the keyboard as it wakes up
            ShipMenu.I.Open(ShipMenu.Tab.Sell);
        }
    }

    /// The lander's hatch: the ramp folds up against the door to shut the cabin (the only shelter in a dust
    /// storm). Worked from a panel inside beside the door, or from outside on the folded ramp (to open it).
    public class ShipHatch : MonoBehaviour
    {
        public static ShipHatch I;
        float ramp = 1f, target = 1f, leverAngle = 50f;
        Renderer lampOpen, lampShut;
        Transform lever;
        public bool Closed => target <= 0f && ramp <= 0.001f;
        public bool Moving => !Mathf.Approximately(ramp, target);
        public bool Shutting => target <= 0f;

        void Awake() => I = this;

        public void Build(Transform lander)
        {
            // panel inside, to the right of the door when facing it
            var dir = Quaternion.Euler(0f, Ship.DoorAngle + 20f, 0f) * Vector3.forward;      // just past the door frame (PIP's bay is further on)
            var t = new GameObject("HatchPanel").transform;
            t.SetParent(lander, false);
            t.localPosition = dir * (Ship.Radius - 0.16f) + Vector3.up * (Ship.FloorY + 1.3f);
            t.localRotation = Quaternion.LookRotation(dir, Vector3.up);       // its front (-Z) faces the cabin
            // the hatch console: a dark back plate, a white and orange housing, the status screen, a big lever
            // in a hazard frame (up = open, down = shut), two signal lamps, the name plate
            Toy.Shell(t, Toy.Dark, Toy.Shade, new Vector3(0f, 0f, 0.02f), new Vector3(0.56f, 0.86f, 0.05f), 0.05f, 0.4f);
            Toy.Shell(t, Toy.Orange, Toy.White, new Vector3(0f, 0f, -0.035f), new Vector3(0.46f, 0.76f, 0.08f), 0.06f, 0.22f);
            Toy.Bolts(t, new Vector3(0f, 0f, -0.002f), 0.38f, 4, 0.03f, new Vector3(90f, 45f, 0f));
            Toy.Panel(t, new Vector3(0f, 0.22f, -0.08f), new Vector2(0.32f, 0.18f));
            Toy.Hazard(t, new Vector3(0f, 0.03f, -0.077f), new Vector2(0.36f, 0.06f), 6);
            Toy.Hazard(t, new Vector3(0f, -0.29f, -0.077f), new Vector2(0.36f, 0.06f), 6);
            // the lever on its hub
            Toy.Cyl(t, Toy.Dark, new Vector3(0f, -0.13f, -0.085f), 0.085f, 0.02f, new Vector3(90f, 0f, 0f));
            Toy.Cyl(t, Toy.Bronze, new Vector3(0f, -0.13f, -0.1f), 0.05f, 0.03f, new Vector3(90f, 0f, 0f));
            lever = new GameObject("Lever").transform;
            lever.SetParent(t, false);
            lever.localPosition = new Vector3(0f, -0.13f, -0.115f);
            Toy.Box(lever, Toy.Steel, new Vector3(0f, 0.08f, 0f), new Vector3(0.035f, 0.16f, 0.03f), 0.012f);
            Toy.Pill(lever, Toy.Orange, new Vector3(0f, 0.17f, -0.01f), 0.028f, 0.09f, new Vector3(0f, 0f, 90f));
            Toy.Ball(lever, Toy.Bronze, Vector3.zero, 0.05f);
            lampShut = Toy.Ball(t, Toy.Glow(new Color(1f, 0.3f, 0.2f), 3f), new Vector3(-0.15f, -0.13f, -0.08f), 0.045f).GetComponent<Renderer>();
            lampOpen = Toy.Ball(t, Toy.Glow(new Color(0.35f, 1f, 0.45f), 3f), new Vector3(0.15f, -0.13f, -0.08f), 0.045f).GetComponent<Renderer>();
            foreach (float x in new[] { -0.15f, 0.15f }) Toy.Ring(t, Toy.Bronze, new Vector3(x, -0.13f, -0.078f), 0.03f, 0.012f, new Vector3(90f, 0f, 0f));
            Toy.Plate(t, new Vector3(0f, -0.36f, -0.077f), new Vector2(0.2f, 0.045f));
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.6f, 0.9f, 0.25f);
            t.gameObject.AddComponent<HatchPanel>();
            // outside: the ramp itself (folded up it is the closed door)
            var rampGo = Ship.RampPivot ? Ship.RampPivot.Find("Ramp") : null;
            if (rampGo) rampGo.gameObject.AddComponent<HatchRamp>();
            Refresh();
        }

        AudioSource hydraulics;

        /// Someone (the commander, PIP, a rover) on the ramp or in the doorway.
        public static bool Blocked()
        {
            if (!Ship.Root) return false;
            Vector3 a = Ship.Root.TransformPoint(new Vector3(0f, Ship.FloorY, -(Ship.Radius + 0.2f)));      // the threshold (the cabin stays free)
            Vector3 b = Ship.Root.TransformPoint(Ship.RampTipLocal);
            bool Near(Vector3 p)
            {
                Vector3 ab = b - a, ap = p - a;
                float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                Vector3 q = a + ab * t;
                Vector2 d = new Vector2(p.x - q.x, p.z - q.z);
                return d.magnitude < 1.2f && p.y > q.y - 1.5f && p.y < q.y + 2.5f;
            }
            if (ToolBelt.I && Near(ToolBelt.I.transform.position)) return true;
            if (Rover.I && Near(Rover.I.transform.position)) return true;
            foreach (var r in LunarRover.All) if (r && Near(r.transform.position)) return true;
            return false;
        }

        public void Close()
        {
            if (target <= 0f) return;
            if (Blocked())
            {
                Sfx.Play(Sfx.Zap, 0.4f);
                Game.I.Notify((L.En ? "Someone is on the ramp: hatch closing blocked." : "Quelqu'un est sur la rampe : fermeture du sas bloquée."), UI.Orange);
                return;
            }
            target = 0f;
            Sfx.Play(Sfx.Clink, 0.35f, 0.05f);                // the lever's clack
            Game.I.Notify((L.En ? "Hatch closing: the cabin is safe from the dust." : "Fermeture du sas : la cabine est à l'abri de la poussière."), UI.Orange);
        }

        public void Open()
        {
            if (target >= 1f) return;
            target = 1f;
            Sfx.Play(Sfx.Clink, 0.35f, 0.05f);
            Sfx.Play(Sfx.Hiss, 0.3f, 0.1f);                   // the seal lets go
        }

        /// Straight open (the new commander arrives from outside).
        public void OpenNow()
        {
            target = ramp = 1f;
            Ship.SetRamp(1f);
            Refresh();
        }

        bool wasNight, wasStorm;
        float autoRetry;

        void Update()
        {
            // it shuts by itself as night falls and when a dust storm comes (as soon as the ramp is clear)
            var ed = EventDirector.I;
            if (ed && !IntroSequence.Playing && !UI.Cinematic)
            {
                bool night = ed.Daylight < 0.3f, stormy = ed.StormComing;
                if ((night && !wasNight) || (stormy && !wasStorm)) autoRetry = 30f;        // try for half a minute
                wasNight = night; wasStorm = stormy;
                if (autoRetry > 0f)
                {
                    autoRetry -= Time.deltaTime;
                    if (target <= 0f) autoRetry = 0f;
                    else if (!Moving && !Blocked())
                    {
                        autoRetry = 0f;
                        target = 0f;
                        Sfx.Play(Sfx.Alarm, 0.3f, 0f);
                        Game.I.Notify(night ? (L.En ? "Night is falling: the hatch closes automatically." : "La nuit tombe : le sas se ferme automatiquement.") : (L.En ? "Storm incoming: the hatch closes automatically." : "Tempête en approche : le sas se ferme automatiquement."), UI.Orange);
                    }
                }
            }
            // closing, and someone steps on the ramp: it opens again
            if (target <= 0f && ramp > 0.02f && Blocked())
            {
                target = 1f;
                Sfx.Play(Sfx.Zap, 0.35f);
                Game.I.Notify((L.En ? "Someone on the ramp: the hatch reopens." : "Quelqu'un sur la rampe : le sas se rouvre."), UI.Orange);
            }
            // the lever swings to its new position first (down = shut, up = open)
            leverAngle = Mathf.MoveTowards(leverAngle, target <= 0f ? -140f : 50f, Time.deltaTime * 420f);
            if (lever) lever.localRotation = Quaternion.Euler(0f, 0f, leverAngle);
            if (!hydraulics && Ship.Root) hydraulics = Sfx.Loop3D(Sfx.HatchLoop, Ship.Root, 0f, 60f);
            if (hydraulics) hydraulics.volume = Mathf.MoveTowards(hydraulics.volume, Moving && !IntroSequence.Playing ? 0.28f : 0f, Time.deltaTime * 3f);
            if (IntroSequence.Playing || !Moving) return;
            ramp = Mathf.MoveTowards(ramp, target, Time.deltaTime * 0.4f);
            Ship.SetRamp(ramp);
            if (!Moving)
            {
                if (target <= 0f) Sfx.Play(Sfx.HatchClunk, 0.6f, 0.03f);      // shut home: clunk, latches, pressure
                else Sfx.Play(Sfx.Thud, 0.45f, 0.05f);                          // the ramp's foot on the ground
                if (target <= 0f) Game.I.Notify((L.En ? "Hatch shut and pressurised." : "Sas fermé et pressurisé."), UI.Green);
                Refresh();
            }
        }

        void Refresh()
        {
            if (lampShut) lampShut.enabled = target <= 0f;
            if (lampOpen) lampOpen.enabled = target > 0f;
        }
    }

    /// The hatch's button outside, on the hull just beside the ramp: one big orange pushbutton in a guarded well
    /// (a press opens the hatch, or shuts it), a status lamp over it: red shut, green open, amber blinking while it moves.
    public class HatchButton : MonoBehaviour, IInteractable
    {
        public Transform cap;
        public Material idle, lit;
        public Renderer lamp;
        bool pressing;
        static Material lampShut, lampOpen, lampMove, lampOff;
        public static readonly Color Col = new Color(1f, 0.5f, 0.15f);

        public string Prompt
        {
            get
            {
                var h = ShipHatch.I;
                if (!h) return "";
                if (h.Moving) return h.Shutting ? (L.En ? "Hatch closing…" : "Fermeture du sas…") : (L.En ? "Hatch opening…" : "Ouverture du sas…");
                return h.Closed ? (L.En ? "Lander hatch — open" : "Sas du vaisseau — ouvrir") : (L.En ? "Lander hatch — close" : "Sas du vaisseau — fermer");
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact()
        {
            var h = ShipHatch.I;
            if (!h || h.Moving || pressing || !cap) return;
            StartCoroutine(Run());
        }

        System.Collections.IEnumerator Run()
        {
            pressing = true;
            yield return PushButton.Press(cap, idle, lit, Col, () =>
            {
                var h = ShipHatch.I;
                if (!h || h.Moving) return;
                if (h.Closed) h.Open(); else h.Close();
            });
            pressing = false;
        }

        void OnDisable() { pressing = false; }

        void Update()
        {
            if (!lamp) return;
            if (!lampShut)
            {
                lampShut = Art.Emissive(new Color(1f, 0.25f, 0.2f), new Color(3f, 0.4f, 0.3f));
                lampOpen = Art.Emissive(new Color(0.35f, 1f, 0.45f), new Color(0.5f, 3f, 0.8f));
                lampMove = Art.Emissive(new Color(1f, 0.7f, 0.2f), new Color(3.2f, 1.9f, 0.4f));
                lampOff = Art.Lit(new Color(0.2f, 0.18f, 0.17f), 0.8f);
            }
            var h = ShipHatch.I;
            var m = !h ? lampOff : h.Moving ? (Mathf.Repeat(Time.time, 0.5f) < 0.25f ? lampMove : lampOff) : h.Closed ? lampShut : lampOpen;
            if (lamp.sharedMaterial != m) lamp.sharedMaterial = m;
        }
    }

    public class HatchPanel : MonoBehaviour, IInteractable
    {
        public string Prompt
        {
            get
            {
                var h = ShipHatch.I;
                if (!h) return "";
                if (h.Moving) return h.Shutting ? (L.En ? "Hatch closing…" : "Fermeture du sas…") : (L.En ? "Hatch opening…" : "Ouverture du sas…");
                bool storm = EventDirector.I && EventDirector.I.Storm > 0.05f;
                return h.Closed ? (L.En ? "Hatch shut — [E] Open the hatch" : "Sas fermé — [E] Ouvrir le sas")
                    : (L.En ? "[E] Shut the hatch" : "[E] Fermer le sas") + (storm ? UI.Col((L.En ? "  — STORM: only the sealed cabin protects you!" : "  — TEMPÊTE : seule la cabine fermée protège !"), UI.Red) : (L.En ? "  — shelter from dust storms" : "  — abri contre les tempêtes de poussière"));
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact()
        {
            var h = ShipHatch.I;
            if (!h || h.Moving) return;
            if (h.Closed) h.Open(); else h.Close();
        }
    }

    public class HatchRamp : MonoBehaviour, IInteractable
    {
        public string Prompt => ShipHatch.I && ShipHatch.I.Closed && !(ShipInterior.I && ShipInterior.I.Inside) ? (L.En ? "Lander hatch — [E] Open" : "Sas du vaisseau — [E] Ouvrir") : "";
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact()
        {
            if (ShipHatch.I && ShipHatch.I.Closed && !(ShipInterior.I && ShipInterior.I.Inside)) ShipHatch.I.Open();
        }
    }

    /// The lander: a hollow, walk-in cabin (ring of hull panels, door, ramp, floor, ceiling).
    /// The cabin furniture (collection shelves, terminal, hologram) is added by ShipInterior.
    public static class Ship
    {
        public static Transform Root;
        public const float Radius = 3.9f;       // inner hull radius (enlarged: the folded ramp must fit inside the hull's height)
        public const float FloorY = 2.6f;       // cabin floor height above the ground
        public const float CeilingY = 9.4f;     // the ramp (6.25 m) folds up against the door without sticking out
        public const float DoorAngle = 180f;    // the door faces -Z (towards the spawn)

        /// The hatch's button outside, on the hull just right of the ramp (seen from its foot), on the belly ring at
        /// hand height from the ground: a white box on a shaded backplate, one big orange pushbutton sunk in a well
        /// with a bronze guard ring (no bumping it by accident), a status lamp and the word SAS over it, a hazard band
        /// on top; its cable climbs from the box into the hull. Story details: a bolt missing from the backplate, a
        /// scratch across the box, the cable clamp knocked askew.
        static void BuildHatchButton(Transform root)
        {
            const float ang = DoorAngle - 24f;
            var q = Quaternion.Euler(0f, ang, 0f);
            var t = new GameObject("HatchButtonPanel").transform;
            t.SetParent(root, false);
            t.localPosition = q * Vector3.forward * (Radius + 0.1f);          // on the belly ring's skin
            t.localRotation = q * Quaternion.Euler(0f, 180f, 0f);               // its face (-Z) looks out, away from the hull
            const float y = 2.02f, well = 1.95f;
            var s = new Sdf(0.007f);
            // adds: the backplate on the hull, the box, the cable gland, the cable up into the hull wall, its clamp
            s.Box(Toy.Shade, new Vector3(0f, y, -0.01f), new Vector3(0.5f, 0.64f, 0.05f), 0.02f);
            s.Box(Toy.White, new Vector3(0f, y, -0.07f), new Vector3(0.36f, 0.54f, 0.1f), 0.035f, default, 0.015f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    if (!(sx > 0 && sy < 0)) s.Ball(Toy.Steel, new Vector3(sx * 0.215f, y + sy * 0.29f, -0.036f), 0.014f, 0.003f);
            s.Cyl(Toy.Steel, new Vector3(0.09f, 2.3f, -0.07f), 0.026f, 0.04f, 0.006f, default, 0.008f);
            s.Rod(Toy.Dark, new Vector3(0.09f, 2.3f, -0.07f), new Vector3(0.09f, 2.82f, -0.125f), 0.017f, 0.017f, 0.006f);
            s.Cyl(Toy.Steel, new Vector3(0.09f, 2.82f, -0.112f), 0.03f, 0.03f, 0.006f, new Vector3(90f, 0f, 0f), 0.006f);
            s.Box(Toy.Dark, new Vector3(0.09f, 2.5f, -0.08f), new Vector3(0.065f, 0.022f, 0.07f), 0.006f, new Vector3(0f, 0f, 9f), 0.004f);
            // cuts: the button's well, the vent slots under it, the missing bolt's hole, the scratch
            s.CutBox(new Vector3(0f, well, -0.125f), new Vector3(0.22f, 0.22f, 0.07f), 0.025f, default, 0f, Toy.Shade);
            for (int k = -1; k <= 1; k++)
                s.CutBox(new Vector3(k * 0.08f, 1.79f, -0.122f), new Vector3(0.06f, 0.012f, 0.03f), 0.005f, default, 0f, Toy.Shade);
            s.CutBall(new Vector3(0.215f, y - 0.29f, -0.036f), 0.011f, 0f, Toy.Dark);
            s.CutRod(new Vector3(0.07f, 1.82f, -0.121f), new Vector3(0.17f, 1.9f, -0.121f), 0.007f, 0.006f, 0f, Toy.Shade);
            // the guard ring round the button, at the bottom of the well
            s.Torus(Toy.Bronze, new Vector3(0f, well, -0.095f), 0.072f, 0.012f, new Vector3(90f, 0f, 0f), 0.006f);
            // paints: the hazard band along the top (orange, slanted dark stripes)
            s.PaintBox(Toy.Orange, new Vector3(0f, 2.245f, -0.12f), new Vector3(0.4f, 0.06f, 0.06f));
            for (int k = -3; k <= 3; k++)
                s.PaintBox(Toy.Dark, new Vector3(k * 0.055f, 2.245f, -0.12f), new Vector3(0.02f, 0.064f, 0.06f), new Vector3(0f, 0f, 35f));
            s.BuildAsync("Sdf_HatchButtonPanel", t, "hatch_panel");

            // the button: its own object to press, sinking into a rubber collar
            var idle = Art.Emissive(HatchButton.Col, HatchButton.Col * 1.8f);
            var face = Quaternion.Euler(-90f, 0f, 0f);                         // its axis out of the face (-Z)
            var cap = Art.Prim(PrimitiveType.Cylinder, "HatchButton", t, idle, new Vector3(0f, well, -0.106f), new Vector3(0.11f, 0.022f, 0.11f), false, face);
            var collar = Art.Prim(PrimitiveType.Cylinder, "ButtonCollar", t, Toy.Rubber, new Vector3(0f, well, -0.093f), new Vector3(0.13f, 0.008f, 0.13f), false, face);
            var lamp = Art.Prim(PrimitiveType.Sphere, "HatchLamp", t, Toy.Dark, new Vector3(-0.1f, 2.14f, -0.122f), new Vector3(0.032f, 0.032f, 0.02f), false);
            foreach (var g in new[] { cap, collar, lamp }) Art.NoShadows(g);
            WaterStation.Label(t, "SAS", "HATCH", new Vector3(0.05f, 2.14f, -0.123f), HatchButton.Col, Quaternion.identity, 0.009f, 0.009f);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, y, -0.07f);
            col.size = new Vector3(0.5f, 0.66f, 0.16f);
            var hb = t.gameObject.AddComponent<HatchButton>();
            hb.cap = cap.transform;
            hb.idle = idle;
            hb.lit = Art.Emissive(Color.Lerp(HatchButton.Col, Color.white, 0.35f), HatchButton.Col * 7f);
            hb.lamp = lamp.GetComponent<Renderer>();
        }

        public static void Build(Vector3 pos, Transform parent)
        {
            var root = new GameObject("Lander").transform;
            root.SetParent(parent);
            root.position = pos;
            Root = root;

            var hull = Art.Panel(new Color(0.9f, 0.9f, 0.88f), 0.5f, 0.25f);
            var hullDark = Art.Panel(new Color(0.55f, 0.56f, 0.6f), 0.55f, 0.5f);
            var inner = Art.Panel(new Color(0.82f, 0.83f, 0.84f), 0.35f, 0.1f);
            var dark = Art.Lit(new Color(0.16f, 0.17f, 0.2f), 0.6f, 0.6f);
            var gold = Art.Lit(new Color(0.78f, 0.52f, 0.28f), 0.75f, 1f);   // bronze
            var accent = Art.Lit(new Color(1f, 0.5f, 0.16f), 0.4f);          // mission orange
            var panel = Art.Lit(new Color(0.1f, 0.16f, 0.35f), 0.9f, 0.4f);
            var glow = Art.Emissive(new Color(1f, 0.9f, 0.7f), new Color(2.6f, 2f, 1.2f));   // warm cabin light behind the windows
            var windowIn = Art.Emissive(new Color(0.75f, 0.5f, 0.36f), new Color(0.55f, 0.3f, 0.18f));      // the dusty Martian day seen from inside

            // ---- floor, belly, ceiling, nose
            var floor = Art.Prim(PrimitiveType.Cylinder, "Floor", root, Art.A.floorMaterial, new Vector3(0f, FloorY - 0.1f, 0f), new Vector3(Radius * 2f + 0.3f, 0.1f, Radius * 2f + 0.3f));
            AddConvex(floor);
            AddConvex(Art.Prim(PrimitiveType.Cylinder, "Belly", root, hullDark, new Vector3(0f, FloorY - 0.55f, 0f), new Vector3(Radius * 2f + 0.2f, 0.35f, Radius * 2f + 0.2f)));
            AddConvex(Art.Prim(PrimitiveType.Cylinder, "GoldFoil", root, gold, new Vector3(0f, FloorY - 1.05f, 0f), new Vector3(Radius * 2f - 0.6f, 0.2f, Radius * 2f - 0.6f)));
            Art.Prim(PrimitiveType.Cylinder, "Ceiling", root, inner, new Vector3(0f, CeilingY + 0.05f, 0f), new Vector3(Radius * 2f + 0.2f, 0.05f, Radius * 2f + 0.2f));
            Art.Prim(PrimitiveType.Sphere, "Nose", root, hull, new Vector3(0f, CeilingY, 0f), new Vector3(Radius * 2f + 0.4f, 4.2f, Radius * 2f + 0.4f));
            // the nose's collider: its upper half only (the lower half is inside the cabin, above the ceiling's reach)
            var noseCol = new GameObject("NoseCollider").transform;
            noseCol.SetParent(root, false);
            noseCol.localPosition = new Vector3(0f, CeilingY, 0f);
            noseCol.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            noseCol.localScale = new Vector3(Radius + 0.2f, Radius + 0.2f, 2.1f);
            var nmc = noseCol.gameObject.AddComponent<MeshCollider>();
            nmc.sharedMesh = SoapFilm.Dome;
            nmc.convex = true;
            Art.Prim(PrimitiveType.Cylinder, "Antenna", root, dark, new Vector3(1.2f, CeilingY + 3f, 0.5f), new Vector3(0.08f, 1.6f, 0.08f));
            Art.Prim(PrimitiveType.Sphere, "AntennaTip", root, Art.Emissive(Color.red, new Color(4f, 0.3f, 0.2f)), new Vector3(1.2f, CeilingY + 4.6f, 0.5f), Vector3.one * 0.25f);

            // ---- hull ring with a door gap
            const int segments = 24;
            float segW = 2f * Mathf.PI * (Radius + 0.1f) / segments + 0.04f;
            float wallH = CeilingY - FloorY;
            for (int i = 0; i < segments; i++)
            {
                float ang = i * 360f / segments + 360f / segments * 0.5f;
                bool door = Mathf.Abs(Mathf.DeltaAngle(ang, DoorAngle)) < 12f;
                var q = Quaternion.Euler(0f, ang, 0f);
                Vector3 dir = q * Vector3.forward;
                if (door)
                {
                    // lintel above the doorway
                    Art.Prim(PrimitiveType.Cube, "Lintel", root, hull, dir * (Radius + 0.1f) + Vector3.up * (FloorY + 2.6f + (wallH - 2.6f) / 2f),
                        new Vector3(segW, wallH - 2.6f, 0.2f), true, q);
                    continue;
                }
                Art.Prim(PrimitiveType.Cube, "Hull", root, i % 2 == 0 ? hull : Art.Panel(new Color(0.86f, 0.86f, 0.85f), 0.5f, 0.25f),
                    dir * (Radius + 0.1f) + Vector3.up * (FloorY + wallH / 2f), new Vector3(segW, wallH, 0.2f), true, q);
                // orange stripe and portholes outside
                Art.Prim(PrimitiveType.Cube, "Stripe", root, accent, dir * (Radius + 0.21f) + Vector3.up * (FloorY + 3.9f), new Vector3(segW, 0.25f, 0.02f), false, q);
                if (i % 4 == 1)
                {
                    Art.Prim(PrimitiveType.Cube, "Window", root, glow, dir * (Radius + 0.21f) + Vector3.up * (FloorY + 2.9f), new Vector3(0.6f, 0.45f, 0.02f), false, q);
                    // from the cabin: a framed porthole showing the dim orange daylight, not a glowing white block
                    Art.Prim(PrimitiveType.Cube, "WindowFrameIn", root, hullDark, dir * (Radius - 0.01f) + Vector3.up * (FloorY + 2.9f), new Vector3(0.72f, 0.57f, 0.02f), false, q);
                    Art.Prim(PrimitiveType.Cube, "WindowIn", root, windowIn, dir * (Radius - 0.025f) + Vector3.up * (FloorY + 2.9f), new Vector3(0.6f, 0.45f, 0.02f), false, q);
                }
            }
            // door frame
            var doorQ = Quaternion.Euler(0f, DoorAngle, 0f);
            Vector3 doorDir = doorQ * Vector3.forward;
            foreach (float side in new[] { -1f, 1f })
                Art.Prim(PrimitiveType.Cube, "DoorFrame", root, accent, doorDir * (Radius + 0.2f) + doorQ * Vector3.right * side * 0.98f + Vector3.up * (FloorY + 1.3f),
                    new Vector3(0.12f, 2.6f, 0.3f), false, doorQ);
            Art.Prim(PrimitiveType.Cube, "DoorLight", root, Art.Emissive(new Color(1f, 0.8f, 0.5f), new Color(3f, 2.2f, 1.2f)),
                doorDir * (Radius + 0.22f) + Vector3.up * (FloorY + 2.75f), new Vector3(1.6f, 0.08f, 0.05f), false, doorQ);

            // ---- ramp down to the ground: a telescopic ramp hinged at the door threshold. Its upper leaf is the
            // door's size (folded up it is the hatch); the extension slides out from under it to reach the ground,
            // at the angle the terrain asks for; two hydraulic jacks from the hull work the leaf.
            Vector3 top = doorDir * (Radius + 0.15f) + Vector3.up * (FloorY - 0.05f);
            rampPivot = new GameObject("RampHinge").transform;
            rampPivot.SetParent(root, false);
            rampPivot.localPosition = top;
            float total = LeafLen + ExtLen;
            float angle = Mathf.Atan2(FloorY, total) * Mathf.Rad2Deg;
            var terrain = Terrain.activeTerrain;
            if (terrain)
                for (int it = 0; it < 3; it++)
                {
                    // where the tip lands, and how high the ground is there (relative to the lander)
                    Vector3 tipLocal = top + doorDir * (total * Mathf.Cos(angle * Mathf.Deg2Rad));
                    float g = terrain.SampleHeight(root.TransformPoint(tipLocal)) + terrain.transform.position.y - root.position.y;
                    float drop = Mathf.Clamp(top.y - g, 0.8f, total * 0.75f);
                    angle = Mathf.Asin(drop / total) * Mathf.Rad2Deg;
                }
            rampDeployed = doorQ * Quaternion.Euler(angle, 0f, 0f);
            rampStowed = doorQ * Quaternion.Euler(-90f, 0f, 0f);
            Toy.RampLeaf(rampPivot, LeafLen, LeafWidth);
            rampExt = new GameObject("RampExt").transform;
            rampExt.SetParent(rampPivot, false);
            Toy.RampExtension(rampExt, ExtLen, LeafWidth - 0.16f);
            var extCol = rampExt.gameObject.AddComponent<BoxCollider>();
            extCol.center = new Vector3(0f, -0.05f, ExtLen * 0.5f);
            extCol.size = new Vector3(LeafWidth - 0.16f, 0.1f, ExtLen);
            // hydraulic jacks, either side of the door: barrel on the hull, rod on the leaf's side
            jacks = new Transform[4];
            for (int s = 0; s < 2; s++)
            {
                jacks[s * 2] = Toy.JackPart(root, true);
                jacks[s * 2 + 1] = Toy.JackPart(root, false);
                Art.Prim(PrimitiveType.Cube, "JackMount", root, hullDark, JackHull(s), new Vector3(0.22f, 0.3f, 0.22f), false, doorQ);
            }

            // ---- main engine under the belly
            Art.Prim(PrimitiveType.Cylinder, "EngineMount", root, hullDark, new Vector3(0f, 1.25f, 0f), new Vector3(2.2f, 0.15f, 2.2f));
            Art.Prim(PrimitiveType.Cylinder, "EngineThroat", root, dark, new Vector3(0f, 1.0f, 0f), new Vector3(0.9f, 0.2f, 0.9f));
            AddConvex(Art.Prim(PrimitiveType.Cylinder, "EngineBell", root, dark, new Vector3(0f, 0.72f, 0f), new Vector3(1.7f, 0.12f, 1.7f)));
            Art.Prim(PrimitiveType.Cylinder, "EngineGlow", root, Art.Emissive(new Color(1f, 0.5f, 0.2f), new Color(1.5f, 0.5f, 0.15f)),
                new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 0.01f, 1.3f));

            // ---- landing gear: every piece starts on the hull and ends on the next piece, so the whole lander reads as one block
            float beltY = FloorY - 0.75f;   // lower part of the belly ring
            const float FootR = Radius + 1.75f;  // foot pads out past the hull
            for (int i = 0; i < 4; i++)
            {
                float yaw = 45f + i * 90f;
                var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 outDir = q * Vector3.forward;
                Vector3 hip = outDir * (Radius - 0.05f) + Vector3.up * beltY;        // on the belly
                Vector3 ankle = outDir * FootR + Vector3.up * 0.42f;                 // above the foot pad
                Vector3 braceRoot = outDir * (Radius - 0.9f) + Vector3.up * (FloorY - 1.2f);   // under the gold foil
                Vector3 knee = Vector3.Lerp(hip, ankle, 0.55f);

                Art.Prim(PrimitiveType.Cube, "LegMount", root, hullDark, hip + outDir * 0.15f, new Vector3(0.75f, 0.7f, 0.6f), true, q);
                Art.Prim(PrimitiveType.Sphere, "HipJoint", root, dark, hip + outDir * 0.35f, Vector3.one * 0.42f, true);
                StrutCollider(Strut("Leg", root, dark, hip + outDir * 0.35f, ankle, 0.17f));
                StrutCollider(Strut("Shock", root, gold, hip + outDir * 0.35f, Vector3.Lerp(hip, ankle, 0.42f), 0.24f));     // piston sleeve
                StrutCollider(Strut("Brace", root, dark, braceRoot, knee, 0.09f));
                Art.Prim(PrimitiveType.Sphere, "KneeJoint", root, dark, knee, Vector3.one * 0.24f, true);
                Art.Prim(PrimitiveType.Sphere, "BraceJoint", root, dark, braceRoot, Vector3.one * 0.22f, true);
                Art.Prim(PrimitiveType.Sphere, "AnkleJoint", root, gold, ankle, Vector3.one * 0.34f, true);
                StrutCollider(Strut("FootStem", root, dark, ankle, outDir * FootR + Vector3.up * 0.2f, 0.12f));
                AddConvex(Art.Prim(PrimitiveType.Cylinder, "Foot", root, gold, outDir * FootR + Vector3.up * 0.12f, new Vector3(1.3f, 0.09f, 1.3f)));
                Art.Prim(PrimitiveType.Cylinder, "FootRim", root, dark, outDir * FootR + Vector3.up * 0.05f, new Vector3(1.4f, 0.04f, 1.4f));
            }

            // ---- solar wings: a collar on the hull, a hinge pin, and an arm that runs under the whole panel as its spine.
            // Folded flat against the hull during the descent.
            solarHinges = new Transform[2];
            const float hingeY = 4.3f;
            for (int k = 0; k < 2; k++)
            {
                int s = k == 0 ? -1 : 1;
                var side = Quaternion.Euler(0f, s * 90f, 0f);
                Art.Prim(PrimitiveType.Cube, "SolarCollar", root, hullDark, new Vector3(s * (Radius + 0.25f), hingeY, 0f), new Vector3(0.35f, 0.75f, 0.9f), true);
                Art.Prim(PrimitiveType.Cylinder, "SolarPin", root, dark, new Vector3(s * (Radius + 0.42f), hingeY, 0f), new Vector3(0.22f, 0.5f, 0.22f), false,
                    Quaternion.Euler(90f, 0f, 0f));
                var hinge = new GameObject(s < 0 ? "SolarHingeL" : "SolarHingeR").transform;
                hinge.SetParent(root, false);
                hinge.localPosition = new Vector3(s * (Radius + 0.42f), hingeY, 0f);
                // arm: from the pin to the elbow; past the elbow the spine (tilting with the panel) carries it
                Art.Prim(PrimitiveType.Cube, "SolarArm", hinge, dark, new Vector3(s * 1.3f, 0f, 0f), new Vector3(2.6f, 0.2f, 0.22f), true);
                Art.Prim(PrimitiveType.Cube, "SolarElbow", hinge, gold, new Vector3(s * 2.55f, 0f, 0f), new Vector3(0.35f, 0.3f, 0.35f), true);
                // panel tilted around its inner edge (sitting on the arm), not around its centre
                var tilt = new GameObject("SolarTilt").transform;
                tilt.SetParent(hinge, false);
                tilt.localPosition = new Vector3(s * 2.55f, 0.12f, 0f);
                tilt.localRotation = Quaternion.Euler(0f, 0f, s * 8f);
                Art.Prim(PrimitiveType.Cube, "SolarFrame", tilt, dark, new Vector3(s * 2.35f, 0f, 0f), new Vector3(4.7f, 0.1f, 3.15f), true);
                Art.Prim(PrimitiveType.Cube, "SolarPanel", tilt, panel, new Vector3(s * 2.35f, 0.04f, 0f), new Vector3(4.5f, 0.06f, 3f));
                for (int c = 1; c < 3; c++)
                    Art.Prim(PrimitiveType.Cube, "SolarRib", tilt, dark, new Vector3(s * (0.1f + c * 1.5f), 0.075f, 0f), new Vector3(0.05f, 0.02f, 3f));
                Art.Prim(PrimitiveType.Cube, "SolarSpine", tilt, dark, new Vector3(s * 2.3f, -0.07f, 0f), new Vector3(4.7f, 0.14f, 0.2f));
                solarHinges[k] = hinge;
            }
            SetDeploy(1f, 1f);

            // ---- on the right flank (seen from the ramp): the ergols cable inlet (the network starts here), the suit's
            // charging post beside it, and the water station (the hopper where the ice goes in, the two buttons)
            Toy.ShipInlet(root, FuelNetwork.InletLocal, FuelNetwork.InletRot);
            WaterStation.Build(root, new Vector3(4.75f, 0f, -2.2f), 270f);
            BuildHatchButton(root);
            SuitDock.InletPost(root, new Vector3(4.45f, 0f, 0.95f), 270f);  // the suit's charging post beside it
            // ---- the hatch: a control panel inside, beside the door; the folded ramp shuts the door
            root.gameObject.AddComponent<ShipHatch>().Build(root);

            var flood = new GameObject("RampLight").AddComponent<Light>();
            flood.transform.SetParent(root, false);
            flood.transform.position = root.position + doorDir * 5.5f + Vector3.up * 4f;
            flood.type = LightType.Point;
            flood.color = new Color(1f, 0.85f, 0.6f);
            flood.range = 12f;
            flood.intensity = 2.5f;
        }

        static Transform rampPivot;
        static Transform[] solarHinges;
        static Quaternion rampDeployed, rampStowed;

        static float solarNow = 1f;
        /// In the cabin's shelter: the ramp is folded up against the door (the hatch is shut).
        public static bool HatchClosed => ShipHatch.I && ShipHatch.I.Closed;
        public static Transform RampPivot => rampPivot;
        /// The ramp / hatch alone (0 = folded up, shut), the solar wings as they are.
        public static void SetRamp(float ramp) => SetDeploy(ramp, solarNow);

        const float LeafLen = 2.62f, LeafWidth = 1.8f, ExtLen = 2.45f;
        static Transform rampExt;
        static Transform[] jacks;

        /// The bottom end of the deployed ramp (lander space).
        public static Vector3 RampTipLocal
        {
            get
            {
                if (!rampPivot) return new Vector3(0f, 0f, -(Radius + 5f));
                var q = Quaternion.Inverse(rampPivot.parent.rotation) * rampPivot.rotation;
                return rampPivot.localPosition + (rampDeployed * Vector3.forward) * (LeafLen + ExtLen - 0.15f);
            }
        }

        static Vector3 JackHull(int s)
        {
            var q = Quaternion.Euler(0f, DoorAngle, 0f);
            // wide of the door frame (±0.98) and low: seen from the cabin the rods run beside the doorway, not across it
            return q * Vector3.forward * (Radius + 0.3f) + q * Vector3.right * (s == 0 ? -1.45f : 1.45f) + Vector3.up * (FloorY + 0.9f);
        }

        /// The jacks follow the leaf: barrel from the hull, rod to the side of the leaf.
        static void UpdateJacks()
        {
            if (jacks == null || !rampPivot || !Root) return;
            for (int s = 0; s < 2; s++)
            {
                Vector3 hull = JackHull(s);
                Vector3 leaf = Root.InverseTransformPoint(rampPivot.TransformPoint(new Vector3((s == 0 ? -1f : 1f) * (LeafWidth * 0.5f + 0.07f), -0.07f, 1.9f)));
                Vector3 d = leaf - hull;
                float len = d.magnitude;
                if (len < 1e-3f) continue;
                Vector3 n = d / len;
                var rot = Quaternion.FromToRotation(Vector3.up, n);
                float barrel = Mathf.Min(0.85f, len * 0.6f);
                var b = jacks[s * 2];
                b.localPosition = hull + n * barrel * 0.5f;
                b.localRotation = rot;
                b.localScale = new Vector3(1f, barrel, 1f);
                var r = jacks[s * 2 + 1];
                Vector3 r0 = hull + n * barrel * 0.85f;
                r.localPosition = (r0 + leaf) * 0.5f;
                r.localRotation = rot;
                r.localScale = new Vector3(1f, Mathf.Max(0.01f, Vector3.Distance(r0, leaf)), 1f);
            }
        }

        /// 0 = folded for flight, 1 = deployed. Ramp/hatch and solar wings animate separately.
        /// The ramp: the leaf swings down first, then the extension slides out to the ground.
        public static void SetDeploy(float ramp, float solar)
        {
            solarNow = solar;
            float swing = Mathf.Clamp01(ramp / 0.62f), slide = Mathf.Clamp01((ramp - 0.62f) / 0.38f);
            if (rampPivot) rampPivot.localRotation = Quaternion.Slerp(rampStowed, rampDeployed, Mathf.SmoothStep(0f, 1f, swing));
            if (rampExt) rampExt.localPosition = new Vector3(0f, -0.14f, Mathf.Lerp(0.12f, LeafLen - 0.17f, Mathf.SmoothStep(0f, 1f, slide)));
            UpdateJacks();
            if (solarHinges == null) return;
            for (int k = 0; k < solarHinges.Length; k++)
            {
                if (!solarHinges[k]) continue;
                float s = k == 0 ? -1f : 1f;
                // folded = wing pointing straight up along the hull
                solarHinges[k].localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(90f * s, 0f, Mathf.SmoothStep(0f, 1f, solar)));
            }
        }

        /// Cylinder spanning from a to b (local space of parent).
        static GameObject Strut(string name, Transform parent, Material m, Vector3 a, Vector3 b, float radius)
        {
            Vector3 d = b - a;
            return Art.Prim(PrimitiveType.Cylinder, name, parent, m, (a + b) * 0.5f, new Vector3(radius * 2f, d.magnitude * 0.5f, radius * 2f),
                false, Quaternion.FromToRotation(Vector3.up, d));
        }

        /// A capsule along a strut (the cylinder Strut made: its axis is local Y, 2 units long, radius 0.5).
        static void StrutCollider(GameObject strut)
        {
            var c = strut.AddComponent<CapsuleCollider>();
            c.direction = 1;
            c.radius = 0.5f;
            c.height = 2f;
        }

        static void AddConvex(GameObject go)
        {
            var old = go.GetComponent<Collider>();
            if (old) Object.DestroyImmediate(old);
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = true;
        }
    }
}
