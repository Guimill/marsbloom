using System;
using UnityEngine;

namespace MarsBloom
{
    /// The achievement cards' pictures: one little sculpted scene per achievement, shot by the same studio as the
    /// other thumbnails (and printed as a 1950s cartoon card by RetroPrint). Each scene is a toy diorama: a chunk of
    /// Martian ground (or ice, or a museum floor), the game's own models posed on it, and two or three small story
    /// details. Nothing here is shown before the achievement is earned, so nothing is spoiled.
    public static partial class Thumbs
    {
        static readonly Vector3 SceneView = new Vector3(0.55f, 0.42f, -1f);

        /// The picture of an achievement's card (null when it has none of its own).
        public static Texture2D Achievement(string id)
        {
            switch (id)
            {
                case "ACH_CABLE": return Scene(id, CableScene);
                case "ACH_PIP": return Scene(id, PipScene);
                case "ACH_MUSEUM": return Scene(id, MuseumScene);
                case "ACH_NITRATE": return Scene(id, NitrateScene);
                case "ACH_CRATER": return Scene(id, CraterScene);
                case "ACH_O2_1": return Scene(id, OneBubbleScene);
                case "ACH_N2_5": return Scene(id, FlatPackScene);
                case "ACH_O2_5": return Scene(id, BreatheScene);
                case "ACH_PLANTS": return Scene(id, SeedTrayScene);
                case "ACH_N2_15": return Scene(id, BalloonScene);
                case "ACH_O2_12": return Scene(id, PainterScene);
                case "ACH_RAIN": return Scene(id, RainScene);
                case "ACH_N2_40": return Scene(id, DeckchairScene);
                case "ACH_WIN": return Scene(id, WinScene);
                case "ACH_DUSTWALL": return Scene(id, DustScene);
                case "ACH_WRECK": return Scene(id, WreckScene);
                case "ACH_JETPACK": return Scene(id, JetpackScene);
                case "ACH_CANYON": return Scene(id, CanyonScene);
                case "ACH_GEYSERS": return Scene(id, GeyserScene);
                case "ACH_POLE": return Scene(id, PoleScene);
                case "ACH_GLACIER": return Scene(id, GlacierScene);
                case "ACH_ASTEROID": return Scene(id, AsteroidScene);
                default: return null;
            }
        }

        static Texture2D Scene(string id, Action<Transform> build) => Get("ach:" + id, SceneView, 1.02f, build);

        // ------------------------------------------------------------------ materials and helpers

        static Material reg, regDark, ochre, ice, iceDeep, water, cloud, dust, nitrate, sinter, soot, gold, rope, velvet;
        static Material Reg => reg ? reg : (reg = Toy.Matte(new Color(0.72f, 0.4f, 0.24f), 0.22f));
        static Material RegDark => regDark ? regDark : (regDark = Toy.Matte(new Color(0.55f, 0.29f, 0.18f), 0.2f));
        static Material Ochre => ochre ? ochre : (ochre = Toy.Matte(new Color(0.8f, 0.55f, 0.3f), 0.2f));
        static Material Ice => ice ? ice : (ice = Art.Lit(new Color(0.78f, 0.9f, 0.97f), 0.85f, 0.05f));
        static Material IceDeep => iceDeep ? iceDeep : (iceDeep = Art.Lit(new Color(0.42f, 0.68f, 0.9f), 0.9f, 0.05f));
        static Material Water => water ? water : (water = Art.Lit(new Color(0.35f, 0.6f, 0.85f), 0.95f, 0.1f));
        static Material Cloud => cloud ? cloud : (cloud = Toy.Matte(new Color(0.96f, 0.96f, 0.97f), 0.1f));
        static Material Dust => dust ? dust : (dust = Toy.Matte(new Color(0.84f, 0.58f, 0.4f), 0.08f));
        static Material Nitrate => nitrate ? nitrate : (nitrate = Toy.Matte(new Color(0.94f, 0.91f, 0.82f), 0.4f));
        static Material Sinter => sinter ? sinter : (sinter = Toy.Matte(new Color(0.86f, 0.78f, 0.62f), 0.3f));
        static Material Soot => soot ? soot : (soot = Toy.Matte(new Color(0.26f, 0.17f, 0.13f), 0.15f));
        static Material Gold => gold ? gold : (gold = Art.Lit(new Color(1f, 0.75f, 0.3f), 0.85f, 1f));
        static Material Rope => rope ? rope : (rope = Toy.Matte(new Color(0.95f, 0.75f, 0.2f), 0.3f));
        static Material Velvet => velvet ? velvet : (velvet = Toy.Matte(new Color(0.62f, 0.1f, 0.12f), 0.35f));

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Holder(Transform p, string name, Vector3 pos = default, Vector3 rot = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(p, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(rot);
            return t;
        }

        static Bounds BoundsOf(Transform t)
        {
            bool any = false;
            var b = new Bounds(t.position, Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (IsFx(r) || !r.enabled) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// Scales t so its largest side (or its height) is `size`, then sets it down with its bottom centre on `at`
        /// (in its parent's space; the studio roots are never rotated or scaled).
        static void Fit(Transform t, float size, Vector3 at, bool byHeight = false)
        {
            var b = BoundsOf(t);
            float side = byHeight ? b.size.y : Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
            if (side > 0.0001f) t.localScale *= size / side;
            b = BoundsOf(t);
            t.position += t.parent.TransformPoint(at) - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        /// A floating chunk of Martian ground, its top at y = 0: an irregular soft-edged plateau (overlapping discs), a
        /// rocky root tapering under it with its strata showing on the sides, half-buried boulders and pebbles on top.
        /// `more` adds to it (vents, a pit, a dent...) before it is computed.
        static void Ground(Transform p, string key, float w, float d, int seed, Action<Sdf> more = null, float h = 0.22f,
                           Material main = null, Material alt = null)
        {
            main = main ? main : Reg;
            alt = alt ? alt : RegDark;
            var s = new Sdf(0.025f);
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            float m = Mathf.Min(w, d);
            s.Cyl(main, V(0f, -h * 0.5f, 0f), m * 0.36f, h, 0.07f);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f + R(-0.3f, 0.3f);
                s.Cyl(main, V(Mathf.Cos(a) * w * 0.27f, -h * 0.5f + R(-0.02f, 0.02f), Mathf.Sin(a) * d * 0.27f), m * R(0.2f, 0.27f), h, 0.07f, default, 0.1f);
            }
            // the root: a rocky lump tapering down, knobbly
            s.Ellipsoid(alt, V(0f, -h * 1.05f, 0f), V(w * 0.33f, h * 1.1f, d * 0.31f), default, 0.12f);
            for (int i = 0; i < 6; i++)
                s.Ellipsoid(alt, V(R(-w, w) * 0.24f, -h * R(1f, 1.7f), R(-d, d) * 0.24f), V(R(0.1f, 0.2f), R(0.08f, 0.16f), R(0.1f, 0.2f)), V(R(0f, 40f), R(0f, 180f), 0f), 0.08f);
            // strata on its sides
            s.PaintBox(Ochre, V(0f, -h * 0.6f, 0f), V(w * 2f, h * 0.16f, d * 2f));
            s.PaintBox(alt, V(0f, -h * 0.95f, 0f), V(w * 2f, h * 0.12f, d * 2f));
            Vector3 OnTop(float spread) { float a = R(0f, Mathf.PI * 2f), u = Mathf.Sqrt(R(0f, 1f)) * spread; return V(Mathf.Cos(a) * w * 0.4f * u, 0f, Mathf.Sin(a) * d * 0.4f * u); }
            for (int i = 0; i < 7; i++)
            {
                float r = R(0.05f, 0.12f);
                var at = OnTop(0.95f);
                s.Ellipsoid(i % 3 == 0 ? alt : main, at + V(0f, -r * 0.3f, 0f), V(r * 1.3f, r * 0.75f, r), V(0f, R(0f, 180f), 0f), 0.04f);
            }
            for (int i = 0; i < 12; i++) s.Ball(alt, OnTop(1f), R(0.018f, 0.035f));
            more?.Invoke(s);
            s.Build("Ground", p, "achg2_" + key);
        }

        static SuitSpec WornSuit() => Suits.Worn ?? Suits.All[0];

        static Toy.AstronautRig Astronaut(Transform p, Vector3 at, float yaw)
        {
            var rig = Toy.Astronaut(WornSuit(), p, false);
            rig.root.localPosition = at;
            rig.root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return rig;
        }

        /// Bends one arm of a Toy.Astronaut: elbow and wrist taken to these points (the rig's own space).
        static void Arm(Transform rig, bool left, Vector3 elbowTo, Vector3 wristTo)
        {
            Vector3 sh = V(-0.25f, 1.42f, 0f), el = V(-0.3f, 1.14f, 0.02f), wr = V(-0.32f, 0.88f, -0.02f);
            if (!left) { sh.x = -sh.x; el.x = -el.x; wr.x = -wr.x; }
            var u = rig.Find(left ? "UpperArmL" : "UpperArmR");
            var f = rig.Find(left ? "ForearmL" : "ForearmR");
            if (!u || !f) return;
            u.localRotation = Quaternion.FromToRotation(el - sh, elbowTo - sh);
            var elbow = sh + u.localRotation * (el - sh);
            f.localPosition = elbow;
            f.localRotation = Quaternion.FromToRotation(wr - el, wristTo - elbow);
        }

        /// Bends one leg of a Toy.Astronaut: the thigh pitched (positive: knee forward), the shin pitched on its own
        /// (negative: foot back).
        static void Leg(Transform rig, bool left, float thighPitch, float shinPitch)
        {
            Vector3 hip = V(-0.11f, 0.92f, 0f), knee = V(-0.12f, 0.52f, -0.02f);
            if (!left) { hip.x = -hip.x; knee.x = -knee.x; }
            var th = rig.Find(left ? "ThighL" : "ThighR");
            var sh = rig.Find(left ? "ShinL" : "ShinR");
            if (!th || !sh) return;
            th.localRotation = Quaternion.Euler(thighPitch, 0f, 0f);
            sh.localPosition = hip + th.localRotation * (knee - hip);
            sh.localRotation = Quaternion.Euler(shinPitch, 0f, 0f);
        }

        static void Head(Transform rig, float pitch, float yaw)
        {
            var h = rig.Find("Helmet");
            if (h) h.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        /// The astronaut beside the planted UN flag, one glove on the pole, the other on the hip (the first step's
        /// card, and the last one's).
        static Toy.AstronautRig FlagScene(SuitSpec s, Transform root)
        {
            var rig = Toy.Astronaut(s, root, false);
            var t = rig.root;
            var pole = Holder(root, "Flag", V(-0.47f, 0f, -0.1f));                // where the glove closes
            UNFlag.Build(pole);
            Arm(t, true, V(-0.43f, 1.2f, -0.06f), V(-0.45f, 1.42f, -0.1f));     // the glove round the pole
            Arm(t, false, V(0.4f, 1.16f, 0.05f), V(0.21f, 0.99f, -0.03f));      // the other on the hip
            Head(t, 14f, -12f);
            return rig;
        }

        static void Pick(Transform p, Vector3 at, Vector3 rot, float size)
        {
            var t = Holder(p, "Pick", default, rot);
            Toy.Tool("tool_icepick", t, out _);
            Fit(t, size, at);
        }

        // ------------------------------------------------------------------ the scenes

        /// PIP plugged to an orange propellant tank by its hose; one drop on the ground under the coupling.
        static void PipScene(Transform p)
        {
            Ground(p, "pip", 2.6f, 1.5f, 1);
            var pip = Holder(p, "Pip", default, V(0f, 150f, 0f));
            Rover.BuildProcedural(pip, out _);
            Fit(pip, 0.8f, V(0.4f, 0f, 0f), true);
            Toy.Tank(p, Toy.Orange, V(-0.85f, 0f, 0.15f), 0.24f, 0.62f, 0.05f);
            Toy.Dial(p, V(-0.85f, 0.42f, -0.095f), 0.09f);
            Toy.Hose(p, Toy.Rubber, 0.028f, V(-0.64f, 0.4f, 0.1f), V(0.08f, 0.34f, 0.02f), 0.22f);
            Toy.Ball(p, Toy.Glow(new Color(1f, 0.55f, 0.2f), 1.2f), V(-0.2f, 0.01f, 0.05f), V(0.07f, 0.015f, 0.05f));
        }

        /// The first donation: an ammonite on a fluted pedestal with its bronze plate, behind a velvet rope; a coin
        /// left on the plinth.
        static void MuseumScene(Transform p)
        {
            Toy.Box(p, Toy.Dark, V(0f, -0.03f, -0.1f), V(1.8f, 0.06f, 1.4f), 0.02f);
            var s = new Sdf(0.012f);
            s.Cyl(Toy.White, V(0f, 0.06f, 0f), 0.32f, 0.12f, 0.03f);
            s.Cyl(Toy.White, V(0f, 0.5f, 0f), 0.22f, 0.8f, 0.03f, default, 0.04f);
            s.Cyl(Toy.White, V(0f, 0.92f, 0f), 0.3f, 0.08f, 0.025f, default, 0.04f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f * Mathf.Deg2Rad;
                s.CutBox(V(Mathf.Sin(a) * 0.225f, 0.5f, Mathf.Cos(a) * 0.225f), V(0.03f, 0.58f, 0.03f), 0.012f, V(0f, i * 30f, 0f), 0f, Toy.Shade);
            }
            s.PaintCyl(Toy.Bronze, V(0f, 0.955f, 0f), 0.31f, 0.012f);
            s.Build("Pedestal", p, "ach_pedestal");
            var tr = GameDB.Treasure("ammonite") ?? GameDB.Treasures[0];
            var a0 = ArtifactModel.Build(tr, p);
            a0.localRotation = Quaternion.Euler(0f, -30f, 0f);
            Fit(a0, 0.42f, V(0f, 0.96f, 0f));
            Toy.Plate(p, V(0f, 0.62f, -0.232f), new Vector2(0.2f, 0.08f));
            Toy.Cyl(p, Gold, V(0.2f, 0.125f, -0.25f), 0.035f, 0.01f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Toy.Cyl(p, Toy.Bronze, V(sx * 0.62f, 0.015f, -0.6f), 0.1f, 0.03f);
                Toy.Cyl(p, Toy.Bronze, V(sx * 0.62f, 0.4f, -0.6f), 0.022f, 0.78f);
                Toy.Ball(p, Toy.Bronze, V(sx * 0.62f, 0.8f, -0.6f), 0.07f);
            }
            Toy.Tube(p, Velvet, Toy.Curve(V(-0.62f, 0.74f, -0.6f), V(-0.25f, 0.56f, -0.6f), V(0.25f, 0.56f, -0.6f), V(0.62f, 0.74f, -0.6f)), 0.022f);
        }

        /// A nitrate block cracked open, fizzing nitrogen bubbles; the ice pick dropped beside it.
        static void NitrateScene(Transform p)
        {
            Ground(p, "nitrate", 2.2f, 1.5f, 3, s =>
            {
                s.Box(Nitrate, V(0f, 0.22f, 0.05f), V(0.6f, 0.5f, 0.5f), 0.06f, V(0f, 20f, 6f), 0.06f);
                s.Box(Nitrate, V(0.28f, 0.14f, -0.12f), V(0.32f, 0.3f, 0.3f), 0.05f, V(8f, -15f, -10f), 0.06f);
                s.Box(Nitrate, V(-0.25f, 0.12f, 0.2f), V(0.3f, 0.26f, 0.28f), 0.05f, V(-6f, 40f, 8f), 0.06f);
                s.Box(Nitrate, V(0.05f, 0.5f, 0.1f), V(0.26f, 0.22f, 0.24f), 0.05f, V(10f, 35f, -12f), 0.05f);
                s.CutBox(V(0.06f, 0.3f, -0.18f), V(0.025f, 0.55f, 0.4f), 0.008f, V(0f, 20f, 14f), 0f, Toy.Shade);
                s.PaintBox(Sinter, V(0f, 0.06f, 0f), V(1.2f, 0.05f, 1f));
            });
            float[] d = { 0.05f, 0.07f, 0.06f, 0.09f, 0.11f, 0.1f, 0.14f };
            for (int i = 0; i < d.Length; i++)
                Toy.Ball(p, Toy.Glass, V(0.06f + Mathf.Sin(i * 1.7f) * 0.07f, 0.62f + i * 0.17f, -0.2f - i * 0.02f), d[i]);
            Pick(p, V(-0.65f, 0f, -0.3f), V(0f, 60f, 82f), 0.7f);
        }

        /// Down in the ice crater: walls of layered ice, a rope hanging from the rim, the commander looking up.
        static void CraterScene(Transform p)
        {
            Ground(p, "crater", 2.6f, 1.8f, 4, s =>
            {
                var rnd = new System.Random(11);
                for (int i = 0; i < 6; i++)
                {
                    float x = -1.1f + i * 0.44f;
                    s.Ellipsoid(Ice, V(x, 0.55f + (float)rnd.NextDouble() * 0.4f, 0.6f + (float)rnd.NextDouble() * 0.15f), V(0.34f, 0.95f, 0.3f), V(0f, 0f, (float)rnd.NextDouble() * 10f - 5f), 0.14f);
                }
                for (int i = 0; i < 4; i++) s.PaintBox(IceDeep, V(0f, 0.3f + i * 0.32f, 0.45f), V(2.6f, 0.05f, 0.5f), V(0f, 0f, 2f));
                s.CutBox(V(0.3f, 0.7f, 0.33f), V(0.04f, 0.9f, 0.2f), 0.01f, V(0f, 0f, 8f), 0f, IceDeep);
                s.CutBox(V(-0.55f, 0.55f, 0.33f), V(0.03f, 0.6f, 0.2f), 0.01f, V(0f, 0f, -12f), 0f, IceDeep);
            }, 0.24f, Ice, IceDeep);
            var rig = Astronaut(p, V(0.15f, 0f, -0.15f), -25f);
            Arm(rig.root, false, V(0.38f, 1.2f, -0.05f), V(0.42f, 1.45f, -0.16f));  // a hand shading the visor
            Head(rig.root, 22f, 8f);
            Toy.Hose(p, Rope, 0.016f, V(-0.45f, 1.55f, 0.5f), V(-0.5f, 0.02f, 0.05f), 0.08f);
            Pick(p, V(0.75f, 0f, -0.35f), V(0f, -30f, 80f), 0.6f);
        }

        /// A little rain cloud over a sprout, the drops filling a puddle at its foot.
        static void RainScene(Transform p)
        {
            Ground(p, "rain", 2.2f, 1.5f, 5, s =>
            {
                s.CutBall(V(-0.2f, 0.36f, -0.1f), 0.4f, 0.04f, Water);
                s.CutBall(V(0.08f, 0.3f, -0.02f), 0.33f, 0.04f, Water);
                s.CutBall(V(-0.42f, 0.29f, -0.2f), 0.31f, 0.04f, Water);
            });
            var sprout = Holder(p, "Sprout");
            MarsBloom.Machine.BuildModel(GameDB.Item("sprout"), sprout, out _, out _);
            Fit(sprout, 0.85f, V(0.5f, 0f, 0.2f), true);
            var c = new Sdf(0.02f);
            c.Ball(Cloud, V(0f, 1.45f, 0f), 0.28f);
            c.Ball(Cloud, V(-0.3f, 1.38f, 0.02f), 0.22f, 0.1f);
            c.Ball(Cloud, V(0.3f, 1.4f, -0.02f), 0.24f, 0.1f);
            c.Ball(Cloud, V(0.1f, 1.62f, 0.05f), 0.2f, 0.1f);
            c.Ellipsoid(Cloud, V(0f, 1.28f, 0f), V(0.55f, 0.12f, 0.25f), default, 0.1f);
            c.PaintBox(Toy.Shade, V(0f, 1.2f, 0f), V(1.4f, 0.1f, 0.7f));
            c.Build("Cloud", p, "ach_cloud");
            var rnd = new System.Random(7);
            for (int i = 0; i < 14; i++)
            {
                float x = -0.45f + (float)rnd.NextDouble() * 0.9f, z = -0.15f + (float)rnd.NextDouble() * 0.3f, y = 0.15f + (float)rnd.NextDouble() * 1.0f;
                Toy.Ball(p, Water, V(x, y, z), V(0.035f, 0.08f, 0.035f));
            }
        }

        /// Mars bloomed: the commander beside the UN flag, a bubble tree behind, a sprout at the boots.
        static void WinScene(Transform p)
        {
            Ground(p, "win", 2.8f, 1.8f, 6, s => s.PaintBox(Toy.Matte(new Color(0.45f, 0.55f, 0.25f), 0.3f), V(0.4f, 0f, 0.3f), V(1.6f, 0.06f, 1.2f)));
            var who = Holder(p, "Who", V(-0.25f, 0f, -0.15f), V(0f, -20f, 0f));
            var rig = FlagScene(WornSuit(), who);
            Head(rig.root, 22f, -6f);
            var tree = Holder(p, "Tree");
            MarsBloom.Machine.BuildModel(GameDB.Item("tree"), tree, out _, out _);
            Fit(tree, 1.9f, V(0.75f, 0f, 0.45f), true);
            var sprout = Holder(p, "Sprout");
            MarsBloom.Machine.BuildModel(GameDB.Item("sprout"), sprout, out _, out _);
            Fit(sprout, 0.32f, V(0.25f, 0f, -0.45f), true);
        }

        /// Walking into the dust wall, headlamp on: the billowing wall all round, a wisp curling at the boots.
        static void DustScene(Transform p)
        {
            Ground(p, "dust", 2.6f, 1.6f, 8);
            var haze = Toy.Matte(new Color(0.9f, 0.7f, 0.55f), 0.05f);
            var s = new Sdf(0.03f);
            var rnd = new System.Random(9);
            // three banks of billows, lower and wider at the bottom, curling over at the top
            for (int band = 0; band < 3; band++)
                for (int i = 0; i < 6; i++)
                {
                    float x = -1.15f + i * 0.46f + (float)rnd.NextDouble() * 0.12f;
                    float y = 0.25f + band * 0.5f + (float)rnd.NextDouble() * 0.1f;
                    float z = 0.45f - band * 0.06f + Mathf.Abs(x) * -0.15f;
                    s.Ellipsoid(band == 1 ? Dust : haze, V(x, y, z), V(0.32f, 0.24f - band * 0.03f, 0.26f), default, 0.18f);
                }
            // tongues of dust reaching forward round the boots
            s.Ellipsoid(haze, V(-0.45f, 0.08f, -0.2f), V(0.45f, 0.08f, 0.3f), V(0f, 20f, 0f), 0.1f);
            s.Ellipsoid(Dust, V(0.5f, 0.06f, -0.1f), V(0.35f, 0.07f, 0.25f), V(0f, -15f, 0f), 0.1f);
            s.Build("DustWall", p, "ach_dustwall2");
            var rig = Astronaut(p, V(0.05f, 0f, 0.05f), -15f);
            Arm(rig.root, true, V(-0.4f, 1.2f, -0.12f), V(-0.42f, 1.36f, -0.36f));   // feeling the way
            Head(rig.root, -6f, 10f);
        }

        /// A crashed UN capsule half sunk in its own crater, one petal hanging open, soot round it, the antenna
        /// snapped off on the ground.
        static void WreckScene(Transform p)
        {
            Ground(p, "wreck", 2.8f, 1.9f, 10, s =>
            {
                s.Torus(Reg, V(0.1f, -0.04f, 0.15f), 0.78f, 0.1f, default, 0.1f);
                s.CutBall(V(0.1f, 0.05f, 0.15f), 0.6f, 0.08f, RegDark);
                s.PaintBall(Soot, V(0.1f, -0.15f, 0.15f), 0.75f);
            });
            var cp = Toy.Capsule(0, p);
            if (cp.petals != null && cp.petals.Length > 0 && cp.petals[0]) cp.petals[0].localRotation = Quaternion.Euler(-55f, 0f, 0f);
            cp.root.localRotation = Quaternion.Euler(24f, 35f, -14f);
            Fit(cp.root, 1.35f, V(0.1f, -0.22f, 0.15f));
            Toy.Cyl(p, Toy.Steel, V(-0.8f, 0.02f, -0.45f), 0.015f, 0.6f, V(0f, 30f, 88f));
            Toy.Ball(p, Toy.Steel, V(-1.06f, 0.03f, -0.6f), 0.06f);
        }

        /// Lift-off: the commander a hand's width above the dust, the pack's two flames, the dust blown out in a ring.
        static void JetpackScene(Transform p)
        {
            Ground(p, "jet", 2.2f, 1.6f, 12, s =>
            {
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40f * Mathf.Deg2Rad;
                    s.Ball(Dust, V(Mathf.Sin(a) * 0.55f, 0.06f, 0.05f + Mathf.Cos(a) * 0.4f), 0.13f + (i % 3) * 0.03f, 0.06f);
                }
            });
            var rig = Astronaut(p, V(0f, 0.55f, 0.05f), 150f);
            var t = rig.root;
            Arm(t, true, V(-0.42f, 1.24f, 0.04f), V(-0.58f, 1.42f, -0.02f));         // arms out for balance
            Arm(t, false, V(0.44f, 1.2f, 0f), V(0.6f, 1.05f, -0.1f));
            Leg(t, true, 28f, -18f);                                                 // one knee up, the other leg hanging
            Leg(t, false, 8f, -30f);
            Head(t, 10f, -25f);                                                      // looking back at the ground
            var pack = Holder(t, "Jetpack", V(0f, 1.12f, 0.22f));
            var s2 = new Sdf(0.01f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s2.Cyl(Toy.White, V(sx * 0.09f, 0f, 0f), 0.075f, 0.44f, 0.035f);
                s2.PaintCyl(Toy.Orange, V(sx * 0.09f, 0.12f, 0f), 0.08f, 0.04f);
                s2.Rod(Toy.Bronze, V(sx * 0.09f, -0.2f, 0f), V(sx * 0.09f, -0.3f, 0f), 0.035f, 0.055f, 0.01f);
                s2.CutCyl(V(sx * 0.09f, -0.3f, 0f), 0.04f, 0.06f, 0.005f, default, 0f, Toy.Dark);
            }
            s2.Box(Toy.Orange, V(0f, 0.02f, -0.05f), V(0.28f, 0.3f, 0.06f), 0.025f, default, 0.02f);
            s2.Build("Pack", pack, "ach_jetpack");
            var outer = Toy.Glow(new Color(1f, 0.42f, 0.08f), 1.1f);
            var inner = Toy.Glow(new Color(1f, 0.78f, 0.3f), 1.3f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                Toy.Cone(pack, outer, V(sx * 0.09f, -0.31f, 0.02f), 0.075f, 0.95f, V(170f, 0f, sx * 10f));
                Toy.Cone(pack, inner, V(sx * 0.09f, -0.31f, 0.02f), 0.04f, 0.5f, V(170f, 0f, sx * 10f));
            }
        }

        /// At the edge of the Eos Chasm: striped cliffs dropping away, the commander looking down, a pebble falling,
        /// a rope tied to a piton going over the edge.
        static void CanyonScene(Transform p)
        {
            var s = new Sdf(0.03f);
            s.Box(Reg, V(-0.55f, -0.8f, 0f), V(1.5f, 1.6f, 1.7f), 0.1f);                // the rim and its cliff
            s.Box(Reg, V(0.85f, -1.55f, 0f), V(1.3f, 0.3f, 1.7f), 0.1f, default, 0.15f); // the canyon floor
            var rnd = new System.Random(13);
            for (int i = 0; i < 7; i++)
                s.Ellipsoid(i % 2 == 0 ? RegDark : Reg, V(0.2f, -0.2f - i * 0.2f, -0.7f + i * 0.23f), V(0.12f, 0.2f, 0.18f), V(0f, 0f, (float)rnd.NextDouble() * 20f), 0.08f);
            for (int i = 0; i < 4; i++)
                s.PaintBox(i % 2 == 0 ? Ochre : RegDark, V(0f, -0.25f - i * 0.32f, 0f), V(3f, 0.12f, 2f), V(0f, 0f, 3f));
            for (int i = 0; i < 4; i++) s.Ball(RegDark, V(0.6f + i * 0.2f, -1.4f, -0.4f + i * 0.25f), 0.08f + i * 0.02f, 0.05f);
            s.Build("Canyon", p, "ach_canyon");
            var rig = Astronaut(p, V(-0.2f, 0f, -0.1f), -70f);
            Head(rig.root, -28f, 0f);
            Arm(rig.root, false, V(0.38f, 1.18f, 0.05f), V(0.2f, 1.0f, -0.03f));
            Toy.Cyl(p, Toy.Steel, V(-0.75f, 0.06f, 0.35f), 0.02f, 0.14f);
            Toy.Tube(p, Rope, Toy.Curve(V(-0.75f, 0.1f, 0.35f), V(-0.2f, 0.02f, 0.4f), V(0.2f, 0.02f, 0.45f), V(0.22f, -1.4f, 0.5f)), 0.014f);
            Toy.Ball(p, RegDark, V(0.5f, -0.5f, -0.2f), 0.05f);
        }

        /// The geyser field: sinter cones round their vents, the biggest one blowing a plume of steam.
        static void GeyserScene(Transform p)
        {
            Vector3[] vents = { V(0f, 0f, 0.1f), V(-0.75f, 0f, 0.3f), V(0.7f, 0f, -0.25f) };
            float[] size = { 1f, 0.6f, 0.5f };
            Ground(p, "geysers", 2.6f, 1.7f, 14, s =>
            {
                for (int i = 0; i < vents.Length; i++)
                {
                    float k = size[i];
                    s.Ellipsoid(Sinter, vents[i] + V(0f, 0.02f, 0f), V(0.32f * k, 0.16f * k, 0.28f * k), default, 0.08f);
                    s.CutCyl(vents[i] + V(0f, 0.15f * k, 0f), 0.06f * k, 0.3f * k, 0.02f, default, 0.02f, Toy.Dark);
                    s.PaintBall(Ochre, vents[i] + V(0.3f * k, 0f, 0f), 0.22f * k);
                }
            });
            // the big vent's fountain: a column of bubbles, small at the mouth, bigger as they rise and spread
            var rnd = new System.Random(21);
            for (int i = 0; i < 16; i++)
            {
                float t = i / 15f, y = 0.25f + t * 1.5f, spread = 0.05f + t * 0.35f;
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                Toy.Ball(p, Toy.Glass, V(Mathf.Cos(a) * spread, y, 0.1f + Mathf.Sin(a) * spread), Mathf.Lerp(0.07f, 0.26f, t) * (0.8f + (float)rnd.NextDouble() * 0.4f));
            }
            Toy.Ball(p, Toy.Glass, V(0.35f, 1.95f, 0.15f), 0.5f);                    // a big one carried off
            // the small vents simmering
            Toy.Ball(p, Toy.Glass, V(-0.75f, 0.24f, 0.3f), 0.1f);
            Toy.Ball(p, Toy.Glass, V(-0.72f, 0.42f, 0.28f), 0.07f);
            Toy.Ball(p, Toy.Glass, V(0.7f, 0.2f, -0.25f), 0.08f);
            // a thin wisp of CO2 still in the mouth
            var c = new Sdf(0.025f);
            c.Ball(Cloud, V(0f, 0.22f, 0.1f), 0.07f);
            c.Ball(Cloud, V(0.02f, 0.32f, 0.1f), 0.06f, 0.04f);
            c.Build("Wisp", p, "ach_geyser_wisp");
        }

        /// A polar cap cracked open: layered ice, the crack glowing hot, meltwater running down its side, steam over
        /// it, and a little UN flag planted on top.
        static void PoleScene(Transform p)
        {
            Ground(p, "pole", 2.8f, 1.9f, 15, s =>
            {
                s.Ellipsoid(Ice, V(0f, 0f, 0.15f), V(1.15f, 0.62f, 0.85f), default, 0.12f);
                for (int i = 0; i < 4; i++) s.PaintBox(i % 2 == 0 ? Toy.Shade : Ochre, V(0f, 0.12f + i * 0.12f, 0f), V(3f, 0.025f, 2f));
                var hot = Toy.Glow(new Color(1f, 0.45f, 0.12f), 2.6f);
                Vector3[] zig = { V(-0.55f, 0.48f, -0.3f), V(-0.25f, 0.58f, -0.2f), V(0.05f, 0.6f, -0.12f), V(0.3f, 0.56f, -0.22f), V(0.55f, 0.45f, -0.32f) };
                for (int i = 0; i < zig.Length - 1; i++)
                {
                    var a = zig[i]; var b = zig[i + 1];
                    s.CutRod(a, b, 0.035f, 0.035f, 0.01f, hot);
                }
                s.CutBox(V(0.15f, 0.25f, -0.52f), V(0.07f, 0.5f, 0.14f), 0.03f, V(25f, 0f, -10f), 0.02f, Water);
            }, 0.24f, Reg, RegDark);
            var c = new Sdf(0.025f);
            c.Ball(Cloud, V(-0.15f, 0.82f, -0.15f), 0.12f);
            c.Ball(Cloud, V(-0.05f, 0.98f, -0.12f), 0.15f, 0.06f);
            c.Ball(Cloud, V(0.2f, 0.85f, -0.2f), 0.1f, 0.06f);
            c.Build("Steam", p, "ach_pole_steam");
            for (int i = 0; i < 4; i++) Toy.Ball(p, Water, V(0.22f + i * 0.02f, 0.18f - i * 0.04f, -0.66f - i * 0.03f), V(0.03f, 0.06f, 0.03f));
            var flag = Holder(p, "Flag", V(0.55f, 0.36f, 0.45f));
            UNFlag.Build(flag);
            flag.localScale = Vector3.one * 0.3f;
        }

        /// The buried glacier: a pit dug through the dust down to blue ice, boot prints leading to it, the ice pick
        /// stuck in the ice, chips of ice thrown around.
        static void GlacierScene(Transform p)
        {
            Ground(p, "glacier", 2.6f, 1.8f, 16, s =>
            {
                s.CutBox(V(0.1f, -0.05f, -0.02f), V(0.95f, 0.4f, 0.68f), 0.12f, V(0f, 10f, 0f), 0.06f, Ice);
                s.PaintBox(IceDeep, V(0.1f, -0.22f, -0.02f), V(1.05f, 0.05f, 0.8f), V(0f, 10f, 0f));      // a darker band low in the ice
                s.PaintBox(Reg, V(0.1f, -0.01f, -0.02f), V(1.15f, 0.05f, 0.9f), V(0f, 10f, 0f));          // the dust skin over it
                for (int i = 0; i < 4; i++)                                                                  // boot prints leading to it
                    s.CutBox(V(-0.55f - i * 0.17f, 0f, -0.45f + (i % 2) * 0.11f), V(0.08f, 0.035f, 0.14f), 0.03f, V(0f, 70f, 0f), 0.01f, RegDark);
                var rnd = new System.Random(16);
                for (int i = 0; i < 9; i++)                                                                  // chips of ice thrown out
                    s.Ellipsoid(Ice, V(0.72f + (float)rnd.NextDouble() * 0.3f, 0.02f, -0.5f + (float)rnd.NextDouble() * 0.9f), V(0.06f, 0.04f, 0.05f), V(0f, i * 40f, 15f));
            }, 0.3f);
            Pick(p, V(0.25f, -0.26f, -0.05f), V(0f, 20f, 25f), 0.65f);
        }

        /// The ammonia ice asteroid coming down: a lumpy rock with frosted patches and craters, its fiery trail.
        static void AsteroidScene(Transform p)
        {
            var s = new Sdf(0.02f);
            var rock = Toy.Matte(new Color(0.42f, 0.38f, 0.36f), 0.25f);
            var frost = Toy.Matte(new Color(0.85f, 0.93f, 0.95f), 0.6f);
            s.Ellipsoid(rock, Vector3.zero, V(0.45f, 0.36f, 0.4f), V(10f, 20f, 0f));
            var rnd = new System.Random(17);
            for (int i = 0; i < 7; i++)
            {
                var d = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f).normalized;
                s.Ball(i % 2 == 0 ? rock : frost, d * 0.34f, 0.12f + (float)rnd.NextDouble() * 0.08f, 0.08f);
            }
            for (int i = 0; i < 4; i++)
            {
                var d = new Vector3((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.2f, -(float)rnd.NextDouble()).normalized;
                s.CutBall(d * 0.46f, 0.08f, 0.02f, Toy.Dark);
            }
            s.PaintBall(frost, V(-0.15f, 0.25f, -0.2f), 0.2f);
            s.PaintBall(frost, V(0.25f, -0.1f, -0.28f), 0.14f);
            s.Build("Asteroid", p, "ach_asteroid");
            var back = V(-1f, 0.38f, 0.3f).normalized;
            var side = Vector3.Cross(back, Vector3.up).normalized;
            var up = Vector3.Cross(side, back).normalized;
            // the tail: one smooth sculpted flame, wide and hot at the rock, thinning out, two tongues licking back
            var fire = Toy.Glow(new Color(1f, 0.4f, 0.08f), 1.05f);
            var hot = Toy.Glow(new Color(1f, 0.78f, 0.32f), 1.25f);
            var f = new Sdf(0.03f);
            f.Rod(fire, back * 0.2f, back * 2.2f, 0.4f, 0.03f);
            f.Rod(fire, back * 0.5f + side * 0.25f, back * 1.7f + side * 0.45f + up * 0.1f, 0.2f, 0.02f, 0.12f);
            f.Rod(fire, back * 0.45f - side * 0.22f, back * 1.5f - side * 0.4f - up * 0.08f, 0.17f, 0.02f, 0.12f);
            f.PaintRod(hot, back * 0.2f, back * 0.75f, 0.34f);
            f.CutBall(V(0f, 0f, 0f), 0.4f, 0.06f);                              // (the rock sits in its hollow)
            f.Build("Tail", p, "ach_asteroid_tail2");
            for (int i = 0; i < 4; i++)
                Toy.Ball(p, rock, back * (1f + i * 0.4f) + side * (i % 2 == 0 ? 0.55f : -0.5f) + up * 0.1f * i, 0.06f - i * 0.01f);
        }

        // ------------------------------------------------------------------ the atmosphere goals and the others

        /// The first cable: the steam engine plugged into the lander's inlet box by a long dark cable snaking over
        /// the ground, a spark at the plug.
        static void CableScene(Transform p)
        {
            Ground(p, "cable", 2.8f, 1.8f, 31);
            var steam = Holder(p, "Steam", default, V(0f, -30f, 0f));
            MarsBloom.Machine.BuildModel(GameDB.Item("steam"), steam, out _, out _);
            Fit(steam, 1.05f, V(0.6f, 0f, 0.2f));
            var inlet = Holder(p, "Inlet", default, V(0f, 20f, 0f));
            Toy.ShipInlet(inlet, V(0f, 0f, 0f));
            Fit(inlet, 0.55f, V(-0.85f, 0f, -0.05f));
            var cable = Toy.Curve(V(-0.7f, 0.12f, -0.15f), V(-0.4f, 0.03f, -0.6f), V(0.05f, 0.03f, 0.05f), V(0.3f, 0.2f, -0.05f), 24);
            Toy.Tube(p, Toy.CableMaterial, cable, 0.03f);
            Toy.Ball(p, Toy.Glow(new Color(1f, 0.75f, 0.3f), 1.4f), V(0.3f, 0.22f, -0.07f), 0.06f);
        }

        /// One percent of hope: the commander holding up a single oxygen bubble in both gloves, looking at it.
        static void OneBubbleScene(Transform p)
        {
            Ground(p, "onebubble", 2f, 1.5f, 32);
            var rig = Astronaut(p, V(0f, 0f, 0.05f), -25f);
            var t = rig.root;
            Arm(t, true, V(-0.36f, 1.5f, -0.12f), V(-0.2f, 1.78f, -0.3f));          // both gloves raised, cupping it from below
            Arm(t, false, V(0.36f, 1.5f, -0.12f), V(0.2f, 1.78f, -0.3f));
            Head(t, 26f, 0f);
            var at = t.TransformPoint(V(0f, 2.12f, -0.32f)) - p.position;
            Toy.Ball(p, Toy.Glass, at, 0.5f);
            Toy.Ball(p, Toy.Glow(Bubbles.O2Tint, 1f), at, 0.1f);                   // its pinch of oxygen
            Toy.Ball(p, Toy.Glow(Bubbles.O2Tint, 1f), at + V(0.07f, -0.05f, 0.02f), 0.05f);
        }

        /// A flat-pack atmosphere: a UN crate opened on the ground, nitrogen bubbles rising out of it, the
        /// instruction leaflet and the little Allen key beside it.
        static void FlatPackScene(Transform p)
        {
            Ground(p, "flatpack", 2.4f, 1.7f, 33);
            var s = new Sdf(0.012f);
            s.Box(Toy.White, V(0f, 0.25f, 0.05f), V(0.9f, 0.5f, 0.6f), 0.04f);
            s.CutBox(V(0f, 0.32f, 0.05f), V(0.8f, 0.5f, 0.5f), 0.02f, default, 0f, Toy.Shade);           // open: hollow inside
            for (int i = -1; i <= 1; i++) s.CutBox(V(i * 0.3f, 0.25f, -0.25f), V(0.012f, 0.46f, 0.02f), 0.004f, default, 0f, Toy.Shade);
            s.PaintBox(Toy.Orange, V(0f, 0.1f, 0.05f), V(1f, 0.06f, 0.7f));
            s.Build("Crate", p, "ach_crate");
            Toy.Emblem(p, V(0.15f, 0.3f, -0.258f), 0.16f);
            Toy.Box(p, Toy.White, V(-0.12f, 0.48f, 0.48f), V(0.92f, 0.04f, 0.62f), 0.02f, V(-62f, 0f, 0f));  // the lid leaning back
            // the leaflet, a little crumpled, and the key
            Toy.Box(p, Toy.White, V(-0.75f, 0.012f, -0.45f), V(0.3f, 0.008f, 0.22f), 0.003f, V(0f, 25f, 3f));
            Toy.Box(p, Toy.Dark, V(-0.77f, 0.02f, -0.46f), V(0.18f, 0.004f, 0.02f), 0.001f, V(0f, 25f, 3f));
            Toy.Box(p, Toy.Dark, V(-0.73f, 0.02f, -0.41f), V(0.12f, 0.004f, 0.02f), 0.001f, V(0f, 25f, 3f));
            Toy.Pipe(p, Toy.Steel, V(-0.45f, 0.02f, -0.62f), V(-0.27f, 0.02f, -0.62f), 0.012f);
            Toy.Pipe(p, Toy.Steel, V(-0.45f, 0.02f, -0.62f), V(-0.45f, 0.02f, -0.54f), 0.012f);
            var rnd = new System.Random(34);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                Toy.Ball(p, Toy.Glass, V(((float)rnd.NextDouble() - 0.5f) * (0.3f + t * 0.6f), 0.55f + t * 1.3f, 0.05f + ((float)rnd.NextDouble() - 0.5f) * 0.3f), Mathf.Lerp(0.1f, 0.3f, t));
            }
        }

        /// Breathing (a bit): the commander stretching both arms up, head back, a few breath bubbles at the visor.
        static void BreatheScene(Transform p)
        {
            Ground(p, "breathe", 2f, 1.5f, 35);
            var rig = Astronaut(p, V(0f, 0f, 0f), -20f);
            var t = rig.root;
            Arm(t, true, V(-0.36f, 1.66f, 0.02f), V(-0.3f, 1.95f, -0.02f));
            Arm(t, false, V(0.36f, 1.66f, 0.02f), V(0.3f, 1.95f, -0.02f));
            Head(t, 24f, 0f);
            for (int i = 0; i < 4; i++)
                Toy.Ball(p, Toy.Glass, t.TransformPoint(V(0.08f * i, 1.85f + i * 0.13f, -0.3f - 0.02f * i)) - p.position, 0.05f + i * 0.02f);
        }

        /// Green thumb: a seed tray of three sprouts and a watering can, still dripping.
        static void SeedTrayScene(Transform p)
        {
            Ground(p, "seedtray", 2.2f, 1.6f, 36);
            var s = new Sdf(0.012f);
            s.Box(Toy.Bronze, V(0f, 0.09f, 0f), V(1.05f, 0.18f, 0.45f), 0.025f);
            s.CutBox(V(0f, 0.14f, 0f), V(0.97f, 0.16f, 0.37f), 0.015f, default, 0f, RegDark);
            s.Box(RegDark, V(0f, 0.1f, 0f), V(0.97f, 0.1f, 0.37f), 0.01f);
            for (int i = -1; i <= 1; i += 2) s.CutBox(V(i * 0.17f, 0.09f, -0.226f), V(0.01f, 0.14f, 0.01f), 0.003f, default, 0f, Soot);
            s.Build("Tray", p, "ach_seedtray");
            float[] hgt = { 0.32f, 0.48f, 0.4f };
            for (int i = 0; i < 3; i++)
            {
                var sp = Holder(p, "Sprout" + i, default, V(0f, i * 70f, 0f));
                MarsBloom.Machine.BuildModel(GameDB.Item("sprout"), sp, out _, out _);
                Fit(sp, hgt[i], V(-0.33f + i * 0.33f, 0.15f, 0f), true);
            }
            var can = new Sdf(0.01f);
            can.Cyl(Toy.Orange, V(0.75f, 0.16f, -0.25f), 0.14f, 0.3f, 0.03f);
            can.Torus(Toy.Orange, V(0.75f, 0.33f, -0.25f), 0.1f, 0.018f, V(90f, 0f, 0f), 0.01f);
            can.Rod(Toy.Orange, V(0.65f, 0.12f, -0.25f), V(0.43f, 0.36f, -0.25f), 0.03f, 0.018f, 0.02f);
            can.Cyl(Toy.Bronze, V(0.42f, 0.37f, -0.25f), 0.035f, 0.025f, 0.006f, V(0f, 0f, 45f), 0.005f);
            can.PaintCyl(Toy.White, V(0.75f, 0.2f, -0.25f), 0.15f, 0.05f);
            can.Build("Can", p, "ach_wateringcan");
            for (int i = 0; i < 3; i++) Toy.Ball(p, Water, V(0.4f - i * 0.02f, 0.3f - i * 0.06f, -0.25f), V(0.025f, 0.045f, 0.025f));
        }

        /// The air fills out: a big nitrogen bubble lifting a little instrument box on a string, its anchor stake
        /// still in the ground.
        static void BalloonScene(Transform p)
        {
            Ground(p, "balloon", 2f, 1.5f, 37);
            Toy.Ball(p, Toy.Glass, V(0.1f, 1.45f, 0.1f), 0.85f);
            var box = new Sdf(0.01f);
            box.Box(Toy.White, V(0.05f, 0.7f, 0.05f), V(0.22f, 0.18f, 0.18f), 0.03f);
            box.PaintBox(Toy.Orange, V(0.05f, 0.65f, 0.05f), V(0.24f, 0.04f, 0.2f));
            box.CutBox(V(0.05f, 0.73f, -0.045f), V(0.12f, 0.06f, 0.02f), 0.01f, default, 0f, Toy.Dark);
            box.Rod(Toy.Bronze, V(0.12f, 0.79f, 0.08f), V(0.16f, 0.95f, 0.1f), 0.008f, 0.006f);
            box.Build("Sonde", p, "ach_sonde2");
            Toy.Ball(p, Toy.Glow(new Color(1f, 0.6f, 0.2f), 1.3f), V(0.16f, 0.96f, 0.1f), 0.03f);
            Toy.Tube(p, Rope, Toy.Curve(V(0.05f, 0.79f, 0.05f), V(0.02f, 0.88f, 0.08f), V(0.12f, 0.95f, 0.1f), V(0.1f, 1.03f, 0.1f), 10), 0.006f);
            Toy.Tube(p, Rope, Toy.Curve(V(0.05f, 0.61f, 0.05f), V(-0.1f, 0.42f, -0.05f), V(-0.3f, 0.22f, -0.1f), V(-0.35f, 0.08f, -0.15f), 12), 0.006f);
            Toy.Cyl(p, Toy.Steel, V(-0.35f, 0.05f, -0.15f), 0.018f, 0.1f);
        }

        /// The sky turns blue: a ladder standing up into the sky, a pot of blue paint and its brush on the top step,
        /// blue drips on the ground under it.
        static void PainterScene(Transform p)
        {
            var blue = Toy.Matte(new Color(0.35f, 0.62f, 0.95f), 0.6f);
            Ground(p, "painter", 2.2f, 1.6f, 38, s =>
            {
                s.PaintBall(blue, V(0.25f, 0f, -0.25f), 0.07f);
                s.PaintBall(blue, V(0.12f, 0f, -0.1f), 0.05f);
                s.PaintBall(blue, V(0.32f, 0f, -0.05f), 0.04f);
            });
            Toy.Ladder(p, V(0f, 0f, 0.15f), V(0.05f, 1.9f, 0.35f), 0.42f, 7);
            var pot = new Sdf(0.01f);
            pot.Cyl(Toy.White, V(0.12f, 1.95f, 0.3f), 0.1f, 0.16f, 0.02f);
            pot.CutCyl(V(0.12f, 2.04f, 0.3f), 0.085f, 0.06f, 0.01f, default, 0f, blue);
            pot.Rod(blue, V(0.2f, 2.02f, 0.24f), V(0.22f, 1.9f, 0.22f), 0.018f, 0.012f, 0.01f);                // a drip down its side
            pot.Torus(Toy.Steel, V(0.12f, 2.04f, 0.3f), 0.1f, 0.008f, V(90f, 20f, 0f));
            pot.Build("Pot", p, "ach_paintpot");
            Toy.Box(p, Toy.Bronze, V(-0.1f, 2.0f, 0.35f), V(0.04f, 0.035f, 0.28f), 0.01f, V(0f, 30f, 0f));
            Toy.Box(p, blue, V(-0.04f, 2.0f, 0.22f), V(0.07f, 0.045f, 0.06f), 0.015f, V(0f, 30f, 0f));
            for (int i = 0; i < 4; i++) Toy.Ball(p, blue, V(0.22f, 1.6f - i * 0.35f, 0.2f - i * 0.1f), V(0.025f, 0.05f, 0.025f));
        }

        /// Just like home: a striped deckchair under a parasol, a drink on the little table, PIP keeping it warm.
        static void DeckchairScene(Transform p)
        {
            Ground(p, "deckchair", 2.6f, 1.7f, 39);
            var s = new Sdf(0.012f);
            // the frame: two side rails bent into the chair's Z, the foot bar, the fabric hanging between
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * 0.26f;
                s.Path(Toy.Bronze, new[] { V(x, 0.02f, -0.45f), V(x, 0.42f, -0.05f), V(x, 0.3f, 0.3f), V(x, 0.95f, 0.55f) }, 0.018f, 0.018f);
                s.Rod(Toy.Bronze, V(x, 0.02f, 0.45f), V(x, 0.55f, 0.15f), 0.016f, 0.016f);
            }
            s.Rod(Toy.Bronze, V(-0.26f, 0.95f, 0.55f), V(0.26f, 0.95f, 0.55f), 0.018f, 0.018f);
            s.Rod(Toy.Bronze, V(-0.26f, 0.02f, -0.45f), V(0.26f, 0.02f, -0.45f), 0.018f, 0.018f);
            s.Path(Toy.White, new[] { V(0f, 0.9f, 0.5f), V(0f, 0.38f, 0.22f), V(0f, 0.3f, -0.05f), V(0f, 0.34f, -0.38f) }, 0.012f, 0.012f);
            s.Build("Frame", p, "ach_deckframe");
            // the fabric as a swept band of stripes
            for (int i = 0; i < 5; i++)
            {
                float x = -0.2f + i * 0.1f;
                Toy.Tube(p, i % 2 == 0 ? Toy.Orange : Toy.White, Toy.Curve(V(x, 0.93f, 0.52f), V(x, 0.42f, 0.24f), V(x, 0.26f, 0.0f), V(x, 0.36f, -0.36f), 16), 0.05f);
            }
            // parasol, table, drink
            Toy.Cyl(p, Toy.White, V(0.75f, 0.75f, 0.35f), 0.02f, 1.5f, V(0f, 0f, -8f));
            Toy.Cone(p, Toy.Orange, V(0.85f, 1.38f, 0.35f), 0.75f, 0.32f, V(0f, 0f, -8f));
            Toy.Cyl(p, Toy.White, V(0.62f, 0.22f, -0.25f), 0.17f, 0.025f);
            Toy.Cyl(p, Toy.Bronze, V(0.62f, 0.11f, -0.25f), 0.015f, 0.22f);
            Toy.Cyl(p, Toy.Glass, V(0.6f, 0.29f, -0.25f), 0.035f, 0.11f);
            Toy.Cyl(p, Toy.Glow(new Color(1f, 0.55f, 0.15f), 0.8f), V(0.6f, 0.27f, -0.25f), 0.03f, 0.06f);
            var pip = Holder(p, "Pip", default, V(0f, 200f, 0f));
            Rover.BuildProcedural(pip, out _);
            Fit(pip, 0.5f, V(-0.8f, 0f, -0.15f), true);
        }
    }
}
