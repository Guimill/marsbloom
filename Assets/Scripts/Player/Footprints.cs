using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Boot prints left in the regolith behind the astronaut: one every stride, left and right, laid flat on the
    /// ground (following the slope), darker where the sole pressed the dust. They fade out after a couple of
    /// minutes (faster in a dust storm). One dynamic mesh for all of them, alpha-blended (particle material).
    public class Footprints : MonoBehaviour
    {
        const int Max = 220;
        const float Stride = 0.72f, Life = 150f, Fade = 40f;
        static readonly Vector2 Size = new Vector2(0.15f, 0.32f);

        struct Print { public Vector3 p, fwd, up; public float born; public bool left; }
        readonly List<Print> prints = new List<Print>();
        Mesh mesh;
        Vector3 last;
        bool left, wasGrounded = true, dirty;
        float fadeTimer, airTime;
        CharacterController cc;
        static Texture2D tex;
        bool multiply;

        void Start()
        {
            cc = GetComponent<CharacterController>();
            last = transform.position;
            var go = new GameObject("Footprints");
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mesh = new Mesh { name = "Footprints" };
            mesh.MarkDynamic();
            mf.sharedMesh = mesh;
            if (!tex) tex = SoleTexture();
            mr.sharedMaterial = GroundMaterial(tex, "Footprint", out multiply);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// Material for marks pressed into the ground: own shader (multiplies the ground, so it follows the light;
        /// pulled in front of the terrain's simplified render mesh), the particle material as a fallback.
        public static Material GroundMaterial(Texture2D tex, string name, out bool multiply)
        {
            var shader = Resources.Load<Shader>("Footprint");
            multiply = shader && shader.isSupported;
            var mat = multiply ? new Material(shader) : new Material(Art.A.particleMaterial);
            mat.name = name;
            mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            return mat;
        }

        AudioSource sand;
        Vector3 prevPos;

        void Walking(float speed)
        {
            if (!sand) sand = Sfx.Loop(Sfx.SandLoop);
            if (!sand) return;
            float k = Mathf.Clamp01(speed / 4.5f);
            sand.volume = Mathf.MoveTowards(sand.volume, speed > 0.4f ? 0.015f + 0.03f * k : 0f, Time.deltaTime * 3f);   // barely there: a light shuffle
            sand.pitch = Mathf.MoveTowards(sand.pitch, 0.8f + 0.45f * k, Time.deltaTime * 2f);
        }

        void Update()
        {
            if (!cc) return;
            if (LunarRover.Driving) { last = transform.position; wasGrounded = true; Walking(0f); return; }    // riding: no prints
            // on the ground: the controller says so, or the feet are within a few centimetres of it (the flag
            // flickers when walking down a slope)
            bool grounded = cc.isGrounded || Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, 0.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            airTime = grounded ? 0f : airTime + Time.deltaTime;
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            Vector3 p = transform.position;
            // the sand under the boots: a soft shuffle that follows the walking pace
            Vector3 mv = p - prevPos; mv.y = 0f; prevPos = p;
            Walking(grounded && !inside ? mv.magnitude / Mathf.Max(Time.deltaTime, 1e-4f) : 0f);
            Vector3 step = p - last;
            step.y = 0f;
            if (!grounded || inside) { if (airTime > 0.35f) wasGrounded = false; if (inside || airTime > 0.35f) last = p; }
            else if (!wasGrounded)
            {
                // landing after a real jump: both feet side by side
                Lay(p, transform.forward, true);
                Lay(p, transform.forward, false);
                Sfx.Step(true);
                wasGrounded = true;
                last = p;
            }
            else if (step.magnitude >= Stride)
            {
                left = !left;
                Lay(p, step.normalized, left);
                last = p;
            }

            // fade (rebuilt a few times a second: cheap)
            fadeTimer -= Time.deltaTime;
            if (fadeTimer <= 0f || dirty)
            {
                fadeTimer = 0.5f;
                float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
                prints.RemoveAll(x => Time.time - x.born > Life * (1f - 0.7f * storm));
                Rebuild(storm);
                dirty = false;
            }
        }

        void Lay(Vector3 at, Vector3 fwd, bool isLeft)
        {
            Vector3 side = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 c = at + side * (isLeft ? -0.13f : 0.13f);
            // on the terrain only (not on the lander's floor, a rock or a machine)
            if (!Physics.Raycast(c + Vector3.up * 0.6f, Vector3.down, out var hit, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            if (!(hit.collider is TerrainCollider)) return;
            var up = hit.normal;
            var f = Vector3.ProjectOnPlane(fwd, up).normalized;
            if (f.sqrMagnitude < 0.01f) return;
            // a little wobble of the foot
            f = Quaternion.AngleAxis(Random.Range(-6f, 6f) + (isLeft ? -4f : 4f), up) * f;
            prints.Add(new Print { p = hit.point + up * 0.03f, fwd = f, up = up, born = Time.time, left = isLeft });
            if (prints.Count > Max) prints.RemoveAt(0);
            dirty = true;
        }

        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color> col = new List<Color>();
        readonly List<int> tri = new List<int>();

        void Rebuild(float storm)
        {
            v.Clear(); uv.Clear(); col.Clear(); tri.Clear();
            float life = Life * (1f - 0.7f * storm);
            foreach (var pr in prints)
            {
                float age = Time.time - pr.born;
                float a = Mathf.Clamp01((life - age) / Fade) * (multiply ? 0.9f : 0.55f);
                if (a <= 0.01f) continue;
                Vector3 r = Vector3.Cross(pr.up, pr.fwd).normalized * (Size.x * 0.5f);
                Vector3 f = pr.fwd * (Size.y * 0.5f);
                int i = v.Count;
                v.Add(pr.p - r - f); v.Add(pr.p + r - f); v.Add(pr.p + r + f); v.Add(pr.p - r + f);
                // the right sole is the left one mirrored
                float u0 = pr.left ? 0f : 1f, u1 = pr.left ? 1f : 0f;
                uv.Add(new Vector2(u0, 0f)); uv.Add(new Vector2(u1, 0f)); uv.Add(new Vector2(u1, 1f)); uv.Add(new Vector2(u0, 1f));
                // multiply mode: the colour the ground is multiplied by inside the print (packed, shaded dust)
                var c = multiply ? new Color(0.5f, 0.4f, 0.36f, a) : new Color(0.22f, 0.12f, 0.08f, a);
                col.Add(c); col.Add(c); col.Add(c); col.Add(c);
                tri.Add(i); tri.Add(i + 2); tri.Add(i + 1);
                tri.Add(i); tri.Add(i + 3); tri.Add(i + 2);
            }
            mesh.Clear();
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
        }

        /// A boot sole (left foot), 64×128: rounded toe, narrower arch, heel; tread bars across, a few studs,
        /// soft edge; white with alpha (tinted by the vertex colour).
        static Texture2D SoleTexture()
        {
            const int W = 64, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "BootSole" };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, vv = (y + 0.5f) / H;
                    // outline: toe ellipse (top), heel ellipse (bottom), joined by a narrower arch on the inner side
                    float toe = Ell(u, vv, 0.47f, 0.7f, 0.42f, 0.27f);
                    float heel = Ell(u, vv, 0.53f, 0.2f, 0.34f, 0.19f);
                    float arch = Ell(u, vv, 0.58f, 0.45f, 0.3f, 0.3f);
                    float d = Mathf.Min(toe, Mathf.Min(heel, arch));
                    float edge = Mathf.Clamp01((1f - d) * 7f);
                    // tread: bars across, broken in the middle, studs on the heel
                    float bars = Mathf.Abs(Mathf.Sin(vv * Mathf.PI * 22f)) > 0.45f ? 1f : 0.35f;
                    if (Mathf.Abs(u - 0.5f) < 0.04f) bars = 0.5f;
                    float a = edge * bars;
                    // the rim of the print is pushed up a little: lighter ring
                    float ring = Mathf.Exp(-Mathf.Pow((d - 0.95f) * 12f, 2f));
                    a = Mathf.Clamp01(a * 0.9f + ring * 0.25f);
                    px[y * W + x] = new Color(1f, 1f, 1f, a);
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static float Ell(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / rx, dy = (v - cy) / ry;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
