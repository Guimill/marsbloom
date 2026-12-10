using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The astronaut, sculpted like PIP and the machines (SDF, ToySdf.cs): each part is one smooth fused surface in
    /// the worn suit's colours (main, accent, trim), a round helmet with a reflective visor set in a bronze rim, a
    /// backpack with its two ergols tanks, a chest control unit, bronze bearings at the joints, chunky gloves and
    /// boots with treaded soles. Story details, kept small: grey repair tape crossed over the left knee pad, a
    /// checklist pad strapped to the left forearm, the backpack's whip antenna bent at the tip.
    /// Built in 11 parts (pelvis, chest, helmet, upper arms, forearms, thighs, shins), each pivoting on its joint, so
    /// the same model is a ragdoll (rigidbodies + joints, Martian gravity) or a still figure (the suit pictures).
    /// Origin at the feet, front = -Z. Meshes are cached per suit and part.
    public static partial class Toy
    {
        public class AstronautRig
        {
            public Transform root;
            public readonly List<Rigidbody> bodies = new List<Rigidbody>();
        }

        const string AstroVersion = "v1";

        public static AstronautRig Astronaut(SuitSpec s, Transform parent, bool ragdoll)
        {
            var rig = new AstronautRig();
            var root = new GameObject("Astronaut_" + s.id).transform;
            root.SetParent(parent, false);
            rig.root = root;
            var main = Matte(s.main, 0.45f, 0.05f);
            var accent = Matte(s.accent, 0.5f, 0.1f);
            var trim = Art.Lit(s.trim, 0.75f, 0.85f);
            var visor = Art.Lit(s.visor * 0.55f, 0.97f, 0.95f);
            var boot = Matte(new Color(0.18f, 0.17f, 0.17f), 0.35f);
            var lamp = Glow(new Color(1f, 0.92f, 0.75f), 2.2f);

            // joints (feet at 0, front -Z)
            Vector3 hip = new Vector3(0f, 0.95f, 0f), chest = new Vector3(0f, 1.05f, 0f), neck = new Vector3(0f, 1.5f, 0f);
            Vector3 shL = new Vector3(-0.25f, 1.42f, 0f), elL = new Vector3(-0.3f, 1.14f, 0.02f), wrL = new Vector3(-0.32f, 0.88f, -0.02f);
            Vector3 hipL = new Vector3(-0.11f, 0.92f, 0f), knL = new Vector3(-0.12f, 0.52f, -0.02f), anL = new Vector3(-0.12f, 0.1f, 0f);
            Vector3 M(Vector3 v) => new Vector3(-v.x, v.y, v.z);

            // still figures (thumbnails) need their meshes at once; ragdolls can show them a moment later
            void Sculpt(Transform part, float cell, System.Action<Sdf> body)
            {
                var sdf = new Sdf(cell);
                body(sdf);
                string key = "astro_" + s.id + "_" + part.name + "_" + AstroVersion;
                if (ragdoll) sdf.BuildAsync("Sdf_" + part.name, part, key);
                else sdf.Build("Sdf_" + part.name, part, key);
            }

            // ---- pelvis: rounded briefs, belt with its buckle light, the bronze hip bearings
            var pelvis = Part(root, "Pelvis", hip);
            Sculpt(pelvis, 0.008f, p =>
            {
                p.Box(main, new Vector3(0f, -0.03f, 0f), new Vector3(0.36f, 0.24f, 0.26f), 0.1f);
                p.Box(trim, new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.055f, 0.28f), 0.025f, default, 0.01f);   // belt
                p.Box(Dark, new Vector3(0f, 0.08f, -0.14f), new Vector3(0.1f, 0.065f, 0.035f), 0.012f, default, 0.008f);   // buckle
                p.CutBox(new Vector3(0f, 0.08f, -0.16f), new Vector3(0.06f, 0.03f, 0.02f), 0.006f, default, 0.003f, Dark);
                p.PaintBox(Screen, new Vector3(0f, 0.08f, -0.155f), new Vector3(0.05f, 0.022f, 0.02f));
                for (int k = -1; k <= 1; k += 2)
                    p.Torus(trim, new Vector3(k * 0.11f, -0.13f, 0f), 0.085f, 0.016f, default, 0.01f);           // hip bearings
                p.CutBox(new Vector3(0f, -0.14f, -0.13f), new Vector3(0.012f, 0.12f, 0.03f), 0.004f, default, 0.003f, Shade);   // front seam
            });

            // ---- chest + backpack
            var torso = Part(root, "Chest", chest);
            Sculpt(torso, 0.008f, c =>
            {
                c.Box(main, new Vector3(0f, 0.25f, 0f), new Vector3(0.46f, 0.5f, 0.3f), 0.13f);
                c.Ellipsoid(main, new Vector3(0f, 0.06f, 0f), new Vector3(0.2f, 0.12f, 0.14f), default, 0.05f);   // waist
                for (int k = -1; k <= 1; k += 2)
                    c.Ellipsoid(accent, new Vector3(k * 0.25f, 0.38f, 0f), new Vector3(0.09f, 0.065f, 0.1f), default, 0.03f);   // shoulder pads
                c.Torus(trim, neck - chest, 0.15f, 0.025f, default, 0.01f);                                       // neck ring
                // the chest control unit, its screen in a recess, two knobs
                c.Box(Shade, new Vector3(0f, 0.2f, -0.16f), new Vector3(0.2f, 0.12f, 0.06f), 0.02f, default, 0.015f);
                c.CutBox(new Vector3(0f, 0.2f, -0.195f), new Vector3(0.11f, 0.06f, 0.03f), 0.008f, default, 0.004f, Dark);
                c.PaintBox(Screen, new Vector3(0f, 0.2f, -0.18f), new Vector3(0.1f, 0.05f, 0.02f));
                for (int k = -1; k <= 1; k += 2)
                    c.Cyl(accent, new Vector3(k * 0.078f, 0.2f, -0.19f), 0.016f, 0.022f, 0.006f, new Vector3(90f, 0f, 0f), 0.004f);
                // the hose from the unit round to the backpack (right side)
                c.Path(Dark, new[] { new Vector3(0.09f, 0.16f, -0.17f), new Vector3(0.19f, 0.06f, -0.12f),
                                     new Vector3(0.24f, 0.05f, 0.02f), new Vector3(0.21f, 0.12f, 0.16f) }, 0.016f, 0.016f, 0.008f);
                // backpack, its band, the two ergols tanks with their rings, a vent between them
                c.Box(main, new Vector3(0f, 0.27f, 0.24f), new Vector3(0.42f, 0.52f, 0.2f), 0.07f, default, 0.03f);
                for (int k = -1; k <= 1; k += 2)
                {
                    c.Cyl(Shade, new Vector3(k * 0.11f, 0.3f, 0.34f), 0.06f, 0.42f, 0.05f, default, 0.01f);
                    c.Torus(trim, new Vector3(k * 0.11f, 0.45f, 0.34f), 0.062f, 0.012f);
                    c.Torus(trim, new Vector3(k * 0.11f, 0.15f, 0.34f), 0.062f, 0.012f);
                }
                for (int i = 0; i < 3; i++)
                    c.CutBox(new Vector3(0f, 0.4f + i * 0.03f, 0.345f), new Vector3(0.07f, 0.013f, 0.03f), 0.004f, default, 0.002f, Dark);
                c.Cyl(Dark, new Vector3(0.15f, 0.54f, 0.22f), 0.03f, 0.04f, 0.01f, default, 0.006f);            // status lamp housing
                // the whip antenna, its tip bent (it caught on something once)
                c.Path(Steel, new[] { new Vector3(-0.15f, 0.52f, 0.28f), new Vector3(-0.15f, 0.68f, 0.29f),
                                      new Vector3(-0.115f, 0.75f, 0.31f) }, 0.012f, 0.01f, 0.006f);
                c.Ball(accent, new Vector3(-0.112f, 0.755f, 0.312f), 0.02f, 0.004f);
                // paint: chest band, the mission roundel, the backpack band, the lamp lens
                c.PaintBox(accent, new Vector3(0f, 0.36f, 0f), new Vector3(0.5f, 0.06f, 0.4f));
                c.PaintCyl(accent, new Vector3(0.155f, 0.25f, -0.15f), 0.042f, 0.2f, new Vector3(90f, 0f, 0f));
                c.PaintCyl(main, new Vector3(0.155f, 0.25f, -0.15f), 0.028f, 0.2f, new Vector3(90f, 0f, 0f));
                c.PaintCyl(accent, new Vector3(0.155f, 0.25f, -0.15f), 0.013f, 0.2f, new Vector3(90f, 0f, 0f));
                c.PaintBox(accent, new Vector3(0f, 0.08f, 0.25f), new Vector3(0.44f, 0.06f, 0.24f));
                c.PaintCyl(Green, new Vector3(0.15f, 0.56f, 0.22f), 0.022f, 0.02f);
            });

            // ---- helmet: shell, the visor dome set in a bronze rim, crest, headlamps, the radio stub
            var head = Part(root, "Helmet", neck);
            Sculpt(head, 0.007f, h =>
            {
                h.Ball(main, new Vector3(0f, 0.16f, 0.01f), 0.17f);
                h.CutBox(new Vector3(0f, -0.07f, 0.01f), new Vector3(0.4f, 0.1f, 0.4f), 0f, default, 0.01f, Dark);   // open at the neck
                h.CutBall(new Vector3(0f, 0.15f, -0.13f), 0.125f, 0.01f, trim);                                   // the visor opening
                h.Ellipsoid(visor, new Vector3(0f, 0.15f, -0.03f), new Vector3(0.135f, 0.112f, 0.135f));
                h.Torus(trim, new Vector3(0f, 0.15f, -0.11f), 0.124f, 0.014f, new Vector3(90f, 0f, 0f), 0.006f);
                h.Box(accent, new Vector3(0f, 0.32f, 0.03f), new Vector3(0.06f, 0.045f, 0.24f), 0.02f, default, 0.02f);   // crest
                for (int k = -1; k <= 1; k += 2)
                {
                    h.Cyl(Dark, new Vector3(k * 0.165f, 0.2f, -0.01f), 0.035f, 0.05f, 0.01f, new Vector3(0f, 0f, 90f), 0.008f);
                    h.PaintCyl(lamp, new Vector3(k * 0.19f, 0.2f, -0.01f), 0.026f, 0.02f, new Vector3(0f, 0f, 90f));
                }
                h.Rod(Steel, new Vector3(0.15f, 0.27f, 0.05f), new Vector3(0.19f, 0.37f, 0.06f), 0.013f, 0.01f, 0.005f);
                h.Ball(accent, new Vector3(0.19f, 0.375f, 0.06f), 0.018f, 0.004f);
            });

            // ---- arms and legs (both sides)
            var arms = new Transform[4];
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0;
                Vector3 sh = left ? shL : M(shL), el = left ? elL : M(elL), wr = left ? wrL : M(wrL);
                Vector3 inward = new Vector3(left ? 1f : -1f, 0f, 0f), outward = -inward;
                var upper = Part(root, left ? "UpperArmL" : "UpperArmR", sh);
                Vector3 e = el - sh;
                Sculpt(upper, 0.007f, u =>
                {
                    Padded(u, main, Vector3.zero, e, 0.075f, 0.068f);
                    u.Torus(trim, e * 0.06f, 0.08f, 0.016f, Up(e), 0.008f);                                        // shoulder bearing
                    u.Ball(trim, e, 0.062f, 0.01f);                                                                // elbow
                    u.PaintRod(accent, e * 0.42f, e * 0.56f, 0.09f);                                              // arm band
                });
                var fore = Part(root, left ? "ForearmL" : "ForearmR", el);
                Vector3 w = wr - el;
                Sculpt(fore, 0.007f, f =>
                {
                    Padded(f, main, Vector3.zero, w, 0.066f, 0.06f);
                    f.Torus(trim, w * 0.9f, 0.066f, 0.016f, Up(w), 0.006f);                                        // wrist ring
                    // the glove: palm, finger block, thumb towards the body
                    Vector3 palm = w * 1.12f;
                    f.Ellipsoid(accent, palm, new Vector3(0.05f, 0.06f, 0.046f), default, 0.02f);
                    f.Ellipsoid(accent, palm + new Vector3(0f, -0.055f, -0.004f), new Vector3(0.046f, 0.04f, 0.04f), default, 0.02f);
                    f.Rod(accent, palm + inward * 0.035f + new Vector3(0f, 0.01f, -0.02f),
                          palm + inward * 0.05f + new Vector3(0f, -0.03f, -0.04f), 0.019f, 0.016f, 0.012f);
                    f.CutBox(palm + new Vector3(0f, -0.07f, -0.04f), new Vector3(0.006f, 0.04f, 0.02f), 0.002f, default, 0.002f, Shade);   // finger split
                    // the wrist display on the front
                    f.Box(Dark, w * 0.5f + new Vector3(0f, 0f, -0.06f), new Vector3(0.06f, 0.05f, 0.022f), 0.008f, default, 0.006f);
                    f.PaintBox(Screen, w * 0.5f + new Vector3(0f, 0f, -0.07f), new Vector3(0.046f, 0.036f, 0.01f));
                    if (left)
                    {
                        // a checklist pad strapped to the outside of the forearm, three lines on it
                        Vector3 pad = w * 0.45f + outward * 0.066f;
                        f.Box(White, pad, new Vector3(0.022f, 0.09f, 0.07f), 0.008f, default, 0.006f);
                        f.PaintRod(Dark, w * 0.33f, w * 0.37f, 0.095f);                                               // its strap, round the arm
                        for (int i = -1; i <= 1; i++)
                            f.PaintBox(Dark, pad + outward * 0.012f + new Vector3(0f, i * 0.022f, 0f), new Vector3(0.012f, 0.008f, 0.048f));
                    }
                });
                arms[k * 2] = upper; arms[k * 2 + 1] = fore;
            }
            var legs = new Transform[4];
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0;
                Vector3 hp = left ? hipL : M(hipL), kn = left ? knL : M(knL), an = left ? anL : M(anL);
                var thigh = Part(root, left ? "ThighL" : "ThighR", hp);
                Vector3 d = kn - hp;
                Sculpt(thigh, 0.007f, t =>
                {
                    Padded(t, main, Vector3.zero, d, 0.09f, 0.08f);
                    t.Ellipsoid(accent, d + new Vector3(0f, 0f, -0.045f), new Vector3(0.068f, 0.068f, 0.04f), default, 0.015f);   // knee pad
                    t.Box(main, d * 0.45f + new Vector3(0f, 0f, 0f) - new Vector3(left ? 0.085f : -0.085f, 0f, 0f),
                          new Vector3(0.03f, 0.1f, 0.08f), 0.012f, default, 0.012f);                                    // thigh pocket
                    t.CutBox(d * 0.45f - new Vector3(left ? 0.1f : -0.1f, -0.035f, 0f), new Vector3(0.012f, 0.008f, 0.07f), 0.002f, default, 0.002f, Shade);
                    if (left)
                    {
                        // grey repair tape crossed over the knee pad
                        t.PaintBox(Shade, d + new Vector3(0f, 0f, -0.07f), new Vector3(0.15f, 0.026f, 0.07f), new Vector3(0f, 0f, 24f));
                        t.PaintBox(Shade, d + new Vector3(0f, 0f, -0.07f), new Vector3(0.15f, 0.026f, 0.07f), new Vector3(0f, 0f, -20f));
                    }
                });
                var shin = Part(root, left ? "ShinL" : "ShinR", kn);
                Vector3 a = an - kn;
                Sculpt(shin, 0.007f, b =>
                {
                    Padded(b, main, Vector3.zero, a, 0.08f, 0.075f);
                    b.Torus(trim, a + new Vector3(0f, 0.075f, -0.01f), 0.08f, 0.016f, default, 0.006f);            // boot cuff
                    b.Box(boot, a + new Vector3(0f, -0.03f, -0.04f), new Vector3(0.14f, 0.15f, 0.27f), 0.05f, default, 0.02f);
                    b.Ellipsoid(boot, a + new Vector3(0f, -0.05f, -0.15f), new Vector3(0.07f, 0.06f, 0.06f), default, 0.02f);   // toe cap
                    b.Box(Dark, a + new Vector3(0f, -0.1f, -0.04f), new Vector3(0.15f, 0.03f, 0.3f), 0.012f, default, 0.005f);   // sole
                    for (int i = 0; i < 4; i++)
                        b.CutBox(a + new Vector3(0f, -0.117f, -0.16f + i * 0.075f), new Vector3(0.16f, 0.014f, 0.022f), 0.004f, default, 0.002f, Rubber);
                    b.PaintBox(accent, a + new Vector3(0f, 0.04f, -0.04f), new Vector3(0.16f, 0.03f, 0.31f));       // boot band
                });
                legs[k * 2] = thigh; legs[k * 2 + 1] = shin;
            }

            if (!ragdoll) return rig;

            // ---- ragdoll: one body per part, joined to its parent part
            Rigidbody Body(Transform t, float mass, Vector3 centre, float radius, float height, int dir)
            {
                var col = t.gameObject.AddComponent<CapsuleCollider>();
                col.center = centre; col.radius = radius; col.height = height; col.direction = dir;
                var rb = t.gameObject.AddComponent<Rigidbody>();
                rb.mass = mass;
                rb.useGravity = false;
                rb.linearDamping = 0.15f;
                rb.angularDamping = 0.6f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.solverIterations = 14;
                rb.maxDepenetrationVelocity = 3f;
                t.gameObject.AddComponent<ConstantForce>().force = Vector3.down * 3.71f * mass;      // Martian gravity
                rig.bodies.Add(rb);
                return rb;
            }
            void Join(Transform t, Rigidbody parentBody, Vector3 axis, float lowTwist, float highTwist, float swing)
            {
                var j = t.gameObject.AddComponent<CharacterJoint>();
                j.connectedBody = parentBody;
                j.anchor = Vector3.zero;
                j.axis = axis;
                j.swingAxis = Vector3.forward;
                j.lowTwistLimit = new SoftJointLimit { limit = lowTwist };
                j.highTwistLimit = new SoftJointLimit { limit = highTwist };
                j.swing1Limit = new SoftJointLimit { limit = swing };
                j.swing2Limit = new SoftJointLimit { limit = swing };
                j.enableProjection = false;            // projection snaps limbs about (sometimes under the ground)
                j.enablePreprocessing = false;
            }
            var rbPelvis = Body(pelvis, 14f, Vector3.zero, 0.16f, 0.4f, 0);
            var rbChest = Body(torso, 22f, new Vector3(0f, 0.25f, 0.08f), 0.22f, 0.55f, 1);
            var rbHead = Body(head, 5f, new Vector3(0f, 0.15f, 0f), 0.17f, 0.34f, 1);
            Join(torso, rbPelvis, Vector3.right, -25f, 30f, 25f);
            Join(head, rbChest, Vector3.right, -35f, 35f, 30f);
            for (int k = 0; k < 2; k++)
            {
                var up = arms[k * 2]; var fo = arms[k * 2 + 1];
                Vector3 ue = fo.localPosition - up.localPosition, fe = new Vector3(0f, -0.27f, 0f);
                var rbU = Body(up, 3f, ue * 0.5f, 0.07f, ue.magnitude + 0.1f, 1);
                var rbF = Body(fo, 2.5f, fe * 0.5f, 0.065f, 0.36f, 1);
                Join(up, rbChest, Vector3.forward, -70f, 70f, 80f);
                Join(fo, rbU, Vector3.right, -5f, 130f, 10f);
                var lt = legs[k * 2]; var sh = legs[k * 2 + 1];
                var rbT = Body(lt, 8f, new Vector3(0f, -0.2f, 0f), 0.09f, 0.48f, 1);
                var rbS = Body(sh, 6f, new Vector3(0f, -0.22f, -0.02f), 0.085f, 0.5f, 1);
                Join(lt, rbPelvis, Vector3.right, -90f, 30f, 35f);
                Join(sh, rbT, Vector3.right, -130f, 5f, 8f);
            }
            // neighbouring parts don't push each other apart
            var cols = root.GetComponentsInChildren<Collider>();
            for (int a = 0; a < cols.Length; a++)
                for (int b = a + 1; b < cols.Length; b++)
                    Physics.IgnoreCollision(cols[a], cols[b]);
            return rig;
        }

        static Transform Part(Transform root, string name, Vector3 pivot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = pivot;
            return t;
        }

        /// Euler angles turning local Y onto d (to lay a torus or a cylinder across a limb).
        static Vector3 Up(Vector3 d) => Quaternion.FromToRotation(Vector3.up, d).eulerAngles;

        /// A padded limb from a (radius r1) to b (radius r2): a tapered capsule with two soft fold grooves.
        static void Padded(Sdf s, Material m, Vector3 a, Vector3 b, float r1, float r2)
        {
            Vector3 d = b - a;
            s.Rod(m, a, b, r1, r2);
            for (int i = 1; i <= 2; i++)
            {
                float t = 0.3f + 0.25f * i;
                s.CutTorus(a + d * t, Mathf.Lerp(r1, r2, t) + 0.002f, 0.008f, Up(d), 0.004f, Shade);
            }
        }
    }
}
