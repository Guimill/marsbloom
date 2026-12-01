using UnityEngine;

namespace MarsBloom
{
    /// The CO₂/O₂ converter's intake fans: a ducted rotor like a real axial fan, sculpted once and copied into both
    /// ducts. Seven swept blades, twisted from a steep root to a flat tip and tapering, melt into a bronze hub
    /// with its bolt circle and an orange spinner. Story details: orange tip marks, a lead balance clip on one blade
    /// (somebody balanced it by hand), a nick in another blade's tip (a pebble sucked in during a storm).
    /// Axis = local Y, spinner towards +Y (the intake side); tips at 0.55 m (the duct's throat is 0.6 m).
    public static partial class Toy
    {
        public const float ConverterFanTip = 0.55f;

        static Sdf ConverterFanSculpture()
        {
            var s = new Sdf(0.007f);
            const int Blades = 7, Segs = 9;
            const float Root = 0.1f, Tip = ConverterFanTip;

            // hub: a bronze drum, a dark back plate, the spinner
            s.Cyl(Bronze, new Vector3(0f, -0.005f, 0f), 0.115f, 0.085f, 0.025f);
            s.Cyl(Dark, new Vector3(0f, -0.055f, 0f), 0.1f, 0.03f, 0.01f, default, 0.01f);
            s.Ellipsoid(Orange, new Vector3(0f, 0.035f, 0f), new Vector3(0.105f, 0.085f, 0.105f), default, 0.02f);

            // blades: each one a chain of thin plates along the span, smooth-joined, pitch and chord easing outwards
            for (int b = 0; b < Blades; b++)
            {
                float phi0 = b * 360f / Blades;
                for (int i = 0; i < Segs; i++)
                {
                    float t = (i + 0.5f) / Segs;
                    float rr = Mathf.Lerp(Root, Tip - 0.02f, t);
                    float seg = (Tip - Root) / Segs * 1.35f;
                    float chord = Mathf.Lerp(0.17f, 0.105f, t);
                    float thick = Mathf.Lerp(0.026f, 0.016f, t);
                    float pitch = Mathf.Lerp(40f, 16f, t);
                    float phi = phi0 + t * t * 14f;                                   // swept back towards the tip
                    var q = Quaternion.AngleAxis(phi, Vector3.up) * Quaternion.AngleAxis(pitch, Vector3.right);
                    Vector3 c = q * new Vector3(rr, 0f, 0f) + Vector3.up * (0.012f - 0.01f * t);
                    s.Box(White, c, new Vector3(seg, thick, chord), thick * 0.45f, q.eulerAngles, i == 0 ? 0.03f : 0.012f);
                }
            }

            // cuts: a nick in one blade's tip
            {
                var q = Quaternion.AngleAxis(2f * 360f / Blades + 14f, Vector3.up) * Quaternion.AngleAxis(16f, Vector3.right);
                s.CutBall(q * new Vector3(Tip - 0.03f, 0f, 0.05f) + Vector3.up * 0.002f, 0.022f, 0.004f, Shade);
            }

            // paints and small adds: orange tip marks, the hub's bolt circle, the lead balance clip
            for (int b = 0; b < Blades; b++)
            {
                var q = Quaternion.AngleAxis(b * 360f / Blades + 14f, Vector3.up) * Quaternion.AngleAxis(16f, Vector3.right);
                s.PaintBox(Orange, q * new Vector3(Tip - 0.03f, 0f, 0f) + Vector3.up * 0.002f, new Vector3(0.07f, 0.06f, 0.16f), q.eulerAngles);
            }
            for (int k = 0; k < Blades; k++)
            {
                float a = (k + 0.5f) * 360f / Blades * Mathf.Deg2Rad;
                s.Ball(Steel, new Vector3(Mathf.Cos(a) * 0.088f, 0.033f, Mathf.Sin(a) * 0.088f), 0.012f, 0.004f);
            }
            {
                var q = Quaternion.AngleAxis(5f * 360f / Blades + 2f, Vector3.up) * Quaternion.AngleAxis(36f, Vector3.right);
                s.Box(Dark, q * new Vector3(Root + 0.07f, 0f, 0f) + Vector3.up * 0.012f, new Vector3(0.035f, 0.04f, 0.05f), 0.008f, q.eulerAngles, 0.004f);
            }
            s.Ball(Orange, new Vector3(0f, 0.118f, 0f), 0.022f, 0.012f);
            return s;
        }

        /// One rotor in a converter duct: outwards = the side the spinner faces (+1: local +Y, -1: local -Y).
        static void ConverterFan(Transform parent, Vector3 pos, float outwards)
        {
            var holder = Node(parent, "Rotor", pos);
            holder.localScale = new Vector3(1f, outwards, 1f);
            ConverterFanSculpture().BuildAsync("Sdf_ConverterFan", holder, "converter_fan");
        }
    }
}
