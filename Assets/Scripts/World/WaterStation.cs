using UnityEngine;

namespace MarsBloom
{
    /// The ship's water station, on the lander's left flank beside the ergols inlet: where the ice comes in and what
    /// becomes of it, all in plain sight. A funnel-shaped hopper with a grille (walk up to it and the mining tank
    /// empties into it: ice chunks tumble in with a crunch), a white tank fed by it, a pipe into the hull, and a
    /// sloping console with two big buttons: blue WATER -> ERGOLS (electrolysis: hydrogen to the reserves, oxygen to the
    /// air) and white WATER -> VAPOUR (boiled into the air: humidity and greenhouse). Story details: frost round the
    /// hopper's rim, a chunk of ice wedged in the grille, a dent in the tank where something hit it.
    public class WaterStation : MonoBehaviour
    {
        public static WaterStation I;
        public const float UnloadReach = 3.6f;
        /// Where the mining tank empties (the hopper's mouth), world.
        public Vector3 Mouth => transform.TransformPoint(MouthLocal);
        static readonly Vector3 MouthLocal = new Vector3(0.32f, 1.45f, -0.05f);
        public const float Batch = 40f;                  // litres per press of a button

        void Awake() => I = this;

        public static WaterStation Build(Transform lander, Vector3 at, float yaw)
        {
            var t = new GameObject("WaterStation").transform;
            t.SetParent(lander, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);         // front (-Z) faces away from the lander
            var ws = t.gameObject.AddComponent<WaterStation>();

            var blue = Art.Lit(new Color(0.25f, 0.55f, 0.95f), 0.6f);
            var frost = Art.Lit(new Color(0.9f, 0.95f, 1f), 0.5f);
            var ice = Art.Lit(new Color(0.72f, 0.85f, 0.97f), 0.85f);
            var s = new Sdf(0.02f);
            // adds: the plinth, the hopper (a funnel on a short throat), the tank, the pipe into the hull, the console
            s.Box(Toy.Dark, new Vector3(0f, 0.1f, 0f), new Vector3(1.5f, 0.2f, 1.05f), 0.05f);
            s.Rod(Toy.Shade, new Vector3(0.32f, 0.85f, -0.05f), new Vector3(0.32f, 1.45f, -0.05f), 0.16f, 0.5f, 0.04f);
            s.Cyl(Toy.Steel, new Vector3(0.32f, 0.55f, -0.05f), 0.17f, 0.7f, 0.04f, default, 0.05f);
            s.Cyl(Toy.White, new Vector3(-0.38f, 0.75f, 0.12f), 0.32f, 1.1f, 0.1f, default, 0.04f);
            s.Rod(Toy.Steel, new Vector3(0.32f, 0.35f, 0.1f), new Vector3(-0.15f, 0.35f, 0.15f), 0.07f, 0.07f, 0.03f);
            s.Rod(Toy.Steel, new Vector3(-0.38f, 1.15f, 0.35f), new Vector3(-0.38f, 1.4f, 1.3f), 0.08f, 0.08f, 0.03f);
            s.Box(Toy.White, new Vector3(-0.38f, 1.05f, -0.42f), new Vector3(0.62f, 0.34f, 0.34f), 0.05f, new Vector3(-30f, 0f, 0f), 0.04f);
            // cuts: the hopper hollowed out, its throat, the dent in the tank
            s.CutRod(new Vector3(0.32f, 0.9f, -0.05f), new Vector3(0.32f, 1.52f, -0.05f), 0.11f, 0.45f, 0f, Toy.Dark);
            s.CutBall(new Vector3(-0.66f, 0.6f, -0.12f), 0.08f, 0.04f, Toy.Shade);
            // the grille over the hopper, a chunk of ice stuck in it
            for (int k = -2; k <= 2; k++)
                s.Rod(Toy.Steel, new Vector3(0.32f + k * 0.16f, 1.43f, -0.47f), new Vector3(0.32f + k * 0.16f, 1.43f, 0.37f), 0.018f, 0.018f, 0.01f);
            s.Ball(ice, new Vector3(0.4f, 1.42f, 0.08f), 0.07f, 0.02f);
            // the button bezels on the console
            for (int k = -1; k <= 1; k += 2)
                s.Cyl(Toy.Bronze, new Vector3(-0.38f + k * 0.15f, 1.16f, -0.5f), 0.075f, 0.05f, 0.015f, new Vector3(-30f, 0f, 0f), 0.01f);
            // paints: frost round the rim, the tank's bands (blue for the water)
            s.PaintCyl(frost, new Vector3(0.32f, 1.43f, -0.05f), 0.56f, 0.05f);
            s.PaintCyl(blue, new Vector3(-0.38f, 0.55f, 0.12f), 0.4f, 0.08f);
            s.PaintCyl(Toy.Orange, new Vector3(-0.38f, 1.12f, 0.12f), 0.4f, 0.05f);
            s.BuildAsync("Sdf_WaterStation", t, "water_station");

            // the two buttons, each its own object to press
            ws.MakeButton(t, new Vector3(-0.53f, 1.19f, -0.52f), Art.Emissive(new Color(0.25f, 0.55f, 1f), new Color(0.6f, 1.4f, 3f)), true);
            ws.MakeButton(t, new Vector3(-0.23f, 1.19f, -0.52f), Art.Emissive(new Color(0.92f, 0.95f, 1f), new Color(2f, 2.1f, 2.3f)), false);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.7f, 0.05f);
            col.size = new Vector3(1.5f, 1.4f, 1.0f);
            return ws;
        }

        void MakeButton(Transform t, Vector3 at, Material m, bool ergols)
        {
            var b = Art.Prim(PrimitiveType.Cylinder, ergols ? "ButtonErgols" : "ButtonVapour", t, m, at, new Vector3(0.11f, 0.03f, 0.11f), true, Quaternion.Euler(-30f, 0f, 0f));
            var bc = b.GetComponent<Collider>();
            if (bc) { Object.Destroy(bc); }
            var box = b.AddComponent<BoxCollider>();
            box.size = new Vector3(1.6f, 3f, 1.6f);                  // easier to aim at (in the button's own scale)
            var btn = b.AddComponent<WaterButton>();
            btn.ergols = ergols;
            btn.station = this;
        }

        /// Ice going in: chunks tumbling into the hopper with a crunch.
        public void Swallow(float litres)
        {
            if (Random.value < Mathf.Min(1f, litres * 0.25f))
            {
                Juice.IceChips(Mouth + Vector3.up * 0.25f, Vector3.down, 6, 1.5f);
                if (Random.value < 0.35f) Sfx.Play(Sfx.Crack, 0.25f, 0.2f);
            }
        }

        /// A press of a button: one batch of the reserve's water, processed with a show.
        public void Process(bool ergols, Transform button)
        {
            var g = Game.I;
            float w = Mathf.Min(Batch, g.Data.water);
            if (w < 0.5f) { Sfx.Play(Sfx.Zap, 0.35f); g.Notify("Plus d'eau dans les réserves : verse de la glace dans la trémie.", UI.Orange); return; }
            StartCoroutine(Press(button));
            Vector3 top = transform.TransformPoint(new Vector3(-0.38f, 1.4f, 0.12f));
            if (ergols)
            {
                float before = g.Data.hydrogen;
                g.Electrolyse(w);
                Juice.Puff(top, Vector3.up, new Color(0.7f, 0.85f, 1f, 0.6f), 10, 1.5f);
                Juice.Flash(top, new Color(0.4f, 0.7f, 1f), 2f, 0.15f);
                Sfx.Play(Sfx.Charge, 0.35f, 0.05f);
                g.Notify($"Électrolyse : {w:0} L d'eau → +{g.Data.hydrogen - before:0.0} kg d'ergols, et de l'O₂ dans l'air.", new Color(0.55f, 0.85f, 1f));
            }
            else
            {
                g.Vaporise(w);
                Juice.Puff(top, Vector3.up, new Color(1f, 1f, 1f, 0.7f), 24, 3f);
                Sfx.Play(Sfx.Hiss, 0.5f, 0.1f);
                g.Notify($"Vaporisation : {w:0} L d'eau partent en vapeur dans l'air.", UI.Text);
            }
        }

        System.Collections.IEnumerator Press(Transform b)
        {
            Sfx.Play(Sfx.Click, 0.5f, 0.05f);
            Vector3 home = b.localPosition, dir = b.localRotation * Vector3.down * 0.012f;
            for (float t = 0f; t < 0.25f && b; t += Time.deltaTime)
            {
                b.localPosition = home + dir * Mathf.Sin(t / 0.25f * Mathf.PI);
                yield return null;
            }
            if (b) b.localPosition = home;
        }
    }

    /// One of the water station's two big buttons.
    public class WaterButton : MonoBehaviour, IInteractable
    {
        public bool ergols;
        public WaterStation station;
        public string Prompt
        {
            get
            {
                var d = Game.I.Data;
                string what = ergols ? "Eau → ergols" : "Eau → vapeur";
                string detail = ergols ? $"{d.hydrogen:0.0} kg d'ergols" : $"humidité {Game.I.Humidity:0.0} %";
                return $"{what} — {UI.Col($"{d.water:0} L d'eau", new Color(0.55f, 0.85f, 1f))} en réserve · {detail}";
            }
        }
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact() { if (station) station.Process(ergols, transform); }
    }
}
