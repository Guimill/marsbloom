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
            // cuts: the hopper hollowed out, the dent in the tank
            s.CutRod(new Vector3(0.32f, 0.9f, -0.05f), new Vector3(0.32f, 1.52f, -0.05f), 0.11f, 0.45f, 0f, Toy.Dark);
            s.CutBall(new Vector3(-0.66f, 0.6f, -0.12f), 0.08f, 0.04f, Toy.Shade);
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
            s.BuildAsync("Sdf_WaterStation", t, "water_station_v3");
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
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0.05f);
            col.size = new Vector3(1.5f, 1.4f, 1.0f);
            return ws;
        }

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
            var b = Art.Prim(PrimitiveType.Cylinder, ergols ? "ButtonErgols" : "ButtonH2O", t, idle, at,
                new Vector3(0.15f, 0.035f, 0.15f), false, Quaternion.Euler(-30f, 0f, 0f));
            // a rubber collar round its foot: the cap sinks into it
            var collar = Art.Prim(PrimitiveType.Cylinder, "ButtonCollar", t, Toy.Rubber, at + Quaternion.Euler(-30f, 0f, 0f) * new Vector3(0f, -0.012f, 0f),
                new Vector3(0.185f, 0.018f, 0.185f), false, Quaternion.Euler(-30f, 0f, 0f));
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

        /// A press of a button: one batch of the reserve's water, processed with a show.
        public void Process(bool ergols)
        {
            var g = Game.I;
            float w = Mathf.Min(Batch, g.Data.water);
            if (w < 0.5f) { Sfx.Play(Sfx.Zap, 0.3f); g.Notify((L.En ? "No water left in the reserves: pour ice into the hopper." : "Plus d'eau dans les réserves : verse de la glace dans la trémie."), UI.Orange); return; }
            flow = 1.5f;
            Vector3 top = transform.TransformPoint(TankC + new Vector3(0f, 0.62f, 0f));
            if (ergols)
            {
                float before = g.Data.hydrogen;
                g.Electrolyse(w);
                Juice.Puff(top, Vector3.up, new Color(1f, 0.8f, 0.5f, 0.6f), 10, 1.5f);
                Juice.Flash(top, ErgolsCol, 2f, 0.15f);
                Sfx.Play(Sfx.Charge, 0.25f, 0.05f);
                g.Notify((L.En ? $"PROPELLANT: {w:0} L of water → +{g.Data.hydrogen - before:0.0} kg of propellant, and O₂ into the air." : $"ERGOLS : {w:0} L d'eau → +{g.Data.hydrogen - before:0.0} kg d'ergols, et de l'O₂ dans l'air."), ErgolsCol);
            }
            else
            {
                g.Vaporise(w);
                Juice.Puff(top, Vector3.up, new Color(1f, 1f, 1f, 0.7f), 24, 3f);
                Sfx.Play(Sfx.Hiss, 0.35f, 0.1f);
                g.Notify((L.En ? $"H₂O: {w:0} L of water turn to vapour in the air." : $"H₂O : {w:0} L d'eau partent en vapeur dans l'air."), H2OCol);
            }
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
        public string Prompt
        {
            get
            {
                var d = Game.I.Data;
                string what = ergols ? (L.En ? "PROPELLANT — water becomes propellant" : "ERGOLS — l'eau devient des ergols") : (L.En ? "H₂O — water turns to vapour in the air" : "H₂O — l'eau part en vapeur dans l'air");
                string detail = ergols ? (L.En ? $"{d.hydrogen:0.0} kg of propellant" : $"{d.hydrogen:0.0} kg d'ergols") : (L.En ? $"humidity {Game.I.Humidity:0.0} %" : $"humidité {Game.I.Humidity:0.0} %");
                return (L.En ? $"{what} · {UI.Col($"{d.water:0} L of water", new Color(0.55f, 0.85f, 1f))} in reserve · {detail}" : $"{what} · {UI.Col($"{d.water:0} L d'eau", new Color(0.55f, 0.85f, 1f))} en réserve · {detail}");
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact() { if (station && !pressing) StartCoroutine(Press()); }

        System.Collections.IEnumerator Press()
        {
            pressing = true;
            yield return PushButton.Press(transform, idle, lit, color, () => { if (station) station.Process(ergols); });
            pressing = false;
        }

        void OnDisable() { pressing = false; }
    }

    /// The press of a big lit pushbutton: the cap goes down into its collar (squashed a little, lighting up), the
    /// machine does its work as it bottoms out, it stays down a moment, then springs back up with a little wobble.
    public static class PushButton
    {
        public static System.Collections.IEnumerator Press(Transform b, Material idle, Material lit, Color color, System.Action atBottom)
        {
            var r = b.GetComponent<Renderer>();
            Vector3 home = b.localPosition, size = b.localScale;
            Vector3 dir = b.localRotation * Vector3.down;
            const float travel = 0.028f, down = 0.07f, hold = 0.12f, back = 0.4f;
            Sfx.Play(Sfx.Click, 0.5f, 0.05f);
            if (r && lit) r.sharedMaterial = lit;
            for (float t = 0f; t < down; t += Time.deltaTime)
            {
                float k = t / down;
                k = k * k * (3f - 2f * k);
                b.localPosition = home + dir * travel * k;
                b.localScale = new Vector3(size.x * (1f + 0.07f * k), size.y * (1f - 0.25f * k), size.z * (1f + 0.07f * k));
                yield return null;
            }
            b.localPosition = home + dir * travel;
            Juice.Flash(b.position, color, 1.2f, 0.15f);
            Sfx.Play(Sfx.Clink, 0.25f, 0.1f);
            atBottom?.Invoke();
            yield return new WaitForSeconds(hold);
            Sfx.Play(Sfx.Click, 0.3f, 0.12f);
            for (float t = 0f; t < back; t += Time.deltaTime)
            {
                // springs back past its rest, then settles
                float off = travel * Mathf.Exp(-t * 9f) * Mathf.Cos(t * 24f);
                b.localPosition = home + dir * off;
                float sq = Mathf.Clamp(off / travel, -0.3f, 1f);
                b.localScale = new Vector3(size.x * (1f + 0.07f * sq), size.y * (1f - 0.25f * sq), size.z * (1f + 0.07f * sq));
                if (t > 0.15f && r && idle) r.sharedMaterial = idle;
                yield return null;
            }
            b.localPosition = home;
            b.localScale = size;
            if (r && idle) r.sharedMaterial = idle;
        }
    }
}
