using UnityEngine;

namespace MarsBloom
{
    /// The higher models of the hand tools, each its own sculpture (like the bubble launcher's wand, pistol and
    /// rotary guns): the mining laser Mk I to Mk V and the atmospheric vacuum's three turbines. Same family look
    /// (white mission plastic, orange bands, bronze fittings), but every model is a different machine, not a bigger
    /// copy of the last one.
    public static partial class Toy
    {
        static readonly Vector3 R90 = new Vector3(90f, 0f, 0f);
        static readonly Color Soot = new Color(0.3f, 0.27f, 0.25f), HeatBlue = new Color(0.42f, 0.47f, 0.66f),
                              Tape = new Color(0.86f, 0.74f, 0.32f), Frost = new Color(0.86f, 0.93f, 1f);
        /// The beam's colour per laser model (index = model 1-5): red, orange, yellow, white, blue-white.
        static readonly Color[] LaserTint =
        {
            new Color(1f, 0.25f, 0.18f), new Color(1f, 0.25f, 0.18f), new Color(1f, 0.5f, 0.15f), new Color(1f, 0.8f, 0.25f),
            new Color(1f, 0.95f, 0.75f), new Color(0.5f, 0.75f, 1f),
        };

        /// Bronze muzzle with the lens sunk in it, glowing the beam's colour. Returns the point in front of the lens.
        static Vector3 SdfMuzzle(Sdf s, float y, float z, float r, float lensR, Material glow)
        {
            s.Cyl(Bronze, new Vector3(0f, y, z), r, 0.024f, 0.007f, R90, 0.008f);
            s.CutCyl(new Vector3(0f, y, z + 0.018f), lensR, 0.024f, 0.003f, R90, 0f, Dark);
            s.Cyl(glow, new Vector3(0f, y, z + 0.004f), lensR * 0.95f, 0.006f, 0.002f, R90);
            return new Vector3(0f, y, z + 0.02f);
        }

        /// Steel frame and rubber pad of a shoulder stock behind the body (ends at z).
        static void SdfStock(Sdf s, float zFrom, float z, float pad)
        {
            s.Rod(Steel, new Vector3(0f, 0.03f, zFrom), new Vector3(0f, 0.02f, z + 0.015f), 0.011f, 0.011f, 0.008f);
            s.Rod(Steel, new Vector3(0f, -0.05f, zFrom), new Vector3(0f, -0.085f, z + 0.015f), 0.011f, 0.011f, 0.008f);
            s.Box(Rubber, new Vector3(0f, -0.03f, z), new Vector3(0.052f, pad, 0.032f), 0.013f, default, 0.012f);
            for (int i = 0; i < 3; i++) s.CutBox(new Vector3(0f, -0.03f - pad * 0.3f + i * pad * 0.3f, z - 0.017f), new Vector3(0.06f, 0.006f, 0.006f), 0.002f, default, 0.002f, Dark);
        }

        /// The mining laser, model 1 to 5:
        /// Mk I, the hand cutter: compact body, short barrel with one glowing coil, a battery under it.
        /// Mk II, the drill: longer barrel in a perforated cooling sleeve (the coil glows through the holes), sight on
        /// a rail, battery box on the side, foregrip.
        /// Mk III, the melter: heavy barrel with two glowing grooves, a three-prong focusing crown, a frosted coolant
        /// canister on top piped into the barrel.
        /// Mk IV, the thermal lance: long barrel through a stack of radiator discs, white-hot coils, flared muzzle,
        /// carry handle, shoulder stock.
        /// Mk V, the plasma lance: a plasma chamber (a white sphere with a glowing window), the barrel through three
        /// magnetic rings, four prongs at the muzzle, twin argon tanks, stock and hazard stripes.
        static Vector3 SdfLaser(Transform t, int v)
        {
            v = Mathf.Clamp(v, 1, 5);
            var glow = Glow(LaserTint[v], 3f);
            var s = new Sdf(v >= 4 ? 0.0034f : 0.003f);
            const float ay = 0.012f;
            Vector3 tip;
            if (v == 1)
            {
                s.Box(White, new Vector3(0f, 0f, -0.01f), new Vector3(0.11f, 0.12f, 0.26f), 0.045f);
                s.Box(Orange, new Vector3(0f, -0.004f, -0.01f), new Vector3(0.114f, 0.032f, 0.2f), 0.012f, default, 0.004f);
                s.Cyl(Bronze, new Vector3(0f, 0f, -0.145f), 0.045f, 0.03f, 0.012f, R90, 0.015f);
                s.Rod(Bronze, new Vector3(0f, ay, 0.1f), new Vector3(0f, ay, 0.2f), 0.036f, 0.033f, 0.015f);
                s.Torus(glow, new Vector3(0f, ay, 0.15f), 0.035f, 0.0055f, R90, 0.002f);
                tip = SdfMuzzle(s, ay, 0.205f, 0.043f, 0.026f, glow);
                for (int i = 0; i < 3; i++) s.Box(Bronze, new Vector3(0f, 0.068f, -0.07f + i * 0.04f), new Vector3(0.07f, 0.024f, 0.012f), 0.004f, default, 0.006f);
                // the battery under the front, its lead into the body
                s.Rod(Orange, new Vector3(0f, -0.072f, 0f), new Vector3(0f, -0.072f, 0.11f), 0.022f, 0.022f, 0.01f);
                foreach (float z in new[] { 0.015f, 0.095f }) s.Torus(Bronze, new Vector3(0f, -0.072f, z), 0.023f, 0.005f, R90, 0.003f);
                s.Path(Rubber, Curve(new Vector3(0f, -0.072f, 0.125f), new Vector3(0f, -0.065f, 0.15f), new Vector3(0f, -0.035f, 0.15f), new Vector3(0f, -0.02f, 0.12f), 6), 0.006f, 0.006f, 0.003f);
                SdfGrip(s, Orange, -0.06f, -0.07f);
                for (int i = 0; i < 3; i++) s.CutBox(new Vector3(-0.056f, -0.03f, -0.09f + i * 0.03f), new Vector3(0.012f, 0.03f, 0.012f), 0.004f, default, 0.002f, Dark);
                s.Ball(Green, new Vector3(-0.022f, 0.061f, -0.11f), 0.008f, 0.002f);
                s.Ball(Amber, new Vector3(0f, 0.061f, -0.11f), 0.008f, 0.002f);
                SdfEmblem(s, new Vector3(-0.056f, 0.012f, 0.045f), 0.017f, Vector3.left);
                // story: repair tape round the battery, a scratch down the right side
                s.PaintCyl(Matte(Tape, 0.3f), new Vector3(0f, -0.072f, 0.055f), 0.024f, 0.016f, R90);
                s.CutBox(new Vector3(0.056f, 0.025f, -0.02f), new Vector3(0.008f, 0.004f, 0.06f), 0.002f, new Vector3(22f, 0f, 0f), 0.002f, Shade);
            }
            else if (v == 2)
            {
                s.Box(White, new Vector3(0f, 0f, -0.03f), new Vector3(0.12f, 0.13f, 0.3f), 0.05f);
                s.Box(Orange, new Vector3(0f, -0.006f, -0.03f), new Vector3(0.124f, 0.034f, 0.24f), 0.012f, default, 0.004f);
                s.Cyl(Bronze, new Vector3(0f, 0f, -0.185f), 0.05f, 0.032f, 0.012f, R90, 0.015f);
                // inner barrel, the perforated cooling sleeve round it (the coil glows through the holes)
                s.Rod(Steel, new Vector3(0f, ay, 0.1f), new Vector3(0f, ay, 0.33f), 0.03f, 0.028f, 0.012f);
                s.Rod(Shade, new Vector3(0f, ay, 0.135f), new Vector3(0f, ay, 0.29f), 0.046f, 0.046f, 0.01f);
                for (int ring = 0; ring < 4; ring++)
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (k * 60f + ring * 30f) * Mathf.Deg2Rad;
                        s.CutBall(new Vector3(Mathf.Cos(a) * 0.047f, ay + Mathf.Sin(a) * 0.047f, 0.155f + ring * 0.04f), 0.011f, 0.002f, glow);
                    }
                foreach (float z in new[] { 0.135f, 0.29f }) s.Torus(Bronze, new Vector3(0f, ay, z), 0.048f, 0.007f, R90, 0.004f);
                tip = SdfMuzzle(s, ay, 0.335f, 0.04f, 0.024f, glow);
                // rail and reflex sight on top
                s.Box(Bronze, new Vector3(0f, 0.075f, -0.03f), new Vector3(0.03f, 0.02f, 0.2f), 0.006f, default, 0.008f);
                s.Box(White, new Vector3(0f, 0.095f, 0.03f), new Vector3(0.03f, 0.03f, 0.07f), 0.012f, default, 0.006f);
                s.Ball(Lens, new Vector3(0f, 0.098f, 0.068f), 0.013f, 0.002f);
                // battery box on the right, ribbed, its charge lamp
                s.Box(Orange, new Vector3(0.075f, -0.025f, -0.03f), new Vector3(0.04f, 0.07f, 0.15f), 0.014f, default, 0.01f);
                for (int i = 0; i < 3; i++) s.CutBox(new Vector3(0.096f, -0.025f, -0.08f + i * 0.05f), new Vector3(0.006f, 0.05f, 0.006f), 0.002f, default, 0.001f, Dark);
                s.Ball(Green, new Vector3(0.095f, 0.002f, 0.035f), 0.007f, 0.002f);
                // foregrip with finger grooves, pistol grip
                s.Rod(Rubber, new Vector3(0f, -0.055f, 0.15f), new Vector3(0f, -0.17f, 0.165f), 0.022f, 0.02f, 0.012f);
                for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.1f - i * 0.025f, 0.156f + i * 0.004f), 0.021f, 0.004f, default, 0.002f, Dark);
                SdfGrip(s, Orange, -0.065f, -0.1f);
                SdfEmblem(s, new Vector3(-0.061f, 0.005f, 0.02f), 0.018f, Vector3.left);
                s.Ball(Green, new Vector3(-0.025f, 0.066f, -0.15f), 0.008f, 0.002f);
                s.Ball(Amber, new Vector3(0f, 0.066f, -0.15f), 0.008f, 0.002f);
                // story: soot round the muzzle, a chipped corner at the front of the body
                s.PaintCyl(Matte(Soot, 0.2f), new Vector3(0f, ay, 0.344f), 0.05f, 0.012f, R90);
                s.CutBall(new Vector3(0.06f, 0.065f, 0.12f), 0.013f, 0.003f, Shade);
            }
            else if (v == 3)
            {
                s.Box(White, new Vector3(0f, 0f, -0.04f), new Vector3(0.13f, 0.14f, 0.32f), 0.055f);
                s.Box(Orange, new Vector3(0f, -0.008f, -0.04f), new Vector3(0.134f, 0.036f, 0.26f), 0.012f, default, 0.004f);
                s.Cyl(Bronze, new Vector3(0f, 0f, -0.205f), 0.055f, 0.034f, 0.012f, R90, 0.015f);
                // heavy barrel, two glowing grooves
                s.Rod(Bronze, new Vector3(0f, ay, 0.1f), new Vector3(0f, ay, 0.33f), 0.042f, 0.038f, 0.016f);
                foreach (float z in new[] { 0.17f, 0.24f }) s.CutTorus(new Vector3(0f, ay, z), 0.041f, 0.009f, R90, 0.002f, glow);
                tip = SdfMuzzle(s, ay, 0.335f, 0.048f, 0.03f, glow);
                // the focusing crown: three prongs leaning in ahead of the lens, sooty at their ends
                for (int i = 0; i < 3; i++)
                {
                    float a = (90f + i * 120f) * Mathf.Deg2Rad;
                    Vector3 b0 = new Vector3(Mathf.Cos(a) * 0.05f, ay + Mathf.Sin(a) * 0.05f, 0.335f);
                    Vector3 b1 = new Vector3(Mathf.Cos(a) * 0.024f, ay + Mathf.Sin(a) * 0.024f, 0.41f);
                    s.Rod(Steel, b0, b1, 0.009f, 0.006f, 0.006f);
                    s.PaintBall(Matte(Soot, 0.2f), b1, 0.012f);
                }
                tip = new Vector3(0f, ay, 0.42f);
                // the coolant canister on top, frosted at the back, its valve and the hose into the barrel
                Vector3 cb = new Vector3(0f, 0.105f, -0.12f), cf = new Vector3(0f, 0.105f, 0.06f);
                s.Rod(White, cb, cf, 0.036f, 0.036f, 0.012f);
                foreach (float z in new[] { -0.08f, 0.02f }) s.Box(Bronze, new Vector3(0f, 0.075f, z), new Vector3(0.04f, 0.03f, 0.025f), 0.008f, default, 0.012f);
                foreach (float z in new[] { -0.03f, 0.03f }) s.PaintCyl(Matte(SoapBlue, 0.5f), new Vector3(0f, 0.105f, z), 0.038f, 0.016f, R90);
                s.Cyl(Bronze, new Vector3(0f, 0.105f, 0.104f), 0.014f, 0.02f, 0.004f, R90, 0.006f);
                s.Path(Rubber, Curve(new Vector3(0f, 0.105f, 0.114f), new Vector3(0f, 0.11f, 0.17f), new Vector3(0f, 0.08f, 0.2f), new Vector3(0f, 0.05f, 0.21f), 8), 0.008f, 0.008f, 0.004f);
                s.PaintBall(Matte(Frost, 0.7f), cb + new Vector3(0f, 0.022f, -0.02f), 0.032f);
                // vents both sides, foregrip, pistol grip, emblem, lamps
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < 4; i++)
                        s.CutBox(new Vector3(side * 0.066f, -0.035f, -0.15f + i * 0.035f), new Vector3(0.012f, 0.032f, 0.012f), 0.004f, default, 0.002f, Dark);
                s.Rod(Rubber, new Vector3(0f, -0.065f, 0.17f), new Vector3(0f, -0.19f, 0.185f), 0.024f, 0.022f, 0.014f);
                for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.115f - i * 0.026f, 0.177f + i * 0.004f), 0.023f, 0.0045f, default, 0.002f, Dark);
                SdfGrip(s, Orange, -0.07f, -0.11f);
                SdfEmblem(s, new Vector3(-0.066f, 0.025f, 0.03f), 0.02f, Vector3.left);
                for (int i = 0; i < 3; i++) s.Ball(i == 2 ? Amber : Green, new Vector3(0.04f, 0.071f, -0.17f + i * 0.022f), 0.008f, 0.002f);
            }
            else if (v == 4)
            {
                s.Box(White, new Vector3(0f, 0f, -0.06f), new Vector3(0.13f, 0.14f, 0.3f), 0.05f);
                s.Box(Orange, new Vector3(0f, -0.008f, -0.06f), new Vector3(0.134f, 0.036f, 0.24f), 0.012f, default, 0.004f);
                SdfStock(s, -0.2f, -0.35f, 0.15f);
                // the long barrel through its stack of radiator discs (blued by the heat at the front)
                s.Rod(Steel, new Vector3(0f, ay, 0.08f), new Vector3(0f, ay, 0.44f), 0.032f, 0.028f, 0.014f);
                for (int i = 0; i < 9; i++) s.Cyl(Bronze, new Vector3(0f, ay, 0.12f + i * 0.022f), 0.062f, 0.008f, 0.003f, R90, 0.004f);
                s.PaintCyl(Matte(HeatBlue, 0.7f, 0.8f), new Vector3(0f, ay, 0.29f), 0.07f, 0.05f, R90);
                foreach (float z in new[] { 0.33f, 0.37f }) s.Torus(glow, new Vector3(0f, ay, z), 0.032f, 0.007f, R90, 0.003f);
                s.Rod(Bronze, new Vector3(0f, ay, 0.4f), new Vector3(0f, ay, 0.455f), 0.034f, 0.05f, 0.012f);
                tip = SdfMuzzle(s, ay, 0.465f, 0.054f, 0.035f, glow);
                // carry handle (yellow tape where the hand goes), the battery pack on the left
                s.Path(Steel, new[] { new Vector3(0f, 0.07f, -0.16f), new Vector3(0f, 0.135f, -0.13f), new Vector3(0f, 0.135f, 0f), new Vector3(0f, 0.07f, 0.03f) }, 0.011f, 0.011f, 0.007f);
                s.PaintCyl(Matte(Tape, 0.3f), new Vector3(0f, 0.135f, -0.065f), 0.015f, 0.05f, R90);
                s.Box(Orange, new Vector3(-0.08f, -0.02f, -0.06f), new Vector3(0.04f, 0.085f, 0.17f), 0.014f, default, 0.012f);
                for (int i = 0; i < 4; i++) s.CutBox(new Vector3(-0.101f, -0.02f, -0.12f + i * 0.04f), new Vector3(0.006f, 0.06f, 0.006f), 0.002f, default, 0.001f, Dark);
                s.Ball(Green, new Vector3(-0.1f, 0.02f, 0.02f), 0.007f, 0.002f);
                // foregrip just behind the radiator, pistol grip, emblem, lamps
                s.Rod(Rubber, new Vector3(0f, -0.06f, 0.09f), new Vector3(0f, -0.18f, 0.1f), 0.023f, 0.021f, 0.013f);
                for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.105f - i * 0.025f, 0.094f), 0.022f, 0.0045f, default, 0.002f, Dark);
                SdfGrip(s, Orange, -0.07f, -0.12f);
                SdfEmblem(s, new Vector3(0.066f, 0.0f, -0.03f), 0.02f, Vector3.right);
                for (int i = 0; i < 3; i++) s.Ball(i == 2 ? Amber : Green, new Vector3(0.042f, 0.071f, -0.19f + i * 0.022f), 0.008f, 0.002f);
            }
            else
            {
                s.Box(White, new Vector3(0f, 0f, -0.07f), new Vector3(0.14f, 0.15f, 0.32f), 0.055f);
                s.Box(Orange, new Vector3(0f, -0.01f, -0.07f), new Vector3(0.144f, 0.036f, 0.26f), 0.012f, default, 0.004f);
                SdfStock(s, -0.22f, -0.37f, 0.17f);
                // the plasma chamber: a white sphere, a bronze belt, a window on the top-left where the plasma glows
                Vector3 ch = new Vector3(0f, ay, 0.12f);
                s.Ball(White, ch, 0.075f, 0.02f);
                s.Torus(Bronze, ch, 0.076f, 0.008f, default, 0.004f);
                Vector3 wdir = new Vector3(-0.707f, 0.707f, 0f);
                s.CutCyl(ch + wdir * 0.075f, 0.034f, 0.05f, 0.006f, new Vector3(0f, 0f, 45f), 0.004f, glow);
                s.Ball(glow, ch, 0.056f);
                s.Torus(Bronze, ch + wdir * 0.066f, 0.036f, 0.005f, new Vector3(0f, 0f, 45f), 0.003f);
                // the barrel through three magnetic rings, a glowing rim inside each
                s.Rod(Steel, new Vector3(0f, ay, 0.18f), new Vector3(0f, ay, 0.5f), 0.03f, 0.027f, 0.014f);
                for (int i = 0; i < 3; i++)
                {
                    float z = 0.25f + i * 0.08f;
                    s.Torus(Bronze, new Vector3(0f, ay, z), 0.054f, 0.016f, R90, 0.006f);
                    s.Torus(glow, new Vector3(0f, ay, z), 0.038f, 0.006f, R90, 0.002f);
                }
                SdfMuzzle(s, ay, 0.51f, 0.044f, 0.028f, glow);
                for (int i = 0; i < 4; i++)
                {
                    float a = (45f + i * 90f) * Mathf.Deg2Rad;
                    Vector3 b0 = new Vector3(Mathf.Cos(a) * 0.045f, ay + Mathf.Sin(a) * 0.045f, 0.51f);
                    Vector3 b1 = new Vector3(Mathf.Cos(a) * 0.03f, ay + Mathf.Sin(a) * 0.03f, 0.6f);
                    s.Rod(Bronze, b0, b1, 0.009f, 0.006f, 0.006f);
                    s.Ball(glow, b1, 0.007f, 0.002f);
                }
                tip = new Vector3(0f, ay, 0.62f);
                // twin argon tanks along the sides, violet bands, hoses into the chamber
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * 0.1f;
                    Vector3 back = new Vector3(x, 0.01f, -0.2f), front = new Vector3(x, 0.01f, 0.0f);
                    s.Rod(White, back, front, 0.03f, 0.03f, 0.01f);
                    foreach (float z in new[] { -0.15f, -0.04f }) s.Box(Bronze, new Vector3(side * 0.075f, 0.01f, z), new Vector3(0.03f, 0.035f, 0.024f), 0.008f, default, 0.01f);
                    foreach (float z in new[] { -0.13f, -0.08f }) s.PaintCyl(Matte(N2Violet, 0.5f), new Vector3(x, 0.01f, z), 0.032f, 0.016f, R90);
                    s.Cyl(Bronze, front + new Vector3(0f, 0f, 0.036f), 0.012f, 0.02f, 0.004f, R90, 0.005f);
                    s.Path(Rubber, Curve(front + new Vector3(0f, 0f, 0.046f), new Vector3(x, 0.02f, 0.07f), new Vector3(x * 0.8f, 0.03f, 0.1f), new Vector3(x * 0.55f, 0.03f, 0.12f), 8), 0.008f, 0.008f, 0.004f);
                }
                // hazard stripes on the top-left of the body, carry handle, grips, emblem, lamps
                for (int i = 0; i < 7; i++)
                    s.PaintBox(i % 2 == 0 ? Orange : Matte(Soot, 0.3f), new Vector3(-0.05f, 0.075f, -0.19f + i * 0.02f), new Vector3(0.05f, 0.02f, 0.014f), new Vector3(0f, 35f, 0f));
                s.Path(Steel, new[] { new Vector3(0f, 0.075f, -0.17f), new Vector3(0f, 0.14f, -0.14f), new Vector3(0f, 0.14f, -0.01f), new Vector3(0f, 0.075f, 0.02f) }, 0.012f, 0.012f, 0.008f);
                s.Rod(Rubber, new Vector3(0f, -0.07f, 0.17f), new Vector3(0f, -0.2f, 0.185f), 0.025f, 0.023f, 0.014f);
                for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.12f - i * 0.026f, 0.177f + i * 0.004f), 0.024f, 0.0045f, default, 0.002f, Dark);
                SdfGrip(s, Orange, -0.075f, -0.13f);
                SdfEmblem(s, new Vector3(0.071f, 0.045f, -0.12f), 0.018f, Vector3.right);
                for (int i = 0; i < 3; i++) s.Ball(i == 2 ? Glow(LaserTint[5], 3f) : Green, new Vector3(0.045f, 0.076f, -0.2f + i * 0.022f), 0.008f, 0.002f);
                // story: a dent in the chamber, burn marks at the prongs' feet
                s.CutBall(ch + new Vector3(0.6f, 0.6f, 0.53f) * 0.083f, 0.014f, 0.006f, White);
                s.PaintCyl(Matte(Soot, 0.2f), new Vector3(0f, ay, 0.52f), 0.05f, 0.012f, R90);
            }
            s.Build("Sdf_Laser" + v, t, "tool_laser" + v);
            if (v == 3) Dial(t, new Vector3(0f, 0.105f, -0.158f), 0.032f);                          // coolant pressure
            if (v == 5) Dial(t, new Vector3(-0.1f, 0.01f, -0.232f), 0.026f);                        // argon pressure
            return tip;
        }

        /// The atmospheric vacuum's three turbines (the first model is "tool_vacuum"): a fan in the intake that spins
        /// while it sucks (a child named "Fan").
        /// Turbine I: the first vacuum's anatomy, a wider bell, a five-blade fan, one cartridge.
        /// Turbine II: a fatter body, a seven-blade fan behind stator vanes, two cartridges, cooling fins round the tail,
        /// a foregrip.
        /// Turbine III: a jet nacelle in front (eleven blades, a nose spinner), three tanks in a rack, a glowing
        /// exhaust at the back, a shoulder stock.
        static Vector3 SdfVacuumTier(Transform t, int v)
        {
            v = Mathf.Clamp(v, 1, 3);
            float R = v == 1 ? 0.1f : v == 2 ? 0.11f : 0.115f;         // body tube
            float B = v == 1 ? 0.175f : v == 2 ? 0.2f : 0.235f;        // intake
            float z0 = 0.33f, z1 = v == 3 ? 0.56f : 0.52f;             // the bell, from the neck to the lip
            var s = new Sdf(0.0035f);
            s.Rod(White, new Vector3(0f, 0f, -0.12f), new Vector3(0f, 0f, 0.28f), R, R);
            foreach (float z in new[] { -0.02f, 0.2f }) s.Torus(Orange, new Vector3(0f, 0f, z), R + 0.002f, 0.011f, R90, 0.008f);
            if (v == 1) s.Cyl(Bronze, new Vector3(0f, 0f, -0.19f), R * 0.7f, 0.05f, 0.018f, R90, 0.02f);
            if (v >= 2)
                for (int i = 0; i < 12; i++)
                {
                    var q = Quaternion.Euler(0f, 0f, i * 30f + 15f);
                    s.Box(Bronze, new Vector3(0f, 0f, -0.09f) + q * new Vector3(0f, R + 0.01f, 0f), new Vector3(0.008f, 0.03f, 0.07f), 0.003f, q.eulerAngles, 0.004f);
                }
            if (v == 2) s.Cyl(Bronze, new Vector3(0f, 0f, -0.19f), R * 0.75f, 0.05f, 0.018f, R90, 0.02f);
            if (v == 3)
            {
                // the exhaust nozzle at the back, warm inside
                s.Rod(Bronze, new Vector3(0f, 0f, -0.12f), new Vector3(0f, 0f, -0.22f), R * 0.85f, R * 0.62f, 0.02f);
                s.CutBox(new Vector3(0f, 0f, -0.45f), new Vector3(0.5f, 0.5f, 0.4f), 0f, default, 0.008f);
                s.CutRod(new Vector3(0f, 0f, -0.16f), new Vector3(0f, 0f, -0.3f), R * 0.4f, R * 0.5f, 0.004f, Glow(new Color(1f, 0.45f, 0.2f), 1.4f));
            }
            // the neck and the intake (a flared bell, or the jet nacelle), flat at the lip, hollow
            s.Cyl(Bronze, new Vector3(0f, 0f, 0.31f), R * 0.88f, 0.07f, 0.02f, R90, 0.025f);
            if (v == 3) s.Rod(White, new Vector3(0f, 0f, 0.3f), new Vector3(0f, 0f, z1), B, B, 0.03f);
            else s.Rod(Bronze, new Vector3(0f, 0f, z0), new Vector3(0f, 0f, z1), R * 0.8f, B, 0.02f);
            s.CutBox(new Vector3(0f, 0f, z1 + 0.2f), new Vector3(1f, 1f, 0.4f), 0f, default, 0.006f);
            Vector3 ca = new Vector3(0f, 0f, z0 + 0.04f), cbk = new Vector3(0f, 0f, z1);
            float ra = v == 3 ? B - 0.03f : R * 0.55f, rb = B - 0.016f;
            s.CutRod(ca, cbk, ra, rb, 0.006f, Dark);
            float zf = z1 - 0.05f;
            float rin = Mathf.Lerp(ra, rb, (zf - ca.z) / (cbk.z - ca.z));
            // the motor's nose at the back of the intake, stator vanes in front of it (II, III)
            s.Rod(Bronze, new Vector3(0f, 0f, z0 + 0.02f), new Vector3(0f, 0f, zf - 0.03f), R * 0.38f, R * 0.32f, 0.01f);
            if (v >= 2)
                for (int i = 0; i < 6; i++)
                {
                    var q = Quaternion.Euler(0f, 0f, i * 60f);
                    float r0 = R * 0.3f, r1 = Mathf.Lerp(ra, rb, (zf - 0.035f - ca.z) / (cbk.z - ca.z)) + 0.004f;
                    s.Box(Steel, new Vector3(0f, 0f, zf - 0.035f) + q * new Vector3(0f, (r0 + r1) * 0.5f, 0f), new Vector3(0.008f, r1 - r0, 0.018f), 0.003f, q.eulerAngles, 0.003f);
                }
            // the lip: an orange rim and its bolts (one bolt a steel replacement on the first turbine)
            s.Torus(Orange, new Vector3(0f, 0f, z1 - 0.006f), B - 0.002f, 0.013f, R90, 0.006f);
            int nb = v == 3 ? 14 : 10;
            for (int i = 0; i < nb; i++)
            {
                float a = i * Mathf.PI * 2f / nb;
                s.Ball(v == 1 && i == 3 ? Steel : Bronze, new Vector3(Mathf.Cos(a) * (B - 0.002f), Mathf.Sin(a) * (B - 0.002f), z1 + 0.008f), 0.008f, 0.002f);
            }
            if (v == 3)
            {
                foreach (float z in new[] { 0.36f, 0.44f }) s.PaintCyl(Orange, new Vector3(0f, 0f, z), B + 0.01f, 0.025f, R90);
                SdfEmblem(s, new Vector3(-B, 0f, 0.4f), 0.035f, Vector3.left);
                s.CutBall(new Vector3(0.7f, 0.7f, 0f) * (B + 0.009f) + new Vector3(0f, 0f, 0.48f), 0.02f, 0.008f, White);     // a dent
            }
            // the gas cartridges: one on top, two side by side, or three in a rack; saddles, a band, a valve, a hose
            // into the neck
            int nt = v;
            float tr = v == 1 ? 0.05f : v == 2 ? 0.042f : 0.04f;
            for (int i = 0; i < nt; i++)
            {
                float ang = nt == 1 ? 90f : nt == 2 ? 90f + (i == 0 ? 20f : -20f) : 90f + (i - 1) * 50f;
                var dir = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f);
                Vector3 c = dir * (R + tr + 0.002f);
                Vector3 back = c + new Vector3(0f, 0f, -0.14f), front = c + new Vector3(0f, 0f, 0.04f);
                s.Rod(White, back, front, tr, tr);
                var rot = new Vector3(0f, 0f, ang - 90f);
                foreach (float z in new[] { -0.1f, 0.01f })
                    s.Box(Bronze, dir * (R + 0.004f) + new Vector3(0f, 0f, z), new Vector3(0.04f, 0.035f, 0.03f), 0.01f, rot, 0.014f);
                s.PaintCyl(Orange, c + new Vector3(0f, 0f, -0.05f), tr + 0.004f, 0.016f, R90);
                Vector3 valve = front + new Vector3(0f, 0f, tr + 0.01f);
                s.Cyl(Bronze, valve, 0.014f, 0.024f, 0.004f, R90, 0.006f);
                s.Path(Rubber, Curve(valve + new Vector3(0f, 0f, 0.012f), valve + dir * 0.02f + new Vector3(0f, 0f, 0.09f),
                    dir * (R + 0.02f) + new Vector3(0f, 0f, 0.27f), dir * (R * 0.8f) + new Vector3(0f, 0f, 0.32f), 8), 0.01f, 0.01f, 0.005f);
                if (v == 2 && i == 0) s.PaintBall(Matte(Tape, 0.3f), Vector3.Lerp(valve, dir * (R + 0.02f) + new Vector3(0f, 0f, 0.27f), 0.45f) + dir * 0.02f, 0.016f);
            }
            // vents on the right, lamps, the emblem on the left, the grip (a foregrip from II, a stock on III)
            for (int i = -1; i <= 1; i++) s.CutBox(new Vector3(R - 0.002f, i * 0.03f, 0.1f), new Vector3(0.03f, 0.011f, 0.1f), 0.004f, default, 0.003f, Dark);
            s.Ball(Green, new Vector3(R * 0.87f, -0.05f, 0.03f), 0.01f, 0.003f);
            s.Ball(Red, new Vector3(R * 0.87f, -0.05f, 0.06f), 0.01f, 0.003f);
            if (v < 3) SdfEmblem(s, new Vector3(-R, 0f, 0.12f), 0.03f, Vector3.left);
            SdfGrip(s, Orange, -(R - 0.025f), -0.07f);
            if (v >= 2)
            {
                s.Rod(Rubber, new Vector3(0f, -R + 0.01f, 0.19f), new Vector3(0f, -R - 0.11f, 0.21f), 0.024f, 0.022f, 0.014f);
                for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -R - 0.04f - i * 0.025f, 0.197f + i * 0.004f), 0.023f, 0.0045f, default, 0.002f, Dark);
            }
            if (v == 3)
            {
                s.Rod(Steel, new Vector3(0f, -R + 0.01f, -0.13f), new Vector3(0f, -R - 0.05f, -0.25f), 0.012f, 0.012f, 0.008f);
                s.Box(Rubber, new Vector3(0f, -R - 0.05f, -0.265f), new Vector3(0.055f, 0.1f, 0.032f), 0.013f, default, 0.012f);
            }
            s.Build("Sdf_Vacuum" + v, t, "tool_vacuum" + v);
            // the gauges on the cartridges' backs, facing the player
            for (int i = 0; i < nt; i++)
            {
                float ang = nt == 1 ? 90f : nt == 2 ? 90f + (i == 0 ? 20f : -20f) : 90f + (i - 1) * 50f;
                if (nt == 3 && i != 1) continue;
                var dir = new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad), 0f);
                Dial(t, dir * (R + tr + 0.002f) + new Vector3(0f, 0f, -0.14f - tr - 0.002f), tr * 0.9f);
            }

            // the fan: its own fine sculpture, turning on the intake's axis (it spins while the vacuum sucks)
            var fan = Node(t, "Fan", new Vector3(0f, 0f, zf));
            var fs = new Sdf(0.002f);
            int blades = v == 1 ? 5 : v == 2 ? 7 : 11;
            float hub = R * 0.32f, fr = rin - 0.01f, chord = v == 3 ? 0.04f : 0.05f;
            fs.Cyl(Bronze, Vector3.zero, hub, 0.03f, 0.008f, R90);
            fs.Rod(v == 3 ? Orange : Bronze, new Vector3(0f, 0f, 0.012f), new Vector3(0f, 0f, 0.04f), hub * 0.9f, 0.006f, 0.006f);
            for (int i = 0; i < blades; i++)
            {
                var q = Quaternion.Euler(0f, 0f, i * 360f / blades) * Quaternion.Euler(32f, 0f, 0f);
                var qa = Quaternion.Euler(0f, 0f, i * 360f / blades);
                fs.Box(i == 0 && v == 2 ? Orange : Steel, qa * new Vector3((hub + fr) * 0.5f, 0f, 0f), new Vector3(fr - hub + 0.01f, chord, 0.006f), 0.0025f, q.eulerAngles, 0.004f);
            }
            fs.Build("Sdf_VacuumFan" + v, fan, "tool_vacfan" + v);
            return new Vector3(0f, 0f, z1 + 0.03f);
        }
    }
}
