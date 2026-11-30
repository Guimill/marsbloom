using UnityEngine;

namespace MarsBloom
{
    /// The nitrate furnace: a rotary kiln on a skid. Red regolith goes in through the hopper, the drum turns
    /// over the burner's flame, the baked grey regolith piles up at the far end and the nitrogen leaves by the
    /// chimney. Origin on the ground, front = -Z. The drum is the spinner (it turns while the furnace runs).
    public static partial class Toy
    {
        static bool NitrateFurnace(Transform t, out Transform spinner, out float h, out float r)
        {
            var regolith = Matte(new Color(0.72f, 0.4f, 0.28f), 0.3f);
            var ash = Matte(new Color(0.55f, 0.53f, 0.5f), 0.25f);
            var fire = Glow(new Color(1f, 0.45f, 0.12f), 3.2f);
            // skid
            Box(t, Dark, new Vector3(0f, 0.1f, 0f), new Vector3(2.5f, 0.2f, 1.4f), 0.05f);
            Box(t, Orange, new Vector3(0f, 0.05f, 0f), new Vector3(2.52f, 0.04f, 1.42f), 0.015f);
            for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Foot(t, new Vector3(sx * 1.1f, 0f, sz * 0.55f), 0.09f);
            // cradles holding the drum
            foreach (float x in new[] { -0.55f, 0.45f })
            {
                Box(t, Bronze, new Vector3(x, 0.42f, 0f), new Vector3(0.14f, 0.45f, 0.9f), 0.03f);
                for (int s = -1; s <= 1; s += 2) Cyl(t, Steel, new Vector3(x, 0.55f, s * 0.36f), 0.08f, 0.16f, new Vector3(0f, 0f, 90f));
            }
            // the rotary drum (spins), riding rings, gear ring
            var drum = Node(t, "KilnDrum", new Vector3(-0.05f, 0.95f, 0f), new Vector3(0f, 0f, 90f));
            Cyl(drum, Orange, Vector3.zero, 0.42f, 1.7f);
            foreach (float y in new[] { -0.55f, 0.55f }) Hoop(drum, Steel, new Vector3(0f, y, 0f), 0.43f, 0.035f);
            Hoop(drum, Bronze, new Vector3(0f, 0f, 0f), 0.44f, 0.03f);
            Bolts(drum, new Vector3(0f, 0.01f, 0f), 0.44f, 16, 0.03f, default, Bronze);
            for (int k = 0; k < 6; k++)
            {
                var q = Quaternion.Euler(0f, k * 60f, 0f);
                Box(drum, White, q * new Vector3(0f, -0.25f, 0.43f), new Vector3(0.08f, 0.5f, 0.02f), 0.01f, q.eulerAngles);
            }
            spinner = drum;
            // burner housing at +X: white box, the flame behind a window, controls, the chimney
            Shell(t, White, Orange, new Vector3(1.05f, 0.75f, 0f), new Vector3(0.5f, 1.1f, 1.0f), 0.08f, 0.35f);
            Box(t, Shade, new Vector3(1.05f, 0.85f, -0.505f), new Vector3(0.3f, 0.24f, 0.02f), 0.03f);
            Box(t, fire, new Vector3(1.05f, 0.85f, -0.515f), new Vector3(0.24f, 0.18f, 0.01f), 0.025f);
            Panel(t, new Vector3(1.05f, 1.15f, -0.505f), new Vector2(0.28f, 0.16f));
            Dial(t, new Vector3(1.05f, 0.5f, -0.505f), 0.14f);
            Lamp(t, new Vector3(1.2f, 1.3f, -0.3f), 0.1f, Glow(new Color(0.35f, 1f, 0.45f), 2.6f));
            Turn(t, White, new Vector3(1.05f, 1.3f, 0.15f), new[] { V(0f, 0f), V(0.16f, 0f), V(0.16f, 0f), V(0.16f, 0.05f), V(0.11f, 0.12f), V(0.1f, 1.2f), V(0.13f, 1.24f), V(0.13f, 1.32f), V(0f, 1.32f) }, default, 1f, 24);
            foreach (float y in new[] { 1.7f, 2.2f }) Hoop(t, Orange, new Vector3(1.05f, y, 0.15f), 0.105f, 0.018f);
            SoapFilm.Plume("N2", t, new Vector3(1.05f, 2.7f, 0.15f), new Color(0.85f, 0.9f, 1f, 0.4f), 9f, 0.6f, 1.2f, 3f, -0.05f);
            Art.Particles("Heat", t, new Vector3(1.05f, 0.85f, -0.6f), new Color(1f, 0.55f, 0.2f, 0.35f), 4f, 0.15f, 0.3f, 0.8f, -0.1f);
            // feed hopper at -X, full of red regolith; a chute into the drum
            Turn(t, Bronze, new Vector3(-0.95f, 1.35f, 0f), new[] { V(0.08f, 0f), V(0.1f, 0f), V(0.42f, 0.5f), V(0.44f, 0.55f), V(0.4f, 0.55f), V(0.08f, 0.04f) }, default, 1f, 24);
            Ball(t, regolith, new Vector3(-0.95f, 1.83f, 0f), new Vector3(0.72f, 0.18f, 0.72f));
            Pipe(t, Bronze, new Vector3(-0.95f, 1.35f, 0f), new Vector3(-0.85f, 1.12f, 0f), 0.07f);
            for (int s = -1; s <= 1; s += 2) Pipe(t, Steel, new Vector3(-0.95f + s * 0.25f, 0.2f, s * 0.25f), new Vector3(-0.95f + s * 0.3f, 1.4f, s * 0.3f), 0.03f);
            // the baked regolith piles up under the drum's far end
            Cone(t, ash, new Vector3(-1.0f, 0.2f, -0.55f), 0.35f, 0.3f);
            Ball(t, ash, new Vector3(-0.85f, 0.25f, -0.6f), new Vector3(0.3f, 0.12f, 0.25f));
            // plate, emblem, hazard band
            Plate(t, new Vector3(0.45f, 0.13f, -0.705f), new Vector2(0.3f, 0.07f));
            Emblem(t, new Vector3(1.05f, 0.5f, 0.505f), 0.2f, new Vector3(0f, 180f, 0f));
            Hazard(t, new Vector3(-0.3f, 0.13f, -0.705f), new Vector2(0.8f, 0.1f), 6);
            h = 2.8f; r = 1.3f;
            return true;
        }
    }
}
