using UnityEngine;

namespace MarsBloom
{
    /// PIP's charging bay in the lander's cabin: a low deck PIP rolls onto, orange side rails to guide his tracks,
    /// a white back panel against the hull with its vents, and a charging arm reaching over to plug into his back.
    /// Story details: two worn strips on the deck where his tracks always run, a spare cable coiled on the floor
    /// by the panel, a blank orange name plate (nobody got round to painting his name). The green status bar on the
    /// panel glows while he charges (a bar, never a ball). Origin on the floor at the front edge of the deck,
    /// +Z towards the hull.
    public static partial class Toy
    {
        /// Where PIP rests in the bay, in the bay's local space (facing the panel).
        public static readonly Vector3 PipBayRest = new Vector3(0f, 0.07f, 0.56f);

        public static Renderer PipDock(Transform t)
        {
            var s = new Sdf(0.015f);
            // adds: the deck with its front chamfer, the side rails, the back panel, the charging arm and plug
            s.Box(Shade, new Vector3(0f, 0.035f, 0.56f), new Vector3(1.16f, 0.07f, 1.1f), 0.02f);
            s.Box(Shade, new Vector3(0f, 0.025f, 0.0f), new Vector3(1.16f, 0.05f, 0.16f), 0.02f, new Vector3(-14f, 0f, 0f), 0.02f);
            for (int k = -1; k <= 1; k += 2)
                s.Box(Orange, new Vector3(k * 0.6f, 0.12f, 0.58f), new Vector3(0.06f, 0.12f, 1.02f), 0.02f, default, 0.015f);
            s.Box(White, new Vector3(0f, 0.72f, 1.13f), new Vector3(1.22f, 1.44f, 0.12f), 0.05f, default, 0.03f);
            s.Rod(Steel, new Vector3(0f, 1.28f, 1.07f), new Vector3(0f, 1.36f, 0.78f), 0.035f, 0.03f, 0.015f);
            s.Rod(Steel, new Vector3(0f, 1.36f, 0.78f), new Vector3(0f, 1.08f, 0.58f), 0.03f, 0.026f, 0.012f);
            s.Cyl(Bronze, new Vector3(0f, 1.02f, 0.56f), 0.05f, 0.1f, 0.015f, default, 0.01f);
            s.Ball(Orange, new Vector3(0f, 1.36f, 0.78f), 0.045f, 0.012f);            // the arm's elbow joint
            // a spare cable coiled on the floor by the panel, its end running up into it
            s.Torus(Rubber, new Vector3(0.42f, 0.09f, 1.0f), 0.13f, 0.022f);
            s.Rod(Rubber, new Vector3(0.42f, 0.11f, 0.87f), new Vector3(0.3f, 0.35f, 1.07f), 0.02f, 0.02f, 0.01f);
            // the blank name plate
            s.Box(Orange, new Vector3(0f, 1.18f, 1.065f), new Vector3(0.34f, 0.09f, 0.02f), 0.01f, default, 0.005f);
            // cuts: the panel's vents
            for (int i = 0; i < 5; i++)
                s.CutBox(new Vector3(-0.3f + i * 0.15f, 0.88f, 1.07f), new Vector3(0.08f, 0.24f, 0.05f), 0.015f, default, 0f, Dark);
            // paints: the worn strips where his tracks run
            for (int k = -1; k <= 1; k += 2)
                s.PaintBox(Dark, new Vector3(k * 0.28f, 0.07f, 0.56f), new Vector3(0.2f, 0.03f, 1.0f));
            s.BuildAsync("Sdf_PipDock", t, "pip_dock");

            // the status bar (glows green while PIP charges)
            var bar = Art.Prim(PrimitiveType.Cube, "StatusBar", t, Art.Emissive(new Color(0.2f, 0.9f, 0.35f), new Color(0.4f, 2.4f, 0.8f)),
                new Vector3(0f, 0.5f, 1.066f), new Vector3(0.5f, 0.035f, 0.02f), false);
            Art.NoShadows(bar);
            // solid back panel (the deck stays low enough to walk over)
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.72f, 1.13f);
            col.size = new Vector3(1.22f, 1.44f, 0.14f);
            return bar.GetComponent<Renderer>();
        }
    }
}
