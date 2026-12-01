using UnityEngine;

namespace MarsBloom
{
    /// The exploration rover, hand-built: an open tubular chassis on four wire-mesh wheels with chevron treads
    /// (the front pair steers), orange fenders, two seats, a console with its screen and T-handle, a dish
    /// antenna and a camera on masts, a rear pallet with the ergols sphere, a toolbox and the refuelling socket,
    /// headlamps. Origin on the ground, front = +Z (it drives along +Z).
    public static partial class Toy
    {
        public const float RoverWheelR = 0.41f;
        public static readonly Vector3[] RoverWheelPos =
        {
            new Vector3(-0.85f, 0.41f, 1.0f), new Vector3(0.85f, 0.41f, 1.0f),
            new Vector3(-0.85f, 0.41f, -1.0f), new Vector3(0.85f, 0.41f, -1.0f),
        };

        /// Builds it under t. wheels: the 4 spinning wheels (front left, front right, rear left, rear right);
        /// steer: the 2 front pivots; seat: the driver's seat (left); socket: the refuelling plug (local).
        public static void LunarRoverModel(Transform t, out Transform[] wheels, out Transform[] steer, out Transform seat, out Vector3 socket)
        {
            var frame = new GameObject("Frame").transform;
            frame.SetParent(t, false);
            var f = frame;
            // chassis: tube frame, floor pan, belly box, cross members
            float y = 0.62f;
            Pipes(f, Steel, 0.035f, new Vector3(-0.62f, y, -1.25f), new Vector3(-0.62f, y, 1.25f), new Vector3(0.62f, y, 1.25f), new Vector3(0.62f, y, -1.25f), new Vector3(-0.62f, y, -1.25f));
            foreach (float z in new[] { -0.6f, 0f, 0.6f }) Pipe(f, Steel, new Vector3(-0.62f, y, z), new Vector3(0.62f, y, z), 0.025f);
            Box(f, Shade, new Vector3(0f, y - 0.02f, 0.05f), new Vector3(1.24f, 0.03f, 1.4f), 0.01f);
            Box(f, Dark, new Vector3(0f, y - 0.11f, 0f), new Vector3(0.9f, 0.12f, 1.9f), 0.04f);
            Box(f, Orange, new Vector3(0f, y - 0.11f, 0.96f), new Vector3(0.92f, 0.13f, 0.04f), 0.015f);
            // suspension arms and fenders
            foreach (var w in RoverWheelPos)
            {
                float s = Mathf.Sign(w.x);
                Pipe(f, Steel, new Vector3(s * 0.6f, 0.56f, w.z + 0.12f), new Vector3(s * 0.72f, 0.45f, w.z), 0.03f);
                Pipe(f, Steel, new Vector3(s * 0.6f, 0.56f, w.z - 0.12f), new Vector3(s * 0.72f, 0.45f, w.z), 0.03f);
                Cyl(f, Bronze, new Vector3(s * 0.66f, 0.62f, w.z), 0.05f, 0.2f);                       // damper
                // the fender: five plates following the wheel's curve (each one tangent to the arc)
                for (int k = -2; k <= 2; k++)
                {
                    float a = k * 24f * Mathf.Deg2Rad;
                    Vector3 p = w + new Vector3(0f, Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.52f);
                    Box(f, Orange, p, new Vector3(0.3f, 0.02f, 0.235f), 0.008f, new Vector3(k * 24f, 0f, 0f));
                }
            }
            // the driver's seat (left)
            {
                const int k = -1;
                Pipes(f, Bronze, 0.018f, new Vector3(k * 0.32f, y, 0.5f), new Vector3(k * 0.32f, 0.76f, 0.5f), new Vector3(k * 0.32f, 0.76f, 0.1f), new Vector3(k * 0.32f, y, 0.1f));
                Box(f, White, new Vector3(k * 0.32f, 0.79f, 0.32f), new Vector3(0.46f, 0.06f, 0.46f), 0.025f);
                Box(f, White, new Vector3(k * 0.32f, 1.05f, 0.07f), new Vector3(0.46f, 0.5f, 0.06f), 0.025f, new Vector3(-10f, 0f, 0f));
                Box(f, Orange, new Vector3(k * 0.32f, 1.05f, 0.10f), new Vector3(0.06f, 0.48f, 0.02f), 0.008f, new Vector3(-10f, 0f, 0f));
            }
            // PIP's cradle on the right (he is too wide for a seat): a deck on two outriggers, a padded back with his
            // name plate, a lap bar over his tracks, chocks in front of them
            Box(f, Shade, new Vector3(0.5f, 0.66f, 0.32f), new Vector3(0.92f, 0.04f, 0.88f), 0.012f);
            foreach (float z in new[] { 0.68f, -0.04f }) Pipe(f, Steel, new Vector3(0.6f, y, z), new Vector3(0.9f, 0.645f, z), 0.022f);
            Box(f, White, new Vector3(0.5f, 0.98f, -0.14f), new Vector3(0.86f, 0.6f, 0.07f), 0.03f, new Vector3(-8f, 0f, 0f));
            Box(f, Orange, new Vector3(0.5f, 0.98f, -0.105f), new Vector3(0.08f, 0.56f, 0.02f), 0.008f, new Vector3(-8f, 0f, 0f));
            Plate(f, new Vector3(0.5f, 1.2f, -0.1f), new Vector2(0.24f, 0.06f), new Vector3(-8f, 180f, 0f));
            Pipes(f, Orange, 0.022f, new Vector3(0.04f, 1.05f, -0.1f), new Vector3(0.04f, 1.06f, 0.76f), new Vector3(0.96f, 1.06f, 0.76f), new Vector3(0.96f, 1.05f, -0.1f));
            foreach (float x in new[] { 0.22f, 0.78f }) Box(f, Orange, new Vector3(x, 0.7f, 0.73f), new Vector3(0.14f, 0.05f, 0.06f), 0.01f, new Vector3(-30f, 0f, 0f));
            // console with its screen, T-handle between the seats
            Pipe(f, Steel, new Vector3(0f, y, 0.85f), new Vector3(0f, 1.02f, 0.95f), 0.03f);
            Box(f, White, new Vector3(0f, 1.1f, 0.98f), new Vector3(0.5f, 0.3f, 0.08f), 0.03f, new Vector3(35f, 0f, 0f));
            Panel(f, new Vector3(0f, 1.11f, 0.935f), new Vector2(0.3f, 0.16f), new Vector3(35f, 0f, 0f));      // facing the seats, tilted up
            Pipe(f, Steel, new Vector3(0f, y, 0.58f), new Vector3(0f, 0.95f, 0.62f), 0.02f);
            Box(f, Bronze, new Vector3(0f, 0.97f, 0.62f), new Vector3(0.14f, 0.03f, 0.03f), 0.012f);
            // the steering wheel before the driver, almost flat like a bus's, on its column from the floor; the wheel
            // itself ("SteeringWheel/Spin") is not baked: it turns with the front wheels
            Pipe(f, Steel, new Vector3(-0.34f, y, 0.94f), new Vector3(-0.34f, 1.24f, 0.79f), 0.025f);
            Cyl(f, Bronze, new Vector3(-0.34f, 1.245f, 0.785f), 0.035f, 0.05f, new Vector3(-12f, 0f, 0f));
            var steering = Node(t, "SteeringWheel", new Vector3(-0.34f, 1.28f, 0.76f), new Vector3(-12f, 0f, 0f));
            var spin = Node(steering, "Spin", Vector3.zero);
            Hoop(spin, Rubber, Vector3.zero, 0.16f, 0.017f);
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, 90f + i * 120f, 0f);
                Pipe(spin, Steel, Vector3.zero, q * new Vector3(0f, 0f, 0.155f), 0.011f, false);
            }
            Cyl(spin, Bronze, Vector3.zero, 0.04f, 0.035f);
            Cyl(spin, Orange, new Vector3(0f, 0.02f, 0f), 0.025f, 0.012f);
            Ball(spin, Orange, new Vector3(0.155f, 0.03f, 0f), 0.034f);          // the knob, to turn it with one hand
            // dish antenna on its mast behind the driver (out of his view), camera on the front right
            Pipe(f, Steel, new Vector3(-0.55f, y, -0.6f), new Vector3(-0.55f, 1.6f, -0.6f), 0.025f);
            Ball(f, White, new Vector3(-0.55f, 1.66f, -0.55f), new Vector3(0.62f, 0.12f, 0.62f), new Vector3(-60f, 0f, 0f));
            Ring(f, Bronze, new Vector3(-0.55f, 1.66f, -0.55f), 0.31f, 0.03f, new Vector3(-60f, 0f, 0f));
            Pipe(f, Bronze, new Vector3(-0.55f, 1.66f, -0.55f), new Vector3(-0.55f, 1.82f, -0.45f), 0.012f);
            Pipe(f, Steel, new Vector3(0.55f, y, 1.0f), new Vector3(0.55f, 1.25f, 1.0f), 0.02f);
            Box(f, Dark, new Vector3(0.55f, 1.3f, 1.02f), new Vector3(0.12f, 0.1f, 0.16f), 0.02f);
            Ball(f, Lens, new Vector3(0.55f, 1.3f, 1.1f), 0.06f);
            // rear pallet: ergols sphere, toolbox, the refuelling socket
            Box(f, Shade, new Vector3(0f, 0.68f, -1.05f), new Vector3(1.1f, 0.06f, 0.6f), 0.02f);
            Ball(f, White, new Vector3(0.25f, 0.95f, -1.05f), 0.5f);
            Hoop(f, Orange, new Vector3(0.25f, 0.95f, -1.05f), 0.25f, 0.02f);
            Box(f, Orange, new Vector3(-0.3f, 0.84f, -1.05f), new Vector3(0.35f, 0.26f, 0.35f), 0.04f);
            Hazard(f, new Vector3(-0.3f, 0.84f, -1.23f), new Vector2(0.3f, 0.08f), 4);
            socket = new Vector3(0f, 0.76f, -1.44f);
            Cyl(f, Bronze, new Vector3(0f, 0.76f, -1.38f), 0.05f, 0.12f, new Vector3(90f, 0f, 0f));
            Hoop(f, Orange, new Vector3(0f, 0.76f, -1.42f), 0.055f, 0.012f, new Vector3(90f, 0f, 0f));
            Pipes(f, Rubber, 0.018f, new Vector3(0.25f, 0.72f, -1.05f), new Vector3(0.1f, 0.74f, -1.3f), new Vector3(0f, 0.76f, -1.32f));
            // headlamps, emblem, plate
            for (int k = -1; k <= 1; k += 2) Lamp(f, new Vector3(k * 0.45f, 0.64f, 1.3f), 0.12f, Glow(new Color(1f, 0.95f, 0.8f), 3f), new Vector3(90f, 0f, 0f));
            Emblem(f, new Vector3(0f, 0.52f, 0.99f), 0.18f, new Vector3(0f, 180f, 0f));
            Plate(f, new Vector3(0.3f, 0.52f, 0.985f), new Vector2(0.2f, 0.05f), new Vector3(0f, 180f, 0f));
            Bake(f);

            // wheels: a pivot (the front ones steer) and the spinning wheel
            wheels = new Transform[4];
            steer = new Transform[2];
            for (int i = 0; i < 4; i++)
            {
                var w = RoverWheelPos[i];
                float s = Mathf.Sign(w.x);
                var pivot = new GameObject(i < 2 ? "SteerPivot" : "WheelPivot").transform;
                pivot.SetParent(t, false);
                pivot.localPosition = w;
                var wheel = new GameObject("Wheel").transform;
                wheel.SetParent(pivot, false);
                // the sculpted wheel, built once and copied on all four (mirrored on the left: hub outwards)
                var mesh = new GameObject("WheelMesh").transform;
                mesh.SetParent(wheel, false);
                if (s < 0f) mesh.localScale = new Vector3(-1f, 1f, 1f);
                RoverWheelSculpture().BuildAsync("Sdf_RoverWheel", mesh, "rover_lrv_wheel");
                wheels[i] = wheel;
                if (i < 2) steer[i] = pivot;
            }
            seat = new GameObject("DriverSeat").transform;
            seat.SetParent(t, false);
            seat.localPosition = new Vector3(-0.32f, 0.82f, 0.32f);
            var pip = new GameObject("PipSeat").transform;                 // where PIP rides (on his cradle's deck)
            pip.SetParent(t, false);
            pip.localPosition = new Vector3(0.5f, 0.68f, 0.34f);
        }

        /// The rover's wheel: a tyre of woven steel wire (its weave in rows of little dark holes) with titanium chevrons
        /// riveted over half the tread, like the Apollo rover's; inside, a spun disc with its lightening holes, the
        /// bronze hub, its bolts and the orange cap. Axis = X, hub on +X.
        static Sdf RoverWheelSculpture()
        {
            var s = new Sdf(0.0065f);
            var ax = new Vector3(0f, 0f, 90f);
            const float R = 0.405f;
            s.Cyl(Steel, Vector3.zero, R, 0.22f, 0.07f, ax);
            s.Cyl(White, new Vector3(0.01f, 0f, 0f), 0.315f, 0.03f, 0.012f, ax, 0.02f);
            // cuts: the tyre hollowed on both sides of the disc, the disc's lightening holes, the weave
            s.CutCyl(new Vector3(-0.075f, 0f, 0f), 0.31f, 0.13f, 0.02f, ax, 0.015f, Shade);
            s.CutCyl(new Vector3(0.085f, 0f, 0f), 0.31f, 0.13f, 0.02f, ax, 0.015f, Shade);
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f + 30f) * Mathf.Deg2Rad;
                s.CutCyl(new Vector3(0.01f, Mathf.Cos(a) * 0.2f, Mathf.Sin(a) * 0.2f), 0.055f, 0.08f, 0.01f, ax, 0.008f, Shade);
            }
            for (int i = 0; i < 48; i++)
                for (int j = -1; j <= 1; j++)
                {
                    float a = (i * 7.5f + (j == 0 ? 3.75f : 0f)) * Mathf.Deg2Rad;
                    s.CutBall(new Vector3(j * 0.06f, Mathf.Cos(a) * (R + 0.004f), Mathf.Sin(a) * (R + 0.004f)), 0.013f, 0.004f, Shade);
                }
            // re-added over the cuts: the chevrons (their V points the way the wheel rolls), the hub, its bolts, the cap
            Vector3 P(float x, float ang) => new Vector3(x, Mathf.Cos(ang) * (R + 0.002f), Mathf.Sin(ang) * (R + 0.002f));
            for (int i = 0; i < 18; i++)
            {
                float a = i * 20f * Mathf.Deg2Rad, ap = (i * 20f + 6f) * Mathf.Deg2Rad;
                s.Rod(Bronze, P(-0.095f, a), P(0f, ap), 0.011f, 0.011f, 0.006f);
                s.Rod(Bronze, P(0.095f, a), P(0f, ap), 0.011f, 0.011f, 0.006f);
            }
            s.Cyl(Bronze, new Vector3(0.05f, 0f, 0f), 0.085f, 0.15f, 0.03f, ax, 0.02f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                s.Ball(Steel, new Vector3(0.126f, Mathf.Cos(a) * 0.058f, Mathf.Sin(a) * 0.058f), 0.011f, 0.003f);
            }
            s.Ball(Orange, new Vector3(0.13f, 0f, 0f), 0.045f, 0.01f);
            return s;
        }
    }
}
