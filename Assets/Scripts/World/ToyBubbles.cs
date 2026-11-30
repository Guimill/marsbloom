using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The bubble art direction's living machines, sculpted: the UN's GMO bubble trees (and their sprouts), whose
    /// sap is water and fatty acids, a soap, so that every twig ends in a calyx blowing a bubble instead of a leaf;
    /// and the bubble wind turbine, a v1 bubble wand grown giant and planted in the ground.
    public static partial class Toy
    {
        /// Picks the look of the machines that have several (the bubble trees): set from the placed machine's id
        /// while it is built, so a tree keeps its shape from one session to the next.
        public static int VariantSeed;

        static Material barkPearl, barkFurrow, rootBark, sapGloss, sapVein, calyx, orangeDeep, solarCell;
        static Material BarkPearl => barkPearl ? barkPearl : (barkPearl = Matte(new Color(0.8f, 0.75f, 0.83f), 0.42f));
        static Material BarkFurrow => barkFurrow ? barkFurrow : (barkFurrow = Matte(new Color(0.7f, 0.64f, 0.74f), 0.38f));
        static Material SapVein => sapVein ? sapVein : (sapVein = Matte(new Color(0.76f, 0.91f, 0.94f), 0.6f));
        static Material RootBark => rootBark ? rootBark : (rootBark = Matte(new Color(0.5f, 0.37f, 0.36f), 0.3f));
        static Material SapGloss => sapGloss ? sapGloss : (sapGloss = Matte(new Color(0.58f, 0.88f, 0.92f), 0.88f));
        static Material Calyx => calyx ? calyx : (calyx = Matte(new Color(0.96f, 0.85f, 0.92f), 0.72f));
        static Material OrangeDeep => orangeDeep ? orangeDeep : (orangeDeep = Matte(new Color(0.72f, 0.3f, 0.1f), 0.4f));
        static Material SolarCell => solarCell ? solarCell : (solarCell = Matte(new Color(0.12f, 0.16f, 0.3f), 0.8f, 0.3f));

        // ================================================================== the GMO bubble tree

        /// A GMO bubble tree bred by the UN for Mars, in three shapes. A red-brown Martian rootstock (roots dug into
        /// the regolith, a swollen foot) grafted at knee height, the graft still taped in UN orange; above it the
        /// pearly scion, its bark furrowed, the soap-sap showing through in thin spirals; six branches in a vase
        /// and a leader, every twig ending in a calyx where a film forms and the tree blows its oxygen into a bubble
        /// (BubbleFoliage). A sap tap with its little bucket on the trunk, a soil probe in the ground beside it.
        static bool SculptBubbleTree(Transform t, out Transform growth, out float h, out float r)
        {
            int seed = Mathf.Abs(VariantSeed), v = seed % 3;
            h = 4.6f; r = 0.6f;
            growth = Node(t, "Growth", Vector3.zero);
            var body = Node(growth, "Body", Vector3.zero, new Vector3(0f, (seed * 83) % 360, 0f));
            body.localScale = Vector3.one * (0.92f + 0.04f * ((seed * 37) % 5));
            var rnd = new System.Random(17 + v * 7919);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var s = new Sdf(0.03f);

            // ---- trunk: a curved axis, thick at the foot, its roots spreading into the ground
            float lean = R(-0.12f, 0.12f), tz = R(-0.08f, 0.08f);
            Vector3[] axis =
            {
                new Vector3(0f, -0.15f, 0f), new Vector3(0.02f, 0.7f, 0.01f), new Vector3(lean * 0.4f - 0.03f, 1.5f, -0.02f),
                new Vector3(lean * 0.8f, 2.2f, tz * 0.7f), new Vector3(lean, 2.6f, tz),
            };
            Vector3 Axis(float y)
            {
                for (int i = 0; i < axis.Length - 1; i++)
                    if (y <= axis[i + 1].y) return Vector3.Lerp(axis[i], axis[i + 1], Mathf.InverseLerp(axis[i].y, axis[i + 1].y, y));
                return axis[axis.Length - 1];
            }
            float TrunkR(float y) => Mathf.Lerp(0.27f, 0.15f, Mathf.Clamp01((y + 0.15f) / 2.75f));
            s.Path(BarkPearl, axis, 0.27f, 0.15f);
            s.Ellipsoid(BarkPearl, new Vector3(0f, 0.28f, 0f), new Vector3(0.36f, 0.34f, 0.36f), default, 0.14f);
            float yaw0 = R(0f, 360f);
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0f, yaw0 + 36f + i * 72f + R(-12f, 12f), 0f);
                float reach = R(0.85f, 1.05f);
                s.Path(BarkPearl, new[] { q * new Vector3(0f, 0.55f, 0.12f), q * new Vector3(0f, 0.25f, 0.38f * reach), q * new Vector3(0f, 0.03f, 0.66f * reach),
                    q * new Vector3(0f, -0.14f, 0.92f * reach) }, 0.15f, 0.04f, 0.16f);
            }
            // the graft union: a swelling ring where the scion was set on the rootstock
            s.Torus(BarkPearl, Axis(0.72f), TrunkR(0.72f) * 0.92f, 0.055f, default, 0.07f);

            // ---- six branches in a vase, three twigs fanning out of each end and one from the middle; the leader
            var mounts = new List<(Vector3 p, Vector3 d, float size)>();
            void Twig(Vector3 from, Vector3 d, float len, float size)
            {
                Vector3 mid = from + d * len * 0.5f + Vector3.up * 0.04f, tip = from + d * len;
                s.Path(BarkPearl, new[] { from, mid, tip }, 0.05f, 0.034f, 0.035f);
                mounts.Add((tip, (tip - mid).normalized, size));
            }
            for (int i = 0; i < 6; i++)
            {
                var q = Quaternion.Euler(0f, yaw0 + i * 60f + R(-12f, 12f), 0f);
                float y0 = Mathf.Lerp(1.85f, 2.45f, (i % 3) / 2f) + R(-0.08f, 0.08f);
                Vector3 b0 = Axis(y0);
                float reach = R(1.15f, 1.55f), rise = R(0.85f, 1.3f);
                Vector3 b1 = b0 + q * new Vector3(0f, 0.22f * rise, 0.3f * reach);
                Vector3 b2 = b0 + q * new Vector3(0f, 0.55f * rise, 0.72f * reach);
                Vector3 b3 = b0 + q * new Vector3(0f, 1.0f * rise, 1.0f * reach);
                s.Path(BarkPearl, new[] { b0, b1, b2, b3 }, 0.115f, 0.055f, 0.07f);
                Vector3 end = (b3 - b2).normalized, across = Vector3.Cross(end, Vector3.up).normalized;
                for (int k = 0; k < 3; k++)
                {
                    var tq = Quaternion.AngleAxis(-35f + k * 35f + R(-8f, 8f), Vector3.up) * Quaternion.AngleAxis(R(-25f, 10f), across);
                    Twig(b3, (tq * end + Vector3.up * 0.35f).normalized, R(0.4f, 0.7f), R(0.55f, 0.92f));
                }
                Vector3 side = q * Quaternion.Euler(0f, i % 2 == 0 ? 50f : -50f, 0f) * Vector3.forward;
                Twig(b2, (side + Vector3.up * 0.55f).normalized, R(0.35f, 0.5f), R(0.4f, 0.6f));
            }
            Vector3 top = axis[axis.Length - 1];
            Vector3 l1 = top + new Vector3(R(-0.1f, 0.1f), 0.45f, R(-0.1f, 0.1f)), l2 = l1 + new Vector3(R(-0.1f, 0.1f), 0.42f, R(-0.1f, 0.1f));
            s.Path(BarkPearl, new[] { top, l1, l2 }, 0.14f, 0.06f, 0.05f);
            for (int k = 0; k < 3; k++)
            {
                var q = Quaternion.Euler(0f, yaw0 + 30f + k * 120f, 0f);
                Twig(l2, (q * Vector3.forward * 0.7f + Vector3.up).normalized, R(0.35f, 0.55f), R(0.6f, 0.85f));
            }

            // ---- cuts: shallow furrows up the scion's bark (their faces a shade darker than the bark, not stripes)
            for (int g = 0; g < 7; g++)
            {
                float a0 = yaw0 + g * (360f / 7f) + R(-10f, 10f);
                Vector3 prev = Vector3.zero;
                for (int k = 0; k <= 5; k++)
                {
                    float y = 0.95f + k * 0.27f;
                    Vector3 p = Axis(y) + Quaternion.Euler(0f, a0 + k * 5f, 0f) * Vector3.forward * (TrunkR(y) + 0.004f);
                    if (k > 0) s.CutRod(prev, p, 0.022f, 0.022f, 0.012f, BarkFurrow);
                    prev = p;
                }
            }
            // ---- paints: the rootstock's red-brown up to the graft, the orange grafting tape wound round it, the
            // soap-sap rising in three spirals under the pearly bark, the calyx colour at each twig's end
            s.PaintCyl(RootBark, new Vector3(0f, 0.15f, 0f), 1.3f, 1.08f);
            s.PaintCyl(Orange, Axis(0.69f), 0.36f, 0.035f, new Vector3(6f, 0f, 4f));
            s.PaintCyl(Orange, Axis(0.765f), 0.36f, 0.03f, new Vector3(6f, 0f, 4f));
            for (int sp = 0; sp < 3; sp++)
            {
                Vector3 prev = Vector3.zero;
                for (int k = 0; k <= 8; k++)
                {
                    float y = 0.85f + k * 0.2f;
                    Vector3 p = Axis(y) + Quaternion.Euler(0f, yaw0 + 20f + sp * 120f + k * 15f, 0f) * Vector3.forward * TrunkR(y);
                    if (k > 0) s.PaintRod(SapVein, prev, p, 0.017f);
                    prev = p;
                }
            }
            foreach (var m in mounts) s.PaintBall(Calyx, m.p, 0.09f);
            s.BuildAsync("Sdf_BubbleTree", body, "machine_tree_v" + v);          // big: computed in the background

            // ---- the calyx at each twig's end (its own fine sculpture, built once), its film blowing a bubble
            foreach (var m in mounts) BubbleMouth(body, m.p - m.d * 0.02f, m.d, 1.06f);
            var leaves = new List<(Vector3 p, Vector3 d, float size)>();
            foreach (var m in mounts) leaves.Add((m.p + m.d * 0.035f, m.d, m.size));

            // ---- the sap tap on the trunk (its spout blows a tiny bubble too), the soil probe beside the tree
            float tapAz = yaw0 + 180f + 15f;
            Vector3 tapAxis = Axis(1.05f), outward = Quaternion.Euler(0f, tapAz, 0f) * Vector3.forward;
            if (s.March(tapAxis + outward * 0.9f, tapAxis, out var hit, out var n))
            {
                var rot = Quaternion.LookRotation(new Vector3(n.x, 0f, n.z).normalized, Vector3.up);
                Vector3 spout = TreeTap(body, hit, rot);
                leaves.Add((spout, (rot * new Vector3(0f, -0.4f, 1f)).normalized, 0.06f));
            }
            float probeAz = tapAz + 38f;
            SoilProbe(t, Quaternion.Euler(0f, probeAz, 0f) * Vector3.forward * 0.85f, probeAz + 160f);

            var foliage = body.gameObject.AddComponent<BubbleFoliage>();
            foliage.at = leaves.ConvertAll(x => x.p).ToArray();
            foliage.dir = leaves.ConvertAll(x => x.d).ToArray();
            foliage.size = leaves.ConvertAll(x => x.size).ToArray();
            foliage.releaseEvery = 6f;

            // one collider: the trunk (the canopy is soap)
            var col = Node(growth, "Col", Vector3.zero);
            var cc = col.gameObject.AddComponent<CapsuleCollider>();
            cc.center = new Vector3(0f, 1.3f, 0f);
            cc.height = 2.7f;
            cc.radius = 0.3f;
            return true;
        }

        /// A calyx at a twig's end: the twig swelling into a flared cup, its rolled lip (where the soap film forms)
        /// and five little sepals under it. One fine sculpture shared by every twig of every tree.
        static void BubbleMouth(Transform parent, Vector3 at, Vector3 dir, float scale)
        {
            var s = new Sdf(0.008f);
            s.Rod(Calyx, new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.012f, 0f), 0.032f, 0.044f);
            s.Rod(Calyx, new Vector3(0f, 0.01f, 0f), new Vector3(0f, 0.048f, 0f), 0.046f, 0.064f, 0.012f);
            s.Torus(Calyx, new Vector3(0f, 0.054f, 0f), 0.062f, 0.016f, default, 0.008f);
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0f, i * 72f + 36f, 0f);
                s.Ellipsoid(Calyx, q * new Vector3(0f, 0.018f, 0.05f), new Vector3(0.022f, 0.012f, 0.032f), (q * Quaternion.Euler(-35f, 0f, 0f)).eulerAngles, 0.012f);
            }
            s.CutCyl(new Vector3(0f, 0.076f, 0f), 0.05f, 0.06f, 0.01f, default, 0.006f);     // the cup, where the sap pools
            var go = s.Build("Sdf_BubbleMouth", parent, "tree_mouth");
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            go.transform.localScale = Vector3.one * scale;
        }

        /// The sap tap: a bronze spile driven into the bark (collar, hook), its spout bending down over a little steel
        /// bucket hung on the hook by its bail, the soap-sap in it. Local +Z = out of the bark, origin on the bark.
        /// Returns (in the parent's space) the spout's mouth.
        static Vector3 TreeTap(Transform parent, Vector3 at, Quaternion rot)
        {
            var s = new Sdf(0.006f);
            s.Rod(Bronze, new Vector3(0f, 0f, -0.03f), new Vector3(0f, 0.004f, 0.075f), 0.014f, 0.012f);
            s.Torus(Bronze, new Vector3(0f, 0.002f, 0.012f), 0.02f, 0.006f, new Vector3(90f, 0f, 0f), 0.004f);
            s.Rod(Bronze, new Vector3(0f, 0.004f, 0.075f), new Vector3(0f, -0.02f, 0.098f), 0.012f, 0.011f, 0.006f);
            s.Rod(Steel, new Vector3(0f, 0.008f, 0.045f), new Vector3(0f, 0.032f, 0.052f), 0.0055f, 0.005f, 0.002f);
            Vector3 bc = new Vector3(0f, -0.13f, 0.105f);
            s.Cyl(Steel, bc, 0.06f, 0.11f, 0.012f);
            s.Torus(Steel, bc + new Vector3(0f, 0.055f, 0f), 0.06f, 0.0065f, default, 0.003f);
            s.Path(Steel, new[] { bc + new Vector3(-0.062f, 0.04f, 0f), bc + new Vector3(-0.045f, 0.13f, -0.02f), new Vector3(0f, 0.036f, 0.052f),
                                  bc + new Vector3(0.045f, 0.13f, -0.02f), bc + new Vector3(0.062f, 0.04f, 0f) }, 0.0048f, 0.0048f, 0.002f);
            s.CutRod(new Vector3(0f, -0.004f, 0.088f), new Vector3(0f, -0.03f, 0.1f), 0.0065f, 0.0065f, 0.002f, SapGloss);
            s.CutCyl(bc + new Vector3(0f, 0.025f, 0f), 0.052f, 0.11f, 0.006f, default, 0.003f, Steel);
            s.Cyl(SapGloss, bc + new Vector3(0f, -0.017f, 0f), 0.052f, 0.036f, 0.004f);
            var go = s.Build("Sdf_SapTap", parent, "tree_tap");
            go.transform.localPosition = at;
            go.transform.localRotation = rot;
            return at + rot * new Vector3(0f, -0.034f, 0.1f);
        }

        /// The UN's soil probe planted beside each tree: a steel stake, a white box with an orange band, a tiny
        /// solar panel on top and a green light: all is well.
        static void SoilProbe(Transform parent, Vector3 at, float yaw)
        {
            var s = new Sdf(0.006f);
            s.Rod(Steel, new Vector3(0f, -0.12f, 0f), new Vector3(0f, 0.36f, 0f), 0.011f, 0.011f);
            s.Rod(Steel, new Vector3(0f, -0.15f, 0f), new Vector3(0f, -0.12f, 0f), 0.004f, 0.011f, 0.002f);
            s.Box(White, new Vector3(0f, 0.4f, 0f), new Vector3(0.07f, 0.09f, 0.045f), 0.012f, default, 0.01f);
            s.Box(Orange, new Vector3(0f, 0.37f, 0f), new Vector3(0.074f, 0.016f, 0.049f), 0.005f, default, 0.003f);
            s.Box(SolarCell, new Vector3(0f, 0.455f, 0.006f), new Vector3(0.082f, 0.012f, 0.062f), 0.003f, new Vector3(-25f, 0f, 0f), 0.004f);
            s.Ball(Green, new Vector3(0.018f, 0.415f, -0.024f), 0.0075f, 0.002f);
            var go = s.Build("Sdf_SoilProbe", parent, "tree_probe");
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(3f, yaw, -2f);
        }

        /// The seed gun's sprout: the same GMO plant, young. Three roots gripping the regolith, the red-brown
        /// rootstock up to its orange graft tape, a pearly shoot with two cupped seed leaves, three stems each ending
        /// in a calyx with a little bubble.
        static bool SculptBubbleSprout(Transform t, out Transform growth, out float h, out float r)
        {
            int seed = Mathf.Abs(VariantSeed);
            h = 0.55f; r = 0.2f;
            growth = Node(t, "Growth", Vector3.zero);
            var body = Node(growth, "Body", Vector3.zero, new Vector3(0f, (seed * 47) % 360, 0f));
            var s = new Sdf(0.008f);
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f + 20f, 0f);
                s.Path(RootBark, new[] { q * new Vector3(0f, 0.04f, 0.01f), q * new Vector3(0f, 0f, 0.05f), q * new Vector3(0f, -0.025f, 0.09f) }, 0.014f, 0.007f, 0.012f);
            }
            Vector3 tip0 = new Vector3(0.004f, 0.36f, 0f);
            s.Path(BarkPearl, new[] { new Vector3(0f, -0.03f, 0f), new Vector3(0.012f, 0.14f, 0.005f), new Vector3(-0.008f, 0.28f, 0.01f), tip0 }, 0.02f, 0.012f);
            for (int sd = -1; sd <= 1; sd += 2)
                s.Ellipsoid(Calyx, new Vector3(sd * 0.05f, 0.17f, 0f), new Vector3(0.045f, 0.012f, 0.025f), new Vector3(0f, 0f, sd * -25f), 0.012f);
            var at = new List<Vector3>();
            var dir = new List<Vector3>();
            var size = new List<float>();
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f + 40f, 0f);
                Vector3 d = (q * Vector3.forward * (i == 0 ? 0.35f : 0.75f) + Vector3.up).normalized;
                Vector3 tip = tip0 + d * (0.09f + 0.03f * i);
                s.Path(BarkPearl, new[] { tip0, Vector3.Lerp(tip0, tip, 0.5f) + Vector3.up * 0.01f, tip }, 0.011f, 0.009f, 0.006f);
                s.Rod(Calyx, tip - d * 0.01f, tip + d * 0.012f, 0.011f, 0.02f, 0.006f);
                s.Torus(Calyx, tip + d * 0.016f, 0.02f, 0.0065f, Quaternion.FromToRotation(Vector3.up, d).eulerAngles, 0.004f);
                at.Add(tip + d * 0.02f);
                dir.Add(d);
                size.Add(0.12f + 0.04f * i);
            }
            s.PaintCyl(RootBark, Vector3.zero, 0.15f, 0.14f);
            s.PaintCyl(Orange, new Vector3(0f, 0.08f, 0f), 0.05f, 0.018f, new Vector3(8f, 0f, 5f));
            s.Build("Sdf_BubbleSprout", body, "machine_sprout");
            var foliage = body.gameObject.AddComponent<BubbleFoliage>();
            foliage.at = at.ToArray();
            foliage.dir = dir.ToArray();
            foliage.size = size.ToArray();
            foliage.releaseEvery = 14f;
            return true;
        }

        // ================================================================== the bubble wind turbine

        /// The v1 bubble wand grown giant (13.7 m) and planted in the ground as a wind turbine. The foot: the wand's
        /// orange handle, finger grooves and all, gripped by the bronze collar of a socket sunk in the regolith on four
        /// buttresses, beside the soap tank (sight glass) and its pump. A telescopic white mast (how it fitted in a
        /// delivery capsule: bronze collars between the sections), the soap pipe running up it, climbing rungs up the
        /// back. The head turns on a yaw bearing with two drive motors: the v1's white neck, a bronze clamp, a fork
        /// bracing the hollow bronze ring like a slingshot; pores along the ring's inner edge wet the film, a few
        /// drips of soap hang under it; an anemometer on top (it spins), a red light. BubbleTurbine blows the bubbles.
        static bool SculptBubbleTurbine(Transform t, out Transform spinner, out float h, out float r)
        {
            h = 13.7f; r = 1.1f;
            // ---- the foot
            var f = new Sdf(0.022f);
            f.Cyl(Dark, new Vector3(0f, 0.12f, 0f), 1.0f, 0.55f, 0.14f);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                f.Rod(Dark, q * new Vector3(0f, 0.32f, 0.82f), q * new Vector3(0f, 1.05f, 0.34f), 0.09f, 0.07f, 0.08f);
            }
            f.Cyl(Bronze, new Vector3(0f, 0.47f, 0f), 0.42f, 0.2f, 0.06f, default, 0.06f);
            f.Torus(Bronze, new Vector3(0f, 0.58f, 0f), 0.37f, 0.06f, default, 0.03f);
            f.Cyl(Orange, new Vector3(0f, 1.5f, 0f), 0.34f, 1.9f, 0.12f, default, 0.04f);
            f.Rod(White, new Vector3(0f, 2.35f, 0f), new Vector3(0f, 2.75f, 0f), 0.3f, 0.235f, 0.08f);
            Vector3 tk = new Vector3(0.68f, 0f, 0f);
            f.Cyl(White, tk + new Vector3(0f, 0.86f, 0f), 0.28f, 0.95f, 0.12f, default, 0.05f);
            f.Torus(Orange, tk + new Vector3(0f, 1.12f, 0f), 0.285f, 0.03f, default, 0.015f);
            f.Cyl(Bronze, tk + new Vector3(0f, 1.36f, 0f), 0.12f, 0.08f, 0.03f, default, 0.04f);
            f.Box(Bronze, new Vector3(0.4f, 0.6f, -0.14f), new Vector3(0.22f, 0.24f, 0.2f), 0.05f, default, 0.05f);
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0f, i * 45f + 22.5f, 0f);
                f.Cyl(Bronze, q * new Vector3(0f, 0.41f, 0.84f), 0.04f, 0.05f, 0.012f, default, 0.01f);
            }
            // cuts: the handle's finger grooves, the tank's sight glass (the soap's level)
            for (int i = 0; i < 6; i++) f.CutTorus(new Vector3(0f, 0.85f + i * 0.27f, 0f), 0.35f, 0.035f, default, 0.015f, OrangeDeep);
            f.CutBox(tk + new Vector3(0.27f, 0.84f, 0f), new Vector3(0.06f, 0.5f, 0.07f), 0.02f, default, 0.008f, SapGloss);
            // the soap pipe from the pump up the handle (re-added over the grooves), held by clamps
            Vector3 pd = new Vector3(0.725f, 0f, -0.689f);
            f.Path(Bronze, new[] { new Vector3(0.4f, 0.62f, -0.24f), new Vector3(0.36f, 0.9f, -0.27f), pd * 0.4f + Vector3.up * 1.2f, pd * 0.395f + Vector3.up * 2.3f,
                                   pd * 0.3f + Vector3.up * 2.72f }, 0.035f, 0.035f, 0.02f);
            for (int i = 0; i < 3; i++) f.Box(Steel, pd * 0.395f + Vector3.up * (1.3f + i * 0.4f), new Vector3(0.1f, 0.05f, 0.1f), 0.02f, new Vector3(0f, 46.5f, 0f), 0.01f);
            f.BuildAsync("Sdf_TurbineFoot", t, "machine_bubble_wind_foot");     // the three big parts: in the background
            // colliders: the plinth (a real cylinder, not the sculptor's cross of capsules), the handle, the tank
            var plinth = Node(t, "ColPlinth", new Vector3(0f, 0.12f, 0f));
            plinth.localScale = new Vector3(2f, 0.275f, 2f);
            var pmc = plinth.gameObject.AddComponent<MeshCollider>();
            pmc.sharedMesh = ColCylinder;
            pmc.convex = true;
            ColCapsule(t, new Vector3(0f, 0.45f, 0f), new Vector3(0f, 2.75f, 0f), 0.34f);
            ColCapsule(t, tk + new Vector3(0f, 0.4f, 0f), tk + new Vector3(0f, 1.38f, 0f), 0.28f);

            // ---- the telescopic mast
            var m = new Sdf(0.02f);
            m.Rod(White, new Vector3(0f, 2.7f, 0f), new Vector3(0f, 5.1f, 0f), 0.235f, 0.22f);
            m.Cyl(Bronze, new Vector3(0f, 5.1f, 0f), 0.25f, 0.14f, 0.04f, default, 0.03f);
            m.Rod(White, new Vector3(0f, 5.1f, 0f), new Vector3(0f, 7.3f, 0f), 0.19f, 0.175f, 0.03f);
            m.Cyl(Bronze, new Vector3(0f, 7.3f, 0f), 0.205f, 0.13f, 0.035f, default, 0.03f);
            m.Rod(White, new Vector3(0f, 7.3f, 0f), new Vector3(0f, 8.62f, 0f), 0.155f, 0.145f, 0.03f);
            for (int c = 0; c < 2; c++)
                for (int i = 0; i < 8; i++)
                {
                    float y = c == 0 ? 5.1f : 7.3f, rr = c == 0 ? 0.25f : 0.205f;
                    m.Ball(Steel, new Vector3(0f, y, 0f) + Quaternion.Euler(0f, i * 45f, 0f) * new Vector3(0f, 0f, rr), 0.022f, 0.006f);
                }
            m.Path(Bronze, new[] { pd * 0.3f + Vector3.up * 2.72f, pd * 0.285f + Vector3.up * 3f, pd * 0.27f + Vector3.up * 5f, pd * 0.24f + Vector3.up * 5.3f,
                                   pd * 0.225f + Vector3.up * 7.2f, pd * 0.2f + Vector3.up * 7.45f, pd * 0.195f + Vector3.up * 8.55f }, 0.035f, 0.035f, 0.02f);
            Vector3 back = -pd, sideR = Vector3.Cross(back, Vector3.up).normalized;
            for (int i = 0; i < 16; i++)
            {
                float y = 2.95f + i * 0.36f;
                float rm = y < 5.1f ? 0.23f : y < 7.3f ? 0.185f : 0.15f;
                Vector3 c0 = back * (rm * 0.4f) + Vector3.up * y, o0 = back * (rm + 0.15f) + Vector3.up * y;
                m.Rod(Steel, c0 + sideR * 0.13f, o0 + sideR * 0.13f, 0.016f, 0.016f, 0.01f);
                m.Rod(Steel, c0 - sideR * 0.13f, o0 - sideR * 0.13f, 0.016f, 0.016f, 0.01f);
                m.Rod(Steel, o0 + sideR * 0.13f, o0 - sideR * 0.13f, 0.017f, 0.017f, 0.006f);
            }
            m.BuildAsync("Sdf_TurbineMast", t, "machine_bubble_wind_mast");
            m.Colliders(t, 0.3f);

            // ---- the head (turns to face the wind; +Z = downwind, where the bubble grows)
            var head = Node(t, "Head", new Vector3(0f, 8.62f, 0f));
            const float ringR = 2.0f, tube = 0.12f;
            Vector3 rc = new Vector3(0f, 2.72f, 0f);
            var hs = new Sdf(0.022f);
            hs.Cyl(Bronze, new Vector3(0f, 0.09f, 0f), 0.24f, 0.18f, 0.05f);
            hs.Torus(Steel, new Vector3(0f, 0.1f, 0f), 0.25f, 0.035f, default, 0.02f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                hs.Box(Dark, new Vector3(sd * 0.3f, 0.12f, 0f), new Vector3(0.14f, 0.2f, 0.16f), 0.04f, default, 0.04f);
                hs.Cyl(Bronze, new Vector3(sd * 0.3f, 0.25f, 0f), 0.05f, 0.06f, 0.015f, default, 0.02f);
            }
            hs.Rod(White, new Vector3(0f, 0.18f, 0f), new Vector3(0f, 0.62f, 0f), 0.17f, 0.15f, 0.05f);
            hs.Box(Bronze, new Vector3(0f, 0.66f, 0f), new Vector3(0.46f, 0.22f, 0.3f), 0.07f, default, 0.05f);
            float brace = 42f * Mathf.Deg2Rad;
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 onRing = rc + new Vector3(sd * Mathf.Sin(brace), -Mathf.Cos(brace), 0f) * ringR;
                hs.Path(White, new[] { new Vector3(sd * 0.17f, 0.7f, 0f), new Vector3(sd * 0.6f, 0.95f, 0f), onRing }, 0.1f, 0.075f, 0.06f);
            }
            hs.Torus(Bronze, rc, ringR, tube, new Vector3(90f, 0f, 0f), 0.06f);
            hs.Path(Bronze, new[] { new Vector3(-0.2f, 0.62f, -0.13f), new Vector3(-0.62f, 0.9f, -0.13f),
                                    rc + new Vector3(-Mathf.Sin(brace), -Mathf.Cos(brace), 0f) * ringR + new Vector3(0f, 0f, -0.1f) }, 0.028f, 0.028f, 0.02f);
            hs.Cyl(Bronze, rc + Vector3.up * (ringR + tube + 0.04f), 0.06f, 0.12f, 0.02f, default, 0.04f);
            foreach (float a in new[] { 157f, 166f, 199f })
            {
                float ar = a * Mathf.Deg2Rad;
                hs.Ellipsoid(SapGloss, rc + new Vector3(Mathf.Sin(ar), Mathf.Cos(ar), 0f) * ringR + new Vector3(0f, -tube - 0.035f, 0f), new Vector3(0.03f, 0.055f, 0.03f), default, 0.035f);
            }
            hs.Ball(Red, new Vector3(0f, 0.8f, -0.16f), 0.045f, 0.01f);
            // cuts: the pores along the ring's inner edge, where the soap seeps out to wet the film
            for (int i = 0; i < 24; i++)
            {
                float a = (i + 0.5f) * 15f * Mathf.Deg2Rad;
                hs.CutBall(rc + new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * (ringR - tube - 0.004f), 0.032f, 0.008f, SapGloss);
            }
            SdfEmblem(hs, new Vector3(0f, 0.66f, -0.15f), 0.075f, Vector3.back);
            hs.BuildAsync("Sdf_TurbineHead", head, "machine_bubble_wind_head");

            // the anemometer on top of the ring: three cups on a hub (it spins with the wind)
            var vane = Node(head, "Anemometer", rc + Vector3.up * (ringR + tube + 0.1f));
            var an = new Sdf(0.008f);
            an.Cyl(Steel, Vector3.zero, 0.022f, 0.1f, 0.008f);
            an.Cyl(Bronze, new Vector3(0f, 0.06f, 0f), 0.035f, 0.04f, 0.012f, default, 0.01f);
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f, 0f);
                Vector3 tip = q * new Vector3(0f, 0.07f, 0.17f);
                an.Rod(Steel, new Vector3(0f, 0.07f, 0f), tip, 0.009f, 0.008f, 0.006f);
                an.Ball(White, tip, 0.045f, 0.008f);
                an.CutBall(tip + q * Vector3.right * 0.022f, 0.04f, 0.004f, Orange);
            }
            an.Build("Sdf_Anemometer", vane, "machine_bubble_wind_anemometer");
            spinner = vane;

            var turbine = t.gameObject.AddComponent<BubbleTurbine>();
            turbine.head = head;
            turbine.ringCenter = rc;
            return true;
        }

        /// A capsule collider from a to b.
        static void ColCapsule(Transform p, Vector3 a, Vector3 b, float radius)
        {
            var n = Node(p, "Col", (a + b) * 0.5f);
            n.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            var c = n.gameObject.AddComponent<CapsuleCollider>();
            c.direction = 1;
            c.radius = radius;
            c.height = (b - a).magnitude + 2f * radius;
        }
    }
}
