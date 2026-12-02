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
            // the chimney: out of the tank's top, back to the hull, then straight up it to the upper water tank
            s.Rod(Toy.Steel, new Vector3(-0.38f, 1.25f, 0.2f), new Vector3(-0.38f, 1.65f, 0.92f), 0.1f, 0.1f, 0.05f);
            s.Rod(Toy.Steel, new Vector3(-0.38f, 1.65f, 0.92f), new Vector3(-0.38f, 5.7f, 0.92f), 0.1f, 0.1f, 0.05f);
            for (float y = 2.2f; y < 5.6f; y += 1.1f)                                    // its brackets on the hull
                s.Box(Toy.Dark, new Vector3(-0.38f, y, 1.08f), new Vector3(0.3f, 0.08f, 0.3f), 0.02f, default, 0.02f);
            s.Ellipsoid(Toy.White, new Vector3(-0.38f, 6.15f, 0.8f), new Vector3(0.5f, 0.55f, 0.45f), default, 0.08f);
            s.Rod(Toy.Steel, new Vector3(-0.38f, 6.15f, 0.95f), new Vector3(-0.38f, 6.15f, 1.35f), 0.12f, 0.12f, 0.03f);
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
            s.PaintBox(blue, new Vector3(-0.38f, 6.15f, 0.8f), new Vector3(1.2f, 0.12f, 1.2f));
            s.BuildAsync("Sdf_WaterStation", t, "water_station_v2");

            // the two buttons, each its own object to press, its name written over it
            ws.MakeButton(t, new Vector3(-0.55f, 1.19f, -0.52f), ErgolsCol, true);
            ws.MakeButton(t, new Vector3(-0.21f, 1.19f, -0.52f), H2OCol, false);
            // the little lights running up the chimney
            if (!lampOn) { lampOn = Art.Emissive(new Color(0.5f, 0.8f, 1f), new Color(0.8f, 1.8f, 3.2f)); lampOff = Art.Lit(new Color(0.18f, 0.2f, 0.24f), 0.6f); }
            ws.flowLamps = new Renderer[8];
            for (int i = 0; i < ws.flowLamps.Length; i++)
            {
                var l = Art.Prim(PrimitiveType.Cube, "FlowLamp", t, lampOff, new Vector3(-0.38f, 1.9f + i * 0.48f, 0.81f), new Vector3(0.06f, 0.1f, 0.03f), false);
                Art.NoShadows(l);
                ws.flowLamps[i] = l.GetComponent<Renderer>();
            }
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0.05f);
            col.size = new Vector3(1.5f, 1.4f, 1.0f);
            return ws;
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
            Label(t, ergols ? (L.En ? "PROPELLANT" : "ERGOLS") : "H₂O", at + new Vector3(0f, 0.13f, 0.05f), c, null,
                ergols && L.En ? 0.0085f : 0.011f);                                  // (the longer English word, smaller)
        }

        static Material textMat;
        /// A name written on a console (lying on the water station's sloping console unless a rotation is given).
        public static void Label(Transform parent, string text, Vector3 local, Color c, Quaternion? rot = null, float size = 0.011f)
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
            Vector3 top = transform.TransformPoint(new Vector3(-0.38f, 6.4f, 0.8f));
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
