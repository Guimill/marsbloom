using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The ship's water station, on the lander's right flank (seen from the ramp) beside the ergols inlet: where the ice
    /// comes in and where it goes, all in plain sight. A funnel-shaped hopper with a grille (walk up to it and the
    /// mining tank empties into it: ice chunks tumble in with a crunch), a white tank fed by it, and from the tank a
    /// chimney climbing up the hull to the ship's upper water tank - a row of little lights runs up it while water
    /// flows. On a sloping console, two big buttons, each with its name over it: ERGOLS (orange: electrolysis,
    /// hydrogen to the reserves, oxygen to the air) and H₂O (blue: boiled into the air as vapour). Story details:
    /// frost round the hopper's rim, a chunk of ice wedged in the grille, a dent in the tank.
    public class WaterStation : MonoBehaviour
    {
        public static WaterStation I;
        public const float UnloadReach = 3.6f;
        /// Where the mining tank empties (the hopper's mouth), world.
        public Vector3 Mouth => transform.TransformPoint(MouthLocal);
        static readonly Vector3 MouthLocal = new Vector3(0.32f, 1.45f, -0.05f);
        public const float Batch = 40f;                  // litres per press of a button
        static readonly Color ErgolsCol = new Color(1f, 0.62f, 0.15f), H2OCol = new Color(0.3f, 0.65f, 1f);

        Renderer[] flowLamps;
        float flow;                                      // > 0 while water climbs the chimney
        static Material lampOn, lampOff;

        void Awake() => I = this;

        public static WaterStation Build(Transform lander, Vector3 at, float yaw)
        {
            var t = new GameObject("WaterStation").transform;
            t.SetParent(lander, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);         // front (-Z) faces away from the lander, +Z to the hull
            var ws = t.gameObject.AddComponent<WaterStation>();

            var blue = Art.Lit(H2OCol, 0.6f);
            var frost = Art.Lit(new Color(0.9f, 0.95f, 1f), 0.5f);
            var ice = Art.Lit(new Color(0.72f, 0.85f, 0.97f), 0.85f);
            var s = new Sdf(0.025f);
            // adds: the plinth, the hopper (a funnel on a short throat), the tank, the console
            s.Box(Toy.Dark, new Vector3(0f, 0.1f, 0f), new Vector3(1.5f, 0.2f, 1.05f), 0.05f);
            s.Rod(Toy.Shade, new Vector3(0.32f, 0.85f, -0.05f), new Vector3(0.32f, 1.45f, -0.05f), 0.16f, 0.5f, 0.04f);
            s.Cyl(Toy.Steel, new Vector3(0.32f, 0.55f, -0.05f), 0.17f, 0.7f, 0.04f, default, 0.05f);
            s.Cyl(Toy.White, new Vector3(-0.38f, 0.75f, 0.12f), 0.32f, 1.1f, 0.1f, default, 0.04f);
            s.Rod(Toy.Steel, new Vector3(0.32f, 0.35f, 0.1f), new Vector3(-0.15f, 0.35f, 0.15f), 0.07f, 0.07f, 0.03f);
            s.Box(Toy.White, new Vector3(-0.38f, 1.05f, -0.42f), new Vector3(0.7f, 0.34f, 0.34f), 0.05f, new Vector3(-30f, 0f, 0f), 0.04f);
            // the sight glass on the tank's front, under the console: a housing bolted on the tank (the batch rises in it)
            var gRot = new Vector3(0f, GaugeYaw, 0f);
            s.Box(Toy.Shade, GaugeAt(0.33f, 0.5f), new Vector3(0.16f, 0.56f, 0.1f), 0.03f, gRot, 0.03f);
            foreach (float by in new[] { 0.25f, 0.75f })
                s.Ball(Toy.Steel, GaugeAt(0.385f, by), 0.022f, 0.006f);
            // cuts: the hopper hollowed out, the dent in the tank, the sight glass's window
            s.CutRod(new Vector3(0.32f, 0.9f, -0.05f), new Vector3(0.32f, 1.52f, -0.05f), 0.11f, 0.45f, 0f, Toy.Dark);
            s.CutBall(new Vector3(-0.66f, 0.6f, -0.12f), 0.08f, 0.04f, Toy.Shade);
            s.CutBox(GaugeAt(0.38f, 0.5f), new Vector3(0.09f, 0.44f, 0.08f), 0.015f, gRot, 0f, Toy.Dark);
            // the grille over the hopper, a chunk of ice stuck in it
            for (int k = -2; k <= 2; k++)
                s.Rod(Toy.Steel, new Vector3(0.32f + k * 0.16f, 1.43f, -0.47f), new Vector3(0.32f + k * 0.16f, 1.43f, 0.37f), 0.02f, 0.02f, 0.01f);
            s.Ball(ice, new Vector3(0.4f, 1.42f, 0.08f), 0.07f, 0.02f);
            // the button bezels on the console
            for (int k = -1; k <= 1; k += 2)
                s.Cyl(Toy.Bronze, new Vector3(-0.38f + k * 0.17f, 1.16f, -0.5f), 0.1f, 0.05f, 0.015f, new Vector3(-30f, 0f, 0f), 0.01f);
            // paints: frost round the rim, the tanks' bands (blue: water)
            s.PaintCyl(frost, new Vector3(0.32f, 1.43f, -0.05f), 0.56f, 0.06f);
            s.PaintCyl(blue, new Vector3(-0.38f, 0.55f, 0.12f), 0.4f, 0.09f);
            s.PaintCyl(Toy.Orange, new Vector3(-0.38f, 1.12f, 0.12f), 0.4f, 0.06f);
            s.PaintBox(Toy.Orange, GaugeAt(0.38f, 0.765f), new Vector3(0.17f, 0.03f, 0.04f), gRot);       // the sight glass's orange cap: propellant
            s.BuildAsync("Sdf_WaterStation", t, "water_station_v4");
            BuildChimney(t, blue, frost);

            // the two buttons, each its own object to press, its name written over it
            ws.MakeButton(t, new Vector3(-0.55f, 1.19f, -0.52f), ErgolsCol, true);
            ws.MakeButton(t, new Vector3(-0.21f, 1.19f, -0.52f), H2OCol, false);
            // the little lights running up the chimney
            if (!lampOn) { lampOn = Art.Emissive(new Color(0.5f, 0.8f, 1f), new Color(0.8f, 1.8f, 3.2f)); lampOff = Art.Lit(new Color(0.18f, 0.2f, 0.24f), 0.6f); }
            float[] lampY = { 2.35f, 2.62f, 3.15f, 3.72f, 4.38f, 4.98f, 5.48f };       // (clear of the clamps and flanges)
            ws.flowLamps = new Renderer[lampY.Length];
            for (int i = 0; i < ws.flowLamps.Length; i++)
            {
                var l = Art.Prim(PrimitiveType.Cube, "FlowLamp", t, lampOff, Pipe(lampY[i]) + WallN * 0.104f, new Vector3(0.06f, 0.1f, 0.03f), false,
                    Quaternion.Euler(0f, WallYaw, 0f));
                Art.NoShadows(l);
                ws.flowLamps[i] = l.GetComponent<Renderer>();
            }
            // the liquid in the sight glass (its height follows the batch)
            if (!fillErgols) { fillErgols = Art.Emissive(ErgolsCol, ErgolsCol * 2.6f); fillWater = Art.Emissive(H2OCol, H2OCol * 2.2f); }
            var fill = Art.Prim(PrimitiveType.Cube, "SightGlassFill", t, fillErgols, GaugeAt(0.352f, GaugeBottom), new Vector3(0.07f, 0.001f, 0.02f), false,
                Quaternion.Euler(0f, GaugeYaw, 0f));
            Art.NoShadows(fill);
            ws.gaugeFill = fill.transform;
            ws.gaugeR = fill.GetComponent<Renderer>();
            fill.SetActive(false);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0.05f);
            col.size = new Vector3(1.5f, 1.4f, 1.0f);
            return ws;
        }

        // ---- the sight glass on the station tank's front (a little to the left, under the console)
        static readonly Vector3 GaugeDir = new Vector3(-0.196f, 0f, -0.981f);
        const float GaugeYaw = 11.3f, GaugeBottom = 0.295f, GaugeHeight = 0.41f;
        static Vector3 GaugeAt(float r, float y) => new Vector3(-0.38f + GaugeDir.x * r, y, 0.12f + GaugeDir.z * r);
        static Material fillErgols, fillWater;
        Transform gaugeFill, ergolsButton;
        Renderer gaugeR;
        float gaugeLevel;
        AudioSource hum;

        /// The batch being processed: the button stays down until it is done, the sight glass and the HUD follow it.
        public bool Busy { get; private set; }
        public bool BusyErgols { get; private set; }
        public float BatchProgress { get; private set; }        // 0..1
        public float BatchWater { get; private set; }           // litres in the batch
        public float BatchMade { get; private set; }            // kg of propellant made so far
        public float DoneAt { get; private set; } = -99f;      // Time.time the last batch finished
        /// The orange ERGOLS button, world (the compass points at it once the tank is emptied).
        public Vector3 ErgolsButton => ergolsButton ? ergolsButton.position : Mouth;

        // ---- the chimney (station frame). The hull's wall behind the station is one flat panel slanted 37.5° to the
        // station's back (the lander's 24-sided ring): everything that touches it is set on that plane.
        static readonly Vector3 WallN = new Vector3(-0.6088f, 0f, -0.7934f);       // the panel's outward normal
        static readonly Vector3 WallT = new Vector3(0.7934f, 0f, -0.6088f);        // along the panel, horizontally
        const float WallYaw = 37.5f;
        static Vector3 OnWall(float y) => new Vector3(-0.30f, y, 1.501f);          // the hull's skin, right behind the pipe
        static Vector3 Pipe(float y) => OnWall(y) + WallN * 0.17f;                  // the riser, 7 cm off the hull
        static readonly Vector3 TankC = OnWall(6.15f) + WallN * 0.44f;              // the upper water tank, against the hull

        /// The chimney that carries the water up to the lander's upper tank: out of the station tank's top in one smooth
        /// bend, then a riser in three sections bolted at bronze flanges, held to the hull by three clamps (a collar
        /// round the pipe, an arm, a plate bolted flat on the panel), up into the upper tank: a round tank resting in a
        /// cradle plate on the hull, two steel hoops anchoring it, its outlet going into the hull through a flange.
        /// Story detail: frost on the bend, where the cold water first turns up.
        static void BuildChimney(Transform t, Material blue, Material frost)
        {
            var s = new Sdf(0.018f);
            // the bend out of the station tank, then the riser
            var bend = Toy.Curve(new Vector3(-0.38f, 1.2f, 0.12f), new Vector3(-0.38f, 1.78f, 0.14f),
                                 Pipe(1.6f), Pipe(2.12f), 14);
            s.Path(Toy.Steel, bend, 0.1f, 0.1f, 0.03f);
            s.Rod(Toy.Steel, Pipe(2.1f), Pipe(5.82f), 0.1f, 0.1f, 0.02f);
            foreach (float fy in new[] { 2.12f, 3.45f, 4.75f, 5.64f })                 // the flanges where the sections join
                s.Torus(Toy.Bronze, Pipe(fy), 0.124f, 0.027f, default, 0.012f);
            // the clamps: collar, arm into the hull, plate bolted on the panel
            foreach (float cy in new[] { 2.85f, 4.1f, 5.3f })
            {
                s.Torus(Toy.Shade, Pipe(cy), 0.117f, 0.028f, default, 0.01f);
                s.Rod(Toy.Shade, Pipe(cy) - WallN * 0.11f, OnWall(cy) - WallN * 0.02f, 0.03f, 0.034f, 0.02f);
                s.Box(Toy.Shade, OnWall(cy) + WallN * 0.012f, new Vector3(0.17f, 0.13f, 0.03f), 0.008f, new Vector3(0f, WallYaw, 0f), 0.015f);
                for (int b = -1; b <= 1; b += 2)
                    s.Ball(Toy.Steel, OnWall(cy) + WallN * 0.03f + WallT * (b * 0.058f), 0.017f, 0.004f);
            }
            // the upper tank in its cradle, anchored by two hoops, its outlet into the hull
            s.Box(Toy.Shade, OnWall(6.15f) + WallN * 0.015f, new Vector3(0.64f, 0.96f, 0.03f), 0.02f, new Vector3(0f, WallYaw, 0f), 0.02f);
            s.Ellipsoid(Toy.White, TankC, new Vector3(0.46f, 0.55f, 0.46f), new Vector3(0f, WallYaw, 0f), 0.05f);
            foreach (float hy in new[] { -0.22f, 0.22f })
                s.Torus(Toy.Steel, TankC + new Vector3(0f, hy, 0f), 0.43f, 0.024f, default, 0.01f);
            s.Rod(Toy.Steel, TankC + new Vector3(0f, 0.12f, 0f), OnWall(6.27f) - WallN * 0.08f, 0.07f, 0.07f, 0.03f);
            s.Torus(Toy.Bronze, OnWall(6.27f) + WallN * 0.02f, 0.1f, 0.026f, new Vector3(90f, WallYaw, 0f), 0.012f);
            // paints: the tank's blue band (water), frost on the bend
            s.PaintCyl(blue, TankC, 0.6f, 0.12f);
            s.PaintBall(frost, bend[bend.Count / 2] + new Vector3(0f, 0.06f, 0f), 0.085f);
            s.BuildAsync("Sdf_WaterChimney", t, "water_chimney_v1");

            // the upper tank can be stood on (a jetpack hop onto it): its body, and a flat top under the boots
            var tank = new GameObject("ChimneyTankCollider");
            tank.transform.SetParent(t, false);
            tank.transform.localPosition = TankC;
            var cap = tank.AddComponent<CapsuleCollider>();
            cap.radius = 0.46f;
            cap.height = 1.1f;
            var top = new GameObject("ChimneyTankTop");
            top.transform.SetParent(t, false);
            top.transform.localPosition = TankC + new Vector3(0f, 0.5f, 0f);
            top.transform.localRotation = Quaternion.Euler(0f, WallYaw, 0f);
            top.AddComponent<BoxCollider>().size = new Vector3(0.62f, 0.08f, 0.62f);
        }

        void MakeButton(Transform t, Vector3 at, Color c, bool ergols)
        {
            var idle = Art.Emissive(c, c * 1.8f);
            // a tall mushroom cap standing well out of its collar, so that a press visibly drives it down (5 cm)
            var axis = Quaternion.Euler(-30f, 0f, 0f);
            var b = Art.Prim(PrimitiveType.Cylinder, ergols ? "ButtonErgols" : "ButtonH2O", t, idle, at + axis * new Vector3(0f, 0.02f, 0f),
                new Vector3(0.15f, 0.05f, 0.15f), false, axis);
            if (ergols) ergolsButton = b.transform;
            // a rubber collar round its foot: the cap sinks into it
            var collar = Art.Prim(PrimitiveType.Cylinder, "ButtonCollar", t, Toy.Rubber, at + axis * new Vector3(0f, -0.012f, 0f),
                new Vector3(0.185f, 0.018f, 0.185f), false, axis);
            Art.NoShadows(collar);
            var box = b.AddComponent<BoxCollider>();
            box.size = new Vector3(1.4f, 3f, 1.4f);                  // easy to aim at (in the button's own scale)
            var btn = b.AddComponent<WaterButton>();
            btn.ergols = ergols;
            btn.station = this;
            btn.idle = idle;
            btn.lit = Art.Emissive(Color.Lerp(c, Color.white, 0.35f), c * 7f);
            btn.color = c;
            // its name over it, on the console (read from the front)
            Label(t, ergols ? "ERGOLS" : "H₂O", ergols ? "PROPELLANT" : "H₂O", at + new Vector3(0f, 0.13f, 0.05f), c, null,
                0.011f, ergols ? 0.0085f : 0.011f);                                  // (the longer English word, smaller)
        }

        static Material textMat;
        static readonly List<(TextMesh tm, string fr, string en, float sizeFr, float sizeEn)> words =
            new List<(TextMesh, string, string, float, float)>();

        /// A name written in the world in both languages: shown in the current one, changed when it changes.
        public static void Label(Transform parent, string fr, string en, Vector3 local, Color c, Quaternion? rot, float sizeFr, float sizeEn)
        {
            var tm = Label(parent, L.En ? en : fr, local, c, rot, L.En ? sizeEn : sizeFr);
            words.Add((tm, fr, en, sizeFr, sizeEn));
        }

        /// The language changed: every name written in the world in the new one.
        public static void Relabel()
        {
            words.RemoveAll(w => !w.tm);
            foreach (var w in words)
            {
                w.tm.text = L.En ? w.en : w.fr;
                w.tm.characterSize = L.En ? w.sizeEn : w.sizeFr;
            }
        }

        /// A name written on a console (lying on the water station's sloping console unless a rotation is given).
        public static TextMesh Label(Transform parent, string text, Vector3 local, Color c, Quaternion? rot = null, float size = 0.011f)
        {
            if (!textMat) textMat = new Material(Art.A.worldTextMaterial) { mainTexture = UI.Font.material.mainTexture };
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = rot ?? Quaternion.Euler(-30f, 0f, 0f);       // lying on the sloping console
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = UI.Font;
            tm.GetComponent<MeshRenderer>().sharedMaterial = textMat;
            tm.fontSize = 64;
            tm.fontStyle = FontStyle.Bold;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = c;
            return tm;
        }

        void Update()
        {
            flow = Mathf.Max(0f, flow - Time.deltaTime);
            UpdateGauge();
            if (flowLamps == null) return;
            // water climbing: a light runs up the chimney, again and again
            int lit = flow > 0f ? (int)(Time.time * 10f) % (flowLamps.Length + 2) : -1;
            for (int i = 0; i < flowLamps.Length; i++)
                if (flowLamps[i]) flowLamps[i].sharedMaterial = (i == lit || i == lit - 1) ? lampOn : lampOff;
        }

        /// Ice going in: chunks tumbling into the hopper with a crunch, the water climbing the chimney.
        public void Swallow(float litres)
        {
            flow = 1.2f;
            if (Random.value < Mathf.Min(1f, litres * 0.25f))
            {
                Juice.IceChips(Mouth + Vector3.up * 0.25f, Vector3.down, 6, 1.5f);
                if (Random.value < 0.35f) Sfx.Play(Sfx.Crack, 0.2f, 0.2f);
            }
        }

        /// The sight glass: the liquid climbs with the batch, stays full a moment when it is done, then drains up the
        /// chimney into the lander (the lights run up it).
        void UpdateGauge()
        {
            if (!gaugeFill) return;
            float want = Busy ? BatchProgress : Time.time - DoneAt < 1.3f ? 1f : 0f;
            gaugeLevel = Busy ? want : Mathf.MoveTowards(gaugeLevel, want, Time.deltaTime * (want > gaugeLevel ? 4f : 0.7f));
            if (!Busy && gaugeLevel > 0f && want == 0f) flow = Mathf.Max(flow, 0.2f);        // draining: water climbing to the lander
            bool show = gaugeLevel > 0.002f;
            if (gaugeFill.gameObject.activeSelf != show) gaugeFill.gameObject.SetActive(show);
            if (!show) return;
            gaugeR.sharedMaterial = BusyErgols ? fillErgols : fillWater;
            float h = gaugeLevel * GaugeHeight;
            // a little slosh on the surface while it fills
            float wob = Busy ? Mathf.Sin(Time.time * 17f) * 0.004f : 0f;
            gaugeFill.localScale = new Vector3(0.07f, Mathf.Max(0.001f, h + wob), 0.02f);
            gaugeFill.localPosition = GaugeAt(0.352f, GaugeBottom + (h + wob) * 0.5f);
        }

        /// A press of a button: one batch of the reserve's water, processed over a few seconds - the water drains,
        /// the sight glass fills, the hum climbs, the numbers count up on the HUD - then a puff from the upper tank.
        public System.Collections.IEnumerator Run(bool ergols)
        {
            var g = Game.I;
            if (Busy) { Sfx.Play(Sfx.Zap, 0.25f); yield break; }
            float w = Mathf.Min(Batch, g.Data.water);
            if (w < 0.5f)
            {
                Sfx.Play(Sfx.Zap, 0.3f);
                g.Notify(L.T("Plus d'eau dans les réserves : pioche de la glace, puis approche-toi de la trémie (elle vide ta cuve).",
                             "No water left in the reserves: mine some ice, then walk up to the hopper (it empties your tank)."), UI.Orange);
                yield break;
            }
            if (ergols)
            {
                // the lander's tanks are limited (15 kg, +40 per propellant tank): only what fits is made
                float room = g.ErgolCapacity - g.Data.hydrogen;
                if (room < 0.05f)
                {
                    Sfx.Play(Sfx.Zap, 0.3f);
                    g.Notify(L.T($"Réservoirs d'ergols pleins ({g.ErgolCapacity:0} kg) : l'eau reste en réserve. Pour stocker plus, il faut des réservoirs d'ergols… et leur plan.",
                                 $"Propellant tanks full ({g.ErgolCapacity:0} kg): the water stays in reserve. To store more you need propellant tanks… and their blueprint."), UI.Orange);
                    yield break;
                }
                w = Mathf.Min(w, room / 0.11f);
            }
            Busy = true; BusyErgols = ergols; BatchWater = w; BatchMade = 0f; BatchProgress = 0f;
            Vector3 top = transform.TransformPoint(TankC + new Vector3(0f, 0.62f, 0f));
            Vector3 glass = transform.TransformPoint(GaugeAt(0.4f, 0.6f));
            if (!hum)
            {
                hum = Sfx.Loop3D(Sfx.ChargeLoop, transform, 0f, 20f);
                if (hum) { hum.spatialBlend = 1f; hum.minDistance = 2f; }
            }
            float dur = Mathf.Clamp(w / 9f, 2.4f, 4.5f), done = 0f, puff = 0f, tick = 0f;
            while (done < w - 0.001f)
            {
                float dt = Time.deltaTime;
                float slice = Mathf.Min(w - done, w * dt / dur);
                if (ergols)
                {
                    float before = g.Data.hydrogen;
                    g.Electrolyse(slice, true);
                    float made = g.Data.hydrogen - before;
                    BatchMade += made;
                    g.Data.ergolsMade += made;
                }
                else g.Vaporise(slice, true);
                done += slice;
                BatchProgress = Mathf.Clamp01(done / w);
                flow = 0.3f;
                if (hum) { hum.volume = Mathf.MoveTowards(hum.volume, 0.3f, dt * 2f); hum.pitch = 0.75f + 0.6f * BatchProgress; }
                // little bubbles rising in the glass, and the change event a few times a second (not every frame)
                if ((puff -= dt) <= 0f)
                {
                    puff = 0.22f;
                    Juice.Puff(glass, Vector3.up, ergols ? new Color(1f, 0.82f, 0.55f, 0.5f) : new Color(0.8f, 0.92f, 1f, 0.5f), 2, 0.4f);
                }
                if ((tick -= dt) <= 0f) { tick = 0.25f; g.RaiseChanged(); }
                if (g.Data.water <= 0.0001f) break;
                yield return null;
            }
            BatchProgress = 1f;
            if (hum) Destroy(hum.gameObject);
            hum = null;
            flow = 1.5f;
            if (ergols)
            {
                Juice.Puff(top, Vector3.up, new Color(1f, 0.8f, 0.5f, 0.6f), 10, 1.5f);
                Juice.Flash(top, ErgolsCol, 2f, 0.15f);
                Sfx.Play(Sfx.ChargeDone, 0.4f, 0.03f);
                Sfx.Play(Sfx.Buy, 0.5f, 0f);
                g.Notify(L.T($"ERGOLS : {done:0} L d'eau → +{BatchMade:0.0} kg d'ergols dans les réserves du vaisseau (et de l'O₂ dans l'air)." + (g.ErgolsFull ? $" Réservoirs pleins : {g.ErgolCapacity:0} kg." : ""),
                             $"PROPELLANT: {done:0} L of water → +{BatchMade:0.0} kg of propellant in the lander's reserves (and O₂ into the air)." + (g.ErgolsFull ? $" Tanks full: {g.ErgolCapacity:0} kg." : "")), ErgolsCol);
            }
            else
            {
                Juice.Puff(top, Vector3.up, new Color(1f, 1f, 1f, 0.7f), 24, 3f);
                Sfx.Play(Sfx.Hiss, 0.35f, 0.1f);
                g.Notify((L.En ? $"H₂O: {done:0} L of water turn to vapour in the air." : $"H₂O : {done:0} L d'eau partent en vapeur dans l'air."), H2OCol);
            }
            g.RaiseChanged();
            DoneAt = Time.time;
            Busy = false;
        }

        void OnDisable()
        {
            Busy = false;
            if (hum) Destroy(hum.gameObject);
            hum = null;
        }

    }

    /// One of the water station's two big buttons.
    public class WaterButton : MonoBehaviour, IInteractable
    {
        public bool ergols;
        public WaterStation station;
        public Material idle, lit;
        public Color color;
        bool pressing;
        Vector3 home;
        bool homeSet;
        public string Prompt
        {
            get
            {
                var d = Game.I.Data;
                if (station && station.Busy)
                    return station.BusyErgols
                        ? L.T($"ÉLECTROLYSE EN COURS — {station.BatchProgress * 100f:0} % · +{station.BatchMade:0.0} kg d'ergols",
                              $"ELECTROLYSIS RUNNING — {station.BatchProgress * 100f:0} % · +{station.BatchMade:0.0} kg of propellant")
                        : L.T($"VAPORISATION EN COURS — {station.BatchProgress * 100f:0} %", $"VAPORISING — {station.BatchProgress * 100f:0} %");
                string what = ergols ? (L.En ? "PROPELLANT — water becomes propellant" : "ERGOLS — l'eau devient des ergols") : (L.En ? "H₂O — water turns to vapour in the air" : "H₂O — l'eau part en vapeur dans l'air");
                string detail = ergols ? (L.En ? $"{d.hydrogen:0.0} kg of propellant" : $"{d.hydrogen:0.0} kg d'ergols") : (L.En ? $"humidity {Game.I.Humidity:0.0} %" : $"humidité {Game.I.Humidity:0.0} %");
                return (L.En ? $"{what} · {UI.Col($"{d.water:0} L of water", new Color(0.55f, 0.85f, 1f))} in reserve · {detail}" : $"{what} · {UI.Col($"{d.water:0} L d'eau", new Color(0.55f, 0.85f, 1f))} en réserve · {detail}");
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact()
        {
            if (!station || pressing) return;
            if (!homeSet) { home = transform.localPosition; homeSet = true; }
            StartCoroutine(Press());
        }

        /// A latching press: the cap goes down and stays down, lit, for the whole batch, then pops back up.
        System.Collections.IEnumerator Press()
        {
            pressing = true;
            yield return PushButton.Down(transform, home, lit, color, PushButton.TravelOf(transform));
            float pressedAt = Time.time;
            if (station) yield return station.Run(ergols);
            if (Time.time - pressedAt < 0.18f) yield return new WaitForSeconds(0.18f - (Time.time - pressedAt));
            yield return PushButton.Up(transform, home, idle, PushButton.TravelOf(transform));
            pressing = false;
        }

        /// While the "first propellant" step waits on it (water in the reserves, never pressed), the ERGOLS cap
        /// pulses: this is the button.
        void Update()
        {
            if (!ergols || pressing || !Game.I) return;
            var d = Game.I.Data;
            bool call = d.objective == 2 && d.water >= 0.5f && d.ergolsMade < 0.01f && !(station && station.Busy);
            var r = GetComponent<Renderer>();
            if (r) r.sharedMaterial = call && Mathf.Repeat(Time.time, 0.9f) < 0.45f ? lit : idle;
        }

        void OnDisable()
        {
            pressing = false;
            if (homeSet) transform.localPosition = home;
            var r = GetComponent<Renderer>();
            if (r && idle) r.sharedMaterial = idle;
        }
    }

    /// The press of a big lit pushbutton, felt in the hand: the cap is pushed down hard into its collar (it gives
    /// slowly, then snaps the last bit and bottoms out with a thunk you feel in the view), lights up, and when let go
    /// springs back up past its rest with a little wobble. No squash: a real cap is rigid, it travels.
    public static class PushButton
    {
        /// How far a cap goes down: most of its height (a cylinder is 2 x its y scale tall).
        public static float TravelOf(Transform b) => b.localScale.y * 1.0f;

        /// Press and release in one go (the machine works as it bottoms out).
        public static System.Collections.IEnumerator Press(Transform b, Material idle, Material lit, Color color, System.Action atBottom)
        {
            Vector3 home = b.localPosition;
            float travel = Mathf.Min(0.028f, TravelOf(b));
            yield return Down(b, home, lit, color, travel);
            atBottom?.Invoke();
            yield return new WaitForSeconds(0.16f);
            yield return Up(b, home, idle, travel);
        }

        public static System.Collections.IEnumerator Down(Transform b, Vector3 home, Material lit, Color color, float travel)
        {
            var r = b.GetComponent<Renderer>();
            Vector3 dir = b.localRotation * Vector3.down;
            const float give = 0.11f, snap = 0.04f;
            Sfx.Play(Sfx.Click, 0.45f, 0.05f);
            // the spring resists: the first 30 % slowly...
            for (float t = 0f; t < give; t += Time.deltaTime)
            {
                float k = t / give;
                b.localPosition = home + dir * travel * 0.3f * k * k;
                yield return null;
            }
            // ...then it gives way and the cap slams down, a hair past the bottom (the rubber squeezes), and lights up
            if (r && lit) r.sharedMaterial = lit;
            for (float t = 0f; t < snap; t += Time.deltaTime)
            {
                float k = t / snap;
                b.localPosition = home + dir * travel * Mathf.Lerp(0.3f, 1.08f, k * k);
                yield return null;
            }
            Sfx.Play(Sfx.Thud, 0.3f, 0.08f);
            Sfx.Play(Sfx.Clink, 0.2f, 0.1f);
            Juice.Shake(0.012f, 0.07f);
            Juice.Flash(b.position, color, 1.4f, 0.18f);
            for (float t = 0f; t < 0.06f; t += Time.deltaTime)
            {
                b.localPosition = home + dir * travel * Mathf.Lerp(1.08f, 1f, t / 0.06f);
                yield return null;
            }
            b.localPosition = home + dir * travel;
        }

        public static System.Collections.IEnumerator Up(Transform b, Vector3 home, Material idle, float travel)
        {
            var r = b.GetComponent<Renderer>();
            Vector3 dir = b.localRotation * Vector3.down;
            const float back = 0.45f;
            Sfx.Play(Sfx.Click, 0.3f, 0.12f);
            for (float t = 0f; t < back; t += Time.deltaTime)
            {
                // springs back past its rest, then settles
                float off = travel * Mathf.Exp(-t * 10f) * Mathf.Cos(t * 26f);
                b.localPosition = home + dir * off;
                if (t > 0.08f && r && idle) r.sharedMaterial = idle;
                yield return null;
            }
            b.localPosition = home;
            if (r && idle) r.sharedMaterial = idle;
        }
    }
}
