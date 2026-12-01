using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The ergols network, hand-built in the same kit as the machines: cable relays (a mast with its cable reel),
    /// spherical ergols tanks, jetpack refuelling stations, the cable inlet under the lander, and the flexible
    /// cables themselves (laid on the ground between the plugs, a little wavy, with orange marker bands).
    public static partial class Toy
    {
        /// Network parts (machine models). Origin on the ground, front = -Z.
        static bool BuildNetworkPart(string id, Transform t, out float h, out float r)
        {
            h = 2f; r = 0.5f;
            switch (id)
            {
                case "cable_relay":
                {
                    // round base on four feet, connector collar with four sockets, mast, cable reel, lamp
                    Turn(t, White, Vector3.zero, SoftCylProfile(0.46f, 0f, 0.16f, 0.04f), default, 1f, 40);
                    Hoop(t, Orange, new Vector3(0f, 0.12f, 0f), 0.455f, 0.018f);
                    Bolts(t, new Vector3(0f, 0.165f, 0f), 0.38f, 12, 0.035f);
                    for (int i = 0; i < 4; i++) Foot(t, At(0.42f, 45f + i * 90f, -0.02f), 0.07f);
                    Turn(t, Bronze, new Vector3(0f, 0.16f, 0f), SoftCylProfile(0.28f, 0f, 0.2f, 0.03f), default, 1f, 32);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f;
                        Cyl(t, Bronze, At(0.32f, a, 0.27f), 0.055f, 0.12f, Face(a, 90f));
                        Hoop(t, Orange, At(0.36f, a, 0.27f), 0.06f, 0.012f, Face(a, 90f));
                        Ball(t, Dark, At(0.385f, a, 0.27f), new Vector3(0.07f, 0.07f, 0.02f), Face(a));
                    }
                    // mast with its bands
                    Turn(t, White, new Vector3(0f, 0.36f, 0f), new[] { V(0f, 0f), V(0.12f, 0f), V(0.12f, 0f), V(0.12f, 0.05f), V(0.07f, 0.12f), V(0.06f, 0.2f), V(0.06f, 1.55f), V(0f, 1.55f) }, default, 1f, 24);
                    foreach (float y in new[] { 0.62f, 1.55f, 1.82f }) Hoop(t, Orange, new Vector3(0f, y, 0f), 0.068f, 0.014f);
                    // cable reel on a fork: drum, flanges, cable turns
                    var fork = new Vector3(0f, 1.12f, 0f);
                    for (int s = -1; s <= 1; s += 2) Box(t, Bronze, fork + new Vector3(s * 0.17f, -0.12f, 0f), new Vector3(0.035f, 0.32f, 0.1f), 0.012f);
                    Box(t, Bronze, fork + new Vector3(0f, -0.27f, 0f), new Vector3(0.38f, 0.05f, 0.12f), 0.015f);
                    Cyl(t, Steel, fork, 0.03f, 0.42f, new Vector3(0f, 0f, 90f));
                    Cyl(t, Orange, fork, 0.13f, 0.24f, new Vector3(0f, 0f, 90f));
                    for (int s = -1; s <= 1; s += 2) Cyl(t, White, fork + new Vector3(s * 0.13f, 0f, 0f), 0.24f, 0.025f, new Vector3(0f, 0f, 90f));
                    for (int k = 0; k < 5; k++) Hoop(t, Rubber, fork + new Vector3(-0.09f + k * 0.045f, 0f, 0f), 0.16f, 0.022f, new Vector3(0f, 0f, 90f));
                    Hose(t, Rubber, 0.022f, fork + new Vector3(0.05f, -0.17f, -0.05f), At(0.32f, 180f, 0.3f), 0.08f);
                    // junction box with its little screen, plate and emblem
                    Box(t, White, new Vector3(0f, 0.68f, -0.11f), new Vector3(0.2f, 0.22f, 0.1f), 0.03f);
                    Panel(t, new Vector3(0f, 0.7f, -0.165f), new Vector2(0.12f, 0.08f));
                    Plate(t, At(0.46f, 30f, 0.08f), new Vector2(0.2f, 0.05f), Face(30f));
                    Emblem(t, At(0.46f, -30f, 0.08f), 0.1f, Face(-30f));
                    // top: signal lamp (green when the network reaches it) and whip antenna
                    Turn(t, Bronze, new Vector3(0f, 1.9f, 0f), SoftCylProfile(0.09f, 0f, 0.06f, 0.015f), default, 1f, 16);
                    Lamp(t, new Vector3(0f, 1.96f, 0f), 0.12f, Green);
                    Antenna(t, new Vector3(0.05f, 1.92f, 0.04f), 0.5f, Screen);
                    h = 2.4f; r = 0.5f;
                    return true;
                }
                case "fuel_tank":
                {
                    // a spherical cryo tank on four legs, a base ring with the network sockets, valves and gauges
                    Turn(t, Dark, Vector3.zero, SoftCylProfile(1.12f, 0f, 0.14f, 0.04f), default, 1f, 48);
                    Hoop(t, Orange, new Vector3(0f, 0.1f, 0f), 1.115f, 0.022f);
                    Bolts(t, new Vector3(0f, 0.145f, 0f), 1.02f, 20, 0.045f);
                    var c = new Vector3(0f, 1.42f, 0f);
                    Ball(t, White, c, 1.9f);
                    Hoop(t, Orange, c, 0.952f, 0.035f);
                    Hoop(t, Bronze, c + Vector3.up * 0.42f, 0.855f, 0.018f);
                    Hoop(t, Bronze, c + Vector3.down * 0.42f, 0.855f, 0.018f);
                    Bolts(t, c + Vector3.up * 0.07f, 0.95f, 24, 0.035f);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45f + i * 90f;
                        Vector3 top = At(0.78f, a, c.y - 0.3f), foot = At(0.92f, a, 0.14f);
                        Pipe(t, Steel, foot, top, 0.055f);
                        Box(t, Bronze, foot, new Vector3(0.2f, 0.04f, 0.2f), 0.015f, Face(a));
                        Clamp(t, Vector3.Lerp(foot, top, 0.5f), 0.055f, Quaternion.FromToRotation(Vector3.up, top - foot).eulerAngles);
                    }
                    // bottom outlet down to the sockets
                    Pipes(t, Bronze, 0.05f, c + Vector3.down * 0.92f, new Vector3(0f, 0.32f, 0f));
                    Turn(t, Bronze, new Vector3(0f, 0.14f, 0f), SoftCylProfile(0.26f, 0f, 0.2f, 0.03f), default, 1f, 32);
                    for (int i = 0; i < 4; i++) { float a = i * 90f; Cyl(t, Bronze, At(0.3f, a, 0.25f), 0.05f, 0.12f, Face(a, 90f)); Hoop(t, Orange, At(0.34f, a, 0.25f), 0.055f, 0.011f, Face(a, 90f)); }
                    // top valve with its hand wheel, safety vent
                    Turn(t, Bronze, c + Vector3.up * 0.9f, SoftCylProfile(0.14f, 0f, 0.14f, 0.02f), default, 1f, 24);
                    HandWheel(t, c + Vector3.up * 1.12f, 0.12f);
                    Pipes(t, Steel, 0.022f, c + new Vector3(0.1f, 0.95f, 0f), c + new Vector3(0.32f, 1.0f, 0f), c + new Vector3(0.32f, 1.18f, 0f));
                    Cyl(t, Orange, c + new Vector3(0.32f, 1.2f, 0f), 0.04f, 0.05f);
                    // level window (cyan), dial, hazard band, plate, emblem
                    Box(t, Shade, At(0.955f, 0f, c.y), new Vector3(0.12f, 0.62f, 0.04f), 0.03f, Face(0f, -2f));
                    Box(t, Screen, At(0.975f, 0f, c.y - 0.1f), new Vector3(0.06f, 0.38f, 0.02f), 0.02f, Face(0f));
                    Dial(t, At(0.93f, 25f, c.y + 0.3f), 0.18f, Face(25f, -18f));
                    Hazard(t, At(1.12f, 0f, 0.07f), new Vector2(0.6f, 0.1f), 5, Face(0f));
                    Plate(t, At(0.93f, -25f, c.y + 0.3f), new Vector2(0.3f, 0.08f), Face(-25f, -18f));
                    Emblem(t, At(0.9f, 180f, c.y + 0.35f), 0.34f, Face(180f, -22f));
                    Lamp(t, new Vector3(-0.2f, c.y + 0.93f, 0.05f), 0.1f, Green);
                    h = 3.4f; r = 1.15f;
                    return true;
                }
                case "fuel_station":
                {
                    // a refuelling post on a pad: two-tone column, screen, keypad, hose and nozzle on its hook
                    Cyl(t, Dark, new Vector3(0f, 0.02f, 0f), 1.15f, 0.04f);
                    Hoop(t, Orange, new Vector3(0f, 0.04f, 0f), 1.12f, 0.03f);
                    for (int i = 0; i < 8; i++) Box(t, Orange, At(0.98f, i * 45f + 22.5f, 0.045f), new Vector3(0.16f, 0.012f, 0.05f), 0.01f, Face(i * 45f + 22.5f));
                    Box(t, Dark, new Vector3(0f, 0.12f, 0.2f), new Vector3(0.62f, 0.2f, 0.5f), 0.05f);
                    Shell(t, Orange, White, new Vector3(0f, 0.95f, 0.2f), new Vector3(0.52f, 1.5f, 0.4f), 0.12f, 0.38f);
                    Panel(t, new Vector3(0f, 1.32f, -0.005f), new Vector2(0.34f, 0.26f));
                    Buttons(t, new Vector3(0f, 1.02f, -0.005f), 3, 2, 0.06f);
                    Hazard(t, new Vector3(0f, 0.28f, -0.002f), new Vector2(0.46f, 0.1f), 4);
                    Vent(t, new Vector3(0.265f, 0.75f, 0.2f), new Vector2(0.26f, 0.2f), 4, new Vector3(0f, -90f, 0f));
                    // top cap, lamp (green: ergols available)
                    Turn(t, Bronze, new Vector3(0f, 1.7f, 0.2f), SoftCylProfile(0.2f, 0f, 0.06f, 0.02f), default, 1f, 24);
                    Lamp(t, new Vector3(0f, 1.76f, 0.2f), 0.14f, Green);
                    // hose holster on the side: hook, hose sagging from the column to the nozzle
                    Box(t, Bronze, new Vector3(-0.31f, 1.05f, 0.1f), new Vector3(0.08f, 0.06f, 0.14f), 0.02f);
                    Hose(t, Rubber, 0.03f, new Vector3(-0.27f, 0.62f, 0.25f), new Vector3(-0.36f, 1.0f, 0.06f), 0.32f, 10);
                    Cyl(t, Orange, new Vector3(-0.37f, 0.94f, 0.04f), 0.045f, 0.22f, new Vector3(-12f, 0f, 0f));
                    Box(t, Dark, new Vector3(-0.37f, 0.86f, 0.0f), new Vector3(0.05f, 0.09f, 0.05f), 0.015f);
                    Cyl(t, Steel, new Vector3(-0.37f, 0.82f, -0.04f), 0.018f, 0.1f, new Vector3(-60f, 0f, 0f));
                    // network sockets behind
                    for (int s = -1; s <= 1; s += 2) { Cyl(t, Bronze, new Vector3(s * 0.15f, 0.16f, 0.47f), 0.05f, 0.1f, new Vector3(90f, 0f, 0f)); Hoop(t, Orange, new Vector3(s * 0.15f, 0.16f, 0.51f), 0.055f, 0.011f, new Vector3(90f, 0f, 0f)); }
                    Plate(t, new Vector3(0.12f, 1.62f, -0.005f), new Vector2(0.2f, 0.05f));
                    Emblem(t, new Vector3(0.265f, 1.3f, 0.32f), 0.14f, new Vector3(0f, -90f, 0f));
                    h = 1.9f; r = 1.15f;
                    return true;
                }
            }
            return false;
        }

        /// The cable inlet under the lander's belly (+Z side, opposite the ramp): a conduit from the belly down to a
        /// ground junction box with its sockets, a hand-wheel valve and a lamp. `at` is the box centre (lander space).
        public static void ShipInlet(Transform ship, Vector3 at, Quaternion rot = default)
        {
            var t = new GameObject("CableInlet").transform;
            t.SetParent(ship, false);
            t.localPosition = at;
            t.localRotation = rot == default ? Quaternion.identity : rot;
            Box(t, Dark, new Vector3(0f, 0.0f, 0f), new Vector3(1.0f, 0.5f, 0.7f), 0.08f);                // sunk a little in the ground
            Shell(t, Orange, White, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 0.7f, 0.6f), 0.1f, 0.22f);
            Hatch(t, new Vector3(0f, 0.62f, 0.302f), new Vector2(0.42f, 0.3f), new Vector3(0f, 180f, 0f));
            Hazard(t, new Vector3(0f, 0.3f, 0.305f), new Vector2(0.8f, 0.1f), 6, new Vector3(0f, 180f, 0f));
            for (int s = -1; s <= 1; s += 2)
            {
                Cyl(t, Bronze, new Vector3(s * 0.46f, 0.42f, 0.1f), 0.06f, 0.12f, new Vector3(0f, 0f, 90f));
                Hoop(t, Orange, new Vector3(s * 0.5f, 0.42f, 0.1f), 0.065f, 0.013f, new Vector3(0f, 0f, 90f));
                Cyl(t, Bronze, new Vector3(s * 0.25f, 0.42f, 0.31f), 0.06f, 0.12f, new Vector3(90f, 0f, 0f));
                Hoop(t, Orange, new Vector3(s * 0.25f, 0.42f, 0.35f), 0.065f, 0.013f, new Vector3(90f, 0f, 0f));
            }
            HandWheel(t, new Vector3(0.22f, 1.0f, 0f), 0.11f);
            Lamp(t, new Vector3(-0.25f, 0.92f, 0.05f), 0.12f, Green);
            Plate(t, new Vector3(0f, 0.84f, 0.302f), new Vector2(0.3f, 0.07f), new Vector3(0f, 180f, 0f));
            // conduit up to the belly, clipped
            Conduit(t, 0.07f, new Vector3(0f, 0.9f, -0.15f), new Vector3(0f, 1.35f, -0.5f), new Vector3(0f, 1.75f, -1.05f));
            Flange(t, new Vector3(0f, 1.78f, -1.1f), 0.14f, new Vector3(-50f, 0f, 0f));
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.95f, 0.9f, 0.65f);
            Bake(t);
            t.gameObject.AddComponent<CableInlet>();          // [E]: take a cable
            // a big enough target to aim at from standing height
            var aim = new GameObject("InletAim").AddComponent<BoxCollider>();
            aim.transform.SetParent(t, false);
            aim.center = new Vector3(0f, 0.9f, 0.1f);
            aim.size = new Vector3(1.1f, 1.2f, 0.9f);
        }

        static Material cableMat;
        public static Material CableMaterial => cableMat ? cableMat : (cableMat = Art.Lit(new Color(0.13f, 0.12f, 0.12f), 0.35f, 0.05f));

        /// A socket box fitted on a machine's body where a cable comes in: a white housing with an orange band, a
        /// bronze collar and the plug sticking out along `normal` (the outside of the body), at `surface`.
        public static void CableSocket(Transform parent, Vector3 surface, Vector3 normal)
        {
            var t = new GameObject("CableSocket").transform;
            t.SetParent(parent, false);
            t.position = surface;
            t.rotation = Quaternion.LookRotation(-normal, Vector3.up);       // local -Z = outwards
            Box(t, White, new Vector3(0f, 0f, -0.02f), new Vector3(0.26f, 0.3f, 0.12f), 0.035f);
            Box(t, Orange, new Vector3(0f, 0.1f, -0.02f), new Vector3(0.265f, 0.04f, 0.125f), 0.012f);
            Box(t, Shade, new Vector3(0f, 0f, -0.08f), new Vector3(0.2f, 0.2f, 0.02f), 0.02f);
            Cyl(t, Bronze, new Vector3(0f, -0.01f, -0.13f), 0.055f, 0.1f, new Vector3(90f, 0f, 0f));
            Hoop(t, Orange, new Vector3(0f, -0.01f, -0.165f), 0.06f, 0.012f, new Vector3(90f, 0f, 0f));
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2)
                Ball(t, Bronze, new Vector3(sx * 0.095f, sy * 0.115f, -0.085f), 0.022f);
            Ball(t, Green, new Vector3(0.08f, 0.09f, -0.09f), 0.03f);
            // a little bracket down to the ground so it never looks stuck on
            Box(t, Dark, new Vector3(0f, -0.22f, -0.02f), new Vector3(0.06f, 0.16f, 0.06f), 0.02f);
            Bake(t);
        }

        /// A flexible cable along a path on the ground (world space: path[0] and the last point are the plugs,
        /// at their height; the points in between give the route, their height is the ground's). It lies on the
        /// ground with a slight wave on the long runs and rises to the plugs. Returns the centre line.
        public static List<Vector3> Cable(Transform root, List<Vector3> path, int seed)
        {
            const float rad = 0.042f;
            var pts = new List<Vector3>();
            if (path == null || path.Count < 2) return pts;
            Vector3 a = path[0], b = path[path.Count - 1];
            // resample the route every 35 cm
            var flat = new List<Vector3>();
            for (int i = 0; i < path.Count; i++) flat.Add(new Vector3(path[i].x, 0f, path[i].z));
            float L = 0f;
            for (int i = 1; i < flat.Count; i++) L += Vector3.Distance(flat[i - 1], flat[i]);
            if (L < 0.05f) return pts;
            int n = Mathf.Clamp(Mathf.CeilToInt(L / 0.35f), 6, 500);
            var rnd = new System.Random(seed);
            float waves = 1f + (float)rnd.NextDouble() * 2f, phase = (float)rnd.NextDouble() * 6.28f;
            float amp = Mathf.Min(0.12f, L * 0.01f);
            var builder = World.I ? World.I.Builder : null;
            int seg = 1;
            float segStart = 0f;
            for (int i = 0; i <= n; i++)
            {
                float s = L * i / n;
                while (seg < flat.Count - 1 && s > segStart + Vector3.Distance(flat[seg - 1], flat[seg])) { segStart += Vector3.Distance(flat[seg - 1], flat[seg]); seg++; }
                float segLen = Mathf.Max(1e-4f, Vector3.Distance(flat[seg - 1], flat[seg]));
                Vector3 p = Vector3.Lerp(flat[seg - 1], flat[seg], Mathf.Clamp01((s - segStart) / segLen));
                Vector3 dir = (flat[seg] - flat[seg - 1]) / segLen, side = Vector3.Cross(Vector3.up, dir).normalized;
                float u = s / L;
                p += side * (Mathf.Sin(u * Mathf.PI * waves + phase) * amp * Mathf.Sin(u * Mathf.PI));
                float ground = builder != null ? builder.Ground(p.x, p.z).y : Mathf.Lerp(a.y, b.y, u);
                float da = s, db = L - s;
                // rises to the plugs in the last metre, otherwise lies on the ground
                float lift = Mathf.Max(Mathf.Max(0f, a.y - ground) * Smooth01(1f - da / 1.1f), Mathf.Max(0f, b.y - ground) * Smooth01(1f - db / 1.1f));
                p.y = ground + rad + 0.01f + lift;
                if (i == 0) p = a;
                if (i == n) p = b;
                pts.Add(p);
            }
            var local = new List<Vector3>(pts.Count);
            foreach (var p in pts) local.Add(root.InverseTransformPoint(p));
            Tube(root, CableMaterial, local, rad, 8, true);
            // orange marker bands every ~4 m, plug fittings at both ends
            for (float s = 2f; s < L - 1.5f; s += 4f)
            {
                int i = Mathf.Clamp(Mathf.RoundToInt(s / L * n), 1, n - 1);
                Vector3 tan = (local[i + 1] - local[i - 1]).normalized;
                Hoop(root, Orange, local[i], rad * 1.12f, rad * 0.35f, Quaternion.FromToRotation(Vector3.up, tan).eulerAngles);
            }
            for (int e = 0; e < 2; e++)
            {
                Vector3 p0 = e == 0 ? local[0] : local[n], p1 = e == 0 ? local[1] : local[n - 1];
                Vector3 tan = (p1 - p0).normalized;
                var rot = Quaternion.FromToRotation(Vector3.up, tan).eulerAngles;
                Cyl(root, Bronze, p0 + tan * 0.07f, rad * 1.7f, 0.14f, rot);
                Hoop(root, Orange, p0 + tan * 0.15f, rad * 1.5f, rad * 0.4f, rot);
            }
            Bake(root);
            return pts;
        }

        static float Smooth01(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ------------------------------------------------------------------ the lander's ramp

        /// The ramp's upper leaf (it is the hatch when folded up): hull-white slab, dark anti-slip deck with steel
        /// treads, orange rails, bronze hinge knuckles; on its outer face an orange band, the mission emblem,
        /// rivets and hazard stripes. Along +Z from the hinge, deck on top (y = 0). Collider included ("Ramp").
        public static Transform RampLeaf(Transform pivot, float len, float width)
        {
            var t = new GameObject("Ramp").transform;
            t.SetParent(pivot, false);
            Box(t, White, new Vector3(0f, -0.07f, len * 0.5f), new Vector3(width, 0.14f, len), 0.04f);
            Box(t, Dark, new Vector3(0f, 0.004f, len * 0.5f + 0.02f), new Vector3(width - 0.22f, 0.012f, len - 0.12f), 0.006f);
            for (float z = 0.22f; z < len - 0.1f; z += 0.22f)
                Box(t, Steel, new Vector3(0f, 0.014f, z), new Vector3(width - 0.34f, 0.016f, 0.045f), 0.006f);
            for (int s = -1; s <= 1; s += 2)
            {
                Box(t, Orange, new Vector3(s * (width * 0.5f - 0.035f), 0.035f, len * 0.5f), new Vector3(0.07f, 0.07f, len), 0.02f);
                BoltRow(t, new Vector3(s * (width * 0.5f - 0.08f), -0.142f, 0.15f), new Vector3(s * (width * 0.5f - 0.08f), -0.142f, len - 0.15f), 9, 0.035f);
            }
            foreach (float x in new[] { -0.6f, 0f, 0.6f })
            {
                Cyl(t, Bronze, new Vector3(x, -0.07f, 0f), 0.075f, 0.3f, new Vector3(0f, 0f, 90f));
                Ball(t, Orange, new Vector3(x + 0.16f, -0.07f, 0f), 0.06f);
            }
            // outer face (outwards when the hatch is shut)
            Box(t, Orange, new Vector3(0f, -0.143f, len * 0.72f), new Vector3(width, 0.01f, 0.2f), 0.004f);
            Emblem(t, new Vector3(0f, -0.146f, len * 0.4f), 0.55f, new Vector3(-90f, 0f, 0f));
            Hazard(t, new Vector3(0f, -0.146f, len - 0.14f), new Vector2(width * 0.8f, 0.12f), 7, new Vector3(-90f, 0f, 0f));
            Hatch(t, new Vector3(0.55f, -0.146f, len * 0.18f), new Vector2(0.3f, 0.2f), new Vector3(-90f, 0f, 0f));
            Bake(t);
            var col = t.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.07f, len * 0.5f);
            col.size = new Vector3(width, 0.14f, len);
            return t;
        }

        /// The ramp's extension (slides out from under the leaf): grey deck with treads, side guides, a bronze toe plate.
        public static void RampExtension(Transform t, float len, float width)
        {
            Box(t, Shade, new Vector3(0f, -0.05f, len * 0.5f), new Vector3(width, 0.1f, len), 0.03f);
            for (float z = 0.2f; z < len - 0.1f; z += 0.22f)
                Box(t, Steel, new Vector3(0f, 0.008f, z), new Vector3(width - 0.2f, 0.016f, 0.045f), 0.006f);
            for (int s = -1; s <= 1; s += 2)
                Box(t, Dark, new Vector3(s * (width * 0.5f - 0.03f), 0.01f, len * 0.5f), new Vector3(0.06f, 0.05f, len), 0.015f);
            Box(t, Bronze, new Vector3(0f, -0.07f, len + 0.06f), new Vector3(width, 0.04f, 0.18f), 0.015f, new Vector3(18f, 0f, 0f));
            Hazard(t, new Vector3(0f, 0.004f, len - 0.12f), new Vector2(width * 0.8f, 0.1f), 6, new Vector3(90f, 0f, 0f));
            Bake(t);
        }

        /// One part of a hydraulic jack, scaled along its length by the caller: the white barrel or the steel rod.
        public static Transform JackPart(Transform parent, bool barrel)
        {
            var t = new GameObject(barrel ? "JackBarrel" : "JackRod").transform;
            t.SetParent(parent, false);
            if (barrel) Cyl(t, White, Vector3.zero, 0.075f, 1f);
            else Cyl(t, Steel, Vector3.zero, 0.034f, 1f);
            return t;
        }
    }
}
