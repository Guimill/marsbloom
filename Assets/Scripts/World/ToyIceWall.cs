using UnityEngine;

namespace MarsBloom
{
    /// The ice quarry's walls: one stretch of the cut ice face of a bench, sculpted (eight variants, built once and
    /// copied all round the crater by WorldBuilder.BuildQuarryWalls). Origin at the foot of the face, face towards +Z,
    /// the body going back into the hill (-Z). Water ice in three tones (clean blue-white, deep clear blue, dusty
    /// grey-beige), sublimation scallops, the precursor robots' vertical saw kerfs, dust strata of old winters a
    /// little tilted. Each variant has its own build (lip or broken top, ledges, ribs) and one story detail: a niche a
    /// block was taken from, a boulder caught in the ice, drill holes, a fallen slab at the foot, a dark crack,
    /// penitentes (sublimation spikes) along the top, a block outlined by kerfs but never taken, frost-streaked ledges.
    public static partial class Toy
    {
        public const float IceWallW = 7.4f, IceWallH = 4.6f, IceWallT = 2.2f;
        public const int IceWallVariants = 8;
        static Material[] wallIce;
        static Material wallCut, wallDust, wallRock, wallHole, wallFrost;

        public static Sdf IceWallSculpture(int variant)
        {
            if (wallIce == null)
            {
                wallIce = new[]
                {
                    Art.Lit(new Color(0.8f, 0.87f, 0.94f), 0.78f),          // clean blue-white
                    Art.Lit(new Color(0.6f, 0.74f, 0.9f), 0.86f),           // deep clear ice
                    Art.Lit(new Color(0.74f, 0.73f, 0.72f), 0.55f),         // dusty ice
                };
                wallCut = Art.Lit(new Color(0.64f, 0.8f, 0.95f), 0.88f);
                wallDust = Art.Lit(new Color(0.6f, 0.5f, 0.43f), 0.4f);
                wallRock = Art.Lit(new Color(0.3f, 0.21f, 0.17f), 0.2f);
                wallHole = Art.Lit(new Color(0.34f, 0.44f, 0.55f), 0.7f);
                wallFrost = Art.Lit(new Color(0.93f, 0.95f, 0.97f), 0.5f);
            }
            var rnd = new System.Random(91 + variant * 17);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            const float W = IceWallW, H = IceWallH, T = IceWallT;
            var ice = wallIce[variant % 3];
            var s = new Sdf(0.2f);

            // adds: the slab, lumps of ice melted into its face
            s.Box(ice, new Vector3(0f, H * 0.5f, -T * 0.5f), new Vector3(W, H, T), 0.35f);
            int lumps = 4 + rnd.Next(6);
            for (int i = 0; i < lumps; i++)
                s.Ellipsoid(ice, new Vector3(R(-W * 0.42f, W * 0.42f), R(0.5f, H - 0.6f), R(-0.15f, 0.08f)),
                    new Vector3(R(0.6f, 1.4f), R(0.5f, 1.2f), R(0.25f, 0.5f)), default, 0.5f);
            // the top: a lip (the bench's edge wasted less), or nothing and a broken edge further down
            bool lip = variant % 2 == 0;
            if (lip) s.Box(ice, new Vector3(0f, H - 0.25f, R(0.1f, 0.35f)), new Vector3(W, 0.5f, R(0.6f, 1f)), 0.22f, new Vector3(R(-4f, 4f), 0f, 0f), 0.3f);
            // ribs (vertical bulges) on some, ledges (horizontal shelves) on others
            if (variant == 1 || variant == 4 || variant == 7)
                for (int i = 0; i < 3 + rnd.Next(3); i++)
                    s.Ellipsoid(ice, new Vector3(R(-W * 0.4f, W * 0.4f), H * 0.5f, 0.05f), new Vector3(R(0.25f, 0.45f), H * 0.45f, R(0.25f, 0.4f)), default, 0.35f);
            var ledges = new System.Collections.Generic.List<(Vector3 c, float len)>();
            if (variant == 3 || variant == 7)
                for (int i = 0; i < 2; i++)
                {
                    var c = new Vector3(R(-1f, 1f), R(1f, H - 1.4f), 0.2f);
                    float len = R(2.5f, 5f);
                    s.Box(ice, c, new Vector3(len, 0.35f, 0.8f), 0.15f, default, 0.25f);
                    ledges.Add((c, len));
                }

            // cuts: the cutter's vertical kerfs, sublimation hollows, a broken top edge
            for (int k = 0; k < 1 + rnd.Next(4); k++)
                s.CutBox(new Vector3(R(-W * 0.4f, W * 0.4f), H * 0.5f - 0.3f, 0.25f), new Vector3(0.3f, H * R(0.6f, 0.9f), 0.9f), 0.06f, default, 0f, wallCut);
            for (int i = 0; i < 2 + rnd.Next(4); i++)
                s.CutBall(new Vector3(R(-W * 0.4f, W * 0.4f), R(0.7f, H - 1f), 0.45f), R(0.4f, 0.85f), 0.25f, wallCut);
            if (!lip)
                for (int i = 0; i < 3; i++)
                    s.CutBall(new Vector3(R(-W * 0.45f, W * 0.45f), H + R(-0.1f, 0.2f), R(0f, 0.4f)), R(0.5f, 0.9f), 0.2f, wallCut);

            // the story detail of this variant
            switch (variant)
            {
                case 0:     // the niche a block was taken from
                    s.CutBox(new Vector3(R(-1.5f, 1.5f), 0.9f, 0.2f), new Vector3(1.7f, 1.6f, 1.6f), 0.12f, default, 0f, wallCut);
                    break;
                case 1:     // a dark boulder caught in the ice
                    s.Ball(wallRock, new Vector3(R(-2f, 2f), R(1.2f, 2.6f), 0.05f), 0.55f, 0.15f);
                    break;
                case 2:     // drill holes along the top edge
                    for (int i = 0; i < 8; i++)
                        s.CutCyl(new Vector3(-W * 0.4f + i * W * 0.8f / 7f, H - 0.7f, 0.3f), 0.16f, 1.6f, 0.03f, default, 0f, wallHole);
                    break;
                case 3:     // a slab fallen from the face, lying at its foot
                    s.Box(ice, new Vector3(R(-1.5f, 1.5f), 0.35f, 0.9f), new Vector3(R(1.6f, 2.4f), 0.7f, 1.1f), 0.2f, new Vector3(R(-8f, 8f), R(-20f, 20f), R(-10f, 10f)), 0.1f);
                    break;
                case 4:     // a dark crack running down the face
                {
                    float x = R(-1.5f, 1.5f);
                    for (int i = 0; i < 3; i++)
                        s.CutBox(new Vector3(x + (i - 1) * 0.25f, H - 0.8f - i * 1.2f, 0.3f), new Vector3(0.24f, 1.5f, 1.4f), 0.05f, new Vector3(0f, 0f, (i - 1) * 12f), 0f, wallHole);
                    break;
                }
                case 5:     // penitentes: sublimation spikes along the top
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -W * 0.42f + i * W * 0.84f / 8f + R(-0.2f, 0.2f);
                        s.Rod(ice, new Vector3(x, H - 0.3f, R(-0.6f, 0f)), new Vector3(x + R(-0.15f, 0.15f), H + R(0.5f, 1.1f), R(-0.6f, 0f)), 0.28f, 0.1f, 0.18f);
                    }
                    break;
                case 6:     // a block outlined by kerfs, never taken
                {
                    float x = R(-1.2f, 1.2f), y = R(1.3f, 2f);
                    s.CutBox(new Vector3(x - 0.9f, y, 0.2f), new Vector3(0.22f, 1.8f, 0.8f), 0.04f, default, 0f, wallCut);
                    s.CutBox(new Vector3(x + 0.9f, y, 0.2f), new Vector3(0.22f, 1.8f, 0.8f), 0.04f, default, 0f, wallCut);
                    s.CutBox(new Vector3(x, y + 0.9f, 0.2f), new Vector3(2f, 0.22f, 0.8f), 0.04f, default, 0f, wallCut);
                    break;
                }
                default:    // frost lying on the ledges
                    foreach (var (c, len) in ledges)
                        s.PaintBox(wallFrost, c + new Vector3(0f, 0.2f, 0.05f), new Vector3(len + 0.3f, 0.16f, 1f));
                    break;
            }

            // paints: the dust strata, slightly tilted, across the face and the cut faces
            float tilt = R(-5f, 5f);
            int bands = 2 + rnd.Next(4);
            for (int i = 0; i < bands; i++)
                s.PaintBox(wallDust, new Vector3(0f, R(0.6f, H - 0.6f), -T * 0.5f), new Vector3(W + 1f, R(0.2f, 0.45f), T * 2.4f), new Vector3(0f, 0f, tilt));
            return s;
        }
    }
}
