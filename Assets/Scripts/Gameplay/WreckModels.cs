using UnityEngine;

namespace MarsBloom
{
    /// The crashed probes, rovers and ships, sculpted like the base's own machines (the steam engine, PIP): every part
    /// is a signed-distance shape melted into the next with a soft blend, seams and grooves are carved, portholes and
    /// vents recessed, stripes, emblems and soot painted on, so each wreck is one smooth, "baked"
    /// surface instead of a pile of hard-edged boxes. Big sculptures are computed on a worker thread (Sdf.BuildAsync):
    /// the map loads without waiting, each wreck appears a moment later, its collision is there from the start.
    public static partial class WreckModels
    {
        public static bool Sculpted(string id) =>
            id == "beagle3" || id == "rover_b" || id == "ares1" || id == "deimos" || id == "kiruna" || id == "hermes" || id == "mole";

        /// Builds the wreck under `ground` (its root, on the terrain). `beacon` receives the world point for the
        /// distress beacon, sitting on the hull.
        public static Transform Sculpt(string id, Transform ground, out Vector3 beacon)
        {
            var body = new GameObject("Model").transform;
            body.SetParent(ground, false);
            afterSnap.Clear();
            beaconSpot = null;
            (Sdf s, Transform frame) main;
            switch (id)
            {
                case "beagle3": main = Beagle(body, ground); break;
                case "rover_b": main = Rover(body, ground); break;
                case "ares1": main = Capsule(body, ground); break;
                case "deimos": main = Relay(body, ground); break;
                case "kiruna": main = Cargo(body, ground); break;
                case "hermes": main = Stage(body, ground); break;
                default: main = Drill(body, ground); break;
            }
            SnapToGround(ground, body, true);
            foreach (var a in afterSnap) a();            // lines and wires, between their ends as they finally lie
            afterSnap.Clear();
            beacon = (beaconSpot.HasValue ? main.frame.TransformPoint(beaconSpot.Value) : TopOf(main.s, main.frame)) + Vector3.up * 0.12f;
            return body;
        }

        /// Lines between the wreck and something lying on the ground (parachute lines, guy wires, a tether) are drawn
        /// once both ends have settled on the terrain.
        static readonly System.Collections.Generic.List<System.Action> afterSnap = new System.Collections.Generic.List<System.Action>();

        /// Where a builder wants the distress beacon (local to its main frame, on the hull); null: on top of the hull.
        static Vector3? beaconSpot;

        static void WireLater(Transform g, Material m, Transform from, Vector3 fromLocal, Transform to, Vector3 toLocal, float radius, float sag, string name)
        {
            afterSnap.Add(() =>
            {
                Vector3 a = g.InverseTransformPoint(from.TransformPoint(fromLocal));
                Vector3 b = g.InverseTransformPoint(to.TransformPoint(toLocal));
                Toy.Tube(g, m, new[] { a, Vector3.Lerp(a, b, 0.5f) + Vector3.down * sag, b }, radius).name = name;
            });
        }

        /// The top of a sculpture as it now lies in the world: straight down onto it on a small grid round its middle,
        /// the highest hit wins (the mesh may not exist yet: the field is marched).
        static Vector3 TopOf(Sdf s, Transform frame)
        {
            var lb = s.LocalBounds();
            var wb = new Bounds(frame.TransformPoint(lb.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                wb.Encapsulate(frame.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
            Vector3 best = new Vector3(wb.center.x, wb.max.y, wb.center.z);
            bool any = false;
            for (int gx = -1; gx <= 1; gx++)
                for (int gz = -1; gz <= 1; gz++)
                {
                    Vector3 c = wb.center + new Vector3(gx * wb.extents.x * 0.35f, 0f, gz * wb.extents.z * 0.35f);
                    Vector3 from = frame.InverseTransformPoint(c + Vector3.up * (wb.extents.y + 0.5f));
                    Vector3 to = frame.InverseTransformPoint(c - Vector3.up * (wb.extents.y + 0.5f));
                    if (!s.March(from, to, out var hit, out _)) continue;
                    Vector3 h = frame.TransformPoint(hit);
                    if (!any || h.y > best.y) { best = h; any = true; }
                }
            return best;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Transform Node(string n, Transform p, Vector3 pos, Vector3 euler)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(euler);
            return t;
        }

        /// Radius of a surface of revolution about local Y at height y (measured on the +X side).
        static float RadiusAt(Sdf s, float y) => s.March(V(4f, y, 0f), V(0f, y, 0f), out var hit, out _) ? hit.x : 0f;

        static void Finish(Sdf s, string name, Transform frame, string key, float minCollider = 0.25f)
        {
            s.BuildAsync(name, frame, key);
            s.Colliders(frame, minCollider);
        }

        // ============================================================ Rover Persévérance-B

        /// A six-wheeled rover stuck in the dust, after the real ones but in the base's soft style: the white electronics
        /// box with recessed side panels under an overhanging deck and its gold-foil belly; the rocker-bogie in thick
        /// tubes with bearing housings, steering actuators over the corner wheels and the differential bar across the
        /// deck; hollow wheels with curved spokes and chevron treads (their own sculpture); the mast, its head bowed to
        /// the ground (the big round eye, the twin cameras); a hexagonal high-gain antenna on its gimbal, the finned power
        /// unit at the back, the arm folded across the front with its turret of tools. Its little helicopter lies in the
        /// dust a few metres away.
        static (Sdf, Transform) Rover(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localPosition = Vector3.down * 0.16f;
            b.localRotation = Quaternion.Euler(-6f, yaw, 4f);
            var s = new Sdf(0.018f);
            var rtg = M(0.25f, 0.25f, 0.27f, 0.45f, 0.6f);

            // ---- chassis: white box, the grey deck overhanging it, gold-foil belly, bumper bar, hazard cameras
            s.Box(White, V(0f, 0.93f, -0.05f), V(1.4f, 0.44f, 2.0f), 0.08f);
            s.Box(Shade, V(0f, 1.175f, -0.05f), V(1.56f, 0.05f, 2.16f), 0.022f, default, 0.02f);
            s.Box(Gold, V(0f, 0.69f, -0.05f), V(1.24f, 0.08f, 1.84f), 0.035f, default, 0.04f);
            s.Rod(Steel, V(-0.5f, 0.75f, 0.97f), V(0.5f, 0.75f, 0.97f), 0.026f, 0.026f, 0.02f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s.Box(Dark, V(sx * 0.32f, 0.89f, 0.965f), V(0.24f, 0.1f, 0.06f), 0.03f, default, 0.02f);
                s.Box(Shade, V(sx * 0.32f, 0.95f, 0.985f), V(0.27f, 0.016f, 0.07f), 0.006f, default, 0.008f);
                for (int k = -1; k <= 1; k += 2) s.Ball(Lens, V(sx * 0.32f + k * 0.055f, 0.89f, 0.995f), 0.026f, 0.004f);
            }

            // ---- rocker-bogie: bearing housings on the flanks, rocker and bogie tubes, steering actuators over the
            // corner wheels, brackets down to the axle stubs
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * 0.9f;
                Vector3 pivot = V(sx * 0.82f, 0.95f, 0.1f), bogie = V(x, 0.7f, -0.52f);
                Vector3 fTop = V(x, 0.74f, 1.0f), mTop = V(x, 0.58f, -0.05f), rTop = V(x, 0.62f, -1.05f);
                s.Cyl(Dark, V(sx * 0.77f, 0.95f, 0.1f), 0.1f, 0.13f, 0.03f, V(0f, 0f, 90f), 0.03f);
                s.Rod(Steel, pivot, fTop, 0.05f, 0.042f, 0.02f);
                s.Rod(Steel, pivot, bogie, 0.05f, 0.045f, 0.02f);
                s.Cyl(Dark, bogie, 0.075f, 0.11f, 0.025f, V(0f, 0f, 90f), 0.02f);
                s.Rod(Steel, bogie, mTop, 0.042f, 0.038f, 0.02f);
                s.Rod(Steel, bogie, rTop, 0.042f, 0.038f, 0.02f);
                foreach (var top in new[] { fTop, rTop })
                {
                    s.Cyl(Dark, top + V(0f, 0.04f, 0f), 0.065f, 0.13f, 0.025f, default, 0.02f);
                    s.Torus(Orange, top + V(0f, 0.1f, 0f), 0.06f, 0.01f, default, 0.008f);
                }
                foreach (var top in new[] { fTop, mTop, rTop })
                {
                    Vector3 axle = V(x, 0.38f, top.z);
                    s.Rod(Steel, top, axle, 0.034f, 0.03f, 0.015f);
                    s.Rod(Dark, axle, axle + V(sx * 0.1f, 0f, 0f), 0.035f, 0.035f, 0.01f);
                }
            }
            // the differential bar across the deck, its pivot, the two links down past the deck edge to the rockers
            s.Rod(Steel, V(-0.7f, 1.27f, 0.3f), V(0.7f, 1.27f, 0.3f), 0.028f, 0.028f, 0.01f);
            s.Cyl(Dark, V(0f, 1.24f, 0.3f), 0.07f, 0.09f, 0.02f, default, 0.02f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s.Ball(Dark, V(sx * 0.7f, 1.27f, 0.3f), 0.04f, 0.01f);
                s.Path(Steel, new[] { V(sx * 0.7f, 1.27f, 0.3f), V(sx * 0.86f, 1.25f, 0.27f), V(sx * 0.84f, 1.04f, 0.12f) }, 0.017f, 0.017f, 0.01f);
            }

            // ---- mast: hinge housing, tube, orange collar, azimuth and elevation joints; the head bowed to the ground
            Vector3 mb = V(0.45f, 1.2f, 0.72f);
            s.Cyl(Dark, mb + V(0f, 0.05f, 0f), 0.085f, 0.1f, 0.03f, default, 0.03f);
            s.Rod(White, mb + V(0f, 0.08f, 0f), mb + V(0f, 0.98f, 0f), 0.055f, 0.045f, 0.03f);
            s.Torus(Orange, mb + V(0f, 0.36f, 0f), 0.056f, 0.012f, default, 0.01f);
            s.Cyl(Dark, mb + V(0f, 1.0f, 0f), 0.07f, 0.06f, 0.02f, default, 0.02f);
            s.Cyl(Dark, mb + V(0f, 1.07f, 0f), 0.055f, 0.2f, 0.02f, V(0f, 0f, 90f), 0.02f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s.Rod(Steel, mb + V(0f, 0.55f, 0f), mb + V(sx * 0.24f, 0.57f, 0.05f), 0.014f, 0.012f, 0.008f);
                s.Box(White, mb + V(sx * 0.27f, 0.57f, 0.05f), V(0.06f, 0.04f, 0.08f), 0.012f, default, 0.008f);
            }
            var hr = Quaternion.Euler(35f, 0f, 0f);
            var hrFwd = (hr * Quaternion.Euler(90f, 0f, 0f)).eulerAngles;      // a cylinder's axis along the head's gaze
            Vector3 hc = mb + V(0f, 1.15f, 0.04f);
            Vector3 H(float hx, float hy, float hz) => hc + hr * V(hx, hy, hz);
            s.Box(White, hc, V(0.5f, 0.2f, 0.24f), 0.06f, hr.eulerAngles, 0.03f);
            // the big round eye on top, the twin cameras either side under it, the two small navigation lenses
            s.Cyl(White, H(0f, 0.12f, 0.02f), 0.085f, 0.2f, 0.03f, hrFwd, 0.03f);
            s.CutCyl(H(0f, 0.12f, 0.13f), 0.06f, 0.06f, 0.01f, hrFwd, 0.006f, Dark);
            s.Ball(Lens, H(0f, 0.12f, 0.09f), 0.05f, 0.004f);
            for (int k = -1; k <= 1; k += 2)
            {
                s.Box(Shade, H(k * 0.16f, -0.03f, 0.12f), V(0.12f, 0.1f, 0.06f), 0.025f, hr.eulerAngles, 0.015f);
                s.CutCyl(H(k * 0.16f, -0.03f, 0.155f), 0.03f, 0.04f, 0.005f, hrFwd, 0.004f, Dark);
                s.Ball(Lens, H(k * 0.16f, -0.03f, 0.14f), 0.025f, 0.003f);
                s.Ball(Lens, H(k * 0.05f, -0.06f, 0.125f), 0.018f, 0.003f);
            }

            // ---- high-gain antenna: a hexagonal panel on its two-axis gimbal; the low-gain and UHF antennas
            Vector3 hg = V(-0.42f, 1.2f, -0.78f);
            s.Rod(Steel, hg, hg + V(0f, 0.2f, 0f), 0.035f, 0.03f, 0.02f);
            s.Cyl(Dark, hg + V(0f, 0.23f, 0f), 0.045f, 0.12f, 0.015f, V(0f, 0f, 90f), 0.015f);
            var pq = Quaternion.Euler(-30f, 25f, 0f);
            Vector3 pc = hg + V(0f, 0.32f, 0f);
            s.Cyl(White, pc, 0.26f, 0.045f, 0.015f, pq.eulerAngles, 0.02f);
            for (int k = 0; k < 6; k++)
            {
                var eq = pq * Quaternion.Euler(0f, k * 60f, 0f);
                s.CutBox(pc + eq * V(0.325f, 0f, 0f), V(0.2f, 0.2f, 0.7f), 0f, eq.eulerAngles, 0.008f);
            }
            s.Ball(Shade, pc + pq * V(0f, 0.03f, 0f), 0.035f, 0.01f);
            s.Rod(Steel, V(-0.62f, 1.2f, 0.02f), V(-0.62f, 1.66f, 0.02f), 0.02f, 0.015f, 0.012f);
            s.Ball(White, V(-0.62f, 1.69f, 0.02f), 0.04f, 0.01f);
            s.Cyl(White, V(0.22f, 1.28f, -0.92f), 0.045f, 0.16f, 0.02f, default, 0.02f);
            s.Ball(White, V(0.22f, 1.37f, -0.92f), 0.045f, 0.01f);

            // ---- the power unit at the back: grey drum, end rings, eight broad fins, two struts to the body
            var rq = Quaternion.Euler(-35f, 0f, 0f);
            Vector3 rc = V(0f, 1.1f, -1.42f);
            s.Cyl(rtg, rc, 0.13f, 0.5f, 0.03f, rq.eulerAngles, 0.02f);
            foreach (float e in new[] { -0.26f, 0.26f }) s.Cyl(Steel, rc + rq * V(0f, e, 0f), 0.15f, 0.04f, 0.015f, rq.eulerAngles, 0.015f);
            for (int k = 0; k < 8; k++)
            {
                var fq = rq * Quaternion.Euler(0f, k * 45f + 22.5f, 0f);
                s.Box(rtg, rc + fq * V(0f, 0f, 0.19f), V(0.03f, 0.44f, 0.13f), 0.012f, fq.eulerAngles, 0.015f);
            }
            for (int sx = -1; sx <= 1; sx += 2) s.Rod(Steel, V(sx * 0.3f, 1.0f, -1.04f), rc + rq * V(sx * 0.1f, -0.12f, 0.1f), 0.025f, 0.022f, 0.015f);

            // ---- the arm folded across the front: shoulder joints, two white segments, elbow, wrist, and the turret
            // of tools (coring drill, a sensor head, the close-up camera, two stabiliser prongs)
            Vector3 sh = V(-0.58f, 0.86f, 1.06f), el = V(0.2f, 0.98f, 1.24f), wr = V(0.56f, 0.82f, 1.18f);
            s.Cyl(Dark, sh + V(0f, 0f, -0.05f), 0.075f, 0.12f, 0.025f, default, 0.03f);
            s.Cyl(Dark, sh, 0.065f, 0.15f, 0.025f, V(0f, 0f, 90f), 0.02f);
            s.Rod(White, sh, el, 0.048f, 0.044f, 0.02f);
            s.Cyl(Dark, el, 0.065f, 0.11f, 0.025f, default, 0.02f);
            s.Rod(White, el, wr, 0.044f, 0.04f, 0.02f);
            s.Cyl(Dark, wr, 0.055f, 0.1f, 0.02f, default, 0.02f);
            Vector3 tc = wr + V(0.02f, -0.12f, 0.06f);
            s.Cyl(Shade, tc, 0.13f, 0.12f, 0.035f, V(90f, 0f, 0f), 0.03f);
            s.Rod(Steel, tc + V(0.05f, -0.1f, 0.02f), tc + V(0.06f, -0.32f, 0.02f), 0.032f, 0.014f, 0.012f);
            s.Box(White, tc + V(-0.13f, -0.04f, 0.02f), V(0.1f, 0.1f, 0.12f), 0.025f, default, 0.015f);
            s.Ball(Lens, tc + V(-0.13f, -0.04f, 0.085f), 0.022f, 0.004f);
            s.Cyl(White, tc + V(0.1f, 0.06f, 0.06f), 0.04f, 0.1f, 0.012f, V(90f, 0f, 0f), 0.012f);
            s.Ball(Lens, tc + V(0.1f, 0.06f, 0.115f), 0.026f, 0.004f);
            for (int k = -1; k <= 1; k += 2) s.Rod(Steel, tc + V(k * 0.07f, -0.08f, -0.03f), tc + V(k * 0.09f, -0.2f, -0.03f), 0.012f, 0.01f, 0.006f);

            // ---- deck: two instrument boxes, the calibration target with its colour chips, the bit carousel, the
            // sample caddy, cable runs, a row of bolts along each edge
            s.Box(White, V(0.3f, 1.28f, -0.62f), V(0.36f, 0.16f, 0.3f), 0.04f, default, 0.03f);
            s.Box(Shade, V(-0.28f, 1.27f, 0.55f), V(0.3f, 0.13f, 0.24f), 0.035f, default, 0.03f);
            s.Box(Dark, V(0.45f, 1.215f, 0.05f), V(0.17f, 0.04f, 0.17f), 0.012f, default, 0.01f);
            Color[] chips = { new Color(0.9f, 0.2f, 0.15f), new Color(0.25f, 0.8f, 0.3f), new Color(0.2f, 0.4f, 0.95f), Color.white };
            for (int k = 0; k < 4; k++) s.Cyl(Art.Lit(chips[k], 0.3f), V(0.41f + (k % 2) * 0.08f, 1.238f, 0.01f + (k / 2) * 0.08f), 0.028f, 0.012f, 0.004f, default, 0.004f);
            s.Cyl(Shade, V(0.02f, 1.225f, 0.72f), 0.15f, 0.05f, 0.015f, default, 0.015f);
            s.Cyl(Steel, V(-0.35f, 1.27f, -0.4f), 0.13f, 0.12f, 0.03f, default, 0.03f);
            s.Path(Cable, new[] { V(0.45f, 1.21f, 0.66f), V(0.62f, 1.21f, 0.4f), V(0.62f, 1.21f, -0.9f), V(0.2f, 1.21f, -1.0f) }, 0.016f, 0.016f, 0.008f);
            s.Path(Orange, new[] { V(-0.6f, 1.21f, 0.9f), V(-0.62f, 1.21f, -0.2f), V(-0.45f, 1.3f, -0.4f) }, 0.014f, 0.014f, 0.008f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int i = 0; i < 12; i++) s.Ball(Steel, V(sx * 0.74f, 1.2f, -1.06f + i * 2.0f / 11f), 0.016f, 0.004f);

            // ---- carved: recessed side panels (the names go on them), the vent at the back with its slats
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s.CutBox(V(sx * 0.7f, 0.93f, -0.47f), V(0.03f, 0.26f, 0.9f), 0.012f, default, 0.006f, Shade);
                s.CutBox(V(sx * 0.7f, 0.93f, 0.55f), V(0.03f, 0.26f, 0.62f), 0.012f, default, 0.006f, Shade);
            }
            s.CutBox(V(0f, 0.92f, -1.05f), V(0.6f, 0.24f, 0.1f), 0.03f, default, 0.008f, Dark);
            for (int i = 0; i < 4; i++) s.Box(Steel, V(0f, 0.84f + i * 0.055f, -1.03f), V(0.54f, 0.022f, 0.03f), 0.01f);
            // ---- painted: orange line round the body, UN emblem on the left flank
            s.PaintBox(Orange, V(0f, 1.085f, -0.05f), V(1.5f, 0.035f, 2.1f));
            UNEmblem(s, V(-0.69f, 0.93f, -0.72f), Vector3.left, 0.14f);

            LetterOn(s, b, (L.En ? "PERSEVERANCE-B" : "PERSÉVÉRANCE-B"), V(1.5f, 0.95f, -0.52f), V(0f, 0.95f, -0.52f), 0.08f, Ink);
            LetterOn(s, b, L.T("ONU · 07", "UN · 07"), V(-1.5f, 0.95f, -0.3f), V(0f, 0.95f, -0.3f), 0.08f, Ink);
            if (s.March(V(0.05f, 2.5f, -0.2f), V(0.05f, 0.5f, -0.2f), out var deck, out _)) beaconSpot = deck;   // the beacon on the deck
            Finish(s, "Sdf_Rover", b, "wreck_rover_b", 0.3f);

            // ---- six wheels: one sculpture, computed once and copied onto the five other hubs; the corner wheels
            // still turned the way they were when it stopped
            var hubs = new System.Collections.Generic.List<Transform>();
            for (int sx = -1; sx <= 1; sx += 2)
                foreach (float z in new[] { 1.0f, -0.05f, -1.05f })
                {
                    float steer = z > 0.5f ? 14f : z < -0.5f ? -14f : 0f;
                    hubs.Add(Node("Wheel", b, V(sx * 1.12f, 0.38f, z), V(0f, (sx > 0 ? 0f : 180f) + steer, 0f)));
                }
            var wheel = RoverWheel();
            wheel.BuildAsync("Sdf_RoverWheel", hubs[0], "wreck_rover_wheel", go =>
            {
                for (int i = 1; i < hubs.Count; i++) if (hubs[i]) UnityEngine.Object.Instantiate(go, hubs[i], false).name = go.name;
            });
            foreach (var hub in hubs) wheel.Colliders(hub, 0.3f);

            // ---- round it: its two ruts curving away behind it (it was turning right, as its wheels still are), in
            // a tone close to the ground's, and the little helicopter down in the dust
            var yq = Quaternion.Euler(0f, yaw, 0f);
            var trackMat = M(0.37f, 0.22f, 0.15f, 0.02f, 0f);
            for (int k = 0; k < 14; k++)
            {
                float t = 1.6f + k * 0.5f;                        // distance behind the rover
                float heading = Mathf.Atan(0.07f * t) * Mathf.Rad2Deg;
                for (int sx = -1; sx <= 1; sx += 2)
                    Toy.Box(g, trackMat, yq * V(sx * 1.12f + 0.035f * t * t, 0.012f, -t), V(0.24f, 0.014f, 0.56f), 0.05f, V(0f, yaw - heading, 0f)).name = "Track";
            }
            Helicopter(g, yq * V(2.7f, 0.12f, -1.4f), yaw + 130f);
            return (s, b);
        }

        /// One rover wheel (axle along local X, outer face +X), shared by all six: a hollow drum open on the outside,
        /// chevron treads, six curved spokes from the hub to the rim against the dark inside, and holes through the
        /// tread spelling ONU in Morse (— — —  — ·  · · —).
        static Sdf RoverWheel()
        {
            var w = new Sdf(0.01f);
            var axle = V(0f, 0f, 90f);
            const float R = 0.3f;
            w.Cyl(Tyre, Vector3.zero, R, 0.26f, 0.025f, axle);
            w.CutCyl(V(0.08f, 0f, 0f), R - 0.045f, 0.24f, 0.02f, axle, 0.008f, Dark);
            for (int k = 0; k < 24; k++)
            {
                var qa = Quaternion.Euler(k * 15f, 0f, 0f);
                for (int h = -1; h <= 1; h += 2)
                    w.Box(Tyre, qa * V(h * 0.055f, R + 0.004f, -0.026f), V(0.12f, 0.022f, 0.035f), 0.008f, (qa * Quaternion.Euler(0f, h * 25f, 0f)).eulerAngles, 0.004f);
            }
            // Morse: dashes are slots, dots round holes, a blank between letters
            int slot = 0;
            foreach (char c in "---|-.|..-")
            {
                var q = Quaternion.Euler(slot * 15f + 7.5f, 0f, 0f);
                if (c == '-') w.CutBox(q * V(0f, R - 0.02f, 0f), V(0.075f, 0.08f, 0.026f), 0.008f, q.eulerAngles, 0.004f, Dark);
                else if (c == '.') w.CutCyl(q * V(0f, R - 0.02f, 0f), 0.014f, 0.08f, 0f, q.eulerAngles, 0.004f, Dark);
                slot++;
            }
            // hub, cap and bolts; six curved spokes
            w.Cyl(Bronze, Vector3.zero, 0.075f, 0.1f, 0.02f, axle, 0.01f);
            w.Ball(Steel, V(0.06f, 0f, 0f), 0.045f, 0.01f);
            for (int k = 0; k < 6; k++) w.Ball(Steel, Quaternion.Euler(k * 60f + 30f, 0f, 0f) * V(0.05f, 0.056f, 0f), 0.009f, 0.002f);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f;
                w.Path(Steel, new[] { Spoke(a, 0f, 0.07f), Spoke(a + 20f, 0.03f, 0.15f), Spoke(a + 10f, 0.04f, 0.22f), Spoke(a - 4f, 0.03f, R - 0.04f) }, 0.016f, 0.013f, 0.006f);
            }
            return w;
        }

        static Vector3 Spoke(float angle, float x, float r) => Quaternion.Euler(angle, 0f, 0f) * V(x, r, 0f);

        /// The rover's little helicopter, down in the dust: a foil-wrapped box under its mast, two coaxial rotors (one
        /// blade snapped, its tip lying beside it), the solar panel on top, four spindly legs, one folded under.
        static void Helicopter(Transform g, Vector3 at, float yaw)
        {
            var n = Node("Helicopter", g, at, V(16f, yaw, -24f));
            var h = new Sdf(0.008f);
            h.Box(Gold, V(0f, 0.12f, 0f), V(0.14f, 0.12f, 0.14f), 0.025f);
            h.Box(White, V(0f, 0.19f, 0f), V(0.12f, 0.025f, 0.12f), 0.008f, default, 0.006f);
            h.Rod(Steel, V(0f, 0.2f, 0f), V(0f, 0.47f, 0f), 0.013f, 0.011f, 0.006f);
            h.Cyl(Shade, V(0f, 0.27f, 0f), 0.032f, 0.045f, 0.01f, default, 0.006f);
            h.Cyl(Shade, V(0f, 0.36f, 0f), 0.03f, 0.045f, 0.01f, default, 0.006f);
            h.Box(Dark, V(0.3f, 0.27f, 0f), V(0.54f, 0.016f, 0.055f), 0.006f, V(0f, 0f, 2f), 0.004f);
            h.Box(Dark, V(-0.3f, 0.27f, 0f), V(0.54f, 0.016f, 0.055f), 0.006f, V(0f, 0f, -2f), 0.004f);
            h.Box(Dark, V(0f, 0.36f, 0.3f), V(0.055f, 0.016f, 0.54f), 0.006f, V(-3f, 0f, 0f), 0.004f);
            h.Box(Dark, V(0f, 0.36f, -0.14f), V(0.055f, 0.016f, 0.22f), 0.006f, V(6f, 0f, 0f), 0.004f);
            h.Box(Steel, V(0f, 0.475f, 0f), V(0.24f, 0.01f, 0.14f), 0.004f, default, 0.004f);
            h.Box(Solar, V(0f, 0.483f, 0f), V(0.22f, 0.01f, 0.12f), 0.004f, default, 0.003f);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                Vector3 hip = q * V(0f, 0.08f, 0.07f);
                Vector3 foot = k == 2 ? q * V(0f, 0.03f, 0.13f) : q * V(0f, -0.12f, 0.25f);
                h.Rod(Steel, hip, foot, 0.01f, 0.008f, 0.004f);
                h.Ball(Dark, foot, 0.016f, 0.003f);
            }
            h.Ball(Lens, V(0f, 0.09f, 0.072f), 0.016f, 0.002f);
            Finish(h, "Sdf_Helicopter", n, "wreck_rover_heli", 0.2f);
            var tip = Node("BladeTip", g, at + Quaternion.Euler(0f, yaw, 0f) * V(0.45f, -0.1f, 0.35f), V(3f, yaw + 50f, -4f));
            Toy.Box(tip, Dark, Vector3.zero, V(0.055f, 0.016f, 0.3f), 0.006f);
        }

        /// The ONU emblem painted on a surface, simplified: a blue field with the white ring of its bubble.
        static void UNEmblem(Sdf s, Vector3 c, Vector3 normal, float size)
        {
            var rot = Quaternion.LookRotation(normal, Mathf.Abs(normal.y) > 0.95f ? Vector3.forward : Vector3.up);
            s.PaintBox(UNBlue, c, V(size * 1.5f, size, 0.12f), rot.eulerAngles);
            var disc = (rot * Quaternion.Euler(90f, 0f, 0f)).eulerAngles;
            s.PaintCyl(White, c, size * 0.33f, 0.13f, disc);
            s.PaintCyl(UNBlue, c, size * 0.21f, 0.14f, disc);
        }

        // ============================================================ Capsule Arès I

        /// A crew capsule lying on its side (local +X faces the sky): a soft-edged cone with carved seams and rivet
        /// rows, a scorched tiled heat shield, recessed windows, RCS quads, the hatch open on a dark empty cabin,
        /// the door swung out. Outside: the shredded parachute, footprints leading to a lone helmet... and no further.
        static (Sdf, Transform) Capsule(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localPosition = V(0f, 1.05f, 0f);
            b.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, 78f);
            var hull = M(0.86f, 0.86f, 0.84f, 0.5f, 0.25f);
            var s = new Sdf(0.022f);
            float slant = Mathf.Atan2(1.45f - 0.78f, 1.7f) * Mathf.Rad2Deg;

            // ---- the cone, flat at both ends with softened edges, the domed heat shield and its lip
            s.Rod(hull, V(0f, -0.3f, 0f), V(0f, 2.1f, 0f), 1.6f, 0.62f);
            s.CutBox(V(0f, -1.2f, 0f), V(4f, 2.5f, 4f), 0f, default, 0.12f);
            s.CutBox(V(0f, 2.9f, 0f), V(4f, 2.3f, 4f), 0f, default, 0.1f);
            s.Ellipsoid(Soot, V(0f, 0.05f, 0f), V(1.5f, 0.28f, 1.5f), default, 0.04f);
            s.Torus(SootWarm, V(0f, 0.06f, 0f), 1.46f, 0.07f, default, 0.04f);
            // docking tunnel on the nose
            s.Cyl(Shade, V(0f, 1.8f, 0f), 0.6f, 0.14f, 0.05f, default, 0.06f);
            s.Torus(Steel, V(0f, 1.88f, 0f), 0.48f, 0.04f, default, 0.02f);
            // radii of the cone, measured on the surface (rivet rows, seams, windows sit exactly on it)
            float[] seamY = { 0.5f, 0.95f, 1.4f };
            var seamR = new float[3]; var rivR = new float[3];
            for (int i = 0; i < 3; i++) { seamR[i] = RadiusAt(s, seamY[i]); rivR[i] = RadiusAt(s, seamY[i] - 0.07f); }
            float rDoor = RadiusAt(s, 0.85f), rWin = RadiusAt(s, 1.3f), rRcs = RadiusAt(s, 1.62f), rPatch = RadiusAt(s, 0.72f), rSeam = RadiusAt(s, 0.9f);
            var wall = Quaternion.Euler(0f, 0f, slant);            // on the +X side: local Y along the wall, X out of it
            Vector3 door = V(rDoor, 0.85f, 0f);
            // rivet rows under each seam; RCS quads; door frame; handholds beside the hatch
            for (int i = 0; i < 3; i++)
                for (int k = 0; k < 28; k++)
                {
                    float a = k * Mathf.PI * 2f / 28f;
                    s.Ball(Steel, V(Mathf.Cos(a) * rivR[i], seamY[i] - 0.07f, Mathf.Sin(a) * rivR[i]), 0.02f, 0.004f);
                }
            for (int k = 0; k < 4; k++)
            {
                var dir = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                var q = dir * Quaternion.Euler(-slant, 0f, 0f);
                s.Box(Dark, dir * V(0f, 1.62f, rRcs), V(0.17f, 0.17f, 0.12f), 0.035f, q.eulerAngles, 0.02f);
            }
            s.Box(Shade, door + wall * V(0.025f, 0f, 0f), V(0.06f, 0.94f, 0.86f), 0.03f, wall.eulerAngles, 0.02f);
            for (int k = 0; k < 3; k++)
            {
                float y = 0.4f + k * 0.35f, r = RadiusAt(s, y), z = -0.56f;
                float x = Mathf.Sqrt(Mathf.Max(0.01f, r * r - z * z));
                Vector3 n = V(x, 0f, z).normalized * 0.07f;
                Vector3 a0 = V(x, y, z), a1 = V(x, y + 0.13f, z);
                s.Path(Orange, new[] { a0, a0 + n, a1 + n, a1 }, 0.017f, 0.017f, 0.006f);
            }
            // ---- carved: ring seams and slanted panel seams (fine grey grooves, not black rings: the lettering crosses
            // them), the hatchway (dark, empty), windows, RCS nozzles, tunnel
            for (int i = 0; i < 3; i++) s.CutTorus(V(0f, seamY[i], 0f), seamR[i], 0.022f, default, 0.006f, Shade);
            for (int k = 0; k < 8; k++)
            {
                var q = Quaternion.Euler(0f, k * 45f + 22.5f, 0f);
                s.CutBox(q * V(0f, 0.9f, rSeam), V(0.022f, 1.55f, 0.04f), 0.008f, (q * Quaternion.Euler(-slant, 0f, 0f)).eulerAngles, 0.004f, Shade);
            }
            s.CutBox(door, V(0.44f, 0.8f, 0.72f), 0.08f, wall.eulerAngles, 0.012f, Dark);
            for (int k = 0; k < 4; k++)
            {
                var dir = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                var q = dir * Quaternion.Euler(-slant, 0f, 0f);
                if (k <= 1) s.CutBox(dir * V(0f, 1.3f, rWin), V(0.24f, 0.18f, 0.12f), 0.04f, q.eulerAngles, 0.008f, Lens);
                for (int n = -1; n <= 1; n += 2)
                    s.CutCyl(dir * V(n * 0.045f, 1.62f, rRcs + 0.06f), 0.024f, 0.07f, 0f, (q * Quaternion.Euler(90f, 0f, 0f)).eulerAngles, 0.004f, Soot);
            }
            s.CutCyl(V(0f, 1.92f, 0f), 0.38f, 0.1f, 0.02f, default, 0.01f, Dark);
            // two heat-shield tiles torn off, the structure showing under them
            s.CutBox(V(0.42f, -0.2f, 0f), V(0.38f, 0.14f, 0.38f), 0.02f, default, 0.008f, Bronze);
            s.CutBox(V(-0.84f, -0.18f, 0.42f), V(0.38f, 0.14f, 0.38f), 0.02f, default, 0.008f, Bronze);
            // the door, swung out on its hinge: porthole, hinge pin
            Vector3 hinge = door + wall * V(0.03f, 0f, 0.37f);
            var open = Quaternion.AngleAxis(-110f, wall * Vector3.up);
            Vector3 dc = hinge + open * (wall * V(0f, 0f, -0.37f));
            var drot = open * wall;
            s.Box(hull, dc, V(0.07f, 0.78f, 0.72f), 0.03f, drot.eulerAngles);
            s.Cyl(Lens, dc + drot * V(0.035f, 0.12f, 0f), 0.1f, 0.03f, 0.01f, (drot * Quaternion.Euler(0f, 0f, 90f)).eulerAngles, 0.005f);
            s.Rod(Steel, hinge + wall * V(0f, -0.32f, 0f), hinge + wall * V(0f, 0.32f, 0f), 0.026f, 0.026f, 0.01f);
            // ---- painted: the heat shield scorched all over (the cone it is cut from would otherwise colour it), a
            // checker of tiles on it, the two bare patches; scorch band and streaks, orange band, UN emblem
            s.PaintCyl(Soot, V(0f, -0.12f, 0f), 1.62f, 0.4f);
            for (int x = -3; x <= 3; x++)
                for (int z = -3; z <= 3; z++)
                    if (((x + z) & 1) == 0) s.PaintBox(SootWarm, V(x * 0.42f, -0.12f, z * 0.42f), V(0.39f, 0.5f, 0.39f));
            s.PaintBox(Bronze, V(0.42f, -0.2f, 0f), V(0.36f, 0.2f, 0.36f));
            s.PaintBox(Bronze, V(-0.84f, -0.18f, 0.42f), V(0.36f, 0.2f, 0.36f));
            s.PaintCyl(SootWarm, V(0f, 0.22f, 0f), 1.7f, 0.2f);
            for (int k = 0; k < 6; k++)
            {
                var q = Quaternion.Euler(0f, k * 60f + 15f, 0f);
                s.PaintBox(Soot, q * V(0f, 0.55f, 1.35f), V(0.22f, 0.7f, 0.5f), (q * Quaternion.Euler(-slant, 0f, 0f)).eulerAngles);
            }
            s.PaintCyl(Orange, V(0f, 1.12f, 0f), 1.6f, 0.08f);
            UNEmblem(s, V(0f, 0.72f, rPatch), Quaternion.Euler(-slant, 0f, 0f) * Vector3.forward, 0.22f);

            // names along the cone on either side (it lies on its side: local +X faces the sky), letters upright
            LetterOn(s, b, (L.En ? "ARES I" : "ARÈS I"), V(0f, 1.15f, 2.6f), V(0f, 1.15f, 0f), 0.2f, Ink, 90f);
            LetterOn(s, b, (L.En ? "UN" : "ONU"), V(0f, 1.15f, -2.6f), V(0f, 1.15f, 0f), 0.2f, Ink, -90f);
            Finish(s, "Sdf_AresCapsule", b, "wreck_ares1");

            // ---- round it: parachute shreds trailing from the nose and their lines, footprints to a lone helmet
            var yq = Quaternion.Euler(0f, yaw, 0f);
            var faded = M(0.82f, 0.45f, 0.22f, 0.15f, 0f);
            var dusty = M(0.78f, 0.7f, 0.6f, 0.15f, 0f);
            for (int k = 0; k < 7; k++)
            {
                var at = yq * V(-2.4f - k * 0.65f, 0.05f, Mathf.Sin(k * 1.7f) * 0.7f);
                for (int f = 0; f < 3; f++)
                {
                    var piece = Toy.Box(g, (k + f) % 2 == 0 ? faded : dusty, at + yq * V(f * 0.18f - 0.18f, 0.02f * f, 0f), V(0.24f, 0.016f, 0.6f - k * 0.04f), 0.006f,
                        V((f - 1) * 22f, yaw + k * 23f, -k * 3f));
                    piece.name = "Canopy";
                    if (k < 3 && f == 1) WireLater(g, Cable, b, V(0f, 1.9f, 0f), piece.transform, Vector3.zero, 0.008f, -0.15f, "Line");
                }
            }
            Vector3 helmet = yq * V(3.8f, 0.14f, -2.2f);
            Footprints(g, yq * V(1.5f, 0f, -0.2f), helmet, 9);
            Toy.Ball(g, White, helmet, V(0.32f, 0.3f, 0.34f)).name = "LostHelmet";
            Toy.Ball(g, Toy.Visor, helmet + yq * V(0.1f, 0.02f, 0.12f), V(0.22f, 0.18f, 0.12f), V(0f, yaw + 30f, 0f)).name = "LostVisor";
            return (s, b);
        }

        // ============================================================ Station relais Deimos-Link

        /// A ground relay still talking to Earth: a braced tripod with knuckled legs, the mast with its equipment box,
        /// the azimuth turntable and the fork holding the dish's elevation axle. The dish (its own sculpture) is a deep
        /// parabolic bowl with a rolled lip, ring seams and panel lines inside, ribs and a hoop behind, four struts up
        /// to the feed horn and its receiver box. Two solar wings, the cabinet (seam, hinges, handle, vents, a green
        /// screen), the battery block and its handles, the cables; a status light still blinks, the anemometer turns.
        static (Sdf, Transform) Relay(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var s = new Sdf(0.02f);
            Vector3 head = V(0f, 2.15f, 0f);
            // tripod (its legs clear of the cabinet and the battery): feet in pads, knuckles, a brace ring, rungs
            var feet = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                feet[i] = Quaternion.Euler(0f, i * 120f + 60f, 0f) * V(0f, 0.04f, 1.1f);
                s.Rod(Steel, feet[i], head, 0.05f, 0.04f, 0.03f);
                s.Cyl(Dark, feet[i], 0.15f, 0.07f, 0.025f, default, 0.04f);
                s.Ball(Bronze, Vector3.Lerp(feet[i], head, 0.5f), 0.055f, 0.02f);
            }
            for (int i = 0; i < 3; i++)
                s.Rod(Steel, Vector3.Lerp(feet[i], head, 0.4f), Vector3.Lerp(feet[(i + 1) % 3], head, 0.4f), 0.022f, 0.022f, 0.012f);
            for (int k = 0; k < 6; k++)
            {
                Vector3 c = Vector3.Lerp(feet[1], head, 0.12f + k * 0.13f);
                s.Rod(Steel, c + V(-0.12f, 0f, 0f), c + V(0.12f, 0f, 0f), 0.02f, 0.02f, 0.01f);
            }
            // mast, collar, equipment box, RF warning plate; the azimuth turntable, the fork and the elevation axle
            s.Rod(White, V(0f, 2.05f, 0f), V(0f, 3.02f, 0f), 0.085f, 0.07f, 0.06f);
            s.Torus(Orange, V(0f, 2.6f, 0f), 0.08f, 0.016f, default, 0.012f);
            s.Box(White, V(0f, 2.32f, 0.14f), V(0.2f, 0.24f, 0.12f), 0.03f, default, 0.03f);
            s.Box(Yellow, V(0f, 2.5f, -0.1f), V(0.15f, 0.15f, 0.03f), 0.01f, V(0f, 0f, 45f), 0.01f);
            s.Cyl(Dark, V(0f, 3.07f, 0f), 0.17f, 0.1f, 0.03f, default, 0.04f);
            s.Torus(Steel, V(0f, 3.07f, 0f), 0.17f, 0.018f, default, 0.01f);
            s.Box(Shade, V(0f, 3.15f, 0f), V(0.66f, 0.06f, 0.26f), 0.025f, default, 0.02f);
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s.Box(Shade, V(sx * 0.3f, 3.31f, 0f), V(0.06f, 0.36f, 0.2f), 0.025f, default, 0.02f);
                s.Cyl(Dark, V(sx * 0.345f, 3.45f, 0f), 0.075f, 0.04f, 0.012f, V(0f, 0f, 90f), 0.01f);
            }
            s.Cyl(Steel, V(0f, 3.45f, 0f), 0.045f, 0.76f, 0.01f, V(0f, 0f, 90f), 0.01f);
            s.Cyl(Dark, V(0.43f, 3.45f, 0f), 0.06f, 0.12f, 0.02f, V(0f, 0f, 90f), 0.015f);
            // solar wings on their arms: frame, cells, cell lines painted
            for (int sx = -1; sx <= 1; sx += 2)
            {
                s.Rod(Steel, V(sx * 0.07f, 1.6f, 0f), V(sx * 1.0f, 1.6f, 0f), 0.03f, 0.026f, 0.02f);
                var wq = Quaternion.Euler(0f, 0f, sx * -20f);
                Vector3 wc = V(sx * 1.0f, 1.6f, 0f) + wq * V(sx * 0.7f, 0f, 0f);
                s.Box(Steel, wc + wq * V(0f, -0.025f, 0f), V(1.46f, 0.03f, 0.86f), 0.015f, wq.eulerAngles, 0.01f);
                s.Box(Solar, wc, V(1.4f, 0.045f, 0.8f), 0.012f, wq.eulerAngles, 0.008f);
                for (int k = 1; k < 4; k++) s.PaintBox(SolarLine, wc + wq * V(sx * (-0.7f + k * 0.35f), 0.02f, 0f), V(0.012f, 0.06f, 0.82f), wq.eulerAngles);
                s.PaintBox(SolarLine, wc + wq * V(0f, 0.02f, 0f), V(1.42f, 0.06f, 0.012f), wq.eulerAngles);
            }
            // cabinet: hinges, handle, cable glands on top; battery block with its two handles; cables
            s.Box(White, V(0.6f, 0.47f, -0.5f), V(0.6f, 0.9f, 0.45f), 0.07f, default, 0.04f);
            for (int k = 0; k < 2; k++) s.Cyl(Steel, V(0.33f, 0.22f + k * 0.5f, -0.735f), 0.03f, 0.1f, 0.01f, default, 0.01f);
            s.Path(Steel, new[] { V(0.84f, 0.36f, -0.72f), V(0.84f, 0.36f, -0.79f), V(0.84f, 0.56f, -0.79f), V(0.84f, 0.56f, -0.72f) }, 0.014f, 0.014f, 0.006f);
            for (int k = 0; k < 3; k++) s.Cyl(Dark, V(0.45f + k * 0.12f, 0.93f, -0.5f), 0.035f, 0.05f, 0.01f, default, 0.015f);
            s.Box(Dark, V(-0.7f, 0.26f, -0.6f), V(0.6f, 0.5f, 0.4f), 0.06f, default, 0.04f);
            for (int sz = -1; sz <= 1; sz += 2)
                s.Path(Steel, new[] { V(-0.86f, 0.5f, -0.6f + sz * 0.12f), V(-0.86f, 0.58f, -0.6f + sz * 0.12f), V(-0.54f, 0.58f, -0.6f + sz * 0.12f), V(-0.54f, 0.5f, -0.6f + sz * 0.12f) }, 0.014f, 0.014f, 0.006f);
            s.Path(Cable, new[] { V(-0.4f, 0.3f, -0.6f), V(-0.1f, 0.06f, -0.6f), V(0.3f, 0.06f, -0.55f), V(0.3f, 0.3f, -0.55f) }, 0.018f, 0.018f, 0.01f);
            s.Path(Cable, new[] { V(0.62f, 0.92f, -0.42f), V(0.35f, 1.6f, -0.2f), V(0.08f, 2.4f, -0.08f), V(0.06f, 3.0f, -0.08f) }, 0.016f, 0.016f, 0.01f);
            // ---- carved: door seam, the screen recess, the vents on the cabinet's side
            s.CutBox(V(0.6f, 0.47f, -0.725f), V(0.014f, 0.8f, 0.03f), 0.004f, default, 0.004f, Dark);
            s.CutBox(V(0.52f, 0.3f, -0.73f), V(0.22f, 0.12f, 0.04f), 0.015f, default, 0.005f, Shade);
            for (int k = 0; k < 4; k++) s.CutBox(V(0.9f, 0.55f + k * 0.07f, -0.5f), V(0.04f, 0.028f, 0.28f), 0.012f, default, 0.004f, Dark);
            // ---- painted: battery band, the green screen
            s.PaintBox(Orange, V(-0.7f, 0.42f, -0.6f), V(0.64f, 0.06f, 0.44f));
            s.PaintBox(Glow(new Color(0.3f, 1f, 0.5f), 1.6f), V(0.52f, 0.3f, -0.72f), V(0.2f, 0.1f, 0.05f));

            // the name on the cabinet door (beside its seam), the screen's text, the status light, the beacon on top
            LetterOn(s, b, "DEIMOS-LINK", V(0.57f, 0.72f, -1.3f), V(0.57f, 0.72f, -0.5f), 0.06f, Ink);
            LetterOn(s, b, (L.En ? "TX > EARTH" : "TX > TERRE"), V(0.52f, 0.3f, -1.3f), V(0.52f, 0.3f, -0.5f), 0.03f, new Color(0.05f, 0.2f, 0.08f));
            if (s.March(V(0.76f, 0.82f, -1.3f), V(0.76f, 0.82f, -0.5f), out var led, out var ln))
                Toy.Ball(b, Glow(new Color(0.3f, 1f, 0.4f), 3f), led + ln * 0.01f, 0.05f).AddComponent<Blink>();
            if (s.March(V(0.78f, 2f, -0.45f), V(0.78f, 0f, -0.45f), out var cab, out _)) beaconSpot = cab;
            Finish(s, "Sdf_Relay", b, "wreck_deimos");

            // ---- the dish, its own sculpture, tilted on the elevation axle (its local X, through its origin): a deep
            // bowl with a rolled lip, two ring seams and radial panel lines inside, ribs and a hoop behind, the hub on
            // its trunnion, four struts up to the feed horn, the receiver box and its warning light
            var dn = Node("Dish", b, V(0f, 3.45f, 0f), V(-50f, 0f, 0f));
            var d = new Sdf(0.016f);
            const float o = 0.2f, R = 2.37f;
            var reflector = M(0.86f, 0.86f, 0.84f, 0.2f, 0.05f);
            d.Cyl(Dark, Vector3.zero, 0.07f, 0.5f, 0.02f, V(0f, 0f, 90f));
            d.Box(Dark, V(0f, 0.08f, 0f), V(0.42f, 0.12f, 0.28f), 0.04f, default, 0.03f);
            d.Rod(Shade, V(0f, 0.1f, 0f), V(0f, o + 0.04f, 0f), 0.16f, 0.24f, 0.03f);
            d.Ellipsoid(White, V(0f, o + 0.42f, 0f), V(1.32f, 0.42f, 1.32f), default, 0.04f);
            for (int k = 0; k < 8; k++)
            {
                var q = Quaternion.Euler(0f, k * 45f + 22.5f, 0f);
                d.Path(Steel, new[] { q * V(0.28f, o - 0.015f, 0f), q * V(0.75f, o + 0.05f, 0f), q * V(1.2f, o + 0.21f, 0f) }, 0.026f, 0.02f, 0.02f);
            }
            d.Torus(Steel, V(0f, o + 0.05f, 0f), 0.75f, 0.02f, default, 0.015f);
            d.CutBox(V(0f, o + 1.42f, 0f), V(4f, 2f, 4f), 0f, default, 0.01f);
            d.CutBall(V(0f, o + 0.07f + R, 0f), R, 0.01f, reflector);
            d.Torus(White, V(0f, o + 0.42f, 0f), 1.28f, 0.045f, default, 0.02f);
            foreach (float r in new[] { 0.55f, 0.95f })
                d.CutTorus(V(0f, o + 0.07f + R - Mathf.Sqrt(R * R - r * r), 0f), r, 0.012f, default, 0.004f, Shade);
            for (int k = 0; k < 12; k++)
            {
                var q = Quaternion.Euler(0f, k * 30f + 15f, 0f);
                d.PaintBox(Shade, q * V(0.72f, o + 0.25f, 0f), V(1.06f, 0.5f, 0.022f), q.eulerAngles);
            }
            Vector3 feed = V(0f, o + 1.12f, 0f);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                d.Rod(Steel, q * V(1.2f, o + 0.4f, 0f), feed + q * V(0.06f, 0.06f, 0f), 0.022f, 0.016f, 0.01f);
            }
            d.Rod(Bronze, feed, feed + V(0f, 0.2f, 0f), 0.1f, 0.055f, 0.02f);
            d.CutCyl(feed + V(0f, -0.03f, 0f), 0.072f, 0.12f, 0f, default, 0.008f, Dark);
            d.Box(White, feed + V(0f, 0.3f, 0f), V(0.17f, 0.13f, 0.17f), 0.035f, default, 0.02f);
            d.Ball(Glow(new Color(1f, 0.2f, 0.15f), 2.5f), feed + V(0f, 0.385f, 0f), 0.028f, 0.006f);
            Finish(d, "Sdf_RelayDish", dn, "wreck_deimos_dish", 0.3f);

            // ---- guy wires to orange pegs between the legs (drawn once the pegs sit on the ground), an anemometer
            // turning on its arm under the dish
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, yaw + i * 120f, 0f);
                var peg = Toy.Cyl(g, Orange, q * V(0f, 0.05f, 2.6f), 0.03f, 0.16f);
                peg.name = "Peg";
                WireLater(g, Cable, b, V(0f, 2.9f, 0f), peg.transform, V(0f, 0.06f, 0f), 0.007f, 0.05f, "GuyWire");
            }
            Toy.Tube(b, Steel, new[] { V(0.07f, 2.75f, 0f), V(0.5f, 2.8f, 0f), V(0.5f, 2.9f, 0f) }, 0.012f);
            var anemo = Node("Anemometer", b, V(0.5f, 2.9f, 0f), Vector3.zero);
            for (int k = 0; k < 3; k++)
            {
                var q = Quaternion.Euler(0f, k * 120f, 0f);
                Toy.Tube(anemo, Steel, new[] { Vector3.zero, q * V(0.12f, 0f, 0f) }, 0.006f);
                Toy.Ball(anemo, White, q * V(0.13f, 0f, 0f), V(0.06f, 0.05f, 0.06f));
            }
            anemo.gameObject.AddComponent<Spin>();
            return (s, b);
        }

        class Spin : MonoBehaviour
        {
            void Update() => transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.Self);
        }

        // ============================================================ Cargo minier Kiruna-7

        /// A private mining freighter broken in two. The forward hull: a long rounded fuselage, nose ogive melted on,
        /// cockpit glazing recessed, grooved rings, portholes, rivet rows, a bent antenna, the torn-off leg, and at
        /// the break the hull is hollow, ribs and cables hanging out. The engine section lies further back.
        static (Sdf, Transform) Cargo(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var fwd = Node("Forward", b, V(0f, 0.9f, 1.8f), V(8f, 0f, 3f));
            var s = new Sdf(0.024f);
            var ax = V(90f, 0f, 0f);
            // ---- hull, nose, RCS pod, torn landing leg
            s.Rod(Grey, V(0f, 0f, -2.6f), V(0f, 0f, 1.5f), 0.95f, 0.95f);
            s.Ellipsoid(Grey, V(0f, 0f, 1.6f), V(0.95f, 0.95f, 1.15f), default, 0.25f);
            s.Box(Dark, V(0.88f, 0.45f, 1.3f), V(0.24f, 0.28f, 0.34f), 0.06f, V(0f, 0f, 25f), 0.05f);
            s.Rod(Steel, V(-0.6f, -0.7f, 0.8f), V(-1.3f, -0.95f, 1.4f), 0.06f, 0.045f, 0.03f);
            s.Rod(Steel, V(-0.6f, -0.7f, 0.2f), V(-1.3f, -0.95f, 1.4f), 0.045f, 0.035f, 0.02f);
            s.Cyl(Dark, V(-1.35f, -1.0f, 1.45f), 0.22f, 0.06f, 0.02f, V(10f, 0f, 30f), 0.02f);
            // porthole rims, rivet rows, the bent antenna
            float pa = 20f * Mathf.Deg2Rad;
            var radial = V(Mathf.Cos(pa), Mathf.Sin(pa), 0f);
            var radialRot = Quaternion.FromToRotation(Vector3.up, radial).eulerAngles;
            for (int k = 0; k < 4; k++) s.Torus(Steel, radial * 0.95f + V(0f, 0f, -0.9f + k * 0.55f), 0.1f, 0.022f, radialRot, 0.01f);
            for (int r = -1; r <= 1; r++)
            {
                float a = (90f + r * 45f) * Mathf.Deg2Rad;
                for (int i = 0; i < 14; i++) s.Ball(Steel, V(Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f, -1.75f + i * 0.22f), 0.022f, 0.005f);
            }
            s.Path(Steel, new[] { V(0.2f, 0.93f, 0.6f), V(0.45f, 1.5f, 0.4f), V(0.9f, 1.55f, -0.1f) }, 0.028f, 0.016f, 0.015f);
            s.Ball(Orange, V(0.9f, 1.55f, -0.1f), 0.05f, 0.01f);
            // ---- carved: the torn end (jagged), the hollow inside, ring grooves, cockpit glazing, RCS nozzles
            s.CutBox(V(0f, 0f, -3.2f), V(3f, 3f, 2.4f), 0f, default, 0.02f, Soot);
            s.CutBox(V(0.4f, 0.3f, -2.0f), V(1.2f, 1.0f, 0.5f), 0f, V(20f, 35f, 10f), 0.01f, Soot);
            s.CutBox(V(-0.5f, -0.4f, -2.05f), V(1.0f, 0.9f, 0.4f), 0f, V(-15f, -25f, 20f), 0.01f, Soot);
            s.CutRod(V(0f, 0f, -2.6f), V(0f, 0f, 1.2f), 0.85f, 0.85f, 0.01f, Dark);
            foreach (float z in new[] { -0.55f, 0.75f }) s.CutTorus(V(0f, 0f, z), 0.95f, 0.022f, ax, 0.006f, Dark);
            s.CutBox(V(0f, 0.55f, 2.05f), V(0.9f, 0.32f, 0.5f), 0.08f, V(-25f, 0f, 0f), 0.01f, Lens);
            for (int sx = -1; sx <= 1; sx += 2) s.Box(Grey, V(sx * 0.15f, 0.56f, 2.05f), V(0.04f, 0.3f, 0.45f), 0.01f, V(-25f, 0f, 0f));
            for (int n = -1; n <= 1; n += 2) s.CutCyl(V(1.0f, 0.5f + n * 0.07f, 1.3f), 0.03f, 0.1f, 0f, V(0f, 0f, 90f), 0.004f, Soot);
            // at the break: a frame ring, broken ribs and cables hanging out of the hollow hull
            s.Torus(Steel, V(0f, 0f, -1.95f), 0.89f, 0.04f, ax);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, 0f, k * 90f + 20f);
                s.Rod(Steel, V(0f, 0f, -1.9f) + q * V(0.86f, 0f, 0f), V(0f, 0f, -2.5f) + q * V(1.0f, 0.3f, 0f), 0.04f, 0.03f, 0.01f);
            }
            s.Path(Orange, new[] { V(0.3f, 0.2f, -1.9f), V(0.5f, -0.1f, -2.5f), V(0.6f, -0.8f, -2.7f) }, 0.022f, 0.02f, 0.01f);
            s.Path(Cable, new[] { V(-0.3f, -0.2f, -1.9f), V(-0.4f, -0.5f, -2.6f), V(-0.2f, -0.9f, -3.0f) }, 0.026f, 0.024f, 0.01f);
            // ---- painted: yellow bands, hazard chevrons, porthole glass, soot at the break
            foreach (float z in new[] { -1.2f, 0.1f, 1.3f }) s.PaintCyl(Yellow, V(0f, 0f, z), 1.2f, 0.28f, ax);
            for (int k = 0; k < 6; k++) s.PaintBox(k % 2 == 0 ? Yellow : Dark, V(0.96f, -0.2f, -1.75f + k * 0.18f), V(0.3f, 0.5f, 0.16f));
            for (int k = 0; k < 4; k++) s.PaintCyl(Lens, radial * 0.95f + V(0f, 0f, -0.9f + k * 0.55f), 0.085f, 0.12f, radialRot);
            s.PaintBox(Soot, V(0f, 0f, -1.82f), V(2.2f, 2.2f, 0.45f));

            LetterOn(s, fwd, "KIRUNA-7", V(-2f, 0.15f, -0.3f), V(0f, 0.15f, -0.3f), 0.34f, Ink);
            LetterOn(s, fwd, (L.En ? "SE-K7 · ORE" : "SE-K7 · MINERAI"), V(-2f, -0.3f, -0.3f), V(0f, -0.3f, -0.3f), 0.13f, Ink);
            Finish(s, "Sdf_CargoFwd", fwd, "wreck_kiruna_fwd", 0.3f);

            // ---- engine section: torn front, hollow, thrust plate, three hollow bells with bronze lips
            var aft = Node("Aft", b, V(1.4f, 0.85f, -4.2f), V(0f, 35f, 12f));
            var a2 = new Sdf(0.024f);
            a2.Rod(Grey, V(0f, 0f, -0.85f), V(0f, 0f, 1.4f), 0.9f, 0.9f);
            a2.Cyl(Dark, V(0f, 0f, -0.95f), 0.82f, 0.14f, 0.05f, ax, 0.04f);
            var bellTop = new Vector3[3]; var bellBot = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                var q = Quaternion.Euler(0f, 0f, k * 120f);
                bellTop[k] = q * V(0f, 0.42f, 0f) + V(0f, 0f, -1.0f);
                bellBot[k] = bellTop[k] + V(0f, 0f, -0.55f);
                a2.Rod(Soot, bellTop[k], bellBot[k], 0.16f, 0.3f, 0.03f);
                a2.Torus(Bronze, bellBot[k], 0.29f, 0.03f, ax, 0.015f);
            }
            a2.CutBox(V(0f, 0f, 1.85f), V(3f, 3f, 2.3f), 0f, default, 0.02f, Soot);
            a2.CutBox(V(-0.4f, 0.3f, 0.7f), V(1.0f, 0.9f, 0.5f), 0f, V(25f, 30f, 10f), 0.01f, Soot);
            a2.CutRod(V(0f, 0f, -0.6f), V(0f, 0f, 1.2f), 0.8f, 0.8f, 0.01f, Dark);
            for (int k = 0; k < 3; k++) a2.CutRod(bellTop[k] + V(0f, 0f, -0.1f), bellBot[k] + V(0f, 0f, -0.06f), 0.1f, 0.25f, 0.01f, Dark);
            a2.Torus(Steel, V(0f, 0f, 0.66f), 0.84f, 0.035f, ax);
            a2.PaintCyl(Yellow, V(0f, 0f, 0.35f), 1.1f, 0.26f, ax);
            a2.PaintBox(Soot, V(0f, 0f, 0.6f), V(2f, 2f, 0.3f));
            LetterOn(a2, aft, "K7", V(2f, 0f, -0.25f), V(0f, 0f, -0.25f), 0.35f, Ink);
            Finish(a2, "Sdf_CargoAft", aft, "wreck_kiruna_aft", 0.3f);

            // ---- spilled ore containers (one sculpture, shared), ore lumps, debris
            var yq = Quaternion.Euler(0f, yaw, 0f);
            Container(g, yq * V(-2.2f, 0.4f, -1.2f), V(0f, yaw + 10f, 0f), false);
            Container(g, yq * V(-2.9f, 0.4f, 0.6f), V(0f, yaw + 47f, 80f), false);
            Container(g, yq * V(2.4f, 0.4f, 1.0f), V(0f, yaw + 84f, 0f), true);
            var ore = M(0.3f, 0.32f, 0.36f, 0.6f, 0.7f);
            for (int k = 0; k < 7; k++)
            {
                var o = Art.RockObject("Ore", g, k % 4, ore, false);
                o.transform.localPosition = yq * V(-3.2f + k * 0.35f, 0.08f, -2f + Mathf.Sin(k) * 0.6f);
                o.transform.localScale = Vector3.one * (0.22f + 0.06f * (k % 3));
            }
            Debris(g, 10, 3f, 6f, Grey, Yellow, 7);
            return (s, fwd);
        }

        static void Container(Transform g, Vector3 at, Vector3 euler, bool yellow)
        {
            var n = Node("Container", g, at, euler);
            var c = new Sdf(0.02f);
            var m = yellow ? Yellow : Grey;
            c.Box(m, Vector3.zero, V(1.2f, 0.8f, 0.8f), 0.06f);
            for (int i = -1; i <= 1; i++) c.Box(m, V(i * 0.45f, 0f, 0f), V(0.08f, 0.84f, 0.84f), 0.03f, default, 0.01f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sz = -1; sz <= 1; sz += 2) c.Ball(Steel, V(sx * 0.58f, 0.38f, sz * 0.38f), 0.045f, 0.012f);
            c.CutBox(V(0.22f, 0.12f, 0.4f), V(0.4f, 0.14f, 0.03f), 0.01f, default, 0.004f, Dark);
            c.PaintBox(Dark, V(0f, -0.3f, 0f), V(1.3f, 0.08f, 0.9f));
            LetterOn(c, n, (L.En ? "ORE" : "MINERAI"), V(0.22f, 0.12f, 1f), V(0.22f, 0.12f, 0f), 0.09f, Ink);
            Finish(c, "Sdf_Container", n, yellow ? "wreck_container_y" : "wreck_container", 0.3f);
        }

        // ============================================================ Étage de fusée Hermès

        /// A spent rocket stage planted at a slant in its crater (local -Z faces the sky): raised stringers, ring
        /// seams, black roll-pattern quarters, the interstage torn open (hollow), a cable raceway, folded grid fins
        /// with real holes, three hollow engine bells (one bent), and the bronze plate someone engraved.
        static (Sdf, Transform) Stage(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localPosition = V(0f, 0.6f, 0f);
            b.localRotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(72f, 0f, 0f);
            var s = new Sdf(0.024f);
            // ---- tube, interstage ring, raised stringers, raceway with brackets, thrust plate, bells, the plate, fins
            s.Rod(White, V(0f, -0.5f, 0f), V(0f, 5.0f, 0f), 0.8f, 0.8f);
            s.Cyl(Shade, V(0f, 4.7f, 0f), 0.83f, 0.25f, 0.04f, default, 0.03f);
            for (int k = 0; k < 10; k++)
            {
                var q = Quaternion.Euler(0f, k * 36f + 18f, 0f);
                s.Box(Shade, q * V(0f, 2.2f, 0.8f), V(0.035f, 4.8f, 0.03f), 0.012f, q.eulerAngles, 0.008f);
            }
            var rq = Quaternion.Euler(0f, 288f, 0f);            // the cable raceway, between two stringers
            s.Box(Shade, rq * V(0f, 2.4f, 0.83f), V(0.1f, 4.4f, 0.08f), 0.03f, rq.eulerAngles, 0.02f);
            for (int k = 0; k < 8; k++) s.Box(Steel, rq * V(0f, 0.5f + k * 0.55f, 0.83f), V(0.15f, 0.03f, 0.11f), 0.01f, rq.eulerAngles, 0.01f);
            s.Cyl(Dark, V(0f, -0.42f, 0f), 0.77f, 0.1f, 0.03f, default, 0.03f);
            var bellTop = new Vector3[3]; var bellBot = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                var q = Quaternion.Euler(0f, k * 120f, 0f);
                bellTop[k] = q * V(0f, 0f, 0.42f) + V(0f, -0.45f, 0f);
                bellBot[k] = bellTop[k] + (k == 1 ? Quaternion.Euler(18f, 0f, 10f) * V(0f, -0.62f, 0f) : V(0f, -0.62f, 0f));
                s.Rod(Soot, bellTop[k], bellBot[k], 0.13f, 0.25f, 0.02f);
                s.Torus(Bronze, bellBot[k], 0.24f, 0.028f, Quaternion.FromToRotation(Vector3.up, bellBot[k] - bellTop[k]).eulerAngles, 0.01f);
            }
            s.Box(Bronze, V(0f, 2.4f, -0.8f), V(0.5f, 0.3f, 0.04f), 0.012f, default, 0.006f);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                s.Box(Steel, q * V(0f, 4.4f, 0.86f), V(0.5f, 0.62f, 0.05f), 0.015f, q.eulerAngles, 0.01f);
            }
            // ---- carved: flat engine end, torn and bitten top, hollow interstage, ring seams, fin holes, bell throats
            s.CutBox(V(0f, -1.25f, 0f), V(3f, 1.8f, 3f), 0f, default, 0.06f);
            s.CutBox(V(0f, 6.0f, 0f), V(3f, 2.3f, 3f), 0f, default, 0.02f, Shade);
            s.CutBox(V(0.5f, 4.85f, 0.3f), V(0.9f, 0.6f, 0.9f), 0f, V(20f, 40f, 15f), 0.01f, Shade);
            s.CutRod(V(0f, 2.5f, 0f), V(0f, 5.5f, 0f), 0.73f, 0.73f, 0.01f, Dark);
            foreach (float y in new[] { 0.6f, 1.6f, 2.6f, 3.6f }) s.CutTorus(V(0f, y, 0f), 0.8f, 0.016f, default, 0.004f, Dark);
            for (int k = 0; k < 4; k++)
            {
                var q = Quaternion.Euler(0f, k * 90f + 45f, 0f);
                for (int gx = -1; gx <= 1; gx++)
                    for (int gy = -1; gy <= 1; gy++)
                        s.CutBox(q * V(gx * 0.145f, 4.4f + gy * 0.18f, 0.86f), V(0.1f, 0.13f, 0.12f), 0.01f, q.eulerAngles, 0f, Dark);
            }
            for (int k = 0; k < 3; k++)
            {
                Vector3 dir = (bellBot[k] - bellTop[k]).normalized;
                s.CutRod(bellTop[k] + (bellBot[k] - bellTop[k]) * 0.15f, bellBot[k] + dir * 0.05f, 0.08f, 0.21f, 0.01f, Dark);
            }
            // ---- painted: roll-pattern quarters, black band, UN emblem (between two stringers, on the side facing the sky)
            for (int k = 0; k < 4; k += 2)
            {
                var q = Quaternion.Euler(0f, k * 90f, 0f);
                s.PaintBox(Dark, q * V(0f, 3.9f, 0.7f), V(1.1f, 0.55f, 0.5f), q.eulerAngles);
            }
            s.PaintCyl(Dark, V(0f, 1.0f, 0f), 0.95f, 0.12f);
            var eq = Quaternion.Euler(0f, 216f, 0f);
            UNEmblem(s, eq * V(0f, 1.35f, 0.8f), eq * Vector3.forward, 0.27f);

            // lettering along the stage (it lies on its side: local -Z faces the sky), the engraved plate
            LetterOn(s, b, (L.En ? "HERMES" : "HERMÈS"), V(0f, 1.65f, -2f), V(0f, 1.65f, 0f), 0.3f, Ink, -90f);
            LetterOn(s, b, (L.En ? "UN" : "ONU"), eq * V(0f, 2.1f, 2f), eq * V(0f, 2.1f, 0f), 0.24f, Ink, -90f);
            LetterOn(s, b, (L.En ? "we'll be back" : "on reviendra"), V(0f, 2.4f, -2f), V(0f, 2.4f, 0f), 0.06f, new Color(0.2f, 0.12f, 0.05f));
            Finish(s, "Sdf_Stage", b, "wreck_hermes", 0.3f);

            // ---- debris thrown round it (no painted crater: a flat coloured disc reads as a plate on the ground)
            Debris(g, 8, 2.8f, 5.5f, White, Dark, 11);
            return (s, b);
        }

        // ============================================================ Foreuse autonome Mole-3

        /// An autonomous drilling rig, stopped: grooved tracks with their rollers, the yellow body melted onto them,
        /// hood, vents, a control panel with its red error screen, exhaust, stack light, the lattice derrick (its own
        /// sculpture) with crown block, kelly and swivel, hoses up the tower; drill rods, core tray, toolbox round it.
        static (Sdf, Transform) Drill(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var s = new Sdf(0.02f);
            // ---- tracks: rounded belts, rollers on the outer faces, track frames melted into the body
            for (int sx = -1; sx <= 1; sx += 2)
            {
                float x = sx * 0.9f;
                s.Box(Rubber, V(x, 0.3f, 0f), V(0.45f, 0.56f, 2.6f), 0.24f);
                for (int k = 0; k < 4; k++) s.Cyl(Steel, V(x + sx * 0.22f, 0.3f, -0.9f + k * 0.6f), 0.16f, 0.06f, 0.02f, V(0f, 0f, 90f), 0.015f);
                s.Box(Yellow, V(x * 0.82f, 0.62f, 0f), V(0.22f, 0.14f, 2.2f), 0.05f, default, 0.04f);
            }
            // body, hood, exhaust, stack light, derrick foot plate with its bolts, rams, handrail, knobs
            s.Box(Yellow, V(0f, 0.95f, -0.3f), V(1.6f, 0.8f, 1.8f), 0.1f, default, 0.06f);
            s.Box(Dark, V(0f, 1.37f, -0.6f), V(1.3f, 0.08f, 1.0f), 0.03f, default, 0.03f);
            s.Rod(Dark, V(-0.55f, 1.35f, -1.0f), V(-0.55f, 1.95f, -1.0f), 0.09f, 0.08f, 0.04f);
            s.Cyl(Dark, V(0.6f, 1.5f, -1.0f), 0.05f, 0.25f, 0.01f, default, 0.03f);
            s.Cyl(M(0.5f, 0.35f, 0.1f, 0.6f), V(0.6f, 1.6f, -1.0f), 0.056f, 0.08f, 0.02f, default, 0.01f);
            s.Cyl(Glow(new Color(1f, 0.2f, 0.15f), 1.8f), V(0.6f, 1.69f, -1.0f), 0.056f, 0.08f, 0.02f, default, 0.01f);
            s.Box(Dark, V(0f, 1.36f, 0.65f), V(1.3f, 0.08f, 1.2f), 0.03f, default, 0.04f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI * 2f / 12f;
                s.Ball(Steel, V(Mathf.Cos(a) * 0.5f, 1.41f, 0.65f + Mathf.Sin(a) * 0.5f), 0.028f, 0.006f);
            }
            for (int sx = -1; sx <= 1; sx += 2) s.Rod(Steel, V(sx * 0.45f, 1.0f, 0.5f), V(sx * 0.5f, 1.5f, 0.2f), 0.035f, 0.03f, 0.015f);
            s.Path(Orange, new[] { V(-0.6f, 1.41f, -0.2f), V(-0.6f, 1.56f, -0.2f), V(-0.6f, 1.56f, -1.0f), V(-0.6f, 1.41f, -1.0f) }, 0.02f, 0.02f, 0.008f);
            s.Ball(Orange, V(0.5f, 0.98f, -1.205f), 0.03f, 0.006f);
            s.Ball(Steel, V(0.5f, 1.06f, -1.205f), 0.026f, 0.006f);
            // ---- carved: grousers across the tracks, vent grooves, the panel recess, exhaust mouth
            for (int sx = -1; sx <= 1; sx += 2)
                for (int k = 0; k < 13; k++) s.CutBox(V(sx * 0.9f, 0.58f, -1.2f + k * 0.2f), V(0.5f, 0.05f, 0.07f), 0.01f, default, 0.006f, Dark);
            for (int k = 0; k < 5; k++) s.CutBox(V(0.8f, 0.95f, -1.0f + k * 0.1f), V(0.04f, 0.35f, 0.05f), 0.012f, default, 0.005f, Dark);
            s.CutBox(V(0.3f, 1.05f, -1.21f), V(0.52f, 0.36f, 0.08f), 0.03f, default, 0.008f, Dark);
            s.CutCyl(V(-0.55f, 1.95f, -1.0f), 0.06f, 0.1f, 0f, default, 0.01f, Soot);
            // ---- painted: hazard stripes along the front, the red error screen, UN emblem
            for (int i = 0; i < 6; i++) s.PaintBox(Dark, V(-0.62f + i * 0.25f, 0.66f, -1.2f), V(0.1f, 0.3f, 0.14f), V(0f, 0f, 35f));
            s.PaintBox(Glow(new Color(1f, 0.25f, 0.2f), 1.8f), V(0.22f, 1.1f, -1.19f), V(0.28f, 0.15f, 0.08f));
            UNEmblem(s, V(-0.8f, 1.2f, -0.85f), Vector3.left, 0.14f);

            // name behind the vents, the side line, the error on the panel screen; the beacon on the hood
            LetterOn(s, b, "MOLE-3", V(1.6f, 1.0f, -0.1f), V(0f, 1.0f, -0.1f), 0.2f, Ink);
            LetterOn(s, b, (L.En ? "AUTONOMOUS DRILL · UN" : "FORAGE AUTONOME · ONU"), V(-1.6f, 0.95f, -0.3f), V(0f, 0.95f, -0.3f), 0.07f, Ink);
            LetterOn(s, b, (L.En ? "ERR 0x3F\nCAVITY" : "ERR 0x3F\nCAVITÉ"), V(0.22f, 1.1f, -1.8f), V(0.22f, 1.1f, -0.5f), 0.035f, new Color(0.3f, 0.02f, 0.02f));
            if (s.March(V(0.2f, 2.5f, -0.4f), V(0.2f, 0f, -0.4f), out var hood, out _)) beaconSpot = hood;
            Finish(s, "Sdf_DrillBase", b, "wreck_mole_base");

            // ---- the derrick: four yellow legs leaning in, steel bracing, crown block, sheave, kelly, swivel, hoses
            var d = new Sdf(0.016f);
            float h = 4.2f;
            Vector3[] legs = { V(-0.55f, 1.38f, 0.15f), V(0.55f, 1.38f, 0.15f), V(-0.55f, 1.38f, 1.15f), V(0.55f, 1.38f, 1.15f) };
            Vector3 axis = V(0f, 1.38f, 0.65f), top = V(0f, 1.38f + h, 0.65f);
            var tops = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                tops[i] = top + (legs[i] - axis) * 0.15f;
                d.Rod(Yellow, legs[i], tops[i], 0.05f, 0.04f, 0.02f);
            }
            int[] ring = { 0, 1, 3, 2 };
            for (int k = 1; k < 4; k++)
            {
                float t = k / 4f;
                for (int i = 0; i < 4; i++)
                    d.Rod(Steel, Vector3.Lerp(legs[ring[i]], tops[ring[i]], t), Vector3.Lerp(legs[ring[(i + 1) % 4]], tops[ring[(i + 1) % 4]], t), 0.022f, 0.022f, 0.01f);
                for (int i = 0; i < 4; i += 2)          // diagonals on two faces
                    d.Rod(Steel, Vector3.Lerp(legs[ring[i]], tops[ring[i]], t - 0.25f), Vector3.Lerp(legs[ring[(i + 1) % 4]], tops[ring[(i + 1) % 4]], t), 0.018f, 0.018f, 0.008f);
            }
            d.Box(Dark, top + V(0f, 0.1f, 0f), V(0.42f, 0.26f, 0.42f), 0.05f, default, 0.04f);
            d.Cyl(Steel, top + V(0f, 0.27f, 0f), 0.16f, 0.07f, 0.02f, V(0f, 0f, 90f), 0.02f);
            d.Rod(Steel, V(0f, 1.4f, 0.65f), V(0f, 4.9f, 0.65f), 0.06f, 0.06f, 0.02f);
            d.Box(Orange, V(0f, 4.6f, 0.65f), V(0.26f, 0.32f, 0.26f), 0.06f, default, 0.04f);
            d.Path(Cable, new[] { V(0.3f, 1.42f, 0.55f), V(0.4f, 1.7f, 0.66f), V(0.25f, 2.6f, 0.66f), V(0.1f, 4.5f, 0.66f) }, 0.024f, 0.022f, 0.01f);
            d.Path(Orange, new[] { V(-0.3f, 1.42f, 0.55f), V(-0.4f, 1.7f, 0.62f), V(-0.2f, 3.0f, 0.64f) }, 0.018f, 0.018f, 0.01f);
            Finish(d, "Sdf_DrillDerrick", b, "wreck_mole_derrick", 0.3f);

            // ---- round it: the hole, drill rods, core tray with pale cores, a red toolbox
            var yq = Quaternion.Euler(0f, yaw, 0f);
            Toy.Cyl(g, M(0.06f, 0.04f, 0.03f, 0.1f, 0f), yq * V(0f, 0.012f, 0.65f), 0.2f, 0.012f).name = "Hole";
            for (int k = 0; k < 5; k++)
                Toy.Cyl(g, Steel, yq * V(-1.9f, 0.08f + (k % 2) * 0.1f, -0.6f + k * 0.12f), 0.035f, 2.0f, V(0f, yaw, 90f)).name = "Rod";
            Toy.Box(g, Dark, yq * V(1.8f, 0.06f, -0.8f), V(0.6f, 0.08f, 1.2f), 0.02f, V(0f, yaw, 0f)).name = "CoreTray";
            for (int k = 0; k < 3; k++)
                Toy.Cyl(g, M(0.75f, 0.68f, 0.6f, 0.2f, 0f), yq * V(1.65f + k * 0.15f, 0.12f, -0.8f), 0.05f, 1.0f, V(90f, yaw, 0f)).name = "Core";
            Toy.Box(g, M(0.75f, 0.15f, 0.1f, 0.4f, 0f), yq * V(1.4f, 0.12f, 0.6f), V(0.4f, 0.22f, 0.22f), 0.04f, V(0f, yaw + 25f, 0f)).name = "Toolbox";
            return (s, b);
        }

        // ============================================================ Beagle 3

        /// A small clamshell lander that came down without its parachute: a white tub on its gold-foil belly, the
        /// impact dent carved in, the open cup with its deck instruments, core tubes in their rack, the robotic arm
        /// melted into the rim reaching out with its camera head; the lid (its own sculpture) hangs open, gold foil
        /// inside; three solar petals unfolded, the fourth snapped off in the dust; the unopened chute, the mole.
        static (Sdf, Transform) Beagle(Transform b, Transform g)
        {
            float yaw = Random.Range(0f, 360f);
            b.localPosition = Vector3.down * 0.12f;
            b.localRotation = Quaternion.Euler(9f, yaw, -6f);
            var s = new Sdf(0.014f);
            // ---- shell: tub, rim, gold belly; hinge; petal knuckles; the arm
            s.Cyl(White, V(0f, 0.22f, 0f), 0.5f, 0.4f, 0.12f);
            s.Torus(Shade, V(0f, 0.43f, 0f), 0.5f, 0.028f, default, 0.015f);
            s.Ellipsoid(Gold, V(0f, 0.08f, 0f), V(0.49f, 0.12f, 0.49f), default, 0.04f);
            s.Cyl(Steel, V(0f, 0.44f, -0.5f), 0.035f, 0.24f, 0.01f, V(0f, 0f, 90f), 0.01f);
            foreach (float a in new[] { 30f, 110f, 190f })
                s.Ball(Shade, Quaternion.Euler(0f, a, 0f) * V(0f, 0.41f, 0.5f), 0.04f, 0.01f);
            Vector3 sh = V(-0.3f, 0.52f, 0.25f), el = V(-0.75f, 0.85f, 0.6f), wr = V(-1.05f, 0.45f, 0.95f);
            s.Ball(Dark, sh, 0.06f, 0.02f);
            s.Path(Steel, new[] { sh, el, wr }, 0.042f, 0.036f, 0.02f);
            s.Ball(Dark, el, 0.055f, 0.01f);
            s.Cyl(White, wr + V(0f, -0.06f, 0f), 0.1f, 0.08f, 0.025f, default, 0.02f);
            s.Box(Dark, wr + V(0.08f, -0.02f, 0.06f), V(0.07f, 0.06f, 0.07f), 0.015f, default, 0.01f);
            s.Rod(Steel, wr + V(-0.07f, -0.1f, -0.02f), wr + V(-0.07f, -0.22f, -0.02f), 0.022f, 0.012f, 0.008f);
            // ---- carved: the impact dent, the open cup (dark inside)
            s.CutBall(V(0.52f, 0.24f, 0.2f), 0.13f, 0.05f);
            s.CutCyl(V(0f, 0.47f, 0f), 0.44f, 0.12f, 0.02f, default, 0.015f, Dark);
            // deck instruments standing on the floor of the cup; core tubes in their rack; the camera lens
            s.Box(Shade, V(-0.18f, 0.47f, -0.12f), V(0.26f, 0.12f, 0.18f), 0.03f, default, 0.02f);
            s.Box(White, V(0.2f, 0.46f, 0.18f), V(0.18f, 0.1f, 0.14f), 0.03f, default, 0.02f);
            s.Cyl(Gold, V(0.2f, 0.52f, 0.18f), 0.06f, 0.012f, 0.004f, default, 0.004f);
            s.Box(Dark, V(0.21f, 0.43f, -0.22f), V(0.26f, 0.05f, 0.07f), 0.012f, default, 0.01f);
            for (int i = 0; i < 5; i++) s.Cyl(i == 2 ? M(0.75f, 0.2f, 0.15f) : Steel, V(0.12f + i * 0.045f, 0.5f, -0.22f), 0.017f, 0.14f, 0.006f, default, 0.006f);
            s.Ball(Lens, wr + V(0.11f, -0.02f, 0.1f), 0.03f, 0.004f);
            // ---- painted: UN emblem on the flank; the name wrapped round the tub
            var eq = Quaternion.Euler(0f, 45f, 0f);
            UNEmblem(s, eq * V(0f, 0.22f, 0.5f), eq * Vector3.forward, 0.09f);

            LetterRound(s, b, "BEAGLE 3", V(0f, 0.22f, 0f), Vector3.up, Vector3.forward, 0.08f, new Color(0.15f, 0.15f, 0.17f));
            Finish(s, "Sdf_Beagle", b, "wreck_beagle3", 0.2f);

            // ---- the lid, open on its hinge: white cap, gold-foil underside, grey rim
            var lidNode = Node("Lid", b, V(0f, 0.44f, -0.5f), V(-118f, 0f, 0f));
            var l = new Sdf(0.012f);
            l.Ellipsoid(White, V(0f, 0f, 0.5f), V(0.5f, 0.13f, 0.5f));
            l.CutBox(V(0f, -0.3f, 0.5f), V(1.2f, 0.6f, 1.2f), 0f, default, 0.01f, Gold);
            l.Torus(Shade, V(0f, 0.005f, 0.5f), 0.49f, 0.022f, default, 0.008f);
            Finish(l, "Sdf_BeagleLid", lidNode, "wreck_beagle3_lid", 0.2f);

            // ---- solar petals (flat panels: rounded slabs with their cell lines), one snapped off on the ground
            float[] petalYaw = { 30f, 110f, 190f };
            for (int i = 0; i < petalYaw.Length; i++)
            {
                var q = Quaternion.Euler(0f, petalYaw[i], 0f);
                var petal = Node("Petal", b, q * V(0f, 0.4f, 0.5f), (q * Quaternion.Euler(i == 1 ? -8f : 4f, 0f, 0f)).eulerAngles);
                Petal(petal);
            }
            var yq = Quaternion.Euler(0f, yaw, 0f);
            var snapped = Node("SnappedPetal", g, yq * V(-1.6f, 0.04f, 0.9f), V(4f, yaw + 63f, 12f));
            Petal(snapped, -0.42f);
            // the mole on its tether, the unopened chute pack, debris, the shallow scar it bounced out of
            var mole = Toy.Pill(g, Steel, yq * V(-0.9f, 0.05f, -1.2f), 0.06f, 0.28f, V(70f, yaw + 30f, 0f));
            mole.name = "Mole";
            WireLater(g, Cable, b, V(-0.33f, 0.3f, -0.38f), mole.transform, Vector3.zero, 0.008f, 0.04f, "Tether");
            Toy.Cyl(g, M(0.9f, 0.88f, 0.82f, 0.2f, 0f), yq * V(1.3f, 0.12f, -0.9f), 0.16f, 0.24f, V(80f, yaw + 20f, 0f)).name = "ChutePack";
            Toy.Box(g, Orange, yq * V(1.3f, 0.12f, -0.9f), V(0.34f, 0.04f, 0.26f), 0.015f, V(80f, yaw + 20f, 0f)).name = "ChuteStrap";
            Debris(g, 6, 1.4f, 2.6f, Shade, Gold, 3);
            Toy.Ball(g, M(0.4f, 0.27f, 0.21f, 0.0f, 0f), V(0.6f, -0.28f, 0.4f), V(3.2f, 0.6f, 2.6f)).name = "Crater";
            return (s, b);
        }

        /// One solar petal: steel frame, dark-blue cells, a grid of cell lines (all rounded slabs), offset `z0`.
        static void Petal(Transform p, float z0 = 0f)
        {
            Toy.Box(p, Steel, V(0f, -0.006f, 0.42f + z0), V(0.66f, 0.016f, 0.86f), 0.008f);
            Toy.Box(p, Solar, V(0f, 0.004f, 0.42f + z0), V(0.62f, 0.02f, 0.82f), 0.006f);
            for (int k = 1; k < 4; k++) Toy.Box(p, SolarLine, V(0f, 0.016f, 0.01f + k * 0.205f + z0), V(0.6f, 0.004f, 0.012f), 0.002f);
            Toy.Box(p, SolarLine, V(0f, 0.016f, 0.42f + z0), V(0.012f, 0.004f, 0.8f), 0.002f);
        }
    }
}
