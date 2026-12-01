using UnityEngine;

namespace MarsBloom
{
    /// The ice quarry's walls: one stretch of the cut ice face of a bench, sculpted (three variants, built once and
    /// copied all round the crater by WorldBuilder.BuildQuarryWalls). Origin at the foot of the face, face towards +Z,
    /// the body going back into the hill (-Z). Clean blue-white water ice with sublimation scallops and a lip at the top
    /// where the bench's edge wasted less; the precursor robots' vertical saw kerfs; dust strata of old winters, a
    /// little tilted. Story details: a niche where a block was taken out, a dark boulder caught in the ice, a row of
    /// drill holes along the top edge.
    public static partial class Toy
    {
        public const float IceWallW = 7.4f, IceWallH = 4.6f, IceWallT = 2.2f;
        static Material wallIce, wallCut, wallDust, wallRock, wallHole;

        public static Sdf IceWallSculpture(int variant)
        {
            if (!wallIce)
            {
                wallIce = Art.Lit(new Color(0.8f, 0.87f, 0.94f), 0.78f);
                wallCut = Art.Lit(new Color(0.64f, 0.8f, 0.95f), 0.88f);
                wallDust = Art.Lit(new Color(0.6f, 0.5f, 0.43f), 0.4f);
                wallRock = Art.Lit(new Color(0.3f, 0.21f, 0.17f), 0.2f);
                wallHole = Art.Lit(new Color(0.34f, 0.44f, 0.55f), 0.7f);
            }
            var rnd = new System.Random(91 + variant * 17);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            const float W = IceWallW, H = IceWallH, T = IceWallT;
            var s = new Sdf(0.2f);

            // adds: the slab, lumps of ice melted into its face, the lip along the top
            s.Box(wallIce, new Vector3(0f, H * 0.5f, -T * 0.5f), new Vector3(W, H, T), 0.35f);
            for (int i = 0; i < 7; i++)
                s.Ellipsoid(wallIce, new Vector3(R(-W * 0.42f, W * 0.42f), R(0.5f, H - 0.6f), R(-0.15f, 0.05f)),
                    new Vector3(R(0.7f, 1.3f), R(0.55f, 1.1f), R(0.28f, 0.45f)), default, 0.5f);
            s.Box(wallIce, new Vector3(0f, H - 0.25f, 0.12f), new Vector3(W, 0.5f, 0.7f), 0.22f, new Vector3(R(-3f, 3f), 0f, 0f), 0.3f);

            // cuts: the cutter's vertical kerfs, sublimation hollows
            for (int k = 0; k < 2 + variant; k++)
                s.CutBox(new Vector3(R(-W * 0.4f, W * 0.4f), H * 0.5f - 0.3f, 0.25f), new Vector3(0.3f, H * 0.85f, 0.9f), 0.06f, default, 0f, wallCut);
            for (int i = 0; i < 4; i++)
                s.CutBall(new Vector3(R(-W * 0.4f, W * 0.4f), R(0.7f, H - 1f), 0.45f), R(0.45f, 0.8f), 0.25f, wallCut);

            // story details, one per variant
            if (variant == 0)          // the niche a block was taken from
                s.CutBox(new Vector3(R(-1.5f, 1.5f), 0.9f, 0.2f), new Vector3(1.7f, 1.6f, 1.6f), 0.12f, default, 0f, wallCut);
            else if (variant == 1)     // a dark boulder caught in the ice
                s.Ball(wallRock, new Vector3(R(-2f, 2f), R(1.2f, 2.6f), 0.05f), 0.55f, 0.15f);
            else                       // drill holes along the top edge
                for (int i = 0; i < 8; i++)
                    s.CutCyl(new Vector3(-W * 0.4f + i * W * 0.8f / 7f, H - 0.7f, 0.3f), 0.16f, 1.6f, 0.03f, default, 0f, wallHole);

            // paints: the dust strata, slightly tilted, across the face and the cut faces
            float tilt = R(-4f, 4f);
            foreach (float y in new[] { 0.9f, 1.6f, 2.45f, 3.35f })
                s.PaintBox(wallDust, new Vector3(0f, y + R(-0.12f, 0.12f), -T * 0.5f), new Vector3(W + 1f, R(0.22f, 0.4f), T * 2.4f), new Vector3(0f, 0f, tilt));
            return s;
        }
    }
}
