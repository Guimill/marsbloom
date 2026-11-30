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
                for (int k = -1; k <= 1; k++)
                {
                    float a = k * 40f * Mathf.Deg2Rad;
                    Vector3 p = w + new Vector3(0f, Mathf.Cos(a) * 0.52f, Mathf.Sin(a) * 0.52f);
                    Box(f, Orange, p, new Vector3(0.3f, 0.02f, 0.34f), 0.008f, new Vector3(-k * 40f, 0f, 0f));
                }
            }
            // seats (left: the driver's)
            for (int k = -1; k <= 1; k += 2)
            {
                Pipes(f, Bronze, 0.018f, new Vector3(k * 0.32f, y, 0.1f), new Vector3(k * 0.32f, 0.76f, 0.1f), new Vector3(k * 0.32f, 0.76f, -0.3f), new Vector3(k * 0.32f, y, -0.3f));
                Box(f, White, new Vector3(k * 0.32f, 0.79f, -0.08f), new Vector3(0.46f, 0.06f, 0.46f), 0.025f);
                Box(f, White, new Vector3(k * 0.32f, 1.05f, -0.33f), new Vector3(0.46f, 0.5f, 0.06f), 0.025f, new Vector3(-10f, 0f, 0f));
                Box(f, Orange, new Vector3(k * 0.32f, 1.05f, -0.30f), new Vector3(0.06f, 0.48f, 0.02f), 0.008f, new Vector3(-10f, 0f, 0f));
            }
            // console with its screen, T-handle between the seats
            Pipe(f, Steel, new Vector3(0f, y, 0.45f), new Vector3(0f, 1.02f, 0.55f), 0.03f);
            Box(f, White, new Vector3(0f, 1.1f, 0.58f), new Vector3(0.5f, 0.3f, 0.08f), 0.03f, new Vector3(35f, 0f, 0f));
            Panel(f, new Vector3(0f, 1.11f, 0.535f), new Vector2(0.3f, 0.16f), new Vector3(35f, 0f, 0f));      // facing the seats, tilted up
            Pipe(f, Steel, new Vector3(0f, y, 0.18f), new Vector3(0f, 0.95f, 0.22f), 0.02f);
            Box(f, Bronze, new Vector3(0f, 0.97f, 0.22f), new Vector3(0.14f, 0.03f, 0.03f), 0.012f);
            // dish antenna and camera on masts
            Pipe(f, Steel, new Vector3(-0.55f, y, 0.9f), new Vector3(-0.55f, 1.6f, 0.9f), 0.025f);
            Ball(f, White, new Vector3(-0.55f, 1.66f, 0.95f), new Vector3(0.62f, 0.12f, 0.62f), new Vector3(-60f, 0f, 0f));
            Ring(f, Bronze, new Vector3(-0.55f, 1.66f, 0.95f), 0.31f, 0.03f, new Vector3(-60f, 0f, 0f));
            Pipe(f, Bronze, new Vector3(-0.55f, 1.66f, 0.95f), new Vector3(-0.55f, 1.82f, 1.05f), 0.012f);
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
                var ax = new Vector3(0f, 0f, 90f);
                Hoop(wheel, Shade, Vector3.zero, 0.36f, 0.045f, ax);                              // the wire-mesh tyre
                Hoop(wheel, Bronze, Vector3.zero, 0.29f, 0.02f, ax);
                for (int k = 0; k < 18; k++)
                {
                    var q = Quaternion.Euler(k * 20f, 0f, 0f);
                    Box(wheel, Bronze, q * new Vector3(0f, 0.395f, 0f), new Vector3(0.2f, 0.022f, 0.06f), 0.008f, q.eulerAngles + new Vector3(0f, 25f, 0f));
                }
                for (int k = 0; k < 6; k++)
                {
                    var q = Quaternion.Euler(k * 60f, 0f, 0f);
                    Pipe(wheel, Steel, q * new Vector3(0f, 0.07f, 0f), q * new Vector3(0f, 0.29f, 0f), 0.012f, false);
                }
                Cyl(wheel, Orange, Vector3.zero, 0.08f, 0.18f, ax);
                Ball(wheel, Bronze, new Vector3(s * 0.1f, 0f, 0f), 0.08f);
                Bake(wheel);
                wheels[i] = wheel;
                if (i < 2) steer[i] = pivot;
            }
            seat = new GameObject("DriverSeat").transform;
            seat.SetParent(t, false);
            seat.localPosition = new Vector3(-0.32f, 0.82f, -0.08f);
        }
    }
}
