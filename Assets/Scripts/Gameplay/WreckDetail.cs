using UnityEngine;

namespace MarsBloom
{
    /// Shared pieces of the wrecks: painted lettering, the small loose things lying round them (debris, footprints),
    /// and laying those on the terrain (the wrecks themselves are sculpted, see WreckModels).
    public static partial class WreckModels
    {
        // ------------------------------------------------------------------ palette

        static Material M(float r, float g, float b, float smooth = 0.4f, float metal = 0.2f) => Art.Lit(new Color(r, g, b), smooth, metal);
        static Material Glow(Color c, float k) => Art.Emissive(c * 0.5f, c * k);

        static Material White => Toy.White;
        static Material Shade => Toy.Shade;
        static Material Steel => Toy.Steel;
        static Material Dark => Toy.Dark;
        static Material Rubber => Toy.Rubber;
        static Material Orange => Toy.Orange;
        static Material Bronze => Toy.Bronze;
        static Material Lens => Toy.Lens;
        static Material Gold => M(0.85f, 0.62f, 0.25f, 0.8f, 0.9f);            // gold-foil insulation
        static Material Solar => M(0.08f, 0.12f, 0.3f, 0.92f, 0.5f);
        static Material SolarLine => M(0.55f, 0.58f, 0.62f, 0.6f, 0.8f);
        static Material Soot => M(0.1f, 0.08f, 0.07f, 0.15f);
        static Material SootWarm => M(0.2f, 0.13f, 0.09f, 0.2f);
        static Material UNBlue => Art.Lit(new Color(0.22f, 0.52f, 0.93f), 0.3f);
        static Material Yellow => M(0.95f, 0.7f, 0.14f, 0.45f, 0.15f);
        static Material Grey => M(0.5f, 0.52f, 0.55f, 0.5f, 0.45f);
        static Material Tyre => M(0.55f, 0.55f, 0.57f, 0.5f, 0.6f);
        static Material Cable => Toy.CableMaterial;

        // ------------------------------------------------------------------ lettering

        /// Painted lettering is opaque and lit like the hull it is painted on (alpha-clipped font texture): the
        /// transparent world-text shader skips the lighting and the haze, so dark paint came out pale.
        static readonly System.Collections.Generic.Dictionary<Color, Material> paintMats = new System.Collections.Generic.Dictionary<Color, Material>();
        static bool hooked;
        static Material PaintMat(Color c)
        {
            if (paintMats.TryGetValue(c, out var m) && m) return m;
            m = new Material(Art.A.litMaterial) { name = "Paint" };
            var tex = UI.Font.material.mainTexture;
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.25f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            m.renderQueue = 2450;
            paintMats[c] = m;
            if (!hooked)
            {
                hooked = true;
                Font.textureRebuilt += f =>
                {
                    if (f != UI.Font) return;
                    foreach (var pm in paintMats.Values) if (pm) { pm.SetTexture("_BaseMap", f.material.mainTexture); pm.mainTexture = f.material.mainTexture; }
                };
            }
            return m;
        }

        /// Lettering on a surface whose outward normal is `normal` (local to p); `roll` turns it in the plane.
        static void Letter(Transform p, string text, Vector3 pos, Vector3 normal, float height, Color c, float roll = 0f)
        {
            normal = normal.normalized;
            var go = new GameObject("Paint_" + text);
            go.transform.SetParent(p, false);
            go.transform.localPosition = pos + normal * 0.008f;
            go.transform.localRotation = Quaternion.LookRotation(-normal, Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = UI.Font;
            var mr = tm.GetComponent<MeshRenderer>();
            mr.sharedMaterial = PaintMat(c);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tm.fontSize = 64;
            tm.characterSize = height * 0.15f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = c;
        }

        /// Lettering laid exactly on a sculpted surface: marched from `outside` towards `inside` until it meets the
        /// hull, it follows the hull's normal there.
        static void LetterOn(Sdf s, Transform p, string text, Vector3 outside, Vector3 inside, float height, Color c, float roll = 0f)
        {
            if (s.March(outside, inside, out var at, out var n)) Letter(p, text, at, n, height, c, roll);
            else Debug.LogWarning($"Wreck lettering '{text}' missed its hull ({p.name})");
        }

        /// Lettering wrapped round a hull of revolution (a drum, a tub): one letter at a time, each marched in towards
        /// the axis and laid on its own spot, so the word curls round the surface instead of standing off it like a
        /// flat card. `towards`: the side the middle of the word is on.
        static void LetterRound(Sdf s, Transform p, string text, Vector3 axisPoint, Vector3 axis, Vector3 towards, float height, Color c)
        {
            axis = axis.normalized;
            Vector3 mid = Vector3.ProjectOnPlane(towards, axis).normalized;
            if (!s.March(axisPoint + mid * 4f, axisPoint, out var at, out var n))
            {
                Debug.LogWarning($"Wreck lettering '{text}' missed its hull ({p.name})");
                return;
            }
            float radius = Vector3.ProjectOnPlane(at - axisPoint, axis).magnitude;
            // the reading direction at the middle, and which way round the axis that goes
            Vector3 right = Quaternion.LookRotation(-n, Vector3.up) * Vector3.right;
            float sign = Vector3.Dot(Vector3.Cross(axis, mid), right) >= 0f ? 1f : -1f;
            // each letter's width as the TextMesh lays it out (bold, size 64, characterSize = height * 0.15)
            var font = UI.Font;
            font.RequestCharactersInTexture(text, 64, FontStyle.Bold);
            float px = height * 0.15f * 0.1f;
            var adv = new float[text.Length];
            float total = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                adv[i] = font.GetCharacterInfo(text[i], out var ci, 64, FontStyle.Bold) ? ci.advance * px : height * 0.6f;
                total += adv[i];
            }
            float run = -total * 0.5f;
            for (int i = 0; i < text.Length; i++)
            {
                float u = run + adv[i] * 0.5f;
                run += adv[i];
                if (char.IsWhiteSpace(text[i])) continue;
                Vector3 dir = Quaternion.AngleAxis(sign * u / radius * Mathf.Rad2Deg, axis) * mid;
                if (s.March(axisPoint + dir * 4f, axisPoint, out var q, out var qn)) Letter(p, text[i].ToString(), q, qn, height, c);
            }
        }

        static readonly Color Ink = new Color(0.1f, 0.1f, 0.11f);

        // ------------------------------------------------------------------ loose things round a wreck

        /// A scatter of small rounded plates of hull round the wreck.
        static void Debris(Transform p, int n, float r0, float r1, Material a, Material b, int seed)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                float ang = (float)rng.NextDouble() * 360f, r = Mathf.Lerp(r0, r1, (float)rng.NextDouble());
                var at = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 0.03f, r);
                float s = 0.1f + 0.22f * (float)rng.NextDouble();
                Toy.Box(p, i % 2 == 0 ? a : b, at, new Vector3(s * 1.4f, 0.035f, s), 0.015f,
                    new Vector3((float)rng.NextDouble() * 24f - 12f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 24f - 12f)).name = "Debris";
            }
        }

        /// Footprints walking from a to b: pairs of rounded boot marks pressed into the dust.
        static void Footprints(Transform p, Vector3 a, Vector3 b, int n)
        {
            Vector3 d = b - a; d.y = 0f;
            var fwd = d.normalized;
            var side = Vector3.Cross(Vector3.up, fwd);
            float yaw = Quaternion.LookRotation(fwd).eulerAngles.y;
            var mark = M(0.33f, 0.2f, 0.14f, 0.02f, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector3 at = Vector3.Lerp(a, b, i / (float)n) + side * (i % 2 == 0 ? 0.14f : -0.14f);
                Toy.Box(p, mark, new Vector3(at.x, 0.004f, at.z), new Vector3(0.13f, 0.012f, 0.3f), 0.05f, new Vector3(0f, yaw, 0f)).name = "Boot";
            }
        }

        /// Everything lying on the ground round the wreck (debris, shreds, footprints, crates) is laid on the terrain
        /// under it: the wreck's root is one point, the slope around it is not flat. A sculpted wreck also settles:
        /// its body leans with the mean slope under it, and the things round it lie along the slope, not level over it.
        static void SnapToGround(Transform ground, Transform body, bool sculpted = false)
        {
            // the wrecks are placed while the world is being built, before World.I exists
            var w = World.I ? World.I.Builder : WorldBuilder.Current;
            if (w == null || !w.Terrain) return;
            Vector3 root = ground.position;
            if (sculpted && body)
            {
                const float r = 2.5f;
                float dx = (w.Ground(root.x + r, root.z).y - w.Ground(root.x - r, root.z).y) / (2f * r);
                float dz = (w.Ground(root.x, root.z + r).y - w.Ground(root.x, root.z - r).y) / (2f * r);
                var tilt = Quaternion.FromToRotation(Vector3.up, new Vector3(-dx, 1f, -dz).normalized);
                body.SetPositionAndRotation(root + tilt * (body.position - root), tilt * body.rotation);
            }
            foreach (Transform c in ground)
            {
                if (c == body || c.GetComponent<ParticleSystem>() || c.name == "Beacon") continue;
                Vector3 p = c.position;
                float above = p.y - root.y;                 // how high it was meant to sit above the ground
                p.y = w.Ground(p.x, p.z).y + above;
                c.position = p;
                if (sculpted) c.rotation = Quaternion.FromToRotation(Vector3.up, w.Normal(p.x, p.z)) * c.rotation;
            }
        }

        /// A little status light that blinks now and then (a relay still talking to Earth).
        class Blink : MonoBehaviour
        {
            float baseScale;
            void Start() => baseScale = transform.localScale.x;
            void Update() => transform.localScale = Vector3.one * baseScale * (Mathf.Repeat(Time.time, 2f) < 0.15f ? 1.6f : 1f);
        }
    }
}
