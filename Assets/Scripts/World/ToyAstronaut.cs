using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The astronaut, hand-built like PIP and the machines: a suit in the worn model's colours (main, accent,
    /// trim), a round helmet with a reflective visor, a backpack with its two ergols tanks, bronze joints, gloves
    /// and boots. Built in 11 parts (pelvis, chest, helmet, upper arms, forearms, thighs, shins), each pivoting on
    /// its joint, so the same model is a ragdoll (rigidbodies + joints, Martian gravity) or a still figure (the
    /// suit pictures). Origin at the feet, front = -Z.
    public static partial class Toy
    {
        public class AstronautRig
        {
            public Transform root;
            public readonly List<Rigidbody> bodies = new List<Rigidbody>();
        }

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

            // joints (feet at 0, front -Z)
            Vector3 hip = new Vector3(0f, 0.95f, 0f), chest = new Vector3(0f, 1.05f, 0f), neck = new Vector3(0f, 1.5f, 0f);
            Vector3 shL = new Vector3(-0.25f, 1.42f, 0f), elL = new Vector3(-0.3f, 1.14f, 0.02f), wrL = new Vector3(-0.32f, 0.88f, -0.02f);
            Vector3 hipL = new Vector3(-0.11f, 0.92f, 0f), knL = new Vector3(-0.12f, 0.52f, -0.02f), anL = new Vector3(-0.12f, 0.1f, 0f);
            Vector3 M(Vector3 v) => new Vector3(-v.x, v.y, v.z);

            // ---- pelvis
            var pelvis = Part(root, "Pelvis", hip);
            Shell(pelvis, main, accent, new Vector3(0f, -0.02f, 0f), new Vector3(0.36f, 0.24f, 0.24f), 0.09f, 0.08f);
            Box(pelvis, trim, new Vector3(0f, 0.09f, 0f), new Vector3(0.38f, 0.05f, 0.26f), 0.02f);         // belt
            Box(pelvis, Dark, new Vector3(0f, 0.09f, -0.135f), new Vector3(0.1f, 0.06f, 0.02f), 0.01f);     // buckle

            // ---- chest + backpack
            var torso = Part(root, "Chest", chest);
            Shell(torso, main, main, new Vector3(0f, 0.24f, 0f), new Vector3(0.46f, 0.5f, 0.3f), 0.13f, 0.25f);
            Box(torso, accent, new Vector3(0f, 0.36f, -0.005f), new Vector3(0.47f, 0.06f, 0.3f), 0.03f);     // chest band
            Panel(torso, new Vector3(0f, 0.22f, -0.155f), new Vector2(0.16f, 0.1f));
            Buttons(torso, new Vector3(-0.1f, 0.12f, -0.152f), 2, 2, 0.03f);
            Emblem(torso, new Vector3(0.13f, 0.3f, -0.152f), 0.07f);
            Hoop(torso, trim, neck - chest, 0.15f, 0.025f);                                                  // neck ring
            Box(torso, main, new Vector3(0f, 0.27f, 0.23f), new Vector3(0.4f, 0.5f, 0.18f), 0.06f);           // backpack
            Box(torso, accent, new Vector3(0f, 0.08f, 0.235f), new Vector3(0.41f, 0.06f, 0.19f), 0.02f);
            for (int k = -1; k <= 1; k += 2)
            {
                Pill(torso, Shade, new Vector3(k * 0.11f, 0.3f, 0.33f), 0.06f, 0.42f);
                Hoop(torso, trim, new Vector3(k * 0.11f, 0.45f, 0.33f), 0.062f, 0.012f);
            }
            Vent(torso, new Vector3(0f, 0.42f, 0.322f), new Vector2(0.12f, 0.06f), 3, new Vector3(0f, 180f, 0f));
            Lamp(torso, new Vector3(0.17f, 0.52f, 0.22f), 0.06f, Green);
            for (int k = -1; k <= 1; k += 2) Ball(torso, accent, new Vector3(k * 0.25f, 0.38f, 0f), new Vector3(0.17f, 0.12f, 0.2f));   // shoulder pads

            // ---- helmet
            var head = Part(root, "Helmet", neck);
            Ball(head, main, new Vector3(0f, 0.15f, 0.01f), 0.33f);
            Ball(head, visor, new Vector3(0f, 0.15f, -0.035f), new Vector3(0.29f, 0.24f, 0.28f));
            Hoop(head, trim, new Vector3(0f, 0.15f, -0.035f), 0.145f, 0.012f, new Vector3(90f, 0f, 0f));
            Box(head, accent, new Vector3(0f, 0.31f, 0.02f), new Vector3(0.06f, 0.04f, 0.22f), 0.015f);       // crest
            for (int k = -1; k <= 1; k += 2) Lamp(head, new Vector3(k * 0.16f, 0.2f, -0.02f), 0.05f, null, new Vector3(0f, 0f, k * -70f));

            // ---- arms and legs (both sides)
            var arms = new Transform[4];
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0;
                Vector3 sh = left ? shL : M(shL), el = left ? elL : M(elL), wr = left ? wrL : M(wrL);
                var upper = Part(root, left ? "UpperArmL" : "UpperArmR", sh);
                Limb(upper, main, Vector3.zero, el - sh, 0.068f);
                Ball(upper, trim, el - sh, 0.12f);
                Hoop(upper, accent, (el - sh) * 0.5f, 0.072f, 0.014f, Quaternion.FromToRotation(Vector3.up, el - sh).eulerAngles);
                var fore = Part(root, left ? "ForearmL" : "ForearmR", el);
                Limb(fore, main, Vector3.zero, wr - el, 0.06f);
                Hoop(fore, trim, (wr - el) * 0.9f, 0.065f, 0.016f, Quaternion.FromToRotation(Vector3.up, wr - el).eulerAngles);
                Ball(fore, accent, (wr - el) * 1.1f, new Vector3(0.1f, 0.13f, 0.08f));                       // glove
                Box(fore, Screen, (wr - el) * 0.5f + new Vector3(0f, 0f, -0.06f), new Vector3(0.05f, 0.04f, 0.01f), 0.008f);   // wrist display
                arms[k * 2] = upper; arms[k * 2 + 1] = fore;
            }
            var legs = new Transform[4];
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0;
                Vector3 h = left ? hipL : M(hipL), kn = left ? knL : M(knL), an = left ? anL : M(anL);
                var thigh = Part(root, left ? "ThighL" : "ThighR", h);
                Limb(thigh, main, Vector3.zero, kn - h, 0.085f);
                Ball(thigh, accent, kn - h + new Vector3(0f, 0f, -0.04f), new Vector3(0.13f, 0.13f, 0.08f));    // knee pad
                var shin = Part(root, left ? "ShinL" : "ShinR", kn);
                Limb(shin, main, Vector3.zero, an - kn, 0.075f);
                Box(shin, boot, an - kn + new Vector3(0f, -0.03f, -0.04f), new Vector3(0.13f, 0.14f, 0.27f), 0.04f);   // boot
                Box(shin, accent, an - kn + new Vector3(0f, 0.05f, -0.04f), new Vector3(0.135f, 0.03f, 0.25f), 0.01f);
                Box(shin, boot, an - kn + new Vector3(0f, -0.095f, -0.04f), new Vector3(0.14f, 0.03f, 0.29f), 0.012f);   // sole
                legs[k * 2] = thigh; legs[k * 2 + 1] = shin;
            }

            var all = new List<Transform> { pelvis, torso, head };
            all.AddRange(arms); all.AddRange(legs);
            foreach (var p in all) Bake(p);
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

        /// A padded limb from a to b (local to the part): a pill with soft folds.
        static void Limb(Transform t, Material m, Vector3 a, Vector3 b, float r)
        {
            Vector3 d = b - a;
            var rot = Quaternion.FromToRotation(Vector3.up, d).eulerAngles;
            Pill(t, m, (a + b) * 0.5f, r, d.magnitude + r * 0.8f, rot);
            for (int i = 1; i <= 2; i++) Hoop(t, Shade, a + d * (0.3f + 0.25f * i), r * 1.01f, r * 0.12f, rot);
        }
    }
}
