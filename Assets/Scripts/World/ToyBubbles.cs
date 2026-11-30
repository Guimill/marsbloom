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

        /// The seed gun's sprout: one of the fifteen GMO bubble plants (chosen by the plant's id), growing.
        static bool SculptBubbleSprout(Transform t, out Transform growth, out float h, out float r)
        {
            int seed = Mathf.Abs(VariantSeed);
            h = 0.6f; r = 0.25f;
            growth = Node(t, "Growth", Vector3.zero);
            var body = Node(growth, "Body", Vector3.zero, new Vector3(0f, (seed * 47) % 360, 0f));
            BubblePlant(seed % PlantVariants, body, 14f, false);
            return true;
        }

        // ================================================================== the fifteen GMO bubble plants

        /// How many kinds of bubble plant there are (the wild ones of the plain, the seed gun's).
        public const int PlantVariants = 15;

        static Material stemCoral, stemPeach, stemLilac, stemCream, podAmber;
        static Material StemCoral => stemCoral ? stemCoral : (stemCoral = Matte(new Color(0.93f, 0.6f, 0.62f), 0.5f));
        static Material StemPeach => stemPeach ? stemPeach : (stemPeach = Matte(new Color(0.97f, 0.78f, 0.62f), 0.5f));
        static Material StemLilac => stemLilac ? stemLilac : (stemLilac = Matte(new Color(0.74f, 0.62f, 0.9f), 0.5f));
        static Material StemCream => stemCream ? stemCream : (stemCream = Matte(new Color(0.95f, 0.9f, 0.8f), 0.45f));
        static Material PodAmber => podAmber ? podAmber : (podAmber = Matte(new Color(0.98f, 0.7f, 0.35f), 0.6f));

        /// Starts the fifteen plant sculptures in the background (at the beginning of the world's build: they are done
        /// by the time the plants are placed). Returns the holder to destroy once they are finished.
        public static GameObject PrewarmBubblePlants()
        {
            var holder = new GameObject("PlantPrewarm");
            holder.SetActive(false);
            for (int v = 0; v < PlantVariants; v++)
                PlantSculpture(v, new List<(Vector3, Vector3, float)>()).BuildAsync("Sdf_BubblePlant" + v, holder.transform, "bubbleplant_v" + v);
            return holder;
        }

        /// One of the fifteen GMO bubble plants: its sculpted body (one per kind, shared) and its bubbles. Origin on
        /// the ground. `leavesNow`: make the bubbles at once (a wild plant); a machine (the seed gun's sprout) gets
        /// them after its mesh merging.
        public static Transform BubblePlant(int variant, Transform parent, float releaseEvery, bool leavesNow)
        {
            variant = ((variant % PlantVariants) + PlantVariants) % PlantVariants;
            var root = new GameObject("BubblePlant" + variant).transform;
            root.SetParent(parent, false);
            var mounts = new List<(Vector3 p, Vector3 d, float size)>();
            PlantSculpture(variant, mounts).BuildAsync("Sdf_BubblePlant" + variant, root, "bubbleplant_v" + variant);
            var f = root.gameObject.AddComponent<BubbleFoliage>();
            f.at = mounts.ConvertAll(x => x.p).ToArray();
            f.dir = mounts.ConvertAll(x => x.d).ToArray();
            f.size = mounts.ConvertAll(x => x.size).ToArray();
            f.releaseEvery = releaseEvery;
            if (leavesNow) f.AfterBake();
            return root;
        }

        /// Point at u (0..1) along a polyline.
        static Vector3 Along(IList<Vector3> pts, float u)
        {
            float k = Mathf.Clamp01(u) * (pts.Count - 1);
            int i = Mathf.Min(pts.Count - 2, Mathf.FloorToInt(k));
            return Vector3.Lerp(pts[i], pts[i + 1], k - i);
        }

        /// The sculpture of a bubble plant, and where its bubbles grow (no green anywhere: their leaves are the
        /// bubbles). 0 young bubble tree, 1 tulip, 2 tuft, 3 fern, 4 puffball, 5 reeds, 6 coral, 7 cactus,
        /// 8 mushroom, 9 weeping willow, 10 creeper, 11 lanterns, 12 bamboo, 13 star rosette, 14 spiral.
        static Sdf PlantSculpture(int v, List<(Vector3 p, Vector3 d, float size)> mounts)
        {
            var rnd = new System.Random(101 + v * 31);
            float R(float lo, float hi) => lo + (float)rnd.NextDouble() * (hi - lo);
            void Bub(Vector3 p, Vector3 d, float size) => mounts.Add((p, d.normalized, size));
            Vector3 Yaw(float deg, Vector3 x) => Quaternion.Euler(0f, deg, 0f) * x;
            float cell = 0.008f;
            // a calyx with its rolled lip at the end of a stem: where the film forms
            void Cup(Sdf c, Vector3 tip, Vector3 d, float r, Material m)
            {
                d = d.normalized;
                c.Rod(m, tip - d * r * 0.6f, tip + d * r * 0.5f, r * 0.55f, r, r * 0.4f);
                c.Torus(m, tip + d * r * 0.6f, r * 0.95f, Mathf.Max(cell * 0.8f, r * 0.28f), Quaternion.FromToRotation(Vector3.up, d).eulerAngles, r * 0.3f);
            }
            Sdf s;
            switch (v)
            {
                default:
                case 0:     // the young bubble tree: rootstock, graft tape, pearly shoot, seed leaves, three calyxes
                {
                    s = new Sdf(cell = 0.008f);
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f + 20f, 0f);
                        s.Path(RootBark, new[] { q * new Vector3(0f, 0.06f, 0.015f), q * new Vector3(0f, 0f, 0.075f), q * new Vector3(0f, -0.04f, 0.135f) }, 0.02f, 0.01f, 0.018f);
                    }
                    Vector3 top = new Vector3(0.006f, 0.54f, 0f);
                    s.Path(BarkPearl, new[] { new Vector3(0f, -0.04f, 0f), new Vector3(0.018f, 0.21f, 0.008f), new Vector3(-0.012f, 0.42f, 0.015f), top }, 0.03f, 0.018f);
                    for (int sd = -1; sd <= 1; sd += 2)
                        s.Ellipsoid(Calyx, new Vector3(sd * 0.075f, 0.25f, 0f), new Vector3(0.068f, 0.018f, 0.038f), new Vector3(0f, 0f, sd * -25f), 0.018f);
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f + 40f, 0f);
                        Vector3 d = (q * Vector3.forward * (i == 0 ? 0.35f : 0.75f) + Vector3.up).normalized;
                        Vector3 tip = top + d * (0.13f + 0.045f * i);
                        s.Path(BarkPearl, new[] { top, Vector3.Lerp(top, tip, 0.5f) + Vector3.up * 0.015f, tip }, 0.016f, 0.013f, 0.009f);
                        Cup(s, tip, d, 0.024f, Calyx);
                        Bub(tip + d * 0.03f, d, 0.18f + 0.06f * i);
                    }
                    s.PaintCyl(RootBark, Vector3.zero, 0.22f, 0.2f);
                    s.PaintCyl(Orange, new Vector3(0f, 0.12f, 0f), 0.07f, 0.026f, new Vector3(8f, 0f, 5f));
                    break;
                }
                case 1:     // tulip: three cupped lobes at the foot, a coral stem with a bud, one big bubble on top
                {
                    s = new Sdf(cell = 0.008f);
                    for (int i = 0; i < 3; i++)
                        s.Ellipsoid(Calyx, Yaw(i * 120f, new Vector3(0f, 0.03f, 0.06f)), new Vector3(0.035f, 0.014f, 0.065f), new Vector3(-20f, i * 120f, 0f), 0.02f);
                    Vector3 t1 = new Vector3(0f, 0.68f, 0f);
                    s.Path(StemCoral, new[] { new Vector3(0f, -0.02f, 0f), new Vector3(0.02f, 0.3f, 0.01f), new Vector3(-0.012f, 0.55f, 0f), t1 }, 0.018f, 0.012f, 0.02f);
                    s.Ellipsoid(PodAmber, new Vector3(0.026f, 0.36f, 0.008f), new Vector3(0.013f, 0.022f, 0.013f), new Vector3(0f, 0f, -25f), 0.008f);
                    Cup(s, t1, Vector3.up, 0.036f, Calyx);
                    Bub(t1 + Vector3.up * 0.045f, Vector3.up, 0.32f);
                    break;
                }
                case 2:     // tuft: nine lilac blades out of a root clump, a little bubble at each tip
                {
                    s = new Sdf(cell = 0.0085f);
                    s.Ellipsoid(RootBark, new Vector3(0f, 0.005f, 0f), new Vector3(0.06f, 0.03f, 0.06f));
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 40f + R(-12f, 12f), hh = R(0.26f, 0.46f), lean = R(0.08f, 0.2f);
                        Vector3 b0 = Yaw(a, new Vector3(0f, 0.01f, 0.02f)), b1 = Yaw(a, new Vector3(0f, hh * 0.55f, lean * 0.45f)), b2 = Yaw(a, new Vector3(0f, hh, lean));
                        s.Path(StemLilac, new[] { b0, b1, b2 }, 0.011f, 0.0075f, 0.01f);
                        Vector3 d = (b2 - b1).normalized;
                        Bub(b2 + d * 0.01f, d, R(0.045f, 0.085f));
                    }
                    break;
                }
                case 3:     // fern: five arching peach fronds, bubble beads hanging under them; a fiddlehead still curled
                {
                    s = new Sdf(cell = 0.01f);
                    s.Ellipsoid(RootBark, new Vector3(0f, 0.01f, 0f), new Vector3(0.06f, 0.035f, 0.06f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f + R(-10f, 10f), reach = R(0.38f, 0.5f);
                        Vector3[] fr = { new Vector3(0f, 0.02f, 0f), Yaw(a, new Vector3(0f, 0.24f, reach * 0.25f)), Yaw(a, new Vector3(0f, 0.36f, reach * 0.6f)),
                                         Yaw(a, new Vector3(0f, 0.32f, reach * 0.88f)), Yaw(a, new Vector3(0f, 0.2f, reach)) };
                        s.Path(StemPeach, fr, 0.016f, 0.008f, 0.012f);
                        for (int k = 0; k < 5; k++)
                        {
                            Vector3 d = (Vector3.down * 0.8f + Yaw(a, Vector3.forward) * 0.4f).normalized;
                            Bub(Along(fr, 0.35f + k * 0.15f) + d * 0.012f, d, Mathf.Lerp(0.09f, 0.045f, k / 4f));
                        }
                    }
                    var curl = new List<Vector3> { new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.09f, 0.005f) };
                    Vector3 cc = new Vector3(0f, 0.165f, 0.02f);
                    for (int k = 0; k <= 8; k++)
                    {
                        float ang = (-90f + k * 40f) * Mathf.Deg2Rad, rr = Mathf.Lerp(0.035f, 0.013f, k / 8f);
                        curl.Add(cc + new Vector3(0f, Mathf.Sin(ang) * rr, -Mathf.Cos(ang) * rr));
                    }
                    s.Path(StemPeach, curl, 0.012f, 0.008f, 0.01f);
                    break;
                }
                case 4:     // puffball: a rosette at the foot, a cream stem, a head bristling with tiny bubbles
                {
                    s = new Sdf(cell = 0.008f);
                    for (int i = 0; i < 4; i++)
                        s.Ellipsoid(Calyx, Yaw(i * 90f + 45f, new Vector3(0f, 0.015f, 0.07f)), new Vector3(0.03f, 0.01f, 0.07f), new Vector3(-8f, i * 90f + 45f, 0f), 0.02f);
                    Vector3 hd = new Vector3(0.01f, 0.55f, 0f);
                    s.Path(StemCream, new[] { new Vector3(0f, -0.01f, 0f), new Vector3(0.025f, 0.3f, 0.008f), hd }, 0.012f, 0.009f, 0.015f);
                    s.Ball(Calyx, hd, 0.026f, 0.01f);
                    for (int k = 0; k < 18; k++)
                    {
                        float yy = 1f - 2f * (k + 0.5f) / 18f, rad = Mathf.Sqrt(1f - yy * yy), th = k * 2.39996f;
                        Vector3 d = new Vector3(Mathf.Cos(th) * rad, yy, Mathf.Sin(th) * rad);
                        if (d.y < -0.6f) continue;                       // not into the stem
                        Bub(hd + d * 0.024f, d, R(0.05f, 0.065f));
                    }
                    break;
                }
                case 5:     // reeds: five tall cream stems ringed with amber nodes, a calyx and a bubble on each
                {
                    s = new Sdf(cell = 0.011f);
                    s.Ellipsoid(RootBark, new Vector3(0f, 0.01f, 0f), new Vector3(0.08f, 0.04f, 0.08f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f + R(-15f, 15f), hh = R(0.7f, 1.1f);
                        Vector3 b0 = Yaw(a, new Vector3(0f, 0.01f, 0.035f)), top = Yaw(a, new Vector3(0f, hh, R(0.05f, 0.14f)));
                        s.Rod(StemCream, b0, top, 0.014f, 0.01f, 0.012f);
                        var up = Quaternion.FromToRotation(Vector3.up, top - b0).eulerAngles;
                        for (float y = 0.18f; y < hh - 0.08f; y += 0.2f) s.Torus(PodAmber, Vector3.Lerp(b0, top, y / hh), 0.013f, 0.0095f, up, 0.006f);
                        Vector3 d = (top - b0).normalized;
                        Cup(s, top, d, 0.022f, Calyx);
                        Bub(top + d * 0.025f, d, R(0.12f, 0.17f));
                    }
                    break;
                }
                case 6:     // coral: a coral-pink trunk forking twice, swollen joints, a calyx and bubble at each tip
                {
                    s = new Sdf(cell = 0.009f);
                    Vector3 c0 = new Vector3(0f, 0.17f, 0f);
                    s.Rod(StemCoral, new Vector3(0f, -0.02f, 0f), c0, 0.032f, 0.026f);
                    s.Ball(StemCoral, c0, 0.034f, 0.02f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f + R(-15f, 15f);
                        Vector3 c1 = c0 + Yaw(a, new Vector3(0f, 0.13f, 0.1f));
                        s.Rod(StemCoral, c0, c1, 0.024f, 0.018f, 0.015f);
                        s.Ball(StemCoral, c1, 0.024f, 0.012f);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            Vector3 c2 = c1 + Yaw(a + k * 35f, new Vector3(0f, 0.12f, 0.06f));
                            s.Rod(StemCoral, c1, c2, 0.017f, 0.012f, 0.01f);
                            Vector3 d = (c2 - c1).normalized;
                            Cup(s, c2, d, 0.018f, Calyx);
                            Bub(c2 + d * 0.02f, d, R(0.08f, 0.12f));
                        }
                    }
                    break;
                }
                case 7:     // cactus: a ribbed lavender column with two arms, amber areoles budding little bubbles
                {
                    s = new Sdf(cell = 0.009f);
                    s.Rod(StemLilac, new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0.5f, 0f), 0.07f, 0.06f);
                    s.Ball(StemLilac, new Vector3(0f, 0.5f, 0f), 0.06f, 0.03f);
                    for (int sd = -1; sd <= 1; sd += 2)
                    {
                        float lift = sd > 0 ? 0.06f : 0f;
                        Vector3 a0 = new Vector3(sd * 0.05f, 0.24f + lift, 0f), a1 = new Vector3(sd * 0.15f, 0.27f + lift, 0f), a2 = new Vector3(sd * 0.16f, 0.4f + lift, 0f);
                        s.Path(StemLilac, new[] { a0, a1, a2 }, 0.04f, 0.035f, 0.03f);
                        s.Ball(StemLilac, a2, 0.035f, 0.015f);
                        Bub(a2 + Vector3.up * 0.03f, Vector3.up, 0.1f);
                    }
                    for (int i = 0; i < 8; i++)
                        s.CutRod(Yaw(i * 45f, new Vector3(0f, 0.05f, 0.074f)), Yaw(i * 45f, new Vector3(0f, 0.46f, 0.064f)), 0.012f, 0.012f, 0.006f, BarkFurrow);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 45f + 22.5f, y = 0.1f + (i % 4) * 0.1f;
                        Vector3 p = Yaw(a, new Vector3(0f, y, 0.068f - y * 0.02f));
                        s.Ball(PodAmber, p, 0.011f, 0.004f);
                        if (i % 3 == 0) Bub(p, Yaw(a, new Vector3(0f, 0.3f, 1f)), R(0.05f, 0.075f));
                    }
                    Bub(new Vector3(0f, 0.55f, 0f), Vector3.up, 0.14f);
                    break;
                }
                case 8:     // mushroom: a pearly cap with coral gills, a ring on the stalk, dew bubbles under the rim, a baby
                {
                    s = new Sdf(cell = 0.008f);
                    s.Ellipsoid(Calyx, new Vector3(0.01f, 0.33f, 0f), new Vector3(0.16f, 0.065f, 0.16f));
                    s.CutBall(new Vector3(0.01f, 0.18f, 0f), 0.16f, 0.02f, StemCoral);
                    s.Rod(StemCream, new Vector3(0f, -0.02f, 0f), new Vector3(0.01f, 0.31f, 0f), 0.034f, 0.026f, 0.02f);
                    s.Torus(StemCream, new Vector3(0.005f, 0.2f, 0f), 0.03f, 0.009f, default, 0.006f);
                    s.Rod(StemCream, new Vector3(0.13f, -0.01f, 0.08f), new Vector3(0.13f, 0.09f, 0.08f), 0.013f, 0.011f);
                    s.Ellipsoid(Calyx, new Vector3(0.13f, 0.1f, 0.08f), new Vector3(0.05f, 0.025f, 0.05f), default, 0.01f);
                    for (int i = 0; i < 7; i++)
                        Bub(new Vector3(0.01f, 0.285f, 0f) + Yaw(i * 51.4f + R(-8f, 8f), new Vector3(0f, 0f, 0.125f)), Vector3.down, R(0.05f, 0.08f));
                    break;
                }
                case 9:     // weeping willow: a short pearly trunk, seven lilac strands arching out and down, beaded
                {
                    s = new Sdf(cell = 0.01f);
                    Vector3 kt = new Vector3(0f, 0.36f, 0f);
                    s.Rod(BarkPearl, new Vector3(0f, -0.03f, 0f), kt, 0.045f, 0.03f);
                    s.Ball(BarkPearl, kt, 0.04f, 0.02f);
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * (360f / 7f) + R(-10f, 10f), reach = R(0.26f, 0.36f);
                        Vector3[] st = { kt, kt + Yaw(a, new Vector3(0f, 0.07f, reach * 0.35f)), kt + Yaw(a, new Vector3(0f, 0.04f, reach * 0.75f)),
                                         kt + Yaw(a, new Vector3(0f, -0.12f, reach)), kt + Yaw(a, new Vector3(0f, -0.26f, reach * 1.04f)) };
                        s.Path(StemLilac, st, 0.013f, 0.009f, 0.01f);
                        Bub(st[4] + Vector3.down * 0.01f, Vector3.down, R(0.07f, 0.09f));
                        Bub(Along(st, 0.62f), Vector3.down + Yaw(a, Vector3.forward) * 0.3f, 0.05f);
                    }
                    break;
                }
                case 10:    // creeper: five wavy coral runners along the ground, pearls of bubbles sitting on them
                {
                    s = new Sdf(cell = 0.01f);
                    s.Ellipsoid(Calyx, new Vector3(0f, 0.035f, 0f), new Vector3(0.065f, 0.045f, 0.065f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f + R(-12f, 12f), len = R(0.38f, 0.5f);
                        var run = new List<Vector3>();
                        for (int k = 0; k <= 6; k++)
                        {
                            float u = k / 6f;
                            run.Add(Yaw(a + Mathf.Sin(u * 7f + i) * 14f, new Vector3(0f, 0.022f + 0.012f * Mathf.Sin(u * 9f), u * len)));
                        }
                        s.Path(StemCoral, run, 0.015f, 0.01f, 0.01f);
                        for (int k = 2; k <= 6; k += 2) Bub(run[k] + Vector3.up * 0.012f, Vector3.up + Yaw(a, Vector3.forward) * 0.2f, R(0.05f, 0.09f));
                    }
                    break;
                }
                case 11:    // lanterns: a peach stem, three arching sprays each hanging a pearly bell with a bubble under it
                {
                    s = new Sdf(cell = 0.009f);
                    Vector3 l0 = new Vector3(0f, -0.02f, 0f), l1 = new Vector3(0.02f, 0.3f, 0.01f), l2 = new Vector3(0f, 0.5f, 0f);
                    s.Path(StemPeach, new[] { l0, l1, l2 }, 0.016f, 0.011f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f + 30f;
                        Vector3 from = Vector3.Lerp(l1, l2, 0.3f + i * 0.3f);
                        Vector3[] arc = { from, from + Yaw(a, new Vector3(0f, 0.08f, 0.1f)), from + Yaw(a, new Vector3(0f, 0.06f, 0.19f)), from + Yaw(a, new Vector3(0f, -0.03f, 0.22f)) };
                        s.Path(StemPeach, arc, 0.011f, 0.009f, 0.008f);
                        Vector3 bell = arc[3] + Vector3.down * 0.035f;
                        s.Ellipsoid(Calyx, bell, new Vector3(0.032f, 0.042f, 0.032f), default, 0.01f);
                        s.CutBall(bell + Vector3.down * 0.045f, 0.03f, 0.008f, PodAmber);
                        Bub(bell + Vector3.down * 0.035f, Vector3.down, R(0.09f, 0.12f));
                    }
                    break;
                }
                case 12:    // bamboo: three cream canes with their nodes, a bubble budding at each node, one on top
                {
                    s = new Sdf(cell = 0.011f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f + 15f, hh = R(0.6f, 0.95f);
                        Vector3 b0 = Yaw(a, new Vector3(0f, -0.02f, 0.04f)), top = Yaw(a, new Vector3(0f, hh, 0.07f));
                        s.Rod(StemCream, b0, top, 0.02f, 0.017f);
                        int node = 0;
                        for (float y = 0.15f; y < hh; y += 0.15f, node++)
                        {
                            Vector3 p = Vector3.Lerp(b0, top, y / hh);
                            s.Torus(StemCream, p, 0.019f, 0.0095f, default, 0.004f);
                            Vector3 side = Yaw(a + (node % 2 == 0 ? 70f : -70f), Vector3.forward);
                            Bub(p + side * 0.02f, side + Vector3.up * 0.6f, R(0.05f, 0.08f));
                        }
                        Bub(top + Vector3.up * 0.01f, Vector3.up, R(0.09f, 0.12f));
                    }
                    break;
                }
                case 13:    // star rosette: six lobes flat on the ground, tiny bubbles at their tips, a big one in the middle
                {
                    s = new Sdf(cell = 0.008f);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f;
                        s.Ellipsoid(i % 2 == 0 ? Calyx : StemCoral, Yaw(a, new Vector3(0f, 0.02f, 0.1f)), new Vector3(0.045f, 0.013f, 0.11f), new Vector3(-10f, a, 0f), 0.02f);
                        Bub(Yaw(a, new Vector3(0f, 0.035f, 0.2f)), Yaw(a, new Vector3(0f, 1f, 0.6f)), 0.045f);
                    }
                    Vector3 mid = new Vector3(0f, 0.09f, 0f);
                    s.Rod(Calyx, new Vector3(0f, 0.01f, 0f), mid, 0.03f, 0.022f, 0.02f);
                    Cup(s, mid, Vector3.up, 0.03f, Calyx);
                    Bub(mid + Vector3.up * 0.035f, Vector3.up, 0.32f);
                    break;
                }
                case 14:    // spiral: a lavender corkscrew climbing round its axis, bubbles along it growing towards the top
                {
                    s = new Sdf(cell = 0.008f);
                    var sp = new List<Vector3>();
                    for (int k = 0; k <= 30; k++)
                    {
                        float u = k / 30f, ang = u * 2.5f * 360f * Mathf.Deg2Rad, rr = Mathf.Lerp(0.03f, 0.075f, u);
                        sp.Add(new Vector3(Mathf.Cos(ang) * rr, -0.02f + u * 0.7f, Mathf.Sin(ang) * rr));
                    }
                    s.Path(StemLilac, sp, 0.014f, 0.009f, 0.01f);
                    for (int k = 6; k <= 30; k += 3)
                    {
                        Vector3 p = sp[k], outw = new Vector3(p.x, 0f, p.z).normalized;
                        Bub(p + outw * 0.01f, outw + Vector3.up * 0.5f, Mathf.Lerp(0.045f, 0.12f, k / 30f));
                    }
                    break;
                }
            }
            return s;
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
