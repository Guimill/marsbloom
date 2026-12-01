using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Tyre tracks: one ribbon per wheel (PIP's two track belts, the rover's four wheels), laid on the ground
    /// (following it) with the tread pattern of its tyres, pressed into the regolith like the boot prints (same
    /// shader), fading out after a few minutes. `skip` stops the marks while the wheels do not touch the ground
    /// (PIP riding in his cradle on the rover).
    public class WheelTracks : MonoBehaviour
    {
        public Transform[] wheels;
        public float width = 0.085f;
        public float step = 0.25f;               // metres between two points of a ribbon
        public float repeat = 0.2f;              // metres of ground per tread pattern
        public int maxPoints = 700;              // per ribbon
        public string meshName = "PipTracks";
        [System.NonSerialized] public System.Func<bool> skip;
        const float Life = 200f, Fade = 50f, RebuildEvery = 0.12f;

        struct Pt { public Vector3 p, side; public float born, v; public bool start; }
        List<Pt>[] strips;
        bool[] gap;
        Mesh mesh;
        bool multiply, dirty;
        float timer, rebuildCool;
        static Texture2D tex;

        void Start()
        {
            var go = new GameObject(meshName);
            mesh = new Mesh { name = meshName };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (!tex) tex = TreadTexture();
            mr.sharedMaterial = Footprints.GroundMaterial(tex, meshName, out multiply);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void Update()
        {
            if (wheels == null || !World.I) return;
            if (strips == null || strips.Length != wheels.Length)
            {
                strips = new List<Pt>[wheels.Length];
                for (int i = 0; i < strips.Length; i++) strips[i] = new List<Pt>();
                gap = new bool[wheels.Length];
            }
            bool off = skip != null && skip();
            for (int i = 0; i < wheels.Length; i++)
            {
                var w = wheels[i];
                if (!w) continue;
                if (off) { gap[i] = true; continue; }       // a fresh ribbon when the wheels touch the ground again
                var s = strips[i];
                Vector3 c = w.position;
                Vector3 last = s.Count > 0 ? s[s.Count - 1].p : new Vector3(1e9f, 0f, 0f);
                float d = new Vector2(c.x - last.x, c.z - last.z).magnitude;
                if (d < step) continue;
                // on the terrain only (not on the ramp or the cabin floor)
                if (!Physics.Raycast(c + Vector3.up * 0.3f, Vector3.down, out var hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || !(hit.collider is TerrainCollider)) { gap[i] = true; continue; }
                // a new ribbon after a gap (off the terrain, a jump, a catch-up teleport)
                bool start = s.Count == 0 || d > step * 5f || gap[i];
                gap[i] = false;
                Vector3 dir = s.Count > 0 && !start ? (hit.point - s[s.Count - 1].p) : transform.forward;
                dir = Vector3.ProjectOnPlane(dir, hit.normal);
                if (dir.sqrMagnitude < 1e-6f) dir = transform.forward;
                Vector3 side = Vector3.Cross(hit.normal, dir.normalized).normalized * (width * 0.5f);
                float v = start || s.Count == 0 ? 0f : s[s.Count - 1].v + d / repeat;
                s.Add(new Pt { p = hit.point + hit.normal * 0.025f, side = side, born = Time.time, v = v, start = start });
                if (s.Count > maxPoints) s.RemoveAt(0);
                dirty = true;
            }
            timer -= Time.deltaTime;
            rebuildCool -= Time.deltaTime;
            if (timer <= 0f || (dirty && rebuildCool <= 0f))
            {
                timer = 0.5f;
                rebuildCool = RebuildEvery;
                dirty = false;
                foreach (var s in strips) s.RemoveAll(x => Time.time - x.born > Life);
                Rebuild();
            }
        }

        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly List<Color> col = new List<Color>();
        readonly List<int> tri = new List<int>();

        void Rebuild()
        {
            v.Clear(); uv.Clear(); col.Clear(); tri.Clear();
            foreach (var s in strips)
                for (int i = 1; i < s.Count; i++)
                {
                    var a = s[i - 1]; var b = s[i];
                    if (b.start) continue;
                    float aa = Alpha(a), ab = Alpha(b);
                    if (aa <= 0.01f && ab <= 0.01f) continue;
                    int k = v.Count;
                    v.Add(a.p - a.side); v.Add(a.p + a.side); v.Add(b.p + b.side); v.Add(b.p - b.side);
                    uv.Add(new Vector2(0f, a.v)); uv.Add(new Vector2(1f, a.v)); uv.Add(new Vector2(1f, b.v)); uv.Add(new Vector2(0f, b.v));
                    Color ca = Tint(aa), cb = Tint(ab);
                    col.Add(ca); col.Add(ca); col.Add(cb); col.Add(cb);
                    tri.Add(k); tri.Add(k + 2); tri.Add(k + 1);
                    tri.Add(k); tri.Add(k + 3); tri.Add(k + 2);
                }
            mesh.Clear();
            mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
        }

        float Alpha(Pt p)
        {
            float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
            float life = Life * (1f - 0.7f * storm);
            return Mathf.Clamp01((life - (Time.time - p.born)) / Fade) * (multiply ? 0.85f : 0.5f);
        }

        Color Tint(float a) => multiply ? new Color(0.55f, 0.45f, 0.4f, a) : new Color(0.22f, 0.12f, 0.08f, a);

        /// The tyre's tread (32x32, repeats along the track): chevron blocks pressed in, soft edges.
        static Texture2D TreadTexture()
        {
            const int W = 32, H = 32;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "PipTread" };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, vv = (y + 0.5f) / H;
                    float edge = Mathf.Clamp01(Mathf.Min(u, 1f - u) * 9f);
                    float chevron = Mathf.Repeat(vv + Mathf.Abs(u - 0.5f) * 0.5f, 1f);
                    float block = chevron < 0.55f ? 1f : 0.35f;
                    px[y * W + x] = new Color(1f, 1f, 1f, edge * block * 0.9f);
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
    }
}
