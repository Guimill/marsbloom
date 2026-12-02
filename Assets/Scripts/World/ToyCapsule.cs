using UnityEngine;

namespace MarsBloom
{
    /// The delivery capsules sent from Earth: a rounded cone made of petals that open like a flower once landed,
    /// standing on a low frame with splayed landing legs and retro-rocket bells, under an ablative heat shield
    /// that is dropped before the braking burn. Three sizes, each with its own proportions and fittings:
    ///   0  COLIBRI  - small and stubby, 4 petals, 3 legs, one orange band
    ///   1  PÉLICAN  - medium, 6 petals, 4 legs, two bands, panel lines
    ///   2  ATLAS    - large and slender, 8 petals, 6 legs, double ring, cyan beacons, sensor windows
    public static partial class Toy
    {
        public struct CapsuleSpec
        {
            public string name;
            public float R, H, top;          // base radius, height, top radius (as a fraction of R)
            public int petals, legs;
            public float maxR, maxH;         // largest machine it carries (footprint radius, height)
        }

        public static CapsuleSpec[] Capsules => new CapsuleSpec[]
        {
            new CapsuleSpec { name = (L.En ? "Hummingbird" : "Colibri"), R = 1.3f, H = 3.0f, top = 0.56f, petals = 4, legs = 3, maxR = 1.1f, maxH = 2.5f },
            new CapsuleSpec { name = (L.En ? "Pelican" : "Pélican"), R = 2.1f, H = 4.5f, top = 0.46f, petals = 6, legs = 4, maxR = 1.85f, maxH = 3.8f },
            new CapsuleSpec { name = "Atlas", R = 3.1f, H = 6.6f, top = 0.36f, petals = 8, legs = 6, maxR = 99f, maxH = 99f },
        };

        public class CapsuleParts
        {
            public Transform root, frame, shield;
            public Transform[] petals;        // pivots on the hinges: rotate about local X to open (0 = closed)
            public Quaternion[] petalYaw;
            public Vector3[] nozzles;         // retro-rocket exits (local to root)
            public float hingeY;
        }

        static float Yb(CapsuleSpec c) => c.R * 0.3f;

        /// Radius of the outer skin at height y (the tangent line of the rounded cone).
        static float SkinRadius(CapsuleSpec c, float y)
        {
            float r1 = c.R, r2 = c.R * c.top, yb = Yb(c), yt = c.H - r2;
            float sinPhi = (r1 - r2) / (yt - yb), cosPhi = Mathf.Sqrt(Mathf.Max(0f, 1f - sinPhi * sinPhi));
            float y1 = yb + r1 * sinPhi, y2 = yt + r2 * sinPhi;
            if (y <= y1) return Mathf.Sqrt(Mathf.Max(0f, r1 * r1 - (y - yb) * (y - yb)));
            if (y >= y2) return Mathf.Sqrt(Mathf.Max(0f, r2 * r2 - (y - yt) * (y - yt)));
            return Mathf.Lerp(r1 * cosPhi, r2 * cosPhi, (y - y1) / (y2 - y1));
        }

        public static CapsuleParts Capsule(int v, Transform parent)
        {
            v = Mathf.Clamp(v, 0, Capsules.Length - 1);
            var c = Capsules[v];
            float R = c.R, H = c.H, yb = Yb(c), cell = R / 40f, t = R * 0.06f;
            var parts = new CapsuleParts { hingeY = yb };
            var root = new GameObject("Capsule_" + c.name).transform;
            root.SetParent(parent, false);
            parts.root = root;

            // ---------------------------------------------------------------- one petal (sector round +Z)
            float half = 180f / c.petals;
            var petal = new Sdf(cell);
            Vector3 a = new Vector3(0f, yb, 0f), b = new Vector3(0f, H - R * c.top, 0f);
            petal.Rod(White, a, b, R, R * c.top);
            petal.CutRod(a, b, R - t, R * c.top - t, 0f, Shade);
            petal.Torus(Bronze, new Vector3(0f, yb + R * 0.015f, 0f), R - t * 0.5f, t * 0.62f, default, t * 0.3f);    // bronze rim
            petal.CutBox(new Vector3(0f, yb - R, 0f), new Vector3(R * 4f, R * 2f, R * 4f), 0f, default, 0f, Bronze);
            // keep one sector (the cuts come after every solid part, so each petal only keeps its share)
            float gap = R * 0.012f, S = R * 3f;
            float ar = half * Mathf.Deg2Rad;
            var n1 = new Vector3(Mathf.Cos(ar), 0f, -Mathf.Sin(ar));
            var n2 = new Vector3(-Mathf.Cos(ar), 0f, -Mathf.Sin(ar));
            petal.CutBox(n1 * (S + gap), new Vector3(S * 2f, H * 3f, R * 5f), 0f, new Vector3(0f, half, 0f), 0f, White);
            petal.CutBox(n2 * (S + gap), new Vector3(S * 2f, H * 3f, R * 5f), 0f, new Vector3(0f, 180f - half, 0f), 0f, White);
            // bands and panel lines (painted / carved round the whole cone: each petal keeps its share)
            float y0 = yb + (H - yb) * 0.18f;
            petal.PaintCyl(Orange, new Vector3(0f, y0, 0f), R * 1.3f, (H - yb) * (v == 0 ? 0.12f : 0.07f));
            if (v > 0) petal.PaintCyl(Orange, new Vector3(0f, y0 + (H - yb) * 0.11f, 0f), R * 1.3f, (H - yb) * 0.025f);
            if (v > 0)
                foreach (float f in v == 1 ? new[] { 0.5f, 0.78f } : new[] { 0.42f, 0.62f, 0.82f })
                {
                    float y = yb + (H - yb) * f;
                    petal.CutTorus(new Vector3(0f, y, 0f), SkinRadius(c, y), R * 0.014f, default, R * 0.004f, Dark);
                }
            // the mission emblem on every petal
            {
                float y = yb + (H - yb) * (v == 0 ? 0.48f : 0.36f);
                float r = SkinRadius(c, y);
                float slope = (SkinRadius(c, y - 0.05f) - SkinRadius(c, y + 0.05f)) / 0.1f;
                SdfEmblem(petal, new Vector3(0f, y, r), R * (v == 0 ? 0.2f : 0.15f), new Vector3(0f, slope, 1f).normalized);
            }
            if (v == 2)
            {
                // sensor window and a cyan stripe near the top
                float y = yb + (H - yb) * 0.7f;
                petal.CutBall(new Vector3(0f, y, SkinRadius(c, y)), R * 0.06f, R * 0.01f, Dark);
                petal.Ball(Lens, new Vector3(0f, y, SkinRadius(c, y) - R * 0.03f), R * 0.045f);
                petal.PaintCyl(Screen, new Vector3(0f, yb + (H - yb) * 0.9f, 0f), R * 1.3f, (H - yb) * 0.012f);
            }

            parts.petals = new Transform[c.petals];
            parts.petalYaw = new Quaternion[c.petals];
            for (int i = 0; i < c.petals; i++)
            {
                var yaw = Quaternion.Euler(0f, i * 360f / c.petals, 0f);
                var pivot = new GameObject("Petal" + i).transform;
                pivot.SetParent(root, false);
                pivot.localPosition = yaw * new Vector3(0f, yb, R - t * 0.5f);
                pivot.localRotation = yaw;
                var mesh = petal.Build("Sdf_CapsulePetal", pivot, "capsule_petal_" + v);
                mesh.transform.localPosition = -new Vector3(0f, yb, R - t * 0.5f);
                parts.petals[i] = pivot;
                parts.petalYaw[i] = yaw;
            }

            // ---------------------------------------------------------------- frame, legs, retro-rockets
            var frame = new Sdf(cell);
            frame.Cyl(Dark, new Vector3(0f, yb * 0.55f, 0f), R * 1.01f, yb * 0.9f, R * 0.03f);
            frame.CutCyl(new Vector3(0f, yb * 0.55f, 0f), R * 0.86f, yb * 2f, 0f, default, 0f, Shade);
            frame.Torus(Steel, new Vector3(0f, yb * 0.98f, 0f), R * 0.99f, R * 0.035f, default, R * 0.02f);
            if (v == 2) frame.Torus(Steel, new Vector3(0f, yb * 0.2f, 0f), R * 1.0f, R * 0.03f, default, R * 0.02f);
            parts.nozzles = new Vector3[c.legs];
            for (int i = 0; i < c.legs; i++)
            {
                float ang = (i + 0.25f) * 360f / c.legs;
                var q = Quaternion.Euler(0f, ang, 0f);
                Vector3 top = q * new Vector3(0f, yb * 0.7f, R * 0.98f), foot = q * new Vector3(0f, R * 0.035f, R * 1.45f);
                Vector3 knee = Vector3.Lerp(top, foot, 0.45f) + Vector3.up * R * 0.06f;
                frame.Rod(Steel, top, knee, R * 0.05f, R * 0.045f, R * 0.02f);
                frame.Rod(White, knee, foot, R * 0.04f, R * 0.035f, R * 0.01f);
                frame.Rod(Orange, Vector3.Lerp(top, knee, 0.25f), Vector3.Lerp(top, knee, 0.75f), R * 0.07f, R * 0.065f, R * 0.01f);   // damper
                frame.Cyl(Bronze, foot, R * 0.13f, R * 0.05f, R * 0.02f, default, R * 0.02f);
                // retro-rocket bell between this leg and the next
                var qn = Quaternion.Euler(0f, ang + 180f / c.legs, 0f);
                Vector3 n0 = qn * new Vector3(0f, yb * 0.55f, R * 1.0f), n1b = qn * new Vector3(0f, yb * 0.05f, R * 1.08f);
                frame.Rod(Bronze, n0, n1b, R * 0.05f, R * (v == 2 ? 0.11f : 0.085f), R * 0.02f);
                frame.CutRod(n0 + (n1b - n0) * 0.35f, n1b + (n1b - n0) * 0.2f, R * 0.035f, R * (v == 2 ? 0.09f : 0.068f), 0f, Rubber);
                parts.nozzles[i] = n1b;
            }
            if (v == 2)
                for (int i = 0; i < c.legs; i++)
                {
                    var q = Quaternion.Euler(0f, (i + 0.75f) * 360f / c.legs, 0f);
                    frame.Ball(Screen, q * new Vector3(0f, yb * 0.6f, R * 1.01f), R * 0.035f);
                }
            var fr = frame.Build("Sdf_CapsuleFrame", root, "capsule_frame_" + v);
            parts.frame = fr.transform;

            // ---------------------------------------------------------------- heat shield (dropped in flight)
            var shield = new Sdf(cell);
            shield.Ellipsoid(Rubber, new Vector3(0f, yb * 0.1f, 0f), new Vector3(R * 1.06f, R * 0.24f, R * 1.06f));
            shield.CutBox(new Vector3(0f, yb * 0.1f + R, 0f), new Vector3(R * 4f, R * 2f, R * 4f), 0f, default, 0f, Bronze);
            shield.PaintCyl(Bronze, new Vector3(0f, yb * 0.1f, 0f), R * 1.2f, R * 0.06f);
            shield.Torus(Bronze, new Vector3(0f, yb * 0.1f, 0f), R * 1.04f, R * 0.04f, default, R * 0.02f);
            var sh = shield.Build("Sdf_CapsuleShield", root, "capsule_shield_" + v);
            parts.shield = sh.transform;
            return parts;
        }
    }
}
