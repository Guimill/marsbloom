using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Sculpted (signed-distance) versions of the hand-built models: the parts melt into each other (forged head into
    /// the shaft, saddles into the boiler, grip into the body), grooves and recesses are carved, colours are painted on
    /// the surface. Screens sit flat in recesses or follow the curve they are painted on; dials are seated along the
    /// surface normal.
    public static partial class Toy
    {
        static readonly Color SoapBlue = new Color(0.55f, 0.85f, 1f);

        /// Pistol grip leaning back under (0, y, z), melted into the body: finger scallops, bronze butt, trigger, guard.
        static void SdfGrip(Sdf s, Material m, float y, float z)
        {
            Vector3 top = new Vector3(0f, y + 0.02f, z), bot = new Vector3(0f, y - 0.15f, z - 0.045f);
            s.Rod(m, top, bot, 0.033f, 0.03f, 0.025f);
            for (int i = 0; i < 3; i++) s.CutBall(Vector3.Lerp(top, bot, 0.3f + i * 0.22f) + new Vector3(0f, 0f, 0.032f), 0.014f, 0.005f, Rubber);
            s.Ball(Bronze, bot + new Vector3(0f, -0.012f, -0.004f), 0.03f, 0.012f);
            s.Rod(Orange, new Vector3(0f, y - 0.02f, z + 0.065f), new Vector3(0f, y - 0.055f, z + 0.075f), 0.008f, 0.007f, 0.004f);
            s.Path(Bronze, new[] { new Vector3(0f, y + 0.005f, z + 0.035f), new Vector3(0f, y - 0.085f, z + 0.055f), new Vector3(0f, y - 0.075f, z + 0.12f),
                                   new Vector3(0f, y + 0.008f, z + 0.125f) }, 0.006f, 0.006f, 0.004f);
        }

        /// Painted mission emblem (orange disc, white ring, orange core) on whatever surface is at c, facing `axis`.
        static void SdfEmblem(Sdf s, Vector3 c, float r, Vector3 axis)
        {
            var rot = Quaternion.FromToRotation(Vector3.up, axis).eulerAngles;
            s.PaintCyl(Orange, c, r, r * 1.2f, rot);
            s.PaintCyl(White, c, r * 0.68f, r * 1.2f, rot);
            s.PaintCyl(Orange, c, r * 0.4f, r * 1.2f, rot);
        }

        static readonly Color O2Blue = new Color(0.3f, 0.6f, 1f), N2Violet = new Color(0.62f, 0.38f, 1f);

        /// The UN's terraforming cannon, variant 1-3 (4, 6 or 8 barrels, the tanks a little bigger each time): a heavy
        /// rotary bubble gun. White receiver with its moulded orange band, rubber shoulder pad, pistol grip, foregrip
        /// and a carry handle over the top; the oxygen tank (blue bands) on the left and the nitrogen tank (violet
        /// bands) on the right, each on its saddles with a valve, a handwheel and a hose into the drive motor; the
        /// barrel cluster in front is its own sculpture ("Barrels", turning on the gun's axis when it fires): flared
        /// bubble nozzles held by two bronze clamp discs. Returns the nozzle point at the top of the cluster.
        static Vector3 SdfBubbleCannon(Transform t, int v)
        {
            int n = v == 1 ? 4 : v == 2 ? 6 : 8;
            float tankR = v == 1 ? 0.04f : v == 2 ? 0.045f : 0.05f;
            float rb = n == 4 ? 0.046f : n == 6 ? 0.056f : 0.066f;        // radius of the barrel circle
            const float ay = 0.02f, az = 0.25f;                           // the barrels' axis
            var s = new Sdf(0.0045f);
            // receiver, moulded orange band, rubber shoulder pad at the back
            s.Box(White, new Vector3(0f, 0f, -0.02f), new Vector3(0.16f, 0.15f, 0.42f), 0.055f);
            s.Box(Orange, new Vector3(0f, -0.012f, -0.02f), new Vector3(0.164f, 0.034f, 0.4f), 0.014f, default, 0.004f);
            s.Box(Rubber, new Vector3(0f, -0.005f, -0.27f), new Vector3(0.13f, 0.14f, 0.09f), 0.04f, default, 0.02f);
            // the drive motor in front (cooling fins on the biggest one) and the bearing ring the barrels turn in
            s.Cyl(Bronze, new Vector3(0f, ay, 0.215f), rb + 0.036f, 0.07f, 0.02f, new Vector3(90f, 0f, 0f), 0.03f);
            s.Torus(Steel, new Vector3(0f, ay, 0.248f), rb + 0.03f, 0.008f, new Vector3(90f, 0f, 0f), 0.004f);
            if (v == 3)
                for (int i = 0; i < 12; i++)
                {
                    var q = Quaternion.Euler(0f, 0f, i * 30f);
                    s.Box(Bronze, new Vector3(0f, ay, 0.21f) + q * new Vector3(0f, rb + 0.045f, 0f), new Vector3(0.009f, 0.022f, 0.055f), 0.003f, q.eulerAngles, 0.004f);
                }
            // carry handle over the top, foregrip under the front, pistol grip and trigger under the back
            s.Path(Steel, new[] { new Vector3(0f, 0.07f, -0.14f), new Vector3(0f, 0.155f, -0.1f), new Vector3(0f, 0.155f, 0.07f), new Vector3(0f, 0.07f, 0.11f) }, 0.013f, 0.013f, 0.008f);
            s.Rod(Rubber, new Vector3(0f, -0.07f, 0.12f), new Vector3(0f, -0.2f, 0.14f), 0.026f, 0.023f, 0.015f);
            for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.115f - i * 0.03f, 0.127f + i * 0.0045f), 0.025f, 0.0045f, default, 0.002f, Dark);
            SdfGrip(s, Orange, -0.075f, -0.13f);
            // oxygen tank on the left (blue bands), nitrogen tank on the right (violet bands): saddles, valve and
            // handwheel at the front, a hose up into the motor
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (0.08f + tankR);
                var gas = Matte(side < 0 ? O2Blue : N2Violet, 0.5f);
                Vector3 back = new Vector3(x, 0.035f, -0.2f), front = new Vector3(x, 0.035f, 0.1f);
                s.Rod(White, back, front, tankR, tankR, 0.012f);
                foreach (float z in new[] { -0.15f, 0.05f })
                    s.Box(Bronze, new Vector3(side * 0.082f, 0.035f, z), new Vector3(0.03f, 0.045f, 0.026f), 0.008f, default, 0.01f);
                foreach (float z in new[] { -0.12f, -0.04f, 0.04f })
                    s.PaintCyl(gas, new Vector3(x, 0.035f, z), tankR + 0.01f, 0.024f, new Vector3(90f, 0f, 0f));
                Vector3 valve = front + new Vector3(0f, 0f, tankR + 0.012f);
                s.Cyl(Bronze, valve, 0.014f, 0.03f, 0.005f, new Vector3(90f, 0f, 0f), 0.006f);
                s.Torus(Steel, valve + new Vector3(0f, 0f, 0.02f), 0.019f, 0.0045f, new Vector3(90f, 0f, 0f), 0.003f);
                s.Path(Rubber, Curve(valve + new Vector3(0f, 0.01f, 0.01f), new Vector3(x * 0.95f, 0.085f, 0.19f), new Vector3(x * 0.6f, 0.07f, 0.215f),
                    new Vector3(x * 0.35f, 0.045f, 0.215f), 8), 0.009f, 0.009f, 0.005f);
            }
            // vents under the tanks, the mission emblem, status lights (oxygen, ready, nitrogen)
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 4; i++)
                    s.CutBox(new Vector3(side * 0.08f, -0.048f, -0.13f + i * 0.045f), new Vector3(0.012f, 0.028f, 0.016f), 0.004f, default, 0.002f, Dark);
            SdfEmblem(s, new Vector3(-0.081f, -0.045f, 0.08f), 0.017f, Vector3.left);
            s.Ball(Glow(O2Blue, 3f), new Vector3(-0.04f, 0.075f, 0.0f), 0.009f, 0.002f);
            s.Ball(Green, new Vector3(0f, 0.075f, 0.0f), 0.009f, 0.002f);
            s.Ball(Glow(N2Violet, 3f), new Vector3(0.04f, 0.075f, 0.0f), 0.009f, 0.002f);
            s.Build("Sdf_BubbleCannon" + v, t, "tool_bubblegun" + v);
            // the two gauges (oxygen, nitrogen) on top, tilted towards the gunner
            Dial(t, new Vector3(-0.04f, 0.079f, -0.06f), 0.034f, new Vector3(60f, 0f, 0f));
            Dial(t, new Vector3(0.04f, 0.079f, -0.06f), 0.034f, new Vector3(60f, 0f, 0f));

            // the barrel cluster: its own sculpture on the gun's axis, so that it can spin
            var spin = Node(t, "Barrels", new Vector3(0f, ay, az));
            var bs = new Sdf(0.003f);
            bs.Cyl(Steel, new Vector3(0f, 0f, 0.02f), rb * 0.55f, 0.04f, 0.008f, new Vector3(90f, 0f, 0f));
            foreach (float z in new[] { 0.11f, 0.29f })
                bs.Cyl(Bronze, new Vector3(0f, 0f, z), rb + 0.03f, 0.02f, 0.006f, new Vector3(90f, 0f, 0f), 0.004f);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / n;
                var c = new Vector3(Mathf.Cos(a) * rb, Mathf.Sin(a) * rb, 0f);
                bs.Rod(White, c + new Vector3(0f, 0f, 0.01f), c + new Vector3(0f, 0f, 0.36f), 0.017f, 0.016f, 0.004f);
                bs.Rod(Orange, c + new Vector3(0f, 0f, 0.35f), c + new Vector3(0f, 0f, 0.385f), 0.019f, 0.026f, 0.004f);
                bs.CutCyl(c + new Vector3(0f, 0f, 0.39f), 0.0125f, 0.09f, 0f, new Vector3(90f, 0f, 0f), 0.002f, Dark);
            }
            bs.Build("Sdf_BubbleBarrels" + n, spin, "tool_bubblebarrels" + n);
            return new Vector3(0f, ay + rb, az + 0.42f);
        }

        /// The bubble bazooka: a shoulder tube that inflates one giant bubble at a time in its flared bell. White tube with
        /// orange bands, hollow bronze venturi at the back, rubber shoulder pad, pistol grip and foregrip, the reflex
        /// sight on the left, the air cartridge under the left side (one oxygen band, three nitrogen bands) with its
        /// valve and the hose into the bell, a ready light, a row of bolts, the emblem. Returns the centre of the bell.
        static Vector3 SdfBubbleBazooka(Transform t)
        {
            var s = new Sdf(0.004f);
            const float R = 0.072f;
            // tube, rear venturi and front bell (both hollow, cut flat), the bell's bronze lip and its bolts
            s.Rod(White, new Vector3(0f, 0f, -0.22f), new Vector3(0f, 0f, 0.2f), R, R);
            s.Rod(Bronze, new Vector3(0f, 0f, -0.22f), new Vector3(0f, 0f, -0.33f), R * 0.85f, R * 1.25f, 0.02f);
            s.Rod(Orange, new Vector3(0f, 0f, 0.19f), new Vector3(0f, 0f, 0.32f), R * 1.05f, R * 1.75f, 0.03f);
            s.CutBox(new Vector3(0f, 0f, -0.45f), new Vector3(0.4f, 0.4f, 0.2f), 0f, default, 0.01f);
            s.CutRod(new Vector3(0f, 0f, -0.17f), new Vector3(0f, 0f, -0.45f), R * 0.55f, R * 1.1f, 0.006f, Dark);
            s.CutBox(new Vector3(0f, 0f, 0.47f), new Vector3(0.4f, 0.4f, 0.2f), 0f, default, 0.01f);
            s.CutRod(new Vector3(0f, 0f, 0.17f), new Vector3(0f, 0f, 0.41f), R * 0.6f, R * 1.6f, 0.006f, Shade);
            s.Torus(Bronze, new Vector3(0f, 0f, 0.365f), R * 1.62f, 0.011f, new Vector3(90f, 0f, 0f), 0.006f);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f * Mathf.Deg2Rad;
                s.Ball(Steel, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * R * 1.62f + new Vector3(0f, 0f, 0.374f), 0.007f, 0.002f);
            }
            foreach (float z in new[] { -0.16f, -0.01f, 0.13f }) s.PaintCyl(Orange, new Vector3(0f, 0f, z), R + 0.01f, 0.03f, new Vector3(90f, 0f, 0f));
            // rubber shoulder pad under the back, pistol grip and trigger, foregrip with finger grooves
            s.Box(Rubber, new Vector3(0f, -0.07f, -0.15f), new Vector3(0.07f, 0.06f, 0.13f), 0.025f, default, 0.02f);
            SdfGrip(s, Orange, -0.065f, -0.03f);
            s.Rod(Rubber, new Vector3(0f, -0.065f, 0.09f), new Vector3(0f, -0.19f, 0.11f), 0.025f, 0.022f, 0.015f);
            for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.11f - i * 0.028f, 0.097f + i * 0.004f), 0.024f, 0.0045f, default, 0.002f, Dark);
            // reflex sight on the left, on its bronze bridge: dark housing, a lens at each end
            Vector3 sc = new Vector3(-0.085f, 0.07f, 0.01f);
            s.Box(Bronze, new Vector3(-0.05f, 0.055f, 0.01f), new Vector3(0.05f, 0.02f, 0.045f), 0.008f, default, 0.012f);
            s.Box(Dark, sc, new Vector3(0.05f, 0.055f, 0.09f), 0.015f, default, 0.008f);
            foreach (float e in new[] { -1f, 1f })
                s.CutCyl(sc + new Vector3(0f, 0.005f, e * 0.048f), 0.017f, 0.02f, 0f, new Vector3(90f, 0f, 0f), 0.003f, Lens);
            // the air cartridge on its saddles under the left side: one oxygen band, three nitrogen bands, valve, hose
            Vector3 c0 = new Vector3(-0.095f, -0.055f, -0.17f), c1 = new Vector3(-0.095f, -0.055f, 0.05f);
            s.Rod(White, c0, c1, 0.042f, 0.042f, 0.012f);
            foreach (float z in new[] { -0.12f, 0.01f })
                s.Box(Bronze, new Vector3(-0.065f, -0.045f, z), new Vector3(0.03f, 0.03f, 0.025f), 0.008f, default, 0.01f);
            float[] bandZ = { -0.14f, -0.095f, -0.05f, -0.005f };
            for (int i = 0; i < 4; i++)
                s.PaintCyl(Matte(i == 0 ? O2Blue : N2Violet, 0.5f), new Vector3(-0.095f, -0.055f, bandZ[i]), 0.052f, 0.02f, new Vector3(90f, 0f, 0f));
            Vector3 valve = c1 + new Vector3(0f, 0f, 0.054f);
            s.Cyl(Bronze, valve, 0.013f, 0.028f, 0.005f, new Vector3(90f, 0f, 0f), 0.006f);
            s.Torus(Steel, valve + new Vector3(0f, 0f, 0.018f), 0.017f, 0.0042f, new Vector3(90f, 0f, 0f), 0.003f);
            s.Path(Rubber, Curve(valve + new Vector3(0f, 0.008f, 0.01f), new Vector3(-0.1f, -0.03f, 0.14f), new Vector3(-0.08f, -0.02f, 0.19f),
                new Vector3(-0.05f, -0.01f, 0.22f), 8), 0.009f, 0.009f, 0.005f);
            // ready light, a row of bolts and the emblem on the right side
            s.Ball(Green, new Vector3(0.03f, 0.068f, -0.08f), 0.01f, 0.002f);
            s.Ball(Glow(O2Blue, 3f), new Vector3(0.052f, 0.052f, -0.08f), 0.008f, 0.002f);
            for (int i = 0; i < 6; i++) s.Ball(Steel, new Vector3(0.071f, 0.012f, -0.19f + i * 0.03f), 0.006f, 0.002f);
            SdfEmblem(s, new Vector3(0.073f, 0.01f, 0.06f), 0.02f, Vector3.right);
            s.Build("Sdf_BubbleBazooka", t, "tool_bubblebazooka");
            return new Vector3(0f, 0f, 0.32f);
        }

        /// The launcher's first stage, the v1 bubble wand (the bubble wind turbine is this very wand grown giant): the
        /// orange handle with its finger grooves, its bronze pommel and wrist loop, the little soap cartridge clipped on
        /// its side (sight glass, pump button); the white telescopic stick, a bronze collar between its two sections and
        /// a strip of grey tape where it was mended, the soap pipe running up it in two clips; at the top the white neck,
        /// the bronze clamp with the emblem, the slingshot fork bracing the hollow bronze ring, the pores along the ring's
        /// inner edge and two drips of soap hanging under it; the soap film in the ring. Stick along +Y, the ring in the
        /// XY plane (its bubble grows towards +Z). Returns the ring's centre.
        static Vector3 SdfBubbleWand(Transform t)
        {
            var s = new Sdf(0.003f);
            const float R = 0.118f, tube = 0.0085f;
            Vector3 rc = new Vector3(0f, 0.585f, 0f);
            // ---- adds: the handle, its ferrule, the pommel and its wrist loop
            s.Rod(Orange, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.035f, 0f), 0.0185f, 0.0165f);
            s.Cyl(Bronze, new Vector3(0f, 0.04f, 0f), 0.0172f, 0.012f, 0.003f, default, 0.003f);
            s.Ball(Bronze, new Vector3(0f, -0.108f, 0f), 0.021f, 0.006f);
            s.Torus(Bronze, new Vector3(0f, -0.138f, 0f), 0.013f, 0.0035f, new Vector3(0f, 0f, 90f), 0.002f);
            // the soap cartridge clipped on the right of the handle, its pump button on top
            Vector3 cart = new Vector3(0.031f, -0.035f, 0f);
            s.Rod(White, cart + new Vector3(0f, -0.038f, 0f), cart + new Vector3(0f, 0.034f, 0f), 0.0125f, 0.0125f);
            s.Box(Bronze, new Vector3(0.0165f, -0.012f, 0f), new Vector3(0.014f, 0.014f, 0.012f), 0.003f, default, 0.003f);
            s.Box(Bronze, new Vector3(0.0165f, -0.058f, 0f), new Vector3(0.014f, 0.01f, 0.012f), 0.003f, default, 0.003f);
            s.Cyl(Bronze, cart + new Vector3(0f, 0.043f, 0f), 0.007f, 0.01f, 0.002f, default, 0.003f);
            // the telescopic stick: two white sections, the bronze collar between them; the neck
            s.Rod(White, new Vector3(0f, 0.04f, 0f), new Vector3(0f, 0.27f, 0f), 0.0105f, 0.0105f);
            s.Cyl(Bronze, new Vector3(0f, 0.27f, 0f), 0.0138f, 0.016f, 0.003f, default, 0.003f);
            s.Rod(White, new Vector3(0f, 0.27f, 0f), new Vector3(0f, 0.445f, 0f), 0.009f, 0.0088f);
            s.Rod(White, new Vector3(0f, 0.445f, 0f), new Vector3(0f, 0.472f, 0f), 0.0102f, 0.0094f, 0.004f);
            // the grey tape where the stick was mended (a little proud of it)
            var tape = Matte(new Color(0.56f, 0.57f, 0.6f), 0.3f);
            s.Cyl(tape, new Vector3(0f, 0.16f, 0f), 0.0118f, 0.026f, 0.002f, new Vector3(0f, 0f, 4f), 0.002f);
            // the clamp and the slingshot fork bracing the hollow ring
            s.Box(Bronze, new Vector3(0f, 0.479f, 0f), new Vector3(0.032f, 0.017f, 0.021f), 0.004f, default, 0.004f);
            float brace = 42f * Mathf.Deg2Rad;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 onRing = rc + new Vector3(sd * Mathf.Sin(brace), -Mathf.Cos(brace), 0f) * R;
                s.Path(White, new[] { new Vector3(sd * 0.011f, 0.483f, 0f), new Vector3(sd * 0.036f, 0.499f, 0f), onRing }, 0.0058f, 0.0048f, 0.004f);
            }
            s.Torus(Bronze, rc, R, tube, new Vector3(90f, 0f, 0f), 0.004f);
            // ---- cuts: the grip's finger grooves, the cartridge's sight glass (the soap's level), the ring's pores
            for (int i = 0; i < 3; i++) s.CutTorus(new Vector3(0f, -0.072f + i * 0.03f, 0f), 0.0192f, 0.0036f, default, 0.002f, OrangeDeep);
            s.CutBox(cart + new Vector3(0f, -0.004f, -0.0125f), new Vector3(0.006f, 0.04f, 0.007f), 0.002f, default, 0.002f, SapGloss);
            for (int i = 0; i < 12; i++)          // on the film's side of the inner edge: dimples, not teeth
            {
                float a = (i + 0.5f) * 30f * Mathf.Deg2Rad;
                s.CutBall(rc + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * (R - tube + 0.0006f) + new Vector3(0f, 0f, 0.0042f), 0.0028f, 0.001f, SapGloss);
            }
            // ---- re-added over the cuts: the soap pipe from the cartridge up the stick to the ring, its two clips;
            // two drips of soap hanging under the ring
            s.Path(Bronze, new[] { cart + new Vector3(-0.004f, 0.044f, 0.006f), new Vector3(0.0125f, 0.075f, 0.0072f), new Vector3(0.0125f, 0.262f, 0.0072f),
                                   new Vector3(0.011f, 0.285f, 0.0064f), new Vector3(0.011f, 0.44f, 0.0064f), new Vector3(0.016f, 0.474f, 0.008f) }, 0.0035f, 0.0035f, 0.002f);
            foreach (float y in new[] { 0.14f, 0.36f })
                s.Torus(Steel, new Vector3(0.0028f, y, 0.0016f), y < 0.27f ? 0.0142f : 0.0127f, 0.0025f, default, 0.0015f);
            foreach (float a in new[] { 163f, 194f })
            {
                float ar = a * Mathf.Deg2Rad;
                s.Ellipsoid(SapGloss, rc + new Vector3(Mathf.Sin(ar), Mathf.Cos(ar), 0f) * R + new Vector3(0f, -tube - 0.0035f, 0f),
                    new Vector3(0.0036f, 0.0062f, 0.0036f), default, 0.003f);
            }
            // ---- paints: the cartridge's orange band, the emblem on the clamp (facing the one who holds it)
            s.PaintCyl(Orange, cart + new Vector3(0f, 0.022f, 0f), 0.0145f, 0.008f);
            SdfEmblem(s, new Vector3(0f, 0.479f, -0.0105f), 0.0072f, Vector3.back);
            s.Build("Sdf_BubbleWand", t, "tool_bubblewand");
            // the soap film in the ring
            var film = Art.MeshObject("Film", t, SoapFilm.Sphere, SoapFilm.Tinted(new Color(0.88f, 0.96f, 1f)), rc, new Vector3(R - tube * 0.5f, R - tube * 0.5f, 0.0035f));
            Art.NoShadows(film);
            return rc;
        }

        /// The first stage of the bubble launcher: a chunky two-shot pistol. White frame with its orange band, two barrels
        /// over and under on a bronze rib (the top one ringed blue for oxygen, the bottom one violet for nitrogen) with
        /// flared nozzles; the twin gas vials clipped on top (blue, violet), hammer and sights, pistol grip and trigger
        /// guard, vents and a gauge on the left, the emblem on the right. The two muzzles are marked ("Muzzle0" on top,
        /// "Muzzle1" under it); returns the top one.
        static Vector3 SdfBubblePistol(Transform t)
        {
            var s = new Sdf(0.0025f);
            const float yTop = 0.026f, yBot = -0.022f;
            // frame and its moulded band
            s.Box(White, new Vector3(0f, 0f, -0.02f), new Vector3(0.074f, 0.1f, 0.22f), 0.03f);
            s.Box(Orange, new Vector3(0f, -0.004f, -0.02f), new Vector3(0.077f, 0.02f, 0.205f), 0.008f, default, 0.003f);
            // two barrels on a bronze rib: flared nozzles with their bores, a ring in each gas's colour
            s.Box(Bronze, new Vector3(0f, (yTop + yBot) * 0.5f, 0.14f), new Vector3(0.012f, 0.035f, 0.12f), 0.004f, default, 0.004f);
            for (int b = 0; b < 2; b++)
            {
                float y = b == 0 ? yTop : yBot;
                s.Rod(White, new Vector3(0f, y, 0.07f), new Vector3(0f, y, 0.2f), 0.0185f, 0.0175f, 0.004f);
                s.Rod(Bronze, new Vector3(0f, y, 0.195f), new Vector3(0f, y, 0.215f), 0.02f, 0.025f, 0.003f);
                s.CutCyl(new Vector3(0f, y, 0.222f), 0.012f, 0.05f, 0f, new Vector3(90f, 0f, 0f), 0.002f, Dark);
                s.Torus(Matte(b == 0 ? O2Blue : N2Violet, 0.5f), new Vector3(0f, y, 0.182f), 0.019f, 0.0045f, new Vector3(90f, 0f, 0f), 0.002f);
                Node(t, "Muzzle" + b, new Vector3(0f, y, 0.232f));
            }
            // the twin gas vials clipped on top: oxygen on the left (blue bands), nitrogen on the right (violet bands)
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.017f;
                s.Rod(White, new Vector3(x, 0.066f, -0.085f), new Vector3(x, 0.066f, 0.02f), 0.015f, 0.015f, 0.006f);
                foreach (float z in new[] { -0.06f, -0.02f, 0.01f })
                    s.PaintCyl(Matte(side < 0 ? O2Blue : N2Violet, 0.5f), new Vector3(x, 0.066f, z), 0.0185f, 0.012f, new Vector3(90f, 0f, 0f));
                s.Ball(Bronze, new Vector3(x, 0.066f, 0.036f), 0.009f, 0.003f);
            }
            foreach (float z in new[] { -0.06f, 0f }) s.Box(Bronze, new Vector3(0f, 0.058f, z), new Vector3(0.06f, 0.012f, 0.012f), 0.004f, default, 0.004f);
            // hammer at the back, rear notch, front sight on the top barrel
            s.Box(Dark, new Vector3(0f, 0.055f, -0.125f), new Vector3(0.018f, 0.03f, 0.022f), 0.006f, new Vector3(-25f, 0f, 0f), 0.004f);
            s.Box(Dark, new Vector3(0f, 0.056f, -0.105f), new Vector3(0.03f, 0.012f, 0.01f), 0.003f, default, 0.003f);
            s.CutBox(new Vector3(0f, 0.062f, -0.105f), new Vector3(0.008f, 0.012f, 0.02f), 0.001f, default, 0.001f, Dark);
            s.Box(Dark, new Vector3(0f, yTop + 0.021f, 0.19f), new Vector3(0.005f, 0.01f, 0.012f), 0.002f, default, 0.002f);
            // vents on the left, the emblem on the right; grip, trigger and guard
            for (int i = 0; i < 3; i++) s.CutBox(new Vector3(-0.037f, -0.03f, i * 0.02f), new Vector3(0.01f, 0.022f, 0.008f), 0.002f, default, 0.0015f, Dark);
            SdfEmblem(s, new Vector3(0.037f, 0.025f, 0f), 0.014f, Vector3.right);
            SdfGrip(s, Orange, -0.05f, -0.075f);
            s.Build("Sdf_BubblePistol", t, "tool_bubblepistol");
            Dial(t, new Vector3(-0.038f, 0.022f, -0.07f), 0.026f, new Vector3(0f, 90f, 0f));
            return new Vector3(0f, yTop, 0.232f);
        }

        static bool SculptTool(string key, Transform t, out Vector3 tip)
        {
            tip = Vector3.zero;
            switch (key)
            {
                case "tool_icepick":
                {
                    var k = Node(t, "Pick", new Vector3(0f, -0.04f, 0f), new Vector3(20f, 0f, 0f));
                    var s = new Sdf(0.0025f);
                    // handle: white shaft, orange rubber grip with finger rings, bronze pommel and wrist loop, ferrule
                    s.Rod(White, new Vector3(0f, -0.26f, 0f), new Vector3(0f, 0.17f, 0f), 0.021f, 0.019f);
                    s.Rod(Orange, new Vector3(0f, -0.295f, 0f), new Vector3(0f, -0.1f, 0f), 0.031f, 0.028f, 0.012f);
                    for (int i = 0; i < 6; i++) s.CutTorus(new Vector3(0f, -0.27f + i * 0.032f, 0f), 0.032f, 0.0055f, default, 0.003f, Rubber);
                    s.Ball(Bronze, new Vector3(0f, -0.312f, 0f), 0.033f, 0.014f);
                    s.Torus(Bronze, new Vector3(0f, -0.348f, 0f), 0.017f, 0.0045f, new Vector3(0f, 0f, 90f), 0.004f);
                    s.Torus(Bronze, new Vector3(0f, 0.115f, 0f), 0.022f, 0.006f, default, 0.006f);
                    // head: forged collar; curved pick forward; chisel adze behind with three rounded teeth
                    s.Box(Bronze, new Vector3(0f, 0.19f, 0f), new Vector3(0.056f, 0.075f, 0.1f), 0.022f, default, 0.018f);
                    s.Path(Steel, Curve(new Vector3(0f, 0.195f, 0.03f), new Vector3(0f, 0.205f, 0.12f), new Vector3(0f, 0.17f, 0.2f), new Vector3(0f, 0.115f, 0.265f), 10), 0.022f, 0.0025f, 0.012f);
                    s.Box(Steel, new Vector3(0f, 0.183f, -0.1f), new Vector3(0.046f, 0.017f, 0.11f), 0.007f, new Vector3(-12f, 0f, 0f), 0.012f);
                    s.Ellipsoid(Steel, new Vector3(0f, 0.17f, -0.155f), new Vector3(0.03f, 0.011f, 0.016f), new Vector3(-12f, 0f, 0f), 0.01f);
                    for (int i = -1; i <= 1; i += 2) s.CutCyl(new Vector3(i * 0.011f, 0.17f, -0.172f), 0.0055f, 0.05f, 0f, new Vector3(-12f, 0f, 0f), 0.003f);
                    // rivets, lamp, emblem on the cheek, ice-sensor window on the shaft
                    for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) s.Ball(Bronze, new Vector3(sx * 0.029f, 0.21f, sz * 0.03f), 0.006f, 0.002f);
                    s.Cyl(Bronze, new Vector3(0f, 0.232f, 0f), 0.013f, 0.014f, 0.004f, default, 0.006f);
                    s.Ball(Amber, new Vector3(0f, 0.244f, 0f), 0.01f, 0.002f);
                    SdfEmblem(s, new Vector3(0.03f, 0.185f, 0.012f), 0.017f, Vector3.right);
                    s.PaintBox(Shade, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.03f, 0.052f, 0.02f));
                    s.PaintBox(Screen, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.022f, 0.04f, 0.02f));
                    s.Ball(Green, new Vector3(0f, 0.052f, 0.019f), 0.005f, 0.002f);
                    s.Build("Sdf_IcePick", k, "tool_icepick");
                    tip = Quaternion.Euler(20f, 0f, 0f) * new Vector3(0f, 0.115f, 0.265f) + new Vector3(0f, -0.04f, 0f);
                    return true;
                }
                case "tool_vacuum":
                {
                    var s = new Sdf(0.003f);
                    // body tube with raised bands, bronze tail cap and neck
                    s.Rod(White, new Vector3(0f, 0f, -0.1f), new Vector3(0f, 0f, 0.28f), 0.095f, 0.1f);
                    s.Torus(Orange, new Vector3(0f, 0f, 0f), 0.097f, 0.011f, new Vector3(90f, 0f, 0f), 0.008f);
                    s.Torus(Orange, new Vector3(0f, 0f, 0.21f), 0.1f, 0.011f, new Vector3(90f, 0f, 0f), 0.008f);
                    s.Cyl(Bronze, new Vector3(0f, 0f, -0.17f), 0.07f, 0.05f, 0.018f, new Vector3(90f, 0f, 0f), 0.02f);
                    s.Cyl(Bronze, new Vector3(0f, 0f, 0.32f), 0.085f, 0.08f, 0.02f, new Vector3(90f, 0f, 0f), 0.025f);
                    // flared intake bell, hollow and dark inside, orange lip with bolts, grille across the mouth
                    s.Rod(Bronze, new Vector3(0f, 0f, 0.35f), new Vector3(0f, 0f, 0.5f), 0.08f, 0.165f, 0.02f);
                    s.CutRod(new Vector3(0f, 0f, 0.39f), new Vector3(0f, 0f, 0.53f), 0.055f, 0.148f, 0.006f, Dark);
                    s.Torus(Orange, new Vector3(0f, 0f, 0.505f), 0.158f, 0.014f, new Vector3(90f, 0f, 0f), 0.006f);
                    for (int i = 0; i < 10; i++) { float a = i * 36f * Mathf.Deg2Rad; s.Ball(Bronze, new Vector3(Mathf.Cos(a) * 0.158f, Mathf.Sin(a) * 0.158f, 0.52f), 0.008f, 0.002f); }
                    for (int i = 0; i < 3; i++) { var q = Quaternion.Euler(0f, 0f, i * 60f); s.Rod(Bronze, q * new Vector3(-0.12f, 0f, 0.47f), q * new Vector3(0.12f, 0f, 0.47f), 0.006f, 0.006f, 0.004f); }
                    s.Ball(Orange, new Vector3(0f, 0f, 0.47f), 0.018f, 0.006f);
                    // CO2 cartridge on its saddles, band, valve cap, hose down into the bell
                    s.Rod(White, new Vector3(0f, 0.152f, -0.14f), new Vector3(0f, 0.152f, 0.05f), 0.052f, 0.052f);
                    s.Box(Bronze, new Vector3(0f, 0.1f, -0.1f), new Vector3(0.05f, 0.05f, 0.035f), 0.012f, default, 0.02f);
                    s.Box(Bronze, new Vector3(0f, 0.1f, 0.02f), new Vector3(0.05f, 0.05f, 0.035f), 0.012f, default, 0.02f);
                    s.Torus(Orange, new Vector3(0f, 0.152f, -0.045f), 0.054f, 0.007f, new Vector3(90f, 0f, 0f), 0.005f);
                    s.Cyl(Bronze, new Vector3(0f, 0.152f, 0.075f), 0.03f, 0.04f, 0.01f, new Vector3(90f, 0f, 0f), 0.012f);
                    s.Path(Rubber, Curve(new Vector3(0f, 0.152f, 0.095f), new Vector3(0f, 0.178f, 0.2f), new Vector3(0f, 0.13f, 0.32f), new Vector3(0f, 0.09f, 0.39f), 10), 0.012f, 0.012f, 0.006f);
                    // side vents, keys, emblem, status lamp
                    for (int i = -1; i <= 1; i++) s.CutBox(new Vector3(0.098f, i * 0.028f, 0.11f), new Vector3(0.03f, 0.011f, 0.1f), 0.004f, default, 0.003f, Dark);
                    s.Ball(Green, new Vector3(0.087f, 0.045f, 0.05f), 0.01f, 0.003f);
                    s.Ball(Red, new Vector3(0.087f, 0.045f, 0.075f), 0.01f, 0.003f);
                    SdfEmblem(s, new Vector3(-0.1f, 0f, 0.12f), 0.03f, Vector3.left);
                    s.Ball(Green, new Vector3(0f, 0.101f, 0.25f), 0.012f, 0.003f);
                    SdfGrip(s, Orange, -0.075f, -0.07f);
                    s.Build("Sdf_Vacuum", t, "tool_vacuum");
                    Dial(t, new Vector3(0f, 0.152f, -0.188f), 0.05f);
                    tip = new Vector3(0f, 0f, 0.55f);
                    return true;
                }
                case "tool_bubblegun1":
                case "tool_bubblegun2":
                case "tool_bubblegun3":
                    tip = SdfBubbleCannon(t, key[key.Length - 1] - '0');
                    return true;
                case "tool_bubblebazooka":
                    tip = SdfBubbleBazooka(t);
                    return true;
                case "tool_bubblepistol":
                    tip = SdfBubblePistol(t);
                    return true;
                case "tool_bubblewand":
                    tip = SdfBubbleWand(t);
                    return true;
            }
            return false;
        }

        /// The steam engine, sculpted: boiler on saddles melted into the skid, chimney and dome grown out of the boiler,
        /// riveted bands, firebox with its glowing slit, engine block, cylinders, bearings; the flywheel turns. Its boiler
        /// boils soapy water: the chimney puffs bubbles instead of steam (BubbleChimney).
        static bool SculptSteam(Transform t, out Transform spinner, out float h, out float r)
        {
            h = 2.7f; r = 1.5f;
            var s = new Sdf(0.014f);
            // skid, orange lip, saddles
            s.Box(Dark, new Vector3(0f, 0.15f, 0f), new Vector3(3f, 0.3f, 1.8f), 0.1f);
            s.Box(Orange, new Vector3(0f, 0.035f, 0f), new Vector3(3.04f, 0.07f, 1.84f), 0.03f, default, 0.01f);
            foreach (float sx in new[] { -0.9f, 0.3f }) s.Box(Bronze, new Vector3(sx, 0.45f, 0f), new Vector3(0.24f, 0.36f, 1.0f), 0.06f, default, 0.06f);
            // boiler with dished ends and raised riveted bands
            s.Cyl(White, new Vector3(-0.3f, 1.05f, 0f), 0.65f, 2.2f, 0.26f, new Vector3(0f, 0f, 90f), 0.08f);
            foreach (float bx in new[] { -0.95f, -0.3f, 0.35f })
            {
                s.Torus(Orange, new Vector3(bx, 1.05f, 0f), 0.65f, 0.035f, new Vector3(0f, 0f, 90f), 0.03f);
                for (int i = 0; i < 18; i++)
                {
                    float a = i * 20f * Mathf.Deg2Rad;
                    s.Ball(Bronze, new Vector3(bx + 0.07f, 1.05f + Mathf.Sin(a) * 0.655f, Mathf.Cos(a) * 0.655f), 0.022f, 0.006f);
                }
            }
            // chimney grown out of the boiler, flared hollow crown, band
            s.Rod(Bronze, new Vector3(-0.8f, 1.55f, 0f), new Vector3(-0.8f, 2.48f, 0f), 0.18f, 0.16f, 0.12f);
            s.Rod(Bronze, new Vector3(-0.8f, 2.42f, 0f), new Vector3(-0.8f, 2.62f, 0f), 0.16f, 0.25f, 0.04f);
            s.CutBox(new Vector3(-0.8f, 2.92f, 0f), new Vector3(0.8f, 0.5f, 0.8f), 0f, default, 0.02f);
            s.CutCyl(new Vector3(-0.8f, 2.75f, 0f), 0.165f, 0.5f, 0.02f, default, 0.015f, Dark);
            s.Torus(Orange, new Vector3(-0.8f, 2.05f, 0f), 0.17f, 0.025f, default, 0.015f);
            // steam dome, safety valve with its weighted lever, whistle
            s.Ellipsoid(Bronze, new Vector3(0.1f, 1.72f, 0f), new Vector3(0.17f, 0.2f, 0.17f), default, 0.1f);
            s.Cyl(Bronze, new Vector3(0.1f, 1.9f, 0f), 0.08f, 0.06f, 0.02f, default, 0.03f);
            s.Cyl(Bronze, new Vector3(-0.35f, 1.74f, 0f), 0.045f, 0.12f, 0.015f, default, 0.04f);
            s.Rod(Steel, new Vector3(-0.35f, 1.8f, 0f), new Vector3(-0.35f, 1.8f, 0.42f), 0.018f, 0.016f, 0.01f);
            s.Ball(Bronze, new Vector3(-0.35f, 1.8f, 0.44f), 0.055f, 0.01f);
            s.Rod(Bronze, new Vector3(0.22f, 1.82f, 0f), new Vector3(0.36f, 1.98f, 0f), 0.025f, 0.02f, 0.02f);
            s.Rod(Bronze, new Vector3(0.36f, 1.98f, 0f), new Vector3(0.42f, 2.06f, 0f), 0.035f, 0.03f, 0.01f);
            // firebox under the boiler: glowing slit, door hinges
            s.Box(Dark, new Vector3(-0.3f, 0.47f, -0.45f), new Vector3(0.5f, 0.3f, 0.26f), 0.05f, default, 0.05f);
            s.CutBox(new Vector3(-0.3f, 0.48f, -0.585f), new Vector3(0.34f, 0.045f, 0.06f), 0.015f, default, 0.006f, Amber);
            for (int sx = -1; sx <= 1; sx += 2) s.Cyl(Bronze, new Vector3(-0.3f + sx * 0.27f, 0.47f, -0.56f), 0.025f, 0.2f, 0.008f, default, 0.008f);
            // engine: block, cylinders with heads, connecting rods to the crank, bearing blocks round the axle
            s.Box(White, new Vector3(0.78f, 0.5f, 0f), new Vector3(0.5f, 0.42f, 1.2f), 0.08f, default, 0.06f);
            for (int sz = -1; sz <= 1; sz += 2)
            {
                s.Cyl(Bronze, new Vector3(0.78f, 0.95f, sz * 0.42f), 0.13f, 0.5f, 0.03f, default, 0.04f);
                s.Torus(Orange, new Vector3(0.78f, 1.2f, sz * 0.42f), 0.12f, 0.025f, default, 0.015f);
                s.Cyl(Bronze, new Vector3(0.78f, 1.24f, sz * 0.42f), 0.1f, 0.05f, 0.02f, default, 0.015f);
                s.Rod(Steel, new Vector3(0.78f, 1.24f, sz * 0.42f), new Vector3(1.35f, 1.1f, sz * 0.2f), 0.03f, 0.028f, 0.012f);
                s.Box(Bronze, new Vector3(1.35f, 0.7f, sz * 0.3f), new Vector3(0.14f, 0.8f, 0.14f), 0.04f, default, 0.05f);
                s.Cyl(Bronze, new Vector3(1.35f, 1.1f, sz * 0.3f), 0.09f, 0.14f, 0.02f, new Vector3(90f, 0f, 0f), 0.03f);
            }
            // flyball governor on the block
            s.Rod(Steel, new Vector3(0.62f, 0.7f, 0f), new Vector3(0.62f, 1.12f, 0f), 0.02f, 0.016f, 0.02f);
            s.Ball(Bronze, new Vector3(0.62f, 1.14f, 0f), 0.04f, 0.01f);
            for (int sz = -1; sz <= 1; sz += 2)
            {
                s.Rod(Steel, new Vector3(0.62f, 1.08f, 0f), new Vector3(0.62f, 0.94f, sz * 0.13f), 0.012f, 0.01f, 0.006f);
                s.Ball(Bronze, new Vector3(0.62f, 0.94f, sz * 0.13f), 0.05f, 0.006f);
            }
            // feed-water tank at the back
            s.Cyl(White, new Vector3(-0.5f, 0.56f, 0.66f), 0.25f, 1.2f, 0.12f, new Vector3(0f, 0f, 90f), 0.06f);
            foreach (float tx in new[] { -0.9f, -0.1f }) s.Torus(Orange, new Vector3(tx, 0.56f, 0.66f), 0.25f, 0.02f, new Vector3(0f, 0f, 90f), 0.012f);
            // console standing in front: recessed upright screen with readouts, keys, lamp
            s.Box(White, new Vector3(0.25f, 0.55f, -0.78f), new Vector3(0.38f, 0.5f, 0.2f), 0.05f, default, 0.05f);
            s.CutBox(new Vector3(0.25f, 0.66f, -0.885f), new Vector3(0.28f, 0.18f, 0.04f), 0.02f, default, 0.006f, Shade);
            s.PaintBox(Screen, new Vector3(0.25f, 0.66f, -0.865f), new Vector3(0.25f, 0.15f, 0.02f));
            for (int i = 0; i < 3; i++) s.PaintBox(ScreenHi, new Vector3(0.32f + i * 0.03f, 0.63f + i * 0.012f, -0.865f), new Vector3(0.014f, 0.05f + i * 0.024f, 0.022f));
            s.PaintBox(ScreenHi, new Vector3(0.18f, 0.72f, -0.865f), new Vector3(0.09f, 0.012f, 0.022f));
            for (int i = 0; i < 4; i++) s.Ball(i == 0 ? Green : i == 1 ? Red : Orange, new Vector3(0.13f + i * 0.08f, 0.45f, -0.882f), 0.018f, 0.004f);
            s.Cyl(Bronze, new Vector3(0.4f, 0.81f, -0.78f), 0.03f, 0.03f, 0.008f, default, 0.015f);
            s.Ball(Amber, new Vector3(0.4f, 0.84f, -0.78f), 0.028f, 0.004f);
            // hazard stripes on the skid by the flywheel, name plate on the block, emblem following the boiler's curve
            for (int i = 0; i < 6; i++) s.PaintBox(Orange, new Vector3(0.55f + i * 0.14f, 0.17f, -0.9f), new Vector3(0.06f, 0.22f, 0.06f), new Vector3(0f, 0f, 35f));
            s.PaintBox(Bronze, new Vector3(0.78f, 0.52f, -0.61f), new Vector3(0.3f, 0.08f, 0.04f));
            var ep = s.Surface(new Vector3(-0.62f, 0.85f, -0.7f), out var en);
            SdfEmblem(s, ep, 0.1f, en);
            s.Build("Sdf_Steam", t, "machine_steam");
            s.Colliders(t, 0.3f);
            // separate parts, seated on the surface: pressure dial, water gauge
            var dp = s.Surface(new Vector3(-0.3f, 1.32f, -0.7f), out var dn);
            Dial(t, dp + dn * 0.004f, 0.26f, Quaternion.LookRotation(-dn, Vector3.up).eulerAngles);
            var gp = s.Surface(new Vector3(-0.95f, 0.85f, -0.7f), out var gn);
            SightGlass(t, gp, 0.36f, 0.6f, Glow(new Color(0.3f, 0.65f, 1f), 1.3f), gn, 0.05f);
            // flywheel (turns): spoked rim cast in one piece, counterweight, hub with bolts; the axle turns with it
            var wheel = Node(t, "Flywheel", new Vector3(1.35f, 1.1f, 0f), new Vector3(90f, 0f, 0f));
            var fw = new Sdf(0.006f);
            fw.Cyl(Orange, Vector3.zero, 0.465f, 0.09f, 0.025f);
            fw.CutCyl(Vector3.zero, 0.38f, 0.2f, 0f, default, 0.02f);
            fw.Cyl(Bronze, Vector3.zero, 0.095f, 0.13f, 0.03f, default, 0.02f);
            for (int i = 0; i < 6; i++)
            {
                var q = Quaternion.Euler(0f, i * 60f, 0f);
                fw.Rod(Bronze, q * new Vector3(0f, 0f, 0.08f), q * new Vector3(0f, 0f, 0.4f), 0.028f, 0.02f, 0.03f);
            }
            fw.Box(Orange, new Vector3(0f, 0f, 0.36f), new Vector3(0.3f, 0.07f, 0.09f), 0.03f, default, 0.04f);
            for (int i = 0; i < 6; i++) { float a = (i * 60f + 30f) * Mathf.Deg2Rad; fw.Ball(Bronze, new Vector3(Mathf.Cos(a) * 0.065f, 0.066f, Mathf.Sin(a) * 0.065f), 0.012f, 0.003f); }
            fw.Build("Sdf_Flywheel", wheel, "machine_steam_flywheel");
            Cyl(wheel, Steel, Vector3.zero, 0.06f, 0.75f);
            spinner = wheel;
            Node(t, "Chimney", new Vector3(-0.8f, 2.66f, 0f)).gameObject.AddComponent<BubbleChimney>();
            return true;
        }

        /// On-board computer of the lander: a mainframe filling the wall right of the door. Two server bays with
        /// rows of status lights, a header band with the mission emblem, a sloped console with a keyboard and a big
        /// recessed screen. Front = +Z (the cabin), back against the hull. Returns the blinking lights to animate.
        public static List<Renderer> Mainframe(Transform t)
        {
            var leds = new List<Renderer>();
            var s = new Sdf(0.012f);
            // plinth and the two server bays
            s.Box(Dark, new Vector3(0f, 0.06f, -0.02f), new Vector3(1.86f, 0.12f, 0.78f), 0.03f);
            foreach (float sx in new[] { -0.7f, 0.7f })
            {
                s.Box(White, new Vector3(sx, 1.1f, -0.06f), new Vector3(0.44f, 2.0f, 0.66f), 0.06f, default, 0.03f);
                // recessed front panel, vent slots low down
                s.CutBox(new Vector3(sx, 1.25f, 0.28f), new Vector3(0.32f, 1.3f, 0.06f), 0.02f, default, 0.01f, Dark);
                for (int i = 0; i < 5; i++) s.CutBox(new Vector3(sx, 0.32f + i * 0.055f, 0.27f), new Vector3(0.3f, 0.022f, 0.04f), 0.008f, default, 0f, Dark);
                s.PaintBox(Orange, new Vector3(sx, 2.02f, 0.27f), new Vector3(0.44f, 0.05f, 0.04f));
            }
            // header band joining the bays, with the emblem
            s.Box(White, new Vector3(0f, 2.06f, -0.08f), new Vector3(1.4f, 0.2f, 0.6f), 0.05f, default, 0.04f);
            s.PaintBox(Orange, new Vector3(0f, 1.99f, 0.22f), new Vector3(1.0f, 0.035f, 0.04f));
            SdfEmblem(s, new Vector3(0f, 2.08f, 0.22f), 0.055f, Vector3.forward);
            // pedestal + desk + sloped keyboard deck
            s.Box(Shade, new Vector3(0f, 0.47f, -0.12f), new Vector3(0.84f, 0.82f, 0.46f), 0.05f, default, 0.04f);
            s.Box(White, new Vector3(0f, 0.9f, 0.08f), new Vector3(1.0f, 0.08f, 0.62f), 0.035f, default, 0.03f);
            s.Box(Dark, new Vector3(0f, 0.96f, 0.22f), new Vector3(0.82f, 0.05f, 0.3f), 0.02f, new Vector3(-14f, 0f, 0f), 0.01f);
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 12; c++)
                    s.PaintBox(c % 5 == 4 && r == 0 ? Orange : Shade,
                        new Vector3(-0.33f + c * 0.06f, 0.985f + (r - 1.5f) * -0.012f, 0.16f + r * 0.05f), new Vector3(0.045f, 0.03f, 0.038f), new Vector3(-14f, 0f, 0f));
            // main screen: thick bezel leaning back, recessed glass, readouts
            var tilt = new Vector3(-10f, 0f, 0f);
            Quaternion q = Quaternion.Euler(tilt);
            Vector3 sc = new Vector3(0f, 1.5f, -0.16f);
            s.Box(Dark, sc, new Vector3(0.98f, 0.66f, 0.08f), 0.03f, tilt, 0.02f);
            s.Rod(Shade, new Vector3(0f, 0.95f, -0.2f), sc + q * new Vector3(0f, -0.2f, -0.05f), 0.05f, 0.04f, 0.03f);
            s.CutBox(sc + q * new Vector3(0f, 0f, 0.045f), new Vector3(0.88f, 0.56f, 0.03f), 0.012f, tilt, 0f, Screen);
            for (int i = 0; i < 5; i++)
                s.PaintBox(ScreenHi, sc + q * new Vector3(-0.3f + i * 0.02f, 0.18f - i * 0.075f, 0.03f), new Vector3(0.18f + i * 0.05f, 0.022f, 0.03f), tilt);
            s.PaintBox(ScreenHi, sc + q * new Vector3(0.24f, -0.12f, 0.03f), new Vector3(0.22f, 0.22f, 0.03f), tilt);
            // cables from the bays down into the floor grate
            foreach (float sx in new[] { -0.5f, 0.5f })
                s.Path(Rubber, new[] { new Vector3(sx, 0.75f, -0.3f), new Vector3(sx * 0.85f, 0.35f, -0.34f), new Vector3(sx * 0.7f, 0.12f, -0.2f) }, 0.025f, 0.025f, 0.015f);
            s.Build("Sdf_Mainframe", t, "ship_mainframe");

            // status lights on the bay panels (separate, they blink)
            var rng = new System.Random(7);
            Color[] cols = { new Color(0.3f, 0.95f, 1f), new Color(1f, 0.6f, 0.2f), new Color(0.45f, 1f, 0.5f) };
            var ledMats = new[] { Glow(cols[0], 3f), Glow(cols[1], 3f), Glow(cols[2], 3f) };
            foreach (float sx in new[] { -0.7f, 0.7f })
                for (int row = 0; row < 9; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        var led = Art.Prim(PrimitiveType.Cube, "Led", t, ledMats[rng.Next(ledMats.Length)], new Vector3(sx - 0.105f + col * 0.07f, 0.75f + row * 0.13f, 0.262f),
                            new Vector3(0.035f, 0.022f, 0.012f));
                        leds.Add(led.GetComponent<Renderer>());
                    }
            return leds;
        }

        /// Collection display case of the cabin, in the mainframe's style: white rounded frame with orange edges,
        /// dark recessed back with grooves, three trays with a lip, header with a dark screen for the category name.
        /// Front = -Z (the cabin), back against the hull. 1.9 m between the posts, 3.3 m high.
        public static void CabinShelf(Transform t)
        {
            var s = new Sdf(0.014f);
            s.Box(Dark, new Vector3(0f, 0.11f, 0f), new Vector3(2.08f, 0.22f, 0.62f), 0.04f);
            for (int i = 0; i < 6; i++) s.CutBox(new Vector3(-0.6f + i * 0.24f, 0.11f, -0.31f), new Vector3(0.16f, 0.05f, 0.04f), 0.01f, default, 0f, Rubber);
            foreach (float sx in new[] { -1.01f, 1.01f })
            {
                s.Box(White, new Vector3(sx, 1.68f, 0f), new Vector3(0.13f, 3.1f, 0.62f), 0.05f, default, 0.04f);
                s.PaintBox(Orange, new Vector3(sx, 1.68f, -0.31f), new Vector3(0.045f, 2.9f, 0.04f));
            }
            s.Box(White, new Vector3(0f, 3.2f, 0f), new Vector3(2.16f, 0.3f, 0.64f), 0.09f, default, 0.06f);
            s.CutBox(new Vector3(0f, 3.2f, -0.32f), new Vector3(1.5f, 0.17f, 0.06f), 0.02f, default, 0f, Dark);
            s.Box(Dark, new Vector3(0f, 1.68f, 0.27f), new Vector3(1.92f, 2.95f, 0.06f), 0.02f, default, 0.02f);
            for (int i = 0; i < 7; i++) s.CutBox(new Vector3(-0.81f + i * 0.27f, 1.68f, 0.24f), new Vector3(0.02f, 2.8f, 0.02f), 0.005f);
            for (int r = 0; r < 3; r++)
            {
                float y = 0.75f + r * 0.85f;
                s.Box(White, new Vector3(0f, y, 0.02f), new Vector3(1.92f, 0.06f, 0.52f), 0.02f, default, 0.02f);
                s.Box(Shade, new Vector3(0f, y - 0.015f, -0.245f), new Vector3(1.92f, 0.07f, 0.035f), 0.015f, default, 0.01f);
            }
            s.Build("Sdf_Shelf", t, "ship_shelf");
        }

        /// Upright sleeping station, like on the ISS: a rounded white alcove, a quilted blue sleeping bag strapped
        /// to the back wall with a hood, orange straps, a reading lamp and a small control panel. Front = -Z.
        public static void SleepPod(Transform t)
        {
            var bag = Matte(new Color(0.22f, 0.38f, 0.68f), 0.25f);
            var s = new Sdf(0.012f);
            s.Box(White, new Vector3(0f, 1.25f, 0f), new Vector3(1.2f, 2.5f, 0.62f), 0.28f);
            s.CutBox(new Vector3(0f, 1.25f, -0.2f), new Vector3(0.98f, 2.22f, 0.66f), 0.22f, default, 0.02f, Dark);
            s.PaintBox(Orange, new Vector3(0f, 2.47f, -0.2f), new Vector3(0.7f, 0.06f, 0.4f));
            s.Box(Shade, new Vector3(0f, 0.06f, -0.05f), new Vector3(1.2f, 0.12f, 0.66f), 0.04f, default, 0.03f);
            // the sleeping bag: puffy, quilted, a hood with the opening for the face
            s.Rod(bag, new Vector3(0f, 0.42f, 0.02f), new Vector3(0f, 1.78f, 0.02f), 0.27f, 0.25f, 0.05f);
            for (int i = 0; i < 6; i++) s.CutTorus(new Vector3(0f, 0.6f + i * 0.21f, 0.02f), 0.275f, 0.016f, default, 0.01f, bag);
            s.Ball(bag, new Vector3(0f, 1.98f, 0.03f), 0.23f, 0.08f);
            s.CutBall(new Vector3(0f, 1.98f, -0.19f), 0.13f, 0.03f, Dark);
            foreach (float y in new[] { 0.85f, 1.5f }) s.PaintCyl(Orange, new Vector3(0f, y, 0.02f), 0.32f, 0.06f);
            // reading lamp and panel on the alcove's side
            s.Rod(Shade, new Vector3(0.42f, 2.2f, 0.1f), new Vector3(0.36f, 2.15f, -0.12f), 0.025f, 0.02f, 0.01f);
            s.Box(Dark, new Vector3(0.52f, 1.35f, -0.26f), new Vector3(0.05f, 0.34f, 0.12f), 0.015f, default, 0.01f);
            s.PaintBox(Screen, new Vector3(0.5f, 1.38f, -0.26f), new Vector3(0.03f, 0.22f, 0.08f));
            s.Build("Sdf_SleepPod", t, "ship_sleeppod");
            Art.Prim(PrimitiveType.Sphere, "Lamp", t, Glow(new Color(1f, 0.85f, 0.6f), 3f), new Vector3(0.35f, 2.13f, -0.15f), Vector3.one * 0.07f);
        }

        /// The UN area scanner, held in the hand: a tapered white body, a bronze dish with the cyan emitter at the
        /// front, a recessed screen on top, side fins, a short antenna, an orange notched grip. Front = +Z.
        /// Returns the emitter's position (where the scan beam leaves).
        public static Vector3 ScannerTool(Transform t)
        {
            var s = new Sdf(0.0018f);
            s.Rod(White, new Vector3(0f, 0f, -0.075f), new Vector3(0f, 0.002f, 0.06f), 0.03f, 0.034f, 0.01f);
            s.Ball(Dark, new Vector3(0f, 0f, -0.082f), 0.026f, 0.012f);
            s.Cyl(Bronze, new Vector3(0f, 0.003f, 0.082f), 0.05f, 0.026f, 0.008f, new Vector3(90f, 0f, 0f), 0.012f);
            s.CutCyl(new Vector3(0f, 0.003f, 0.097f), 0.04f, 0.02f, 0.006f, new Vector3(90f, 0f, 0f), 0.004f, Dark);
            s.Box(White, new Vector3(0f, 0.028f, -0.018f), new Vector3(0.05f, 0.022f, 0.075f), 0.01f, default, 0.014f);
            s.CutBox(new Vector3(0f, 0.04f, -0.018f), new Vector3(0.038f, 0.012f, 0.058f), 0.004f, default, 0.002f, Screen);
            foreach (float sx in new[] { -1f, 1f })
                s.Box(Shade, new Vector3(sx * 0.034f, -0.002f, 0.025f), new Vector3(0.012f, 0.03f, 0.05f), 0.005f, new Vector3(0f, sx * 6f, 0f), 0.008f);
            s.PaintCyl(Orange, new Vector3(0f, 0.002f, 0.045f), 0.036f, 0.008f, new Vector3(90f, 0f, 0f));
            // grip, leaning back, notched for the fingers, bronze butt, trigger
            Vector3 top = new Vector3(0f, -0.018f, -0.035f), bot = new Vector3(0f, -0.105f, -0.06f);
            s.Rod(Orange, top, bot, 0.018f, 0.016f, 0.012f);
            for (int i = 0; i < 3; i++) s.CutBall(Vector3.Lerp(top, bot, 0.3f + i * 0.22f) + new Vector3(0f, 0f, 0.017f), 0.007f, 0.003f, Rubber);
            s.Ball(Bronze, bot + new Vector3(0f, -0.006f, -0.002f), 0.017f, 0.007f);
            s.Rod(Orange, new Vector3(0f, -0.022f, 0.0f), new Vector3(0f, -0.04f, 0.006f), 0.005f, 0.004f, 0.003f);
            s.Rod(Shade, new Vector3(0.016f, 0.03f, -0.065f), new Vector3(0.022f, 0.075f, -0.085f), 0.0035f, 0.003f, 0.003f);
            s.Build("Sdf_Scanner", t, "tool_scanner");
            Art.Prim(PrimitiveType.Sphere, "AntennaTip", t, Glow(new Color(0.35f, 0.95f, 1f), 3f), new Vector3(0.022f, 0.078f, -0.086f), Vector3.one * 0.008f);
            Art.Prim(PrimitiveType.Sphere, "Emitter", t, Glow(new Color(0.35f, 0.95f, 1f), 3.5f), new Vector3(0f, 0.003f, 0.09f), new Vector3(0.05f, 0.05f, 0.012f));
            return new Vector3(0f, 0.003f, 0.1f);
        }
    }
}
