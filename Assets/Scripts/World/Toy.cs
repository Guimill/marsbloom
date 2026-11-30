using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The "PIP" art direction, in code: soft rounded shells, mission palette (white / orange / bronze, cyan only
    /// for screens), lots of small mechanical details (bolts, vents, pipes, dials, lamps), every part touching the
    /// next. Every tool, machine and fossil has a hand-built version here, modelled after its generated 3D model.
    /// Only the artifacts keep a generated (Stable Fast 3D) version: debug menu [U] -> "Artefacts : codés / 3D".
    /// Editor preview: Mars Bloom > Models > Aperçu des modèles codés (Editor/ToyPreview.cs).
    public static partial class Toy
    {
        // ------------------------------------------------------------ switch

        /// Artifacts only: show the Stable Fast 3D models kept for the fossils instead of the hand-built ones
        /// (debug menu). Every other generated model was dropped (2026-11-28): tools, machines and PIP are hand-built.
        public static bool UseGenerated
        {
            get => PlayerPrefs.GetInt("use_generated_models", 0) == 1;
            set { PlayerPrefs.SetInt("use_generated_models", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// Set by the editor preview renderer: always build the hand-made versions.
        public static bool Preview;

        /// True when this ModelLibrary key has a hand-built version that replaces the generated one.
        /// Every machine is, the plants too since the bubble art direction (the GMO bubble trees, ToyBubbles.cs).
        public static bool Replaces(string key) =>
            key == "npc_rover" || key.StartsWith("tool_") || key.StartsWith("machine_") ||
            (key.StartsWith("treasure_") && (Preview || !UseGenerated));

        // ---------------------------------------------------------- palette

        static Material white, shade, orange, bronze, rubber, dark, visor, screen, lens, steel;
        public static Material White => white ? white : (white = Art.Lit(new Color(0.93f, 0.93f, 0.91f), 0.62f, 0.05f));
        public static Material Shade => shade ? shade : (shade = Art.Lit(new Color(0.74f, 0.74f, 0.73f), 0.5f, 0.1f));
        public static Material Orange => orange ? orange : (orange = Art.Lit(new Color(1f, 0.5f, 0.16f), 0.55f));
        public static Material Bronze => bronze ? bronze : (bronze = Art.Lit(new Color(0.78f, 0.52f, 0.28f), 0.75f, 0.9f));
        public static Material Steel => steel ? steel : (steel = Art.Lit(new Color(0.62f, 0.63f, 0.66f), 0.75f, 0.85f));
        public static Material Rubber => rubber ? rubber : (rubber = Art.Lit(new Color(0.16f, 0.13f, 0.12f), 0.25f));
        public static Material Dark => dark ? dark : (dark = Art.Lit(new Color(0.22f, 0.22f, 0.24f), 0.45f, 0.3f));
        public static Material Visor => visor ? visor : (visor = Art.Lit(new Color(0.05f, 0.05f, 0.06f), 0.92f, 0.2f));
        public static Material Lens => lens ? lens : (lens = Art.Lit(new Color(0.02f, 0.02f, 0.025f), 0.97f, 0.4f));
        public static Material Screen => screen ? screen : (screen = Art.Emissive(new Color(0.3f, 0.9f, 1f), new Color(0.6f, 2.4f, 2.8f)));
        public static Material Glass => Art.A.bubbleMaterial;
        public static Material Glow(Color c, float k = 2.5f) => Art.Emissive(c * 0.6f, c * k);
        public static Material Matte(Color c, float smooth = 0.35f, float metal = 0f) => Art.Lit(c, smooth, metal);
        static Material Amber => Glow(new Color(1f, 0.6f, 0.2f), 3f);

        // ------------------------------------------------------------ meshes

        static Mesh sphere, cylinder, capsule, cone;
        public static Mesh SphereMesh => sphere ? sphere : (sphere = PrimMesh(PrimitiveType.Sphere));
        public static Mesh CylinderMesh => cylinder ? cylinder : (cylinder = PrimMesh(PrimitiveType.Cylinder));
        public static Mesh CapsuleMesh => capsule ? capsule : (capsule = PrimMesh(PrimitiveType.Capsule));

        static Mesh PrimMesh(PrimitiveType p)
        {
            var go = GameObject.CreatePrimitive(p);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
            return m;
        }

        static void FixWinding(List<Vector3> v, List<Vector3> n, List<int> t)
        {
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 p0 = v[t[i]], p1 = v[t[i + 1]], p2 = v[t[i + 2]];
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) < 0f)
                    (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            }
        }

        static Mesh Finish(string name, List<Vector3> v, List<Vector3> n, List<int> t)
        {
            FixWinding(v, n, t);
            var m = new Mesh { name = name };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// Smooth cone: base radius 0.5 at y=0 (closed), apex at y=1.
        public static Mesh ConeMesh
        {
            get
            {
                if (cone) return cone;
                const int seg = 28;
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg, am = (a0 + a1) * 0.5f;
                    Vector3 N(float a) => new Vector3(Mathf.Cos(a), 0.5f, Mathf.Sin(a)).normalized;
                    int b = v.Count;
                    v.Add(new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f)); n.Add(N(a0));
                    v.Add(Vector3.up); n.Add(N(am));
                    v.Add(new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f)); n.Add(N(a1));
                    t.Add(b); t.Add(b + 1); t.Add(b + 2);
                    v.Add(new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f)); n.Add(Vector3.down);
                    v.Add(new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f)); n.Add(Vector3.down);
                    v.Add(Vector3.zero); n.Add(Vector3.down);
                    t.Add(b + 3); t.Add(b + 4); t.Add(b + 5);
                }
                cone = Finish("SmoothCone", v, n, t);
                return cone;
            }
        }

        static readonly Dictionary<Vector4, Mesh> rounded = new Dictionary<Vector4, Mesh>();

        /// Box of the given size with rounded edges and corners (radius r), smooth normals.
        public static Mesh RoundedBox(Vector3 size, float r, int seg = 10)
        {
            var key = new Vector4(size.x, size.y, size.z, r);
            if (rounded.TryGetValue(key, out var cached)) return cached;
            Vector3 h = size * 0.5f;
            r = Mathf.Min(r, h.x, h.y, h.z);
            Vector3 inner = h - Vector3.one * r;
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var tris = new List<int>();
            Vector3[] faces = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var f in faces)
            {
                Vector3 u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 w = Vector3.Cross(f, u);
                int start = verts.Count;
                for (int i = 0; i <= seg; i++)
                    for (int j = 0; j <= seg; j++)
                    {
                        float a = Ease(i / (float)seg) * 2f - 1f, b = Ease(j / (float)seg) * 2f - 1f;
                        Vector3 p = Vector3.Scale(f + u * a + w * b, h);
                        Vector3 c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = p - c;
                        Vector3 nn = d.sqrMagnitude > 1e-10f ? d.normalized : f;
                        verts.Add(c + nn * r);
                        norms.Add(nn);
                    }
                for (int i = 0; i < seg; i++)
                    for (int j = 0; j < seg; j++)
                    {
                        int a0 = start + i * (seg + 1) + j, a1 = a0 + 1, b0 = a0 + seg + 1, b1 = b0 + 1;
                        tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                    }
            }
            var mesh = Finish("RoundedBox", verts, norms, tris);
            rounded[key] = mesh;
            return mesh;
        }

        static float Ease(float x) => 0.5f - 0.5f * Mathf.Cos(x * Mathf.PI);

        // ------------------------------------------------ turned & swept shapes

        static readonly Dictionary<string, Mesh> lathes = new Dictionary<string, Mesh>();

        /// Surface of revolution about local Y. prof = (radius, height) points from the bottom centre round to the top
        /// centre; repeat a point to make a sharp crease there. Cached per profile.
        public static Mesh LatheMesh(Vector2[] prof, int seg = 32)
        {
            var sb = new System.Text.StringBuilder(seg.ToString());
            foreach (var q in prof) sb.Append('|').Append(Mathf.RoundToInt(q.x * 20000f)).Append(',').Append(Mathf.RoundToInt(q.y * 20000f));
            string key = sb.ToString();
            if (lathes.TryGetValue(key, out var cached) && cached) return cached;
            int n = prof.Length;
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = i > 0 && (prof[i] - prof[i - 1]).sqrMagnitude > 1e-12f ? prof[i - 1] : prof[i];
                Vector2 next = i < n - 1 && (prof[i + 1] - prof[i]).sqrMagnitude > 1e-12f ? prof[i + 1] : prof[i];
                Vector2 tan = next - prev;
                if (tan.sqrMagnitude < 1e-12f) tan = Vector2.up;
                Vector2 n2 = new Vector2(tan.y, -tan.x).normalized;           // outwards for a bottom-to-top profile
                for (int k = 0; k <= seg; k++)
                {
                    float a = k * Mathf.PI * 2f / seg, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    v.Add(new Vector3(prof[i].x * c, prof[i].y, prof[i].x * sn));
                    nn.Add(new Vector3(n2.x * c, n2.y, n2.x * sn));
                }
            }
            for (int i = 0; i < n - 1; i++)
            {
                if ((prof[i + 1] - prof[i]).sqrMagnitude < 1e-12f) continue;     // crease twins
                for (int k = 0; k < seg; k++)
                {
                    int a = i * (seg + 1) + k, b = a + seg + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }
            var mesh = Finish("Lathe", v, nn, t);
            lathes[key] = mesh;
            return mesh;
        }

        /// A turned part (see LatheMesh), axis = local Y rotated by rot.
        public static GameObject Turn(Transform p, Material m, Vector3 pos, Vector2[] prof, Vector3 rot = default, float scale = 1f, int seg = 32) =>
            Art.MeshObject("Turn", p, LatheMesh(prof, seg), m, pos, Vector3.one * scale, Quaternion.Euler(rot));

        /// Adds a circular arc to a profile (centre c, radius r, from a0 to a1 degrees).
        public static void Arc(List<Vector2> l, Vector2 c, float r, float a0, float a1, int steps)
        {
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)steps) * Mathf.Deg2Rad;
                l.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
            }
        }

        /// Profile of a cylinder of radius r from y0 to y1 with rounded edges of radius b.
        public static Vector2[] SoftCylProfile(float r, float y0, float y1, float b)
        {
            b = Mathf.Max(0.0005f, Mathf.Min(b, r * 0.5f, (y1 - y0) * 0.5f));
            var l = new List<Vector2> { new Vector2(0f, y0) };
            Arc(l, new Vector2(r - b, y0 + b), b, -90f, 0f, 3);
            Arc(l, new Vector2(r - b, y1 - b), b, 0f, 90f, 3);
            l.Add(new Vector2(0f, y1));
            return l.ToArray();
        }

        /// Profile of a pressure tank: radius r, total height h, elliptic heads of height e, with a neck (radius nr, height nh).
        public static Vector2[] TankProfile(float r, float h, float e, float nr = 0f, float nh = 0f)
        {
            var l = new List<Vector2> { new Vector2(0f, 0f) };
            for (int i = 1; i <= 6; i++) { float a = (90f - i * 15f) * Mathf.Deg2Rad; l.Add(new Vector2(Mathf.Cos(a) * r, e - Mathf.Sin(a) * e)); }
            for (int i = 0; i <= 6; i++) { float a = i * 15f * Mathf.Deg2Rad; l.Add(new Vector2(Mathf.Cos(a) * r, h - e + Mathf.Sin(a) * e)); }
            if (nr > 0f)
            {
                l[l.Count - 1] = new Vector2(nr, h - e + Mathf.Sqrt(Mathf.Max(0f, 1f - nr * nr / (r * r))) * e);
                l.Add(new Vector2(nr, h - e + Mathf.Sqrt(Mathf.Max(0f, 1f - nr * nr / (r * r))) * e + nh));
                l.Add(new Vector2(nr * 1.25f, h - e + Mathf.Sqrt(Mathf.Max(0f, 1f - nr * nr / (r * r))) * e + nh));
                l.Add(new Vector2(nr * 1.25f, h - e + Mathf.Sqrt(Mathf.Max(0f, 1f - nr * nr / (r * r))) * e + nh * 1.35f));
                l.Add(new Vector2(0f, h - e + Mathf.Sqrt(Mathf.Max(0f, 1f - nr * nr / (r * r))) * e + nh * 1.35f));
            }
            else l.Add(new Vector2(0f, h));
            return l.ToArray();
        }

        /// Bevelled cylinder mesh (radius r, height h, centred), cached per size.
        static Mesh SoftCylMesh(float r, float h)
        {
            float b = Mathf.Min(r * 0.25f, h * 0.25f, 0.012f + r * 0.06f);
            int seg = Mathf.Clamp(Mathf.RoundToInt(14f + r * 60f), 14, 48);
            return LatheMesh(SoftCylProfile(r, -h * 0.5f, h * 0.5f, b), seg);
        }

        /// Tube swept along a path (centres c, radii r), `sides` around, parallel-transport frames, optional caps.
        /// Named "Sweep_<sides>_<rings>" (the editor clearance check rebuilds the path from it).
        public static Mesh SweepMesh(IList<Vector3> c, IList<float> r, int sides = 12, bool caps = true)
        {
            int m = c.Count;
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<int>();
            var T = new Vector3[m];
            for (int i = 0; i < m; i++)
            {
                Vector3 d = i == 0 ? c[1] - c[0] : i == m - 1 ? c[m - 1] - c[m - 2] : c[i + 1] - c[i - 1];
                T[i] = d.sqrMagnitude > 1e-12f ? d.normalized : (i > 0 ? T[i - 1] : Vector3.up);
            }
            Vector3 N = Vector3.Cross(T[0], Mathf.Abs(T[0].y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            for (int i = 0; i < m; i++)
            {
                if (i > 0)
                {
                    N = Vector3.ProjectOnPlane(Quaternion.FromToRotation(T[i - 1], T[i]) * N, T[i]);
                    N = N.sqrMagnitude > 1e-10f ? N.normalized : Vector3.Cross(T[i], Vector3.right).normalized;
                }
                Vector3 B = Vector3.Cross(T[i], N);
                int i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(m - 1, i + 1);
                float ds = (c[i1] - c[i0]).magnitude, dr = ds > 1e-6f ? (r[i1] - r[i0]) / ds : 0f;
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides;
                    Vector3 dir = N * Mathf.Cos(a) + B * Mathf.Sin(a);
                    v.Add(c[i] + dir * r[i]);
                    nn.Add((dir - T[i] * dr).normalized);
                }
            }
            for (int i = 0; i < m - 1; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * (sides + 1) + k, b = a + sides + 1;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            if (caps)
                for (int e = 0; e < 2; e++)
                {
                    int i = e == 0 ? 0 : m - 1;
                    if (r[i] < 1e-5f) continue;
                    Vector3 nrm = e == 0 ? -T[0] : T[m - 1];
                    int ctr = v.Count;
                    v.Add(c[i]); nn.Add(nrm);
                    int ring = v.Count;
                    for (int k = 0; k <= sides; k++) { v.Add(v[i * (sides + 1) + k]); nn.Add(nrm); }
                    for (int k = 0; k < sides; k++) t.AddRange(new[] { ctr, ring + k, ring + k + 1 });
                }
            return Finish("Sweep_" + sides + "_" + m, v, nn, t);
        }

        /// A swept tube through pts (local space of p), constant radius.
        public static GameObject Tube(Transform p, Material m, IList<Vector3> pts, float r, int sides = 0, bool caps = true)
        {
            var rr = new float[pts.Count];
            for (int i = 0; i < rr.Length; i++) rr[i] = r;
            return Tube(p, m, pts, rr, sides, caps);
        }

        /// A swept tube through pts with a radius per point (tapers, ribs).
        public static GameObject Tube(Transform p, Material m, IList<Vector3> pts, IList<float> r, int sides = 0, bool caps = true)
        {
            float rmax = 0f;
            foreach (var x in r) rmax = Mathf.Max(rmax, x);
            if (sides <= 0) sides = Mathf.Clamp(Mathf.RoundToInt(8f + rmax * 120f), 8, 20);
            return Art.MeshObject("Tube", p, SweepMesh(pts, r, sides, caps), m, Vector3.zero, Vector3.one);
        }

        /// Tapering limb / horn / spine along pts, from radius r0 to r1 (r1 = 0 makes a point).
        public static GameObject Taper(Transform p, Material m, IList<Vector3> pts, float r0, float r1, int sides = 0)
        {
            var rr = new float[pts.Count];
            float total = 0f;
            var acc = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) { total += (pts[i] - pts[i - 1]).magnitude; acc[i] = total; }
            for (int i = 0; i < rr.Length; i++) rr[i] = Mathf.Lerp(r0, r1, total > 0f ? acc[i] / total : 0f);
            return Tube(p, m, pts, rr, sides, true);
        }

        /// Path through the points with each corner rounded (bend radius `bend`): pipes with real elbows.
        public static List<Vector3> Bends(IList<Vector3> pts, float bend, int steps = 6)
        {
            var o = new List<Vector3> { pts[0] };
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i - 1], q = pts[i], b = pts[i + 1];
                Vector3 d0 = (q - a).normalized, d1 = (b - q).normalized;
                float ang = Vector3.Angle(d0, d1) * Mathf.Deg2Rad;
                if (ang < 0.02f) { o.Add(q); continue; }
                float tl = Mathf.Min(bend * Mathf.Tan(ang * 0.5f), (q - a).magnitude * 0.45f, (b - q).magnitude * 0.45f);
                Vector3 s0 = q - d0 * tl, e0 = q + d1 * tl;
                for (int k = 0; k <= steps; k++)
                {
                    float u = k / (float)steps;
                    o.Add((1 - u) * (1 - u) * s0 + 2 * (1 - u) * u * q + u * u * e0);
                }
            }
            o.Add(pts[pts.Count - 1]);
            return o;
        }

        /// Points along a cubic Bezier curve.
        public static List<Vector3> Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int n = 12)
        {
            var o = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, w = 1 - u;
                o.Add(w * w * w * a + 3 * w * w * u * b + 3 * w * u * u * c + u * u * u * d);
            }
            return o;
        }

        static readonly Dictionary<Vector4, Mesh> slabs = new Dictionary<Vector4, Mesh>();

        /// Flat slab: rounded rectangle (sx by sz, corner radius rc) extruded to height h, centred, square sides.
        public static Mesh SlabMesh(float sx, float sz, float rc, float h)
        {
            var key = new Vector4(sx, sz, rc, h);
            if (slabs.TryGetValue(key, out var cached) && cached) return cached;
            rc = Mathf.Clamp(rc, 0.001f, Mathf.Min(sx, sz) * 0.5f);
            var outline = new List<Vector2>(); var centres = new List<Vector2>();
            Vector2[] cs = { new Vector2(sx * 0.5f - rc, sz * 0.5f - rc), new Vector2(-sx * 0.5f + rc, sz * 0.5f - rc),
                             new Vector2(-sx * 0.5f + rc, -sz * 0.5f + rc), new Vector2(sx * 0.5f - rc, -sz * 0.5f + rc) };
            for (int q = 0; q < 4; q++)
                for (int k = 0; k <= 6; k++)
                {
                    float a = (q * 90f + k * 15f) * Mathf.Deg2Rad;
                    outline.Add(cs[q] + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rc);
                    centres.Add(cs[q]);
                }
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            int m = outline.Count;
            for (int i = 0; i < m; i++)
            {
                var o = outline[i];
                var nr = (o - centres[i]).normalized;
                v.Add(new Vector3(o.x, -h * 0.5f, o.y)); n.Add(new Vector3(nr.x, 0f, nr.y));
                v.Add(new Vector3(o.x, h * 0.5f, o.y)); n.Add(new Vector3(nr.x, 0f, nr.y));
            }
            for (int i = 0; i < m; i++)
            {
                int a = i * 2, b = ((i + 1) % m) * 2;
                t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                int ctr = v.Count;
                v.Add(new Vector3(0f, sgn * h * 0.5f, 0f)); n.Add(Vector3.up * sgn);
                for (int i = 0; i < m; i++) { v.Add(new Vector3(outline[i].x, sgn * h * 0.5f, outline[i].y)); n.Add(Vector3.up * sgn); }
                for (int i = 0; i < m; i++) t.AddRange(new[] { ctr, ctr + 1 + i, ctr + 1 + (i + 1) % m });
            }
            var mesh = Finish("Slab", v, n, t);
            slabs[key] = mesh;
            return mesh;
        }

        /// Rounded shell made of two parts split `splitY` above its bottom (PIP's belt line): a narrow groove with a dark
        /// gasket shows where they meet. Axis-aligned; lower and upper parts may differ in colour.
        public static void Shell(Transform p, Material lower, Material upper, Vector3 pos, Vector3 size, float r, float splitY, float groove = 0.014f)
        {
            r = Mathf.Min(r, size.x * 0.5f, size.z * 0.5f);
            float y0 = pos.y - size.y * 0.5f, y1 = pos.y + size.y * 0.5f, ys = y0 + splitY;
            float g = Mathf.Min(groove, r * 0.45f);
            float o = 2f * (r - Mathf.Sqrt(Mathf.Max(0f, 2f * r * g - g * g)));        // overlap that leaves a groove g deep
            float lTop = Mathf.Min(ys + o * 0.5f, y1 - 0.01f), uBot = Mathf.Max(ys - o * 0.5f, y0 + 0.01f);
            Box(p, lower, new Vector3(pos.x, (y0 + lTop) * 0.5f, pos.z), new Vector3(size.x, lTop - y0, size.z), Mathf.Min(r, (lTop - y0) * 0.5f));
            Box(p, upper, new Vector3(pos.x, (uBot + y1) * 0.5f, pos.z), new Vector3(size.x, y1 - uBot, size.z), Mathf.Min(r, (y1 - uBot) * 0.5f));
            Art.MeshObject("Gasket", p, SlabMesh(size.x - g * 1.4f, size.z - g * 1.4f, Mathf.Max(0.002f, r - g * 0.7f), g * 1.2f), Dark,
                new Vector3(pos.x, ys, pos.z), Vector3.one, Quaternion.identity);
        }

        static Material clearGlass;

        /// Window glass: the bubble shader toned down to a faint sheen.
        public static Material ClearGlass
        {
            get
            {
                if (clearGlass) return clearGlass;
                clearGlass = new Material(Art.A.bubbleMaterial) { name = "ClearGlass" };
                clearGlass.SetColor("_Tint", new Color(0.7f, 0.9f, 1f, 1f));
                clearGlass.SetFloat("_Intensity", 0.5f);
                return clearGlass;
            }
        }

        static Mesh nutMesh, washerMesh;
        static Mesh NutMesh => nutMesh ? nutMesh : (nutMesh = LatheMesh(new[] {
            new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f),
            new Vector2(0.4f, 0.42f), new Vector2(0.21f, 0.42f), new Vector2(0.21f, 0.42f), new Vector2(0.2f, 0.6f), new Vector2(0f, 0.63f) }, 6));
        static Mesh WasherMesh => washerMesh ? washerMesh : (washerMesh = LatheMesh(new[] {
            new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(0.68f, 0f), new Vector2(0.68f, 0.09f), new Vector2(0.68f, 0.09f), new Vector2(0f, 0.09f) }, 16));

        /// Hex nut on its washer with the bolt end showing; diameter d, axis = rot * up (pointing away from the surface).
        public static void Nut(Transform p, Vector3 pos, float d, Quaternion rot, Material m = null)
        {
            Art.MeshObject("Washer", p, WasherMesh, Shade, pos, Vector3.one * d, rot);
            Art.MeshObject("Nut", p, NutMesh, m ?? Bronze, pos + rot * Vector3.up * d * 0.09f, Vector3.one * d, rot);
        }

        // ----------------------------------------------------------- shapes

        public static GameObject Box(Transform p, Material m, Vector3 pos, Vector3 size, float r, Vector3 rot = default) =>
            Art.MeshObject("Box", p, RoundedBox(size, r), m, pos, Vector3.one, Quaternion.Euler(rot));

        public static GameObject Ball(Transform p, Material m, Vector3 pos, Vector3 size, Vector3 rot = default) =>
            Art.MeshObject("Ball", p, SphereMesh, m, pos, size, Quaternion.Euler(rot));

        public static GameObject Ball(Transform p, Material m, Vector3 pos, float d) => Ball(p, m, pos, Vector3.one * d);

        /// Cylinder of radius r and height h, centred on pos, along local Y (then rotated).
        public static GameObject Cyl(Transform p, Material m, Vector3 pos, float r, float h, Vector3 rot = default) =>
            Art.MeshObject("Cyl", p, SoftCylMesh(r, h), m, pos, Vector3.one, Quaternion.Euler(rot));

        /// Capsule ("pill") of radius r and total length h along local Y.
        public static GameObject Pill(Transform p, Material m, Vector3 pos, float r, float h, Vector3 rot = default) =>
            Art.MeshObject("Pill", p, CapsuleMesh, m, pos, new Vector3(2f * r, h * 0.5f, 2f * r), Quaternion.Euler(rot));

        /// Torus of outer radius R and tube thickness th, lying flat (axis = local Y) before rotation.
        public static GameObject Ring(Transform p, Material m, Vector3 pos, float R, float th, Vector3 rot = default)
        {
            float s = R / 0.62f;
            return Art.MeshObject("Ring", p, Art.Torus, m, pos, new Vector3(s, th / 0.24f, s), Quaternion.Euler(rot));
        }

        static readonly Dictionary<int, Mesh> hoops = new Dictionary<int, Mesh>();

        /// Thin round torus: centre-line radius R, tube radius `tube` (axis = local Y rotated by rot). Unlike Ring (a wide
        /// flat band), nothing of a hoop reaches inside R - tube, so it can turn round another part without touching it.
        public static GameObject Hoop(Transform p, Material m, Vector3 pos, float R, float tube, Vector3 rot = default)
        {
            int key = Mathf.Clamp(Mathf.RoundToInt(tube / R * 400f), 1, 200);
            if (!hoops.TryGetValue(key, out var mesh)) hoops[key] = mesh = HoopMesh(key / 400f);
            return Art.MeshObject("Hoop", p, mesh, m, pos, Vector3.one * R, Quaternion.Euler(rot));
        }

        /// Torus with centre-line radius 1 and tube radius k, smooth normals. Named "Hoop_<k>" (the editor checks read it).
        static Mesh HoopMesh(float k)
        {
            const int n = 48, m = 12;
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= m; j++)
                {
                    float a = i * Mathf.PI * 2f / n, b = j * Mathf.PI * 2f / m;
                    var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var nr = c * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(c + nr * k);
                    nn.Add(nr);
                }
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    int a = i * (m + 1) + j, b = a + m + 1;
                    t.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            return Finish("Hoop_" + k.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture), v, nn, t);
        }

        /// Smooth cone of base radius r and height h, base on pos, apex towards local +Y.
        public static GameObject Cone(Transform p, Material m, Vector3 pos, float r, float h, Vector3 rot = default) =>
            Art.MeshObject("Cone", p, ConeMesh, m, pos, new Vector3(2f * r, h, 2f * r), Quaternion.Euler(rot));

        /// Pipe of radius r from a to b (local space of p), with round joints at both ends.
        public static void Pipe(Transform p, Material m, Vector3 a, Vector3 b, float r, bool joints = true)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-8f) return;
            Art.MeshObject("Pipe", p, CylinderMesh, m, (a + b) * 0.5f, new Vector3(2f * r, d.magnitude * 0.5f, 2f * r),
                Quaternion.FromToRotation(Vector3.up, d));
            if (!joints) return;
            Ball(p, m, a, r * 2.5f);
            Ball(p, m, b, r * 2.5f);
        }

        /// Pipe through a list of points (elbows get joints).
        public static void Pipes(Transform p, Material m, float r, params Vector3[] pts)
        {
            if (pts.Length < 2) return;
            Tube(p, m, Bends(pts, r * 3f), r);
        }

        /// Ring of n bolts of diameter d around a circle (radius R, axis = local Y rotated by rot).
        public static void Bolts(Transform p, Vector3 centre, float R, int n, float d, Vector3 rot = default, Material m = null)
        {
            var q = Quaternion.Euler(rot);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Ball(p, m ?? Bronze, centre + q * new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R), d);
                Ball(p, Shade, centre + q * new Vector3(Mathf.Cos(a) * R, 0f, Mathf.Sin(a) * R), new Vector3(d * 1.3f, d * 0.45f, d * 1.3f), rot);
            }
        }

        /// Row of bolts from a to b.
        public static void BoltRow(Transform p, Vector3 a, Vector3 b, int n, float d, Material m = null)
        {
            for (int i = 0; i < n; i++)
            {
                var c = Vector3.Lerp(a, b, n == 1 ? 0.5f : i / (n - 1f));
                Ball(p, m ?? Bronze, c, d);
                Ball(p, Shade, c, d * 1.3f);
            }
        }

        /// Vent grille: dark recess with horizontal slats and corner screws. `size` is the face (x = width, y = height), facing -Z, rotated by rot.
        public static void Vent(Transform p, Vector3 pos, Vector2 size, int slats, Vector3 rot = default, Material frame = null)
        {
            var t = Node(p, "Vent", pos, rot);
            Box(t, frame ?? Shade, Vector3.zero, new Vector3(size.x + 0.04f * size.x + 0.02f, size.y + 0.02f + 0.04f * size.y, 0.03f), Mathf.Min(size.x, size.y) * 0.12f);
            Box(t, Visor, new Vector3(0f, 0f, -0.01f), new Vector3(size.x, size.y, 0.03f), Mathf.Min(size.x, size.y) * 0.08f);
            for (int i = 0; i < slats; i++)
            {
                float y = -size.y * 0.5f + size.y * (i + 0.5f) / slats;
                Box(t, frame ?? Shade, new Vector3(0f, y, -0.025f), new Vector3(size.x * 0.96f, size.y / slats * 0.35f, 0.02f), 0.004f, new Vector3(-25f, 0f, 0f));
            }
            float bd = Mathf.Clamp(Mathf.Min(size.x, size.y) * 0.09f, 0.008f, 0.05f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    Ball(t, Bronze, new Vector3(sx * (size.x * 0.5f + bd * 0.2f), sy * (size.y * 0.5f + bd * 0.2f), -0.018f), bd);
        }

        /// Round dial (white face, tick marks, orange needle, bronze rim and centre cap) facing -Z, rotated by rot.
        public static void Dial(Transform p, Vector3 pos, float d, Vector3 rot = default)
        {
            var t = Node(p, "Dial", pos, rot);
            Cyl(t, White, Vector3.zero, d * 0.5f, d * 0.12f, new Vector3(90f, 0f, 0f));
            Ring(t, Bronze, new Vector3(0f, 0f, -d * 0.04f), d * 0.52f, d * 0.12f, new Vector3(90f, 0f, 0f));
            for (int k = 0; k < 9; k++)
            {
                float a = (-120f + k * 30f) * Mathf.Deg2Rad;
                Box(t, k > 6 ? Orange : Dark, new Vector3(Mathf.Sin(a) * d * 0.37f, Mathf.Cos(a) * d * 0.37f, -d * 0.065f),
                    new Vector3(d * 0.035f, d * 0.1f, d * 0.01f), d * 0.01f, new Vector3(0f, 0f, -a * Mathf.Rad2Deg));
            }
            Box(t, Orange, new Vector3(d * 0.1f, d * 0.08f, -d * 0.075f), new Vector3(d * 0.06f, d * 0.36f, d * 0.02f), d * 0.02f, new Vector3(0f, 0f, -35f));
            Ball(t, Bronze, new Vector3(0f, 0f, -d * 0.08f), new Vector3(d * 0.12f, d * 0.12f, d * 0.05f));
        }

        /// Little signal lamp: bronze socket + glowing bulb in a wire cage, on top of pos (local +Y of rot).
        public static void Lamp(Transform p, Vector3 pos, float d, Material glow = null, Vector3 rot = default)
        {
            var t = Node(p, "Lamp", pos, rot);
            Cyl(t, Bronze, new Vector3(0f, d * 0.15f, 0f), d * 0.45f, d * 0.3f);
            Ring(t, Orange, new Vector3(0f, d * 0.3f, 0f), d * 0.46f, d * 0.1f);
            Ball(t, glow ?? Amber, new Vector3(0f, d * 0.45f, 0f), d * 0.7f);
            Ring(t, Bronze, new Vector3(0f, d * 0.45f, 0f), d * 0.42f, d * 0.05f, new Vector3(90f, 0f, 0f));
            Ring(t, Bronze, new Vector3(0f, d * 0.45f, 0f), d * 0.42f, d * 0.05f, new Vector3(90f, 90f, 0f));
            Ball(t, Bronze, new Vector3(0f, d * 0.86f, 0f), d * 0.14f);
        }

        /// Hand wheel (valve): bronze ring with a cross, axis along local Y rotated by rot.
        public static void HandWheel(Transform p, Vector3 pos, float R, Vector3 rot = default)
        {
            var t = Node(p, "Valve", pos, rot);
            Cyl(t, Bronze, new Vector3(0f, -R * 0.4f, 0f), R * 0.18f, R * 0.8f);
            Ring(t, Orange, Vector3.zero, R, R * 0.22f);
            Box(t, Orange, Vector3.zero, new Vector3(R * 1.8f, R * 0.12f, R * 0.14f), R * 0.05f);
            Box(t, Orange, Vector3.zero, new Vector3(R * 0.14f, R * 0.12f, R * 1.8f), R * 0.05f);
            Ball(t, Bronze, new Vector3(0f, R * 0.05f, 0f), new Vector3(R * 0.35f, R * 0.25f, R * 0.35f));
            for (int k = 0; k < 4; k++)
                Ball(t, Rubber, Quaternion.Euler(0f, 45f + k * 90f, 0f) * new Vector3(0f, 0f, R), R * 0.3f);
        }

        /// Ladder of n rungs from a (bottom) to b (top), rungs along local X, width w; brackets and end caps.
        public static void Ladder(Transform p, Vector3 a, Vector3 b, float w, int n)
        {
            Pipe(p, Bronze, a + Vector3.left * w * 0.5f, b + Vector3.left * w * 0.5f, 0.025f, false);
            Pipe(p, Bronze, a + Vector3.right * w * 0.5f, b + Vector3.right * w * 0.5f, 0.025f, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(p, Orange, b + Vector3.right * s * w * 0.5f, 0.07f);
                Ball(p, Orange, a + Vector3.right * s * w * 0.5f, 0.06f);
                Ring(p, Orange, Vector3.Lerp(a, b, 0.5f) + Vector3.right * s * w * 0.5f, 0.035f, 0.02f);
            }
            for (int i = 1; i < n; i++)
            {
                Vector3 c = Vector3.Lerp(a, b, i / (float)n);
                Pipe(p, Bronze, c + Vector3.left * w * 0.5f, c + Vector3.right * w * 0.5f, 0.018f, false);
                Ball(p, Bronze, c + Vector3.left * w * 0.5f, 0.05f);
                Ball(p, Bronze, c + Vector3.right * w * 0.5f, 0.05f);
            }
        }

        static Material screenHi, screenDim, red, green;
        static Material ScreenHi => screenHi ? screenHi : (screenHi = Art.Emissive(new Color(0.85f, 1f, 1f), new Color(2.6f, 3.2f, 3.2f)));
        static Material ScreenDim => screenDim ? screenDim : (screenDim = Art.Emissive(new Color(0.12f, 0.45f, 0.55f), new Color(0.15f, 0.8f, 1f)));
        static Material Red => red ? red : (red = Glow(new Color(1f, 0.25f, 0.2f), 2.6f));
        static Material Green => green ? green : (green = Glow(new Color(0.35f, 1f, 0.45f), 2.6f));

        /// A screen with a shaded bezel, corner screws and something on it (title bar, curve, gauges), facing -Z, rotated by rot.
        public static void Panel(Transform p, Vector3 pos, Vector2 size, Vector3 rot = default)
        {
            var t = Node(p, "Screen", pos, rot);
            float m = Mathf.Min(size.x, size.y);
            Box(t, Shade, Vector3.zero, new Vector3(size.x + 0.06f, size.y + 0.06f, 0.04f), m * 0.18f);
            Box(t, Screen, new Vector3(0f, 0f, -0.02f), new Vector3(size.x, size.y, 0.02f), m * 0.12f);
            float z = -0.032f;
            // title bar
            Box(t, ScreenDim, new Vector3(0f, size.y * 0.36f, z), new Vector3(size.x * 0.86f, size.y * 0.1f, 0.004f), size.y * 0.03f);
            Box(t, ScreenHi, new Vector3(-size.x * 0.28f, size.y * 0.36f, z - 0.002f), new Vector3(size.x * 0.22f, size.y * 0.05f, 0.004f), size.y * 0.02f);
            // curve
            int nPts = 6;
            Vector3 prev = default;
            for (int i = 0; i < nPts; i++)
            {
                float u = i / (nPts - 1f);
                var q = new Vector3(Mathf.Lerp(-size.x * 0.4f, size.x * 0.1f, u), -size.y * 0.05f + Mathf.Sin(u * 5.5f + pos.x * 3f) * size.y * 0.15f, z);
                if (i > 0) Pipe(t, ScreenHi, prev, q, m * 0.018f, false);
                prev = q;
            }
            // bar gauges
            for (int i = 0; i < 3; i++)
            {
                float hgt = size.y * (0.18f + 0.14f * ((i * 7 + (int)(pos.y * 10f)) % 3));
                Box(t, ScreenHi, new Vector3(size.x * (0.2f + i * 0.09f), -size.y * 0.3f + hgt * 0.5f, z), new Vector3(size.x * 0.05f, hgt, 0.004f), size.x * 0.01f);
            }
            Box(t, ScreenDim, new Vector3(0f, -size.y * 0.36f, z), new Vector3(size.x * 0.86f, size.y * 0.025f, 0.004f), 0.002f);
            float bd = Mathf.Clamp(m * 0.08f, 0.008f, 0.04f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    Ball(t, Bronze, new Vector3(sx * (size.x * 0.5f + 0.015f), sy * (size.y * 0.5f + 0.015f), -0.02f), bd);
        }

        // ---------------------------------------------------- more detail kit

        /// Ribbed flexible hose from a to b sagging by `sag` (local -Y), with bronze end fittings.
        public static void Hose(Transform p, Material m, float r, Vector3 a, Vector3 b, float sag, int n = 8)
        {
            // one corrugated tube along a sagging curve, hex fittings at both ends
            Vector3 c = (a + b) * 0.5f + Vector3.down * sag;
            float len = (b - a).magnitude + sag;
            int steps = Mathf.Clamp(Mathf.RoundToInt(len / (r * 0.9f)), 8, 160);
            var pts = new List<Vector3>(); var rad = new List<float>();
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps;
                pts.Add((1 - u) * (1 - u) * a + 2 * (1 - u) * u * c + u * u * b);
                rad.Add(i < 2 || i > steps - 2 ? r : r * (i % 2 == 0 ? 1.1f : 0.94f));
            }
            Tube(p, m, pts, rad);
            Vector3 da = (pts[1] - pts[0]).normalized, db = (pts[steps] - pts[steps - 1]).normalized;
            Cyl(p, Bronze, a + da * r * 1.2f, r * 1.3f, r * 2.4f, Quaternion.FromToRotation(Vector3.up, da).eulerAngles);
            Cyl(p, Bronze, b - db * r * 1.2f, r * 1.3f, r * 2.4f, Quaternion.FromToRotation(Vector3.up, db).eulerAngles);
            Art.MeshObject("Fitting", p, NutMesh, Bronze, a + da * r * 0.2f, new Vector3(r * 3.2f, r * 2.2f, r * 3.2f), Quaternion.FromToRotation(Vector3.up, da));
            Art.MeshObject("Fitting", p, NutMesh, Bronze, b - db * r * 0.2f, new Vector3(r * 3.2f, r * 2.2f, r * 3.2f), Quaternion.FromToRotation(Vector3.up, -db));
        }

        /// Pipe clamp: bronze collar around a pipe of radius r at pos (pipe axis = local Y rotated by rot) with a screw.
        public static void Clamp(Transform p, Vector3 pos, float r, Vector3 rot = default)
        {
            Ring(p, Bronze, pos, r * 1.25f, r * 0.55f, rot);
            Ball(p, Bronze, pos + Quaternion.Euler(rot) * Vector3.forward * r * 1.3f, r * 0.6f);
        }

        /// Flange: thick ring with a circle of bolts (axis = local Y rotated by rot).
        public static void Flange(Transform p, Vector3 pos, float R, Vector3 rot = default, Material m = null)
        {
            var q = Quaternion.Euler(rot);
            Ring(p, m ?? Bronze, pos, R, R * 0.3f, rot);
            int n = R > 0.2f ? 10 : 8;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Nut(p, pos + q * (new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * R * 0.86f + Vector3.up * R * 0.12f), R * 0.17f, q);
            }
        }

        /// Maintenance hatch facing -Z: inset door, frame, hinges, handle, corner screws, little warning stripe.
        public static void Hatch(Transform p, Vector3 pos, Vector2 size, Vector3 rot = default, Material door = null)
        {
            var t = Node(p, "Hatch", pos, rot);
            float m = Mathf.Min(size.x, size.y);
            Box(t, Shade, Vector3.zero, new Vector3(size.x + m * 0.12f, size.y + m * 0.12f, 0.03f), m * 0.12f);
            Box(t, door ?? White, new Vector3(0f, 0f, -0.012f), new Vector3(size.x, size.y, 0.03f), m * 0.1f);
            for (int s = -1; s <= 1; s += 2)
                Cyl(t, Bronze, new Vector3(-size.x * 0.5f - m * 0.03f, s * size.y * 0.3f, -0.02f), m * 0.045f, size.y * 0.2f);
            Pipes(t, Bronze, m * 0.025f, new Vector3(size.x * 0.33f, -size.y * 0.12f, -0.03f), new Vector3(size.x * 0.33f, -size.y * 0.12f, -0.03f - m * 0.1f),
                new Vector3(size.x * 0.33f, size.y * 0.12f, -0.03f - m * 0.1f), new Vector3(size.x * 0.33f, size.y * 0.12f, -0.03f));
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    Ball(t, Bronze, new Vector3(sx * size.x * 0.42f, sy * size.y * 0.42f, -0.028f), m * 0.06f);
        }

        /// Hazard stripes (orange / dark, slanted) facing -Z, framed by thin bronze trims.
        public static void Hazard(Transform p, Vector3 pos, Vector2 size, int n, Vector3 rot = default)
        {
            var t = Node(p, "Hazard", pos, rot);
            Box(t, Dark, Vector3.zero, new Vector3(size.x, size.y, 0.01f), Mathf.Min(size.x, size.y) * 0.1f);
            float w = size.x / (n * 2f + 1f);
            float len = (size.y * 0.92f - w * 0.57f) / 0.82f;
            for (int i = 0; i < n; i++)
            {
                float x = -size.x * 0.5f + w * (1.5f + i * 2f);
                Box(t, Orange, new Vector3(x, 0f, -0.006f), new Vector3(w, Mathf.Max(len, w), 0.008f), w * 0.15f, new Vector3(0f, 0f, 35f));
            }
            Box(t, Bronze, new Vector3(0f, size.y * 0.5f, -0.008f), new Vector3(size.x * 1.02f, size.y * 0.12f, 0.012f), size.y * 0.05f);
            Box(t, Bronze, new Vector3(0f, -size.y * 0.5f, -0.008f), new Vector3(size.x * 1.02f, size.y * 0.12f, 0.012f), size.y * 0.05f);
        }

        /// Keypad / button cluster facing -Z: rows x cols pushbuttons of mixed colours on a shaded plate.
        public static void Buttons(Transform p, Vector3 pos, int cols, int rows, float step, Vector3 rot = default)
        {
            var t = Node(p, "Buttons", pos, rot);
            Box(t, Shade, Vector3.zero, new Vector3(cols * step + step * 0.5f, rows * step + step * 0.5f, 0.025f), step * 0.25f);
            Material[] ms = { Orange, Green, White, Red, Bronze, Screen };
            for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                {
                    var c = new Vector3((x - (cols - 1) * 0.5f) * step, (y - (rows - 1) * 0.5f) * step, -0.015f);
                    Cyl(t, Dark, c, step * 0.36f, 0.01f, new Vector3(90f, 0f, 0f));
                    Ball(t, ms[(x * 3 + y * 5 + cols) % ms.Length], c + new Vector3(0f, 0f, -0.008f), new Vector3(step * 0.55f, step * 0.55f, step * 0.3f));
                }
        }

        /// Whip antenna on a bronze base: mast, two rings, glowing tip.
        public static void Antenna(Transform p, Vector3 pos, float h, Material tip = null)
        {
            Cyl(p, Bronze, pos + Vector3.up * h * 0.04f, h * 0.05f, h * 0.08f);
            Ball(p, Bronze, pos + Vector3.up * h * 0.09f, h * 0.07f);
            Pipe(p, Steel, pos + Vector3.up * h * 0.09f, pos + Vector3.up * h, h * 0.012f, false);
            Ring(p, Orange, pos + Vector3.up * h * 0.45f, h * 0.035f, h * 0.02f);
            Ring(p, Orange, pos + Vector3.up * h * 0.72f, h * 0.028f, h * 0.018f);
            Ball(p, tip ?? Red, pos + Vector3.up * h, h * 0.05f);
        }

        /// PIP / mission emblem facing -Z: white disc, orange ring, little bronze planet with its ring.
        public static void Emblem(Transform p, Vector3 pos, float d, Vector3 rot = default)
        {
            var t = Node(p, "Emblem", pos, rot);
            Cyl(t, White, Vector3.zero, d * 0.5f, d * 0.06f, new Vector3(90f, 0f, 0f));
            Ring(t, Orange, new Vector3(0f, 0f, -d * 0.02f), d * 0.5f, d * 0.1f, new Vector3(90f, 0f, 0f));
            Ball(t, Orange, new Vector3(0f, 0f, -d * 0.03f), new Vector3(d * 0.4f, d * 0.4f, d * 0.12f));
            Ring(t, Bronze, new Vector3(0f, 0f, -d * 0.05f), d * 0.32f, d * 0.05f, new Vector3(90f, 0f, 25f));
            Ball(t, White, new Vector3(d * 0.25f, d * 0.22f, -d * 0.04f), d * 0.08f);
        }

        /// Bronze name plate with two screws and engraved lines, facing -Z.
        public static void Plate(Transform p, Vector3 pos, Vector2 size, Vector3 rot = default)
        {
            var t = Node(p, "Plate", pos, rot);
            Box(t, Bronze, Vector3.zero, new Vector3(size.x, size.y, 0.015f), size.y * 0.2f);
            for (int s = -1; s <= 1; s += 2) Ball(t, Shade, new Vector3(s * size.x * 0.4f, 0f, -0.008f), size.y * 0.22f);
            Box(t, Dark, new Vector3(0f, size.y * 0.14f, -0.009f), new Vector3(size.x * 0.55f, size.y * 0.1f, 0.004f), 0.002f);
            Box(t, Dark, new Vector3(-size.x * 0.06f, -size.y * 0.14f, -0.009f), new Vector3(size.x * 0.43f, size.y * 0.08f, 0.004f), 0.002f);
        }

        /// Rubber foot pad with a bronze post, under pos.
        public static void Foot(Transform p, Vector3 pos, float r)
        {
            Cyl(p, Rubber, pos + Vector3.up * r * 0.25f, r, r * 0.5f);
            Cyl(p, Bronze, pos + Vector3.up * r * 0.75f, r * 0.55f, r * 0.6f);
            Ring(p, Orange, pos + Vector3.up * r * 0.55f, r * 0.62f, r * 0.2f);
        }

        /// Heat-sink fins: n thin plates along local X centred on pos, each `size` (rotated by rot).
        public static void Fins(Transform p, Vector3 pos, int n, Vector3 size, float step, Material m = null, Vector3 rot = default)
        {
            var t = Node(p, "Fins", pos, rot);
            for (int i = 0; i < n; i++)
                Box(t, m ?? Bronze, new Vector3((i - (n - 1) * 0.5f) * step, 0f, 0f), size, Mathf.Min(size.x, size.y, size.z) * 0.45f);
        }

        /// Coil spring along local Y from pos, radius R, height h, k turns.
        public static void Spring(Transform p, Material m, Vector3 pos, float R, float h, int k, float wire)
        {
            int n = k * 10;
            Vector3 prev = pos + new Vector3(R, 0f, 0f);
            for (int i = 1; i <= n; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                var q = pos + new Vector3(Mathf.Cos(a) * R, h * i / n, Mathf.Sin(a) * R);
                Pipe(p, m, prev, q, wire, false);
                Ball(p, m, q, wire * 2f);
                prev = q;
            }
        }

        /// Cable tray / conduit running along points (dark rubber with bronze clips).
        public static void Conduit(Transform p, float r, params Vector3[] pts)
        {
            Pipes(p, Rubber, r, pts);
            for (int i = 1; i < pts.Length; i++)
            {
                var d = pts[i] - pts[i - 1];
                int clips = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 0.35f));
                for (int k = 1; k <= clips; k++)
                    Hoop(p, Bronze, Vector3.Lerp(pts[i - 1], pts[i], k / (clips + 1f)), r * 1.15f, r * 0.3f, Quaternion.FromToRotation(Vector3.up, d).eulerAngles);
            }
        }


        // ------------------------------------------------- functional assemblies

        static Vector2 V(float r, float y) => new Vector2(r, y);

        /// Riveted pressure tank (turned) standing on pos: radius r, height h, optional neck of radius `neck` on top.
        public static void Tank(Transform p, Material m, Vector3 pos, float r, float h, float neck = 0f)
        {
            float e = Mathf.Min(r * 0.55f, h * 0.3f);
            Turn(p, m, pos, TankProfile(r, h, e, neck, neck > 0f ? r * 0.3f : 0f), default, 1f, Mathf.Clamp(Mathf.RoundToInt(20f + r * 40f), 20, 48));
            int n = Mathf.Clamp(Mathf.RoundToInt(r * 44f), 10, 36);
            float d = Mathf.Clamp(r * 0.075f, 0.016f, 0.05f);
            Bolts(p, pos + Vector3.up * e, r * 1.004f, n, d);
            Bolts(p, pos + Vector3.up * (h - e), r * 1.004f, n, d);
        }

        /// Valve on a pipe of radius r at pos: cast body round the pipe (axis `along`), hex bonnet, stem and hand wheel towards `stem`.
        public static void Valve(Transform p, Vector3 pos, float r, Vector3 along, Vector3 stem)
        {
            along.Normalize(); stem.Normalize();
            var qa = Quaternion.FromToRotation(Vector3.up, along);
            Turn(p, Bronze, pos - along * r * 1.7f, new[] { V(0f, 0f), V(r * 1.45f, 0f), V(r * 1.45f, 0f), V(r * 1.45f, r * 0.45f), V(r * 1.45f, r * 0.45f),
                V(r * 2f, r * 0.9f), V(r * 2.1f, r * 1.7f), V(r * 2f, r * 2.5f), V(r * 1.45f, r * 2.95f), V(r * 1.45f, r * 2.95f), V(r * 1.45f, r * 3.4f), V(0f, r * 3.4f) },
                qa.eulerAngles, 1f, 20);
            var qs = Quaternion.FromToRotation(Vector3.up, stem);
            Turn(p, Bronze, pos + stem * r * 1.5f, new[] { V(0f, 0f), V(r * 1.1f, 0f), V(r * 1.1f, 0f), V(r * 1.1f, r * 1.2f), V(r * 0.6f, r * 1.5f), V(r * 0.6f, r * 1.5f), V(0f, r * 1.5f) },
                qs.eulerAngles, 1f, 6);
            Cyl(p, Steel, pos + stem * r * 3.5f, r * 0.22f, r * 1.4f, qs.eulerAngles);
            HandWheel(p, pos + stem * r * 4.3f, r * 1.7f, qs.eulerAngles);
        }

        /// Level gauge beside a tank: glass tube on two fittings standing off the wall (towards `outward`), liquid up to `level`.
        public static void SightGlass(Transform p, Vector3 bottom, float h, float level, Material fluid, Vector3 outward, float standoff = 0.06f)
        {
            outward.Normalize();
            Vector3 b = bottom + outward * standoff, top = b + Vector3.up * h;
            Pipe(p, Bronze, bottom, b, 0.013f, false);
            Pipe(p, Bronze, bottom + Vector3.up * h, top, 0.013f, false);
            var cap = new[] { V(0f, 0f), V(0.026f, 0f), V(0.026f, 0f), V(0.026f, 0.05f), V(0.026f, 0.05f), V(0f, 0.05f) };
            Turn(p, Bronze, b - Vector3.up * 0.025f, cap, default, 1f, 6);
            Turn(p, Bronze, top - Vector3.up * 0.025f, cap, default, 1f, 6);
            float gl = h - 0.05f;
            Cyl(p, fluid, b + Vector3.up * (0.025f + gl * level * 0.5f), 0.011f, gl * level);
            Cyl(p, ClearGlass, b + Vector3.up * (h * 0.5f), 0.017f, gl);
        }

        /// Electric motor running from pos along `axis`: finned body, end bell, output shaft past the far end, terminal box towards `top`.
        public static void Motor(Transform p, Vector3 pos, float r, float len, Vector3 axis, Vector3 top, Material shell = null)
        {
            axis.Normalize();
            var l = new List<Vector2> { V(0f, 0f) };
            Arc(l, V(r * 0.7f, r * 0.3f), r * 0.3f, -90f, 0f, 3);
            float f0 = r * 0.35f, f1 = len - r * 0.45f;
            int fins = Mathf.Max(3, Mathf.RoundToInt((f1 - f0) / (r * 0.4f)));
            float step = (f1 - f0) / fins;
            for (int i = 0; i < fins; i++)
            {
                float y = f0 + i * step;
                l.Add(V(r, y)); l.Add(V(r * 1.12f, y + step * 0.15f)); l.Add(V(r * 1.12f, y + step * 0.55f)); l.Add(V(r, y + step * 0.7f));
            }
            l.Add(V(r, f1)); l.Add(V(r * 0.88f, len - r * 0.18f)); l.Add(V(r * 0.88f, len - r * 0.18f)); l.Add(V(r * 0.45f, len)); l.Add(V(0f, len));
            var q = Quaternion.FromToRotation(Vector3.up, axis);
            Turn(p, shell ?? White, pos, l.ToArray(), q.eulerAngles, 1f, Mathf.Clamp(Mathf.RoundToInt(16f + r * 90f), 16, 40));
            Cyl(p, Steel, pos + axis * (len + r * 0.2f), r * 0.2f, r * 0.45f, q.eulerAngles);
            top = Vector3.ProjectOnPlane(top, axis).normalized;
            Box(p, Orange, pos + axis * len * 0.45f + top * r * 1.12f, new Vector3(r * 0.75f, r * 0.45f, r * 0.85f), r * 0.12f, Quaternion.LookRotation(axis, top).eulerAngles);
        }

        /// Helical auger flight round local Y: radius ri to ro, from y0, rising `pitch` per turn for `turns` turns, thickness th.
        public static Mesh HelixMesh(float ri, float ro, float y0, float pitch, float turns, float th)
        {
            int n = Mathf.Max(12, Mathf.RoundToInt(turns * 40f));
            var v = new List<Vector3>(); var nn = new List<Vector3>(); var t = new List<int>();
            float total = turns * Mathf.PI * 2f;
            Vector3 P(float a, float rad, float dy) => new Vector3(Mathf.Cos(a) * rad, y0 + a / (Mathf.PI * 2f) * pitch + dy, Mathf.Sin(a) * rad);
            for (int side = 0; side < 2; side++)
            {
                float dy = side == 0 ? th * 0.5f : -th * 0.5f;
                int start = v.Count;
                for (int i = 0; i <= n; i++)
                {
                    float a = total * i / n;
                    var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var tang = new Vector3(-Mathf.Sin(a) * (ri + ro) * 0.5f, pitch / (Mathf.PI * 2f), Mathf.Cos(a) * (ri + ro) * 0.5f).normalized;
                    var nrm = Vector3.Cross(radial, tang).normalized;
                    if (nrm.y < 0f) nrm = -nrm;
                    if (side == 1) nrm = -nrm;
                    v.Add(P(a, ri, dy)); nn.Add(nrm);
                    v.Add(P(a, ro, dy)); nn.Add(nrm);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = start + i * 2, b = a + 2;
                    t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }
            int rim = v.Count;
            for (int i = 0; i <= n; i++)
            {
                float a = total * i / n;
                var radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(P(a, ro, th * 0.5f)); nn.Add(radial);
                v.Add(P(a, ro, -th * 0.5f)); nn.Add(radial);
            }
            for (int i = 0; i < n; i++)
            {
                int a = rim + i * 2, b = a + 2;
                t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
            }
            return Finish("Helix", v, nn, t);
        }

        /// Inspection window facing -Z (rotated by rot): dark recess, glass, bronze frame with screws. Returns the node:
        /// put what should be seen inside it at local z between -0.02 and -0.045.
        public static Transform Window(Transform p, Vector3 pos, Vector2 size, Vector3 rot = default)
        {
            var t = Node(p, "Window", pos, rot);
            float m = Mathf.Min(size.x, size.y), f = Mathf.Clamp(m * 0.09f, 0.015f, 0.04f);
            Box(t, Visor, new Vector3(0f, 0f, -0.005f), new Vector3(size.x, size.y, 0.03f), m * 0.06f);
            Box(t, ClearGlass, new Vector3(0f, 0f, -0.05f), new Vector3(size.x, size.y, 0.006f), m * 0.05f);
            Box(t, Bronze, new Vector3(0f, size.y * 0.5f + f * 0.5f, -0.035f), new Vector3(size.x + f * 2f, f, 0.05f), f * 0.3f);
            Box(t, Bronze, new Vector3(0f, -size.y * 0.5f - f * 0.5f, -0.035f), new Vector3(size.x + f * 2f, f, 0.05f), f * 0.3f);
            Box(t, Bronze, new Vector3(size.x * 0.5f + f * 0.5f, 0f, -0.035f), new Vector3(f, size.y, 0.05f), f * 0.3f);
            Box(t, Bronze, new Vector3(-size.x * 0.5f - f * 0.5f, 0f, -0.035f), new Vector3(f, size.y, 0.05f), f * 0.3f);
            for (int sx = -1; sx <= 1; sx += 2)
                for (int sy = -1; sy <= 1; sy += 2)
                    Ball(t, Shade, new Vector3(sx * (size.x * 0.5f + f * 0.5f), sy * (size.y * 0.5f + f * 0.5f), -0.062f), f * 0.6f);
            return t;
        }

        /// Caterpillar track along Z at x = cx: rubber links looping round two end wheels (radius wr, centres z = +-half),
        /// road wheels in between, bottom of the track on the ground.
        public static void Track(Transform p, float cx, float half, float wr, float width)
        {
            float cy = wr + 0.02f;
            float per = 4f * half + 2f * Mathf.PI * wr;
            int links = Mathf.RoundToInt(per / 0.075f);
            for (int i = 0; i < links; i++)
            {
                float s = i / (float)links * per;
                Vector3 pos; float ang;
                if (s < 2f * half) { pos = new Vector3(cx, cy - wr, -half + s); ang = 0f; }
                else if (s < 2f * half + Mathf.PI * wr) { float a = (s - 2f * half) / wr; pos = new Vector3(cx, cy - wr * Mathf.Cos(a), half + wr * Mathf.Sin(a)); ang = -a * Mathf.Rad2Deg; }
                else if (s < 4f * half + Mathf.PI * wr) { float u = s - 2f * half - Mathf.PI * wr; pos = new Vector3(cx, cy + wr, half - u); ang = 180f; }
                else { float a = (s - 4f * half - Mathf.PI * wr) / wr; pos = new Vector3(cx, cy + wr * Mathf.Cos(a), -half - wr * Mathf.Sin(a)); ang = 180f - a * Mathf.Rad2Deg; }
                Box(p, Rubber, pos, new Vector3(width, 0.035f, 0.062f), 0.012f, new Vector3(ang, 0f, 0f));
                Box(p, Dark, pos + Quaternion.Euler(ang, 0f, 0f) * new Vector3(0f, -0.02f, 0f), new Vector3(width * 0.9f, 0.012f, 0.02f), 0.005f, new Vector3(ang, 0f, 0f));
            }
            for (int e = -1; e <= 1; e += 2)
            {
                Cyl(p, Bronze, new Vector3(cx, cy, e * half), wr * 0.8f, width * 0.8f, new Vector3(0f, 0f, 90f));
                Cyl(p, Orange, new Vector3(cx + Mathf.Sign(cx) * width * 0.42f, cy, e * half), wr * 0.35f, 0.03f, new Vector3(0f, 0f, 90f));
            }
            for (int k = 1; k < 4; k++)
            {
                float z = -half + k * half * 0.5f;
                Cyl(p, Bronze, new Vector3(cx, cy - wr * 0.25f, z), wr * 0.62f, width * 0.7f, new Vector3(0f, 0f, 90f));
            }
        }

        // -------------------------------------------------------- colliders

        static Mesh colSphere, colCylinder;

        /// Low-poly UV sphere (radius 0.5) used as a convex collision hull for balls.
        static Mesh ColSphere
        {
            get
            {
                if (colSphere) return colSphere;
                var v = new List<Vector3>(); var t = new List<int>();
                const int seg = 12, rings = 8;
                for (int j = 0; j <= rings; j++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float ph = Mathf.PI * j / rings, th = Mathf.PI * 2f * i / seg;
                        v.Add(new Vector3(Mathf.Sin(ph) * Mathf.Cos(th), Mathf.Cos(ph), Mathf.Sin(ph) * Mathf.Sin(th)) * 0.5f);
                    }
                for (int j = 0; j < rings; j++)
                    for (int i = 0; i < seg; i++)
                    {
                        int a = j * (seg + 1) + i, b = a + seg + 1;
                        t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
                colSphere = new Mesh { name = "ColSphere" };
                colSphere.SetVertices(v); colSphere.SetTriangles(t, 0); colSphere.RecalculateBounds();
                return colSphere;
            }
        }

        /// Low-poly cylinder (radius 0.5, y -1..1 like the built-in one) used as a convex collision hull.
        static Mesh ColCylinder
        {
            get
            {
                if (colCylinder) return colCylinder;
                var v = new List<Vector3>(); var t = new List<int>();
                const int seg = 16;
                for (int i = 0; i < seg; i++)
                {
                    float a = Mathf.PI * 2f * i / seg;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, -1f, Mathf.Sin(a) * 0.5f));
                    v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 1f, Mathf.Sin(a) * 0.5f));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = i * 2, b = ((i + 1) % seg) * 2;
                    t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                    if (i > 0 && i < seg - 1) { t.AddRange(new[] { 0, b, a }); t.AddRange(new[] { 1, a + 1, b + 1 }); }
                }
                colCylinder = new Mesh { name = "ColCylinder" };
                colCylinder.SetVertices(v); colCylinder.SetTriangles(t, 0); colCylinder.RecalculateBounds();
                return colCylinder;
            }
        }

        /// Collider shaped like `mesh` on `go` (whose transform matches the visual part).
        static void AddShape(GameObject go, Mesh mesh)
        {
            if (mesh == CapsuleMesh)
            {
                var c = go.AddComponent<CapsuleCollider>();
                c.radius = 0.5f; c.height = 2f; c.direction = 1;
            }
            else if (mesh.name == "RoundedBox")
            {
                var c = go.AddComponent<BoxCollider>();
                c.center = mesh.bounds.center; c.size = mesh.bounds.size;
            }
            else
            {
                if (mesh.name.StartsWith("Sweep_") && mesh.isReadable)
                {
                    var exact = go.AddComponent<MeshCollider>();
                    exact.sharedMesh = mesh;
                    return;
                }
                var hull = mesh == SphereMesh ? ColSphere : mesh == CylinderMesh ? ColCylinder : mesh;
                if (!hull.isReadable)
                {
                    var b = go.AddComponent<BoxCollider>();
                    b.center = mesh.bounds.center; b.size = mesh.bounds.size;
                    return;
                }
                var c = go.AddComponent<MeshCollider>();
                c.sharedMesh = HullProxy(hull);
                c.convex = true;
            }
        }

        static readonly Dictionary<Mesh, Mesh> hullProxies = new Dictionary<Mesh, Mesh>();
        static Vector3[] hullDirs;

        /// PhysX convex hulls are capped at 256 polygons: a detailed lathe or hoop gives a "partial hull" warning and
        /// a hitch while cooking. A dense mesh is replaced by its extreme points in 120 directions (≤ 120 points,
        /// so ≤ 236 hull faces): the same outer shape, cooked in no time. Cached per mesh.
        static Mesh HullProxy(Mesh mesh)
        {
            if (mesh.vertexCount <= 120) return mesh;
            if (hullProxies.TryGetValue(mesh, out var proxy) && proxy) return proxy;
            if (hullDirs == null)
            {
                const int n = 120;
                hullDirs = new Vector3[n];
                float golden = Mathf.PI * (3f - Mathf.Sqrt(5f));
                for (int i = 0; i < n; i++)
                {
                    float y = 1f - 2f * (i + 0.5f) / n, r = Mathf.Sqrt(1f - y * y), a = golden * i;
                    hullDirs[i] = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                }
            }
            var src = mesh.vertices;
            var pick = new HashSet<int>();
            foreach (var d in hullDirs)
            {
                int best = 0; float bd = float.MinValue;
                for (int i = 0; i < src.Length; i++) { float p = Vector3.Dot(src[i], d); if (p > bd) { bd = p; best = i; } }
                pick.Add(best);
            }
            var pts = new List<Vector3>(pick.Count);
            foreach (int i in pick) pts.Add(src[i]);
            // a point cloud is enough for convex cooking: one degenerate triangle keeps the mesh valid
            var tris = new int[(pts.Count / 3) * 3];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            proxy = new Mesh { name = mesh.name + "_hull" };
            proxy.SetVertices(pts);
            proxy.SetTriangles(tris, 0);
            proxy.RecalculateBounds();
            hullProxies[mesh] = proxy;
            return proxy;
        }

        /// Tight collision for a hand-built machine: one collider per significant part (boxes for the rounded
        /// shells, capsules for pills, convex hulls for balls / cylinders / cones / rings), small details ignored,
        /// and a fixed cylinder around each moving part's swept volume (so nothing can be walked through,
        /// and moving parts never carry colliders).
        public static void AddColliders(Transform root, Transform spinner, Transform growth)
        {
            var parts = root.GetComponentsInChildren<MeshFilter>(true);
            foreach (var mf in parts)
            {
                var go = mf.gameObject;
                var mesh = mf.sharedMesh;
                if (go.transform == root || !mesh) continue;
                var mr = go.GetComponent<MeshRenderer>();
                if (!mr || mr.HasPropertyBlock() || mr.sharedMaterials.Length != 1) continue;   // beams, FX; sculpted meshes bring their own colliders
                if (spinner && go.transform.IsChildOf(spinner)) continue;
                Vector3 ls = go.transform.lossyScale, rs = root.lossyScale;
                Vector3 size = Vector3.Scale(mesh.bounds.size, new Vector3(Mathf.Abs(ls.x / rs.x), Mathf.Abs(ls.y / rs.y), Mathf.Abs(ls.z / rs.z)));
                float a = Mathf.Min(size.x, size.y, size.z), c = Mathf.Max(size.x, size.y, size.z), b = size.x + size.y + size.z - a - c;
                bool big = c >= 0.3f && b >= 0.12f && a >= 0.05f;
                bool longBar = c >= 0.6f && b >= 0.07f;
                if (!big && !longBar) continue;
                Transform holder = growth && go.transform.IsChildOf(growth) ? growth : root;
                var col = new GameObject("Col").transform;
                col.SetParent(holder, false);
                col.SetPositionAndRotation(go.transform.position, go.transform.rotation);
                Vector3 hs = holder.lossyScale;
                col.localScale = new Vector3(ls.x / hs.x, ls.y / hs.y, ls.z / hs.z);
                col.gameObject.layer = root.gameObject.layer;
                AddShape(col.gameObject, mesh);
            }
            if (spinner)
            {
                // swept volume of the moving part: a cylinder round its spin axis (local Y)
                var lb = ModelFit.LocalBounds(spinner, spinner);
                float rad = 0f;
                for (int i = 0; i < 4; i++)
                {
                    var q = new Vector2((i & 1) == 0 ? lb.min.x : lb.max.x, (i & 2) == 0 ? lb.min.z : lb.max.z);
                    rad = Mathf.Max(rad, q.magnitude);
                }
                var sweep = new GameObject("ColSweep").transform;
                sweep.SetParent(root, false);
                sweep.SetPositionAndRotation(spinner.TransformPoint(new Vector3(0f, lb.center.y, 0f)), spinner.rotation);
                Vector3 ss = spinner.lossyScale, hs = root.lossyScale;
                sweep.localScale = new Vector3(rad * 2f * ss.x / hs.x, Mathf.Max(0.02f, lb.size.y * 0.5f) * ss.y / hs.y, rad * 2f * ss.z / hs.z);
                sweep.gameObject.layer = root.gameObject.layer;
                var mc = sweep.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = ColCylinder;
                mc.convex = true;
            }
        }

        // ------------------------------------------------------------- bake

        /// Merges every plain mesh part under `root` into one mesh per material (huge win on object count),
        /// leaving moving parts (`keep`, merged on their own), particles, lights and property-blocked renderers alone.
        public static void Bake(Transform root, params Transform[] keep)
        {
            var groups = new Dictionary<Material, List<CombineInstance>>();
            var used = new List<GameObject>();
            var keepSet = new HashSet<Transform>();
            if (keep != null) foreach (var k in keep) if (k && k != root) keepSet.Add(k);
            Matrix4x4 inv = root.worldToLocalMatrix;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var go = mf.gameObject;
                if (go.transform == root || !mf.sharedMesh) continue;
                var mr = go.GetComponent<MeshRenderer>();
                if (!mr || mr.HasPropertyBlock() || mr.sharedMaterials.Length != 1 || go.GetComponents<Component>().Length != 3 || go.transform.childCount > 0) continue;
                bool inKeep = false;
                for (var a = go.transform.parent; a && a != root; a = a.parent) if (keepSet.Contains(a)) { inKeep = true; break; }
                if (inKeep) continue;
                var mat = mr.sharedMaterial;
                if (!mat) continue;
                if (!groups.TryGetValue(mat, out var list)) groups[mat] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = inv * go.transform.localToWorldMatrix });
                used.Add(go);
            }
            if (used.Count < 2) { foreach (var k in keepSet) Bake(k); return; }
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = "Baked_" + kv.Key.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                var g = new GameObject("Baked");
                g.layer = root.gameObject.layer;
                g.transform.SetParent(root, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                g.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
            foreach (var go in used) Object.DestroyImmediate(go);
            // drop the now-empty helper nodes
            var all = root.GetComponentsInChildren<Transform>(true);
            for (int i = all.Length - 1; i >= 0; i--)
            {
                var tr = all[i];
                if (tr && tr != root && !keepSet.Contains(tr) && tr.childCount == 0 && tr.GetComponents<Component>().Length == 1)
                    Object.DestroyImmediate(tr.gameObject);
            }
            foreach (var k in keepSet) if (k) Bake(k);
        }

        static Transform Node(Transform p, string name, Vector3 pos, Vector3 rot = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(p, false);
            t.localPosition = pos;
            t.localRotation = Quaternion.Euler(rot);
            return t;
        }

        // ============================================================ TOOLS
        // Frame: forward = +Z, up = +Y, origin roughly at the top of the grip (same as the old view models).

        /// Pistol grip with finger ridges and a trigger, under the body at (0, y, z).
        static void Grip(Transform t, Material m, float y, float z, Material trigger = null)
        {
            var g = Node(t, "Grip", new Vector3(0f, y, z), new Vector3(-15f, 0f, 0f));
            Box(g, m, new Vector3(0f, -0.07f, 0f), new Vector3(0.07f, 0.17f, 0.085f), 0.03f);
            for (int i = 0; i < 3; i++) Box(g, Rubber, new Vector3(0f, -0.04f - i * 0.04f, 0.04f), new Vector3(0.072f, 0.016f, 0.02f), 0.007f);
            Box(g, Bronze, new Vector3(0f, -0.155f, 0f), new Vector3(0.075f, 0.02f, 0.09f), 0.01f);
            for (int s = -1; s <= 1; s += 2)
            {
                Ball(g, Bronze, new Vector3(s * 0.035f, -0.03f, -0.02f), 0.012f);
                Ball(g, Bronze, new Vector3(s * 0.035f, -0.12f, -0.02f), 0.012f);
                Box(g, Shade, new Vector3(s * 0.034f, -0.075f, -0.02f), new Vector3(0.006f, 0.06f, 0.03f), 0.003f);
            }
            Ring(g, Bronze, new Vector3(0f, -0.17f, -0.03f), 0.014f, 0.006f, new Vector3(0f, 0f, 90f));
            // trigger + guard
            Box(t, trigger ?? Orange, new Vector3(0f, y - 0.035f, z + 0.065f), new Vector3(0.02f, 0.05f, 0.025f), 0.009f, new Vector3(15f, 0f, 0f));
            Pipes(t, Bronze, 0.008f, new Vector3(0f, y, z + 0.02f), new Vector3(0f, y - 0.08f, z + 0.04f), new Vector3(0f, y - 0.07f, z + 0.11f), new Vector3(0f, y, z + 0.12f));
        }

        /// Builds the hand-held tool; `tip` receives the muzzle / nozzle point in the parent's local space.
        public static bool Tool(string key, Transform t, out Vector3 tip)
        {
            tip = new Vector3(0f, 0f, 0.3f);
            if (!Replaces(key)) return false;
            if (SculptTool(key, t, out tip)) return true;
            switch (key)
            {
                case "tool_bubblewand":
                {
                    // v1 "giant bubble wand": white mission-issue stick, orange grip, bronze ring holding a soap film
                    const float ringR = 0.13f, ringY = 0.2f;
                    Pill(t, Orange, new Vector3(0f, -0.24f, 0f), 0.034f, 0.17f);
                    for (int i = 0; i < 4; i++) Ring(t, Rubber, new Vector3(0f, -0.29f + i * 0.035f, 0f), 0.036f, 0.011f);
                    Ball(t, Bronze, new Vector3(0f, -0.33f, 0f), 0.06f);
                    Ring(t, Bronze, new Vector3(0f, -0.36f, 0f), 0.024f, 0.009f, new Vector3(0f, 0f, 90f));      // wrist loop
                    Cyl(t, White, new Vector3(0f, -0.03f, 0f), 0.02f, 0.27f);
                    foreach (float y in new[] { -0.15f, -0.02f, 0.08f }) Ring(t, Bronze, new Vector3(0f, y, 0f), 0.024f, 0.011f);
                    Turn(t, Bronze, new Vector3(0f, ringY - ringR - 0.03f, 0f), SoftCylProfile(0.03f, 0f, 0.035f, 0.008f), default, 1f, 16);
                    // the ring, an orange inner lip, bolts, and the soap film
                    Hoop(t, Bronze, new Vector3(0f, ringY, 0f), ringR, 0.015f, new Vector3(90f, 0f, 0f));
                    Hoop(t, Orange, new Vector3(0f, ringY, 0f), ringR - 0.016f, 0.006f, new Vector3(90f, 0f, 0f));
                    Bolts(t, new Vector3(0f, ringY, 0f), ringR, 8, 0.013f, new Vector3(90f, 0f, 0f), Orange);
                    Ball(t, Glass, new Vector3(0f, ringY, 0f), new Vector3(ringR * 1.8f, ringR * 1.8f, 0.004f));
                    // little soap vial clipped on the stick, emblem on the grip
                    Pill(t, Glass, new Vector3(0.035f, -0.06f, 0f), 0.014f, 0.08f);
                    Ring(t, Bronze, new Vector3(0.035f, -0.06f, 0f), 0.016f, 0.006f);
                    Emblem(t, new Vector3(0f, -0.22f, -0.036f), 0.03f);
                    tip = new Vector3(0f, ringY, 0.03f);
                    return true;
                }
                case "tool_icepick":
                {
                    var k = Node(t, "Pick", new Vector3(0f, -0.04f, 0f), new Vector3(20f, 0f, 0f));
                    Pill(k, Orange, new Vector3(0f, -0.2f, 0f), 0.03f, 0.18f);
                    for (int i = 0; i < 4; i++) Ring(k, Rubber, new Vector3(0f, -0.25f + i * 0.035f, 0f), 0.032f, 0.012f);
                    Ball(k, Bronze, new Vector3(0f, -0.3f, 0f), 0.055f);
                    Ring(k, Bronze, new Vector3(0f, -0.33f, 0f), 0.025f, 0.01f, new Vector3(0f, 0f, 90f));    // wrist loop
                    Cyl(k, White, new Vector3(0f, 0.0f, 0f), 0.022f, 0.34f);
                    Ring(k, Bronze, new Vector3(0f, -0.1f, 0f), 0.026f, 0.012f);
                    Ring(k, Bronze, new Vector3(0f, 0.13f, 0f), 0.026f, 0.012f);
                    Box(k, Bronze, new Vector3(0f, 0.19f, 0f), new Vector3(0.055f, 0.08f, 0.11f), 0.022f);
                    Box(k, Orange, new Vector3(0f, 0.19f, 0f), new Vector3(0.058f, 0.02f, 0.114f), 0.008f);
                    BoltRow(k, new Vector3(0.029f, 0.21f, -0.03f), new Vector3(0.029f, 0.21f, 0.03f), 2, 0.012f);
                    BoltRow(k, new Vector3(-0.029f, 0.21f, -0.03f), new Vector3(-0.029f, 0.21f, 0.03f), 2, 0.012f);
                    Cone(k, Steel, new Vector3(0f, 0.19f, 0.04f), 0.026f, 0.21f, new Vector3(100f, 0f, 0f));
                    Box(k, Steel, new Vector3(0f, 0.18f, -0.1f), new Vector3(0.05f, 0.022f, 0.11f), 0.01f, new Vector3(-12f, 0f, 0f));
                    // head: lamp, emblem, plate, pick collar, adze teeth; shaft stripes and little ice-sensor screen
                    Lamp(k, new Vector3(0f, 0.23f, 0f), 0.03f);
                    Emblem(k, new Vector3(0.029f, 0.19f, 0.015f), 0.035f, new Vector3(0f, -90f, 0f));
                    Plate(k, new Vector3(-0.029f, 0.19f, 0.015f), new Vector2(0.05f, 0.016f), new Vector3(0f, 90f, 0f));
                    Ring(k, Orange, new Vector3(0f, 0.188f, 0.06f), 0.03f, 0.012f, new Vector3(100f, 0f, 0f));
                    for (int i = -1; i <= 1; i++) Cone(k, Steel, new Vector3(i * 0.016f, 0.169f, -0.15f), 0.008f, 0.025f, new Vector3(-102f, 0f, 0f));
                    foreach (float ry in new[] { -0.02f, 0.05f }) Ring(k, Orange, new Vector3(0f, ry, 0f), 0.024f, 0.01f);
                    Box(k, Shade, new Vector3(0f, 0.015f, 0.021f), new Vector3(0.03f, 0.05f, 0.008f), 0.004f);
                    Box(k, Screen, new Vector3(0f, 0.015f, 0.025f), new Vector3(0.022f, 0.04f, 0.004f), 0.003f);
                    Ball(k, Green, new Vector3(0f, 0.045f, 0.024f), 0.008f);
                    tip = new Vector3(0f, 0.12f, 0.25f);
                    return true;
                }
                case "tool_laser":
                {
                    Box(t, White, Vector3.zero, new Vector3(0.13f, 0.14f, 0.3f), 0.05f);
                    Box(t, Orange, Vector3.zero, new Vector3(0.136f, 0.05f, 0.2f), 0.02f);
                    Box(t, Bronze, new Vector3(0f, 0f, -0.15f), new Vector3(0.11f, 0.11f, 0.03f), 0.03f);          // rear cap
                    Cyl(t, Bronze, new Vector3(0f, 0.01f, 0.2f), 0.05f, 0.12f, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 4; i++) Ring(t, Orange, new Vector3(0f, 0.01f, 0.165f + i * 0.025f), 0.058f, 0.016f, new Vector3(90f, 0f, 0f));
                    Ring(t, Bronze, new Vector3(0f, 0.01f, 0.265f), 0.06f, 0.024f, new Vector3(90f, 0f, 0f));
                    Cyl(t, Glow(new Color(1f, 0.3f, 0.2f), 3f), new Vector3(0f, 0.01f, 0.262f), 0.035f, 0.006f, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 4; i++) Box(t, Bronze, new Vector3(0f, 0.075f, -0.09f + i * 0.045f), new Vector3(0.09f, 0.03f, 0.016f), 0.007f);   // heat fins
                    Box(t, White, new Vector3(0f, 0.09f, 0.08f), new Vector3(0.03f, 0.03f, 0.08f), 0.012f);     // sight
                    Ball(t, Lens, new Vector3(0f, 0.09f, 0.12f), new Vector3(0.022f, 0.022f, 0.01f));
                    Panel(t, new Vector3(0.068f, 0.035f, -0.06f), new Vector2(0.06f, 0.035f), new Vector3(0f, -90f, 0f));
                    BoltRow(t, new Vector3(0.068f, -0.045f, -0.11f), new Vector3(0.068f, -0.045f, 0.1f), 4, 0.01f);
                    Grip(t, Orange, -0.06f, -0.07f);
                    // battery under the barrel with its lead, charge lamps, glowing coils, muzzle bolts
                    Pill(t, Orange, new Vector3(0f, -0.09f, 0.08f), 0.028f, 0.15f, new Vector3(90f, 0f, 0f));
                    foreach (float bz in new[] { 0.03f, 0.13f }) Ring(t, Bronze, new Vector3(0f, -0.09f, bz), 0.03f, 0.01f, new Vector3(90f, 0f, 0f));
                    Box(t, Bronze, new Vector3(0f, -0.068f, 0.08f), new Vector3(0.03f, 0.02f, 0.06f), 0.008f);
                    Hose(t, Rubber, 0.006f, new Vector3(0f, -0.09f, 0.155f), new Vector3(0f, -0.035f, 0.17f), 0.015f, 4);
                    for (int i = 0; i < 3; i++) Ring(t, Glow(new Color(1f, 0.35f, 0.25f), 2.5f), new Vector3(0f, 0.01f, 0.1775f + i * 0.025f), 0.051f, 0.008f, new Vector3(90f, 0f, 0f));
                    Bolts(t, new Vector3(0f, 0.01f, 0.27f), 0.06f, 6, 0.009f, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 3; i++) Ball(t, i == 2 ? Amber : Green, new Vector3(-0.03f + i * 0.03f, 0.07f, -0.13f), 0.012f);
                    Emblem(t, new Vector3(-0.067f, 0.02f, 0.0f), 0.05f, new Vector3(0f, 90f, 0f));
                    Vent(t, new Vector3(-0.067f, -0.03f, -0.08f), new Vector2(0.06f, 0.025f), 3, new Vector3(0f, 90f, 0f));
                    Buttons(t, new Vector3(0.068f, -0.03f, 0.06f), 3, 1, 0.018f, new Vector3(0f, -90f, 0f));
                    Hose(t, Rubber, 0.005f, new Vector3(0.03f, -0.03f, -0.155f), new Vector3(0.02f, -0.19f, -0.115f), 0.03f, 5);
                    tip = new Vector3(0f, 0.01f, 0.28f);
                    return true;
                }
                case "tool_vacuum":
                {
                    Pill(t, White, new Vector3(0f, 0f, 0.12f), 0.1f, 0.5f, new Vector3(90f, 0f, 0f));
                    Ring(t, Orange, new Vector3(0f, 0f, 0.0f), 0.105f, 0.04f, new Vector3(90f, 0f, 0f));
                    Ring(t, Orange, new Vector3(0f, 0f, 0.22f), 0.105f, 0.04f, new Vector3(90f, 0f, 0f));
                    Vent(t, new Vector3(0.1f, 0f, 0.11f), new Vector2(0.12f, 0.07f), 4, new Vector3(0f, -90f, 0f));
                    Cyl(t, Bronze, new Vector3(0f, 0f, 0.38f), 0.085f, 0.06f, new Vector3(90f, 0f, 0f));
                    Cone(t, Bronze, new Vector3(0f, 0f, 0.52f), 0.17f, 0.16f, new Vector3(-90f, 0f, 0f));
                    Ring(t, Orange, new Vector3(0f, 0f, 0.52f), 0.172f, 0.05f, new Vector3(90f, 0f, 0f));
                    Cyl(t, Visor, new Vector3(0f, 0f, 0.51f), 0.145f, 0.01f, new Vector3(90f, 0f, 0f));
                    Bolts(t, new Vector3(0f, 0f, 0.53f), 0.172f, 8, 0.016f, new Vector3(90f, 0f, 0f));
                    // CO2 tank on top, clamped to the tube, with a hose into the nozzle
                    Pill(t, White, new Vector3(0f, 0.15f, -0.04f), 0.055f, 0.22f, new Vector3(90f, 0f, 0f));
                    Box(t, Bronze, new Vector3(0f, 0.095f, -0.04f), new Vector3(0.05f, 0.05f, 0.06f), 0.015f);
                    Ring(t, Orange, new Vector3(0f, 0.15f, -0.04f), 0.058f, 0.018f, new Vector3(90f, 0f, 0f));
                    Pipes(t, Rubber, 0.012f, new Vector3(0f, 0.15f, 0.06f), new Vector3(0f, 0.17f, 0.2f), new Vector3(0f, 0.09f, 0.36f));
                    Panel(t, new Vector3(0f, 0.2f, -0.06f), new Vector2(0.04f, 0.05f), new Vector3(-90f, 0f, 0f));
                    Box(t, Bronze, new Vector3(0f, 0f, -0.14f), new Vector3(0.12f, 0.12f, 0.04f), 0.04f);
                    Grip(t, Orange, -0.06f, -0.06f);
                    // intake grille, tank gauge facing the player, clamps on the hose, emblem, keys, cooling fins
                    for (int k = 0; k < 3; k++) Box(t, Bronze, new Vector3(0f, 0f, 0.516f), new Vector3(0.28f, 0.012f, 0.01f), 0.005f, new Vector3(0f, 0f, k * 60f));
                    Ball(t, Orange, new Vector3(0f, 0f, 0.52f), new Vector3(0.04f, 0.04f, 0.02f));
                    Dial(t, new Vector3(0f, 0.15f, -0.152f), 0.05f);
                    Clamp(t, new Vector3(0f, 0.163f, 0.13f), 0.012f, new Vector3(90f, 0f, 0f));
                    Clamp(t, new Vector3(0f, 0.13f, 0.28f), 0.012f, new Vector3(120f, 0f, 0f));
                    Emblem(t, new Vector3(-0.1f, 0f, 0.12f), 0.06f, new Vector3(0f, 90f, 0f));
                    Buttons(t, new Vector3(0.1f, 0f, 0.24f), 2, 1, 0.022f, new Vector3(0f, -90f, 0f));
                    Fins(t, new Vector3(0f, -0.098f, 0.15f), 4, new Vector3(0.006f, 0.025f, 0.08f), 0.02f);
                    Lamp(t, new Vector3(0.05f, 0.08f, 0.3f), 0.025f, Green, new Vector3(0f, 0f, -30f));
                    tip = new Vector3(0f, 0f, 0.55f);
                    return true;
                }
                case "tool_seedgun":
                {
                    Box(t, Orange, Vector3.zero, new Vector3(0.12f, 0.13f, 0.28f), 0.05f);
                    Box(t, White, new Vector3(0f, -0.03f, 0f), new Vector3(0.124f, 0.035f, 0.26f), 0.015f);
                    Box(t, Bronze, new Vector3(0f, 0f, -0.14f), new Vector3(0.1f, 0.1f, 0.03f), 0.03f);
                    Cyl(t, Bronze, new Vector3(0f, 0.02f, 0.2f), 0.045f, 0.14f, new Vector3(90f, 0f, 0f));
                    Ring(t, White, new Vector3(0f, 0.02f, 0.15f), 0.05f, 0.02f, new Vector3(90f, 0f, 0f));
                    Ring(t, White, new Vector3(0f, 0.02f, 0.27f), 0.052f, 0.026f, new Vector3(90f, 0f, 0f));
                    Cyl(t, Visor, new Vector3(0f, 0.02f, 0.272f), 0.032f, 0.01f, new Vector3(90f, 0f, 0f));
                    // seed capsule magazine on top: bronze cradle + glowing capsule + end caps
                    Box(t, Bronze, new Vector3(0f, 0.075f, -0.02f), new Vector3(0.06f, 0.03f, 0.16f), 0.012f);
                    Pill(t, Glow(new Color(1f, 0.55f, 0.2f), 2.2f), new Vector3(0f, 0.11f, -0.02f), 0.035f, 0.17f, new Vector3(90f, 0f, 0f));
                    Ring(t, Bronze, new Vector3(0f, 0.11f, -0.07f), 0.038f, 0.014f, new Vector3(90f, 0f, 0f));
                    Ring(t, Bronze, new Vector3(0f, 0.11f, 0.03f), 0.038f, 0.014f, new Vector3(90f, 0f, 0f));
                    Dial(t, new Vector3(0.062f, 0.025f, -0.06f), 0.04f, new Vector3(0f, -90f, 0f));
                    BoltRow(t, new Vector3(-0.062f, 0.04f, -0.1f), new Vector3(-0.062f, 0.04f, 0.1f), 4, 0.01f);
                    Grip(t, White, -0.06f, -0.07f);
                    // seed counter, feed hose, front sight, emblem, keys, leaf badge, muzzle bolts
                    Box(t, Shade, new Vector3(-0.062f, 0.005f, 0.06f), new Vector3(0.006f, 0.045f, 0.07f), 0.003f);
                    Box(t, Screen, new Vector3(-0.065f, 0.005f, 0.06f), new Vector3(0.004f, 0.032f, 0.055f), 0.003f);
                    for (int i = 0; i < 3; i++) Box(t, ScreenHi, new Vector3(-0.067f, 0.005f, 0.04f + i * 0.02f), new Vector3(0.002f, 0.016f, 0.01f), 0.002f);
                    Hose(t, Rubber, 0.007f, new Vector3(0f, 0.11f, 0.068f), new Vector3(0f, 0.058f, 0.17f), 0.01f, 4);
                    Box(t, Bronze, new Vector3(0f, 0.075f, 0.25f), new Vector3(0.01f, 0.025f, 0.015f), 0.004f);
                    Emblem(t, new Vector3(0.062f, 0.0f, 0.07f), 0.045f, new Vector3(0f, -90f, 0f));
                    Buttons(t, new Vector3(0.062f, -0.03f, -0.1f), 3, 1, 0.016f, new Vector3(0f, -90f, 0f));
                    var leafM = Matte(new Color(0.35f, 0.7f, 0.35f), 0.5f);
                    Ball(t, leafM, new Vector3(-0.062f, 0.0f, -0.06f), new Vector3(0.008f, 0.022f, 0.045f), new Vector3(30f, 0f, 0f));
                    Ball(t, leafM, new Vector3(-0.062f, -0.012f, -0.035f), new Vector3(0.008f, 0.016f, 0.03f), new Vector3(-20f, 0f, 0f));
                    Bolts(t, new Vector3(0f, 0.02f, 0.272f), 0.05f, 6, 0.008f, new Vector3(90f, 0f, 0f));
                    tip = new Vector3(0f, 0.02f, 0.3f);
                    return true;
                }
            }
            return false;
        }

        /// Hover drone: white round body, orange arms, white rotor pods with guards, camera eye, landing skids.
        public static bool Drone(Transform t, List<Transform> rotors)
        {
            if (!Replaces("tool_drone")) return false;
            Ball(t, White, Vector3.zero, new Vector3(0.62f, 0.4f, 0.62f));
            Ring(t, Orange, Vector3.zero, 0.32f, 0.06f);
            Ball(t, Shade, new Vector3(0f, -0.14f, 0f), new Vector3(0.34f, 0.14f, 0.34f));
            Lamp(t, new Vector3(0f, 0.18f, 0f), 0.06f);
            Pipe(t, Bronze, new Vector3(0.08f, 0.17f, -0.1f), new Vector3(0.1f, 0.33f, -0.14f), 0.008f);
            // camera eye
            Ball(t, White, new Vector3(0f, -0.03f, 0.24f), new Vector3(0.22f, 0.22f, 0.14f));
            Ball(t, Lens, new Vector3(0f, -0.03f, 0.3f), new Vector3(0.15f, 0.15f, 0.06f));
            Ring(t, Orange, new Vector3(0f, -0.03f, 0.31f), 0.1f, 0.035f, new Vector3(90f, 0f, 0f));
            Ball(t, Art.Emissive(Color.white, new Color(2f, 2f, 2f)), new Vector3(-0.025f, 0f, 0.33f), 0.025f);
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                Vector3 dir = q * Vector3.forward;
                Pipe(t, Orange, dir * 0.25f, dir * 0.58f, 0.04f, false);
                Cyl(t, White, dir * 0.6f + Vector3.up * 0.0f, 0.075f, 0.16f);
                Ring(t, Orange, dir * 0.6f + Vector3.up * 0.075f, 0.08f, 0.03f);
                Ring(t, Shade, dir * 0.6f + Vector3.up * 0.1f, 0.24f, 0.025f);           // rotor guard
                for (int s = 0; s < 3; s++)
                    Pipe(t, Shade, dir * 0.6f + Vector3.up * 0.06f, dir * 0.6f + (Quaternion.Euler(0f, s * 120f, 0f) * dir) * 0.23f + Vector3.up * 0.1f, 0.008f, false);
                var rotor = Node(t, "Rotor", dir * 0.6f + Vector3.up * 0.128f);
                Box(rotor, Bronze, Vector3.zero, new Vector3(0.38f, 0.012f, 0.05f), 0.006f);
                Ball(rotor, Bronze, Vector3.zero, new Vector3(0.05f, 0.03f, 0.05f));
                rotors.Add(rotor);
                Pipe(t, Bronze, dir * 0.6f + Vector3.down * 0.08f, dir * 0.62f + Vector3.down * 0.22f, 0.015f);   // skid leg
            }
            // nav lights, emblem, panel seams, arm bolts, cargo claw, side vents
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                Vector3 dir = q * Vector3.forward;
                Ball(t, i < 2 ? Green : Red, dir * 0.6f + Vector3.down * 0.09f, 0.05f);
                BoltRow(t, dir * 0.3f + Vector3.up * 0.04f, dir * 0.52f + Vector3.up * 0.04f, 3, 0.022f);
                float va = i * 90f;
                Vent(t, At(0.29f, va, -0.02f), new Vector2(0.1f, 0.05f), 2, Face(va));
            }
            Emblem(t, new Vector3(0f, 0.18f, -0.15f), 0.1f, new Vector3(65f, 0f, 0f));
            Ring(t, Shade, new Vector3(0f, 0.08f, 0f), 0.287f, 0.015f);
            Ring(t, Shade, new Vector3(0f, -0.08f, 0f), 0.287f, 0.015f);
            Cyl(t, Bronze, new Vector3(0f, -0.2f, 0f), 0.04f, 0.06f);
            for (int k = 0; k < 3; k++)
            {
                var q = Quaternion.Euler(0f, k * 120f, 0f);
                Pipes(t, Bronze, 0.01f, new Vector3(0f, -0.22f, 0f), q * new Vector3(0f, -0.27f, 0.06f), q * new Vector3(0f, -0.33f, 0.03f));
                Ball(t, Orange, q * new Vector3(0f, -0.335f, 0.03f), 0.025f);
            }
            return true;
        }

        // ========================================================= MACHINES
        // Origin on the ground, front = -Z.

        public static bool Machine(ItemDef def, Transform t, out Transform spinner, out Transform growth, out float h, out float r)
        {
            bool ok = BuildMachine(def, t, out spinner, out growth, out h, out r);
            if (ok)
            {
                AddColliders(t, spinner, growth);
                Bake(t, spinner, growth);
                // living films and bubbles (leaves, a turbine's soap film) come after: no colliders, never merged
                foreach (var a in t.GetComponentsInChildren<IAfterBake>(true)) a.AfterBake();
            }
            return ok;
        }

        /// Editor checks only: the machine as built, before colliders and mesh merging.
        public static bool MachineRaw(ItemDef def, Transform t, out Transform spinner) => BuildMachine(def, t, out spinner, out _, out _, out _);

        /// Point on a vertical cylinder of radius R at angle deg (0 = front / -Z, clockwise seen from above) and height y.
        static Vector3 At(float R, float deg, float y) => new Vector3(Mathf.Sin(deg * Mathf.Deg2Rad) * R, y, -Mathf.Cos(deg * Mathf.Deg2Rad) * R);
        /// Rotation making a "-Z facing" detail face outwards at angle deg.
        static Vector3 Face(float deg, float tilt = 0f) => new Vector3(tilt, -deg, 0f);

        static bool BuildMachine(ItemDef def, Transform t, out Transform spinner, out Transform growth, out float h, out float r)
        {
            spinner = null; growth = null; h = 2f; r = 1f;
            if (!Replaces("machine_" + def.id)) return false;
            if (def.id == "steam") return SculptSteam(t, out spinner, out h, out r);
            if (def.id == "tree") return SculptBubbleTree(t, out growth, out h, out r);                  // (ToyBubbles.cs)
            if (def.id == "sprout") return SculptBubbleSprout(t, out growth, out h, out r);
            if (def.id == BubbleTurbine.Id) return SculptBubbleTurbine(t, out spinner, out h, out r);
            if (BuildNetworkPart(def.id, t, out h, out r)) return true;      // relays, tanks, stations (ToyNetwork.cs)
            if (def.id == "nitrate_furnace") return NitrateFurnace(t, out spinner, out h, out r);       // (ToyFurnace.cs)
            if (def.id == "lunar_rover") { LunarRoverModel(t, out _, out _, out _, out _); h = 1.85f; r = 1.3f; return true; }   // (ToyRover.cs)
            switch (def.id)
            {
                case "algae":
                {
                    // photobioreactor: algae culture in a domed tub under grow lights; CO2 in through the filter, O2 collected at the crown
                    var o2 = Matte(new Color(0.35f, 0.75f, 0.95f), 0.5f);
                    Turn(t, White, Vector3.zero, new[] { V(0f, 0f), V(1f, 0f), V(1f, 0f), V(1f, 0.18f), V(0.95f, 0.25f), V(0.95f, 0.25f), V(0f, 0.25f) }, default, 1f, 56);
                    Hoop(t, Orange, new Vector3(0f, 0.2f, 0f), 0.985f, 0.025f);
                    Bolts(t, new Vector3(0f, 0.1f, 0f), 1.0f, 16, 0.05f);
                    Turn(t, Bronze, new Vector3(0f, 0.25f, 0f), new[] { V(0f, 0f), V(0.5f, 0f), V(0.5f, 0f), V(0.5f, 0.05f), V(0.36f, 0.12f), V(0.3f, 0.24f), V(0.3f, 0.38f), V(0.42f, 0.46f), V(0.42f, 0.46f), V(0f, 0.46f) }, default, 1f, 40);
                    // tub: rounded bowl, straight wall, rolled lip; the culture inside
                    Turn(t, White, new Vector3(0f, 0.63f, 0f), new[] { V(0f, 0f), V(0.5f, 0.01f), V(0.8f, 0.06f), V(0.92f, 0.14f), V(0.95f, 0.24f), V(0.95f, 0.5f),
                        V(0.98f, 0.53f), V(0.98f, 0.56f), V(0.95f, 0.585f), V(0.92f, 0.585f), V(0.9f, 0.56f), V(0.9f, 0.535f), V(0.9f, 0.535f), V(0f, 0.535f) }, default, 1f, 56);
                    Cyl(t, Glow(new Color(0.3f, 0.85f, 0.35f), 1.1f), new Vector3(0f, 1.17f, 0f), 0.9f, 0.02f);
                    var algae = Matte(new Color(0.25f, 0.62f, 0.3f), 0.5f);
                    var rnd = new System.Random(3);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = (float)rnd.NextDouble() * 6.28f, rr = 0.15f + (float)rnd.NextDouble() * 0.65f;
                        Ball(t, algae, new Vector3(Mathf.Cos(a) * rr, 1.185f, Mathf.Sin(a) * rr), new Vector3(0.14f, 0.04f, 0.14f) * (0.7f + (float)rnd.NextDouble() * 0.6f));
                    }
                    Ball(t, Glass, new Vector3(0f, 1.2f, 0f), new Vector3(1.8f, 0.9f, 1.8f));
                    SoapFilm.Plume("Bubbles", t, new Vector3(0f, 1.2f, 0f), new Color(0.7f, 1f, 0.8f, 0.6f), 8f, 0.07f, 0.6f, 2f, -0.03f);
                    // dome ribs meeting at the crown fitting; grow-light ring hung under them
                    for (int i = 0; i < 4; i++)
                    {
                        var pts = new Vector3[9];
                        for (int k = 0; k < 9; k++) { float ph = k / 8f * Mathf.PI * 0.5f; pts[k] = At(0.91f * Mathf.Cos(ph), i * 90f + 45f, 1.2f + 0.455f * Mathf.Sin(ph)); }
                        Tube(t, Bronze, pts, 0.018f);
                    }
                    Turn(t, Bronze, new Vector3(0f, 1.6f, 0f), new[] { V(0f, 0f), V(0.13f, 0f), V(0.13f, 0f), V(0.13f, 0.04f), V(0.07f, 0.09f), V(0.055f, 0.2f), V(0.08f, 0.22f), V(0.08f, 0.26f), V(0f, 0.26f) }, default, 1f, 24);
                    Hoop(t, Bronze, new Vector3(0f, 1.42f, 0f), 0.55f, 0.018f);
                    for (int i = 0; i < 4; i++) Pipe(t, Bronze, At(0.55f, i * 90f + 45f, 1.42f), At(0.55f, i * 90f + 45f, 1.57f), 0.01f, false);
                    var growLight = Glow(new Color(1f, 0.55f, 0.95f), 2.2f);
                    for (int i = 0; i < 8; i++) Box(t, growLight, At(0.55f, i * 45f, 1.395f), new Vector3(0.16f, 0.022f, 0.035f), 0.01f, Face(i * 45f));
                    // O2 off-take: crown to pump, valve, O2 colour band
                    Pipes(t, Bronze, 0.035f, new Vector3(0f, 1.84f, 0f), new Vector3(0f, 1.95f, 0f), new Vector3(1.2f, 1.95f, 0f), new Vector3(1.2f, 0.94f, 0f));
                    Valve(t, new Vector3(1.2f, 1.5f, 0f), 0.035f, Vector3.up, Vector3.back);
                    Cyl(t, o2, new Vector3(1.2f, 1.15f, 0f), 0.042f, 0.07f);
                    // circulation pump: two-tone shell, console, cooling vent, service hatch, CO2 filter canister
                    Box(t, Dark, new Vector3(1.2f, 0.13f, 0f), new Vector3(0.46f, 0.26f, 0.46f), 0.06f);
                    for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Foot(t, new Vector3(1.2f + sx * 0.25f, 0f, sz * 0.25f), 0.07f);
                    Shell(t, Orange, White, new Vector3(1.2f, 0.6f, 0f), new Vector3(0.5f, 0.7f, 0.5f), 0.12f, 0.14f);
                    Panel(t, new Vector3(1.2f, 0.74f, -0.255f), new Vector2(0.24f, 0.16f));
                    Buttons(t, new Vector3(1.2f, 0.52f, -0.255f), 3, 2, 0.06f);
                    Vent(t, new Vector3(1.455f, 0.64f, 0f), new Vector2(0.3f, 0.25f), 4, new Vector3(0f, -90f, 0f));
                    Hatch(t, new Vector3(1.2f, 0.64f, 0.255f), new Vector2(0.3f, 0.36f), new Vector3(0f, 180f, 0f));
                    Lamp(t, new Vector3(1.33f, 0.95f, 0.13f), 0.1f);
                    Turn(t, White, new Vector3(1.62f, 0f, 0.32f), new[] { V(0f, 0f), V(0.11f, 0f), V(0.11f, 0f), V(0.11f, 0.06f), V(0.1f, 0.07f), V(0.1f, 0.1f), V(0.11f, 0.11f), V(0.11f, 0.15f),
                        V(0.1f, 0.16f), V(0.1f, 0.19f), V(0.11f, 0.2f), V(0.11f, 0.24f), V(0.1f, 0.25f), V(0.1f, 0.38f), V(0.06f, 0.42f), V(0f, 0.42f) }, default, 1f, 28);
                    Cyl(t, Visor, new Vector3(1.62f, 0.41f, 0.32f), 0.07f, 0.02f);
                    Pipes(t, Bronze, 0.03f, new Vector3(1.62f, 0.3f, 0.32f), new Vector3(1.52f, 0.3f, 0.32f), new Vector3(1.44f, 0.3f, 0.14f));
                    // the pump sends the culture round: hose into the tub wall, return pipe from the tub foot
                    Hose(t, Rubber, 0.035f, new Vector3(0.96f, 0.62f, 0.12f), new Vector3(0.9f, 0.98f, 0.3f), 0.18f);
                    Pipes(t, Bronze, 0.04f, new Vector3(0.96f, 0.4f, -0.12f), new Vector3(0.3f, 0.4f, -0.12f));
                    // struts holding the tub
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 45f + i * 90f;
                        Pipe(t, Bronze, At(0.78f, a, 0.25f), At(0.62f, a, 0.7f), 0.045f);
                        Box(t, Bronze, At(0.8f, a, 0.265f), new Vector3(0.14f, 0.03f, 0.14f), 0.012f, Face(a));
                    }
                    // tub: portholes onto the culture, pressure dial, plate, emblem
                    foreach (float a in new[] { -60f, 60f, 120f, 180f, 240f })
                    {
                        Ring(t, Bronze, At(0.955f, a, 0.97f), 0.08f, 0.035f, Face(a, 90f));
                        Ball(t, Glow(new Color(0.35f, 0.9f, 0.4f), 1.6f), At(0.95f, a, 0.97f), new Vector3(0.12f, 0.12f, 0.05f), Face(a));
                    }
                    Plate(t, At(0.96f, 0f, 0.92f), new Vector2(0.34f, 0.1f), Face(0f));
                    Emblem(t, At(0.96f, -28f, 0.95f), 0.2f, Face(-28f));
                    Dial(t, At(0.96f, 28f, 0.95f), 0.17f, Face(28f));
                    h = 1.95f; r = 1.1f;
                    return true;
                }
                case "bacteria":
                {
                    // three stirred bioreactor vats round a control column: heating jackets, stirrer motors, gas off-takes to the column
                    Turn(t, White, Vector3.zero, new[] { V(0f, 0f), V(1.15f, 0f), V(1.15f, 0f), V(1.15f, 0.18f), V(1.1f, 0.25f), V(1.1f, 0.25f), V(0f, 0.25f) }, default, 1f, 56);
                    Hoop(t, Orange, new Vector3(0f, 0.2f, 0f), 1.135f, 0.025f);
                    Bolts(t, new Vector3(0f, 0.1f, 0f), 1.15f, 18, 0.05f);
                    Turn(t, White, new Vector3(0f, 0.25f, 0f), new[] { V(0f, 0f), V(0.34f, 0f), V(0.34f, 0f), V(0.34f, 0.06f), V(0.26f, 0.14f), V(0.24f, 0.2f), V(0.24f, 1.5f),
                        V(0.27f, 1.53f), V(0.27f, 1.6f), V(0.2f, 1.66f), V(0f, 1.68f) }, default, 1f, 32);
                    foreach (float ry in new[] { 0.5f, 1.3f }) Hoop(t, Orange, new Vector3(0f, ry, 0f), 0.245f, 0.02f);
                    Panel(t, new Vector3(0f, 1.05f, -0.245f), new Vector2(0.2f, 0.26f));
                    Dial(t, new Vector3(0f, 0.72f, -0.245f), 0.14f);
                    Buttons(t, new Vector3(0f, 1.42f, -0.245f), 3, 2, 0.055f);
                    Hatch(t, new Vector3(0f, 1.0f, 0.245f), new Vector2(0.24f, 0.4f), new Vector3(0f, 180f, 0f));
                    Lamp(t, new Vector3(0f, 1.92f, 0f), 0.12f);
                    Plate(t, At(1.105f, 0f, 0.13f), new Vector2(0.3f, 0.09f), Face(0f));
                    SoapFilm.Plume("Gas", t, new Vector3(0, 2.0f, 0), new Color(0.85f, 0.95f, 0.85f, 0.35f), 4f, 0.35f, 0.4f, 3f, -0.02f);
                    var culture = Glow(new Color(0.45f, 0.95f, 0.6f), 1.6f);
                    var colonyBlob = Matte(new Color(0.75f, 1f, 0.75f), 0.6f);
                    var brnd = new System.Random(11);
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = (90f + i * 120f) * Mathf.Deg2Rad;
                        var p = new Vector3(Mathf.Cos(ang) * 0.66f, 0f, Mathf.Sin(ang) * 0.66f);
                        float outDeg = Mathf.Atan2(p.x, -p.z) * Mathf.Rad2Deg;
                        Vector3 inward = -p.normalized;
                        // foot, glass vessel with the culture and its colonies, heating coil, tie rods, domed lid
                        Turn(t, White, p + Vector3.up * 0.25f, new[] { V(0f, 0f), V(0.34f, 0f), V(0.34f, 0f), V(0.34f, 0.16f), V(0.31f, 0.2f), V(0.31f, 0.2f), V(0f, 0.2f) }, default, 1f, 36);
                        Hoop(t, Orange, p + Vector3.up * 0.4f, 0.34f, 0.02f);
                        Cyl(t, culture, p + Vector3.up * 1.0f, 0.25f, 1.1f);
                        Cyl(t, ClearGlass, p + Vector3.up * 1.0f, 0.3f, 1.16f);
                        for (int k = 0; k < 7; k++)
                        {
                            float a = (float)brnd.NextDouble() * 6.28f;
                            Ball(t, colonyBlob, p + new Vector3(Mathf.Cos(a) * 0.255f, 0.55f + (float)brnd.NextDouble() * 0.9f, Mathf.Sin(a) * 0.255f), 0.05f + (float)brnd.NextDouble() * 0.04f);
                        }
                        var coil = new List<Vector3>();
                        for (int k = 0; k <= 96; k++) { float a = k / 96f * Mathf.PI * 8f; coil.Add(p + new Vector3(Mathf.Cos(a) * 0.318f, 0.5f + k / 96f * 1.0f, Mathf.Sin(a) * 0.318f)); }
                        Tube(t, Bronze, coil, 0.012f, 8);
                        for (int k = 0; k < 2; k++)
                        {
                            float b = k * Mathf.PI + 0.4f;
                            Pipe(t, Bronze, p + new Vector3(Mathf.Cos(b) * 0.348f, 0.42f, Mathf.Sin(b) * 0.348f), p + new Vector3(Mathf.Cos(b) * 0.348f, 1.6f, Mathf.Sin(b) * 0.348f), 0.014f, false);
                        }
                        Turn(t, White, p + Vector3.up * 1.56f, new[] { V(0f, 0f), V(0.34f, 0f), V(0.34f, 0f), V(0.34f, 0.08f), V(0.3f, 0.14f), V(0.2f, 0.24f), V(0.08f, 0.28f), V(0f, 0.285f) }, default, 1f, 36);
                        Hoop(t, Orange, p + Vector3.up * 1.6f, 0.345f, 0.02f);
                        Bolts(t, p + Vector3.up * 1.615f, 0.34f, 12, 0.03f);
                        Motor(t, p + Vector3.up * 1.82f, 0.075f, 0.2f, Vector3.up, inward);
                        Dial(t, p + At(0.345f, outDeg, 0.35f), 0.12f, Face(outDeg));
                        Pipes(t, Bronze, 0.014f, p + At(0.3f, outDeg + 40f, 0.62f), p + At(0.42f, outDeg + 40f, 0.62f), p + At(0.42f, outDeg + 40f, 0.55f));
                        // gas off-take: lid -> up -> over to the column head, with a valve
                        Vector3 g0 = p + inward * 0.17f + Vector3.up * 1.79f, g1 = p + inward * 0.17f + Vector3.up * 2.03f;
                        Vector3 g2 = p.normalized * 0.1f + Vector3.up * 2.03f, g3 = p.normalized * 0.1f + Vector3.up * 1.9f;
                        Pipes(t, Bronze, 0.028f, g0, g1, g2, g3);
                        Valve(t, Vector3.Lerp(g1, g2, 0.45f), 0.028f, g2 - g1, Vector3.up);
                        // feed line from the column foot into the vat foot
                        Hose(t, Rubber, 0.03f, p * 0.6f + Vector3.up * 0.33f, p * 0.36f + Vector3.up * 0.42f, 0.05f);
                    }
                    h = 2.1f; r = 1.15f;
                    return true;
                }
                case "electrolyser":
                {
                    // ice in through the hopper, split in the cell stack (visible through the window): H2 to the big tank, O2 to the small one (2:1)
                    var o2 = Matte(new Color(0.35f, 0.75f, 0.95f), 0.5f);
                    for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Foot(t, new Vector3(sx * 0.6f, 0f, sz * 0.4f), 0.1f);
                    Box(t, Dark, new Vector3(0f, 0.105f, 0f), new Vector3(1.36f, 0.05f, 0.96f), 0.02f);
                    Shell(t, Orange, White, new Vector3(0f, 0.65f, 0f), new Vector3(1.5f, 1.1f, 1.1f), 0.22f, 0.26f);
                    var win = Window(t, new Vector3(-0.25f, 0.74f, -0.551f), new Vector2(0.5f, 0.3f));
                    for (int k = 0; k < 11; k++)
                        Box(win, k % 2 == 0 ? Bronze : Steel, new Vector3(-0.225f + k * 0.045f, -0.005f, -0.028f), new Vector3(0.016f, 0.25f, 0.02f), 0.006f);
                    var bub = Matte(new Color(0.9f, 0.97f, 1f), 0.9f);
                    var wr = new System.Random(5);
                    for (int k = 0; k < 16; k++)
                        Ball(win, bub, new Vector3(-0.22f + (float)wr.NextDouble() * 0.44f, -0.12f + (float)wr.NextDouble() * 0.24f, -0.04f), 0.012f + (float)wr.NextDouble() * 0.012f);
                    Vent(t, new Vector3(-0.25f, 0.45f, -0.555f), new Vector2(0.5f, 0.1f), 3);
                    Panel(t, new Vector3(0.32f, 0.86f, -0.555f), new Vector2(0.26f, 0.15f));
                    Plate(t, new Vector3(0.32f, 0.71f, -0.555f), new Vector2(0.26f, 0.06f));
                    Dial(t, new Vector3(0.27f, 0.56f, -0.555f), 0.14f);
                    Buttons(t, new Vector3(0.47f, 0.56f, -0.555f), 1, 3, 0.055f);
                    Vent(t, new Vector3(0.755f, 0.62f, 0f), new Vector2(0.56f, 0.34f), 5, new Vector3(0f, -90f, 0f));
                    Emblem(t, new Vector3(0.755f, 0.92f, 0f), 0.14f, new Vector3(0f, -90f, 0f));
                    Hatch(t, new Vector3(-0.755f, 0.68f, 0f), new Vector2(0.56f, 0.5f), new Vector3(0f, 90f, 0f));
                    // H2 tank (orange band) and O2 tank (blue band) on saddles, each with its gauge and outlet valve
                    Box(t, Bronze, new Vector3(-0.36f, 1.2f, -0.12f), new Vector3(0.4f, 0.06f, 0.3f), 0.02f);
                    Box(t, Bronze, new Vector3(0.4f, 1.2f, -0.12f), new Vector3(0.3f, 0.06f, 0.24f), 0.02f);
                    Tank(t, White, new Vector3(-0.36f, 1.15f, -0.12f), 0.26f, 0.92f, 0.06f);
                    Tank(t, White, new Vector3(0.4f, 1.15f, -0.12f), 0.19f, 0.66f, 0.05f);
                    Cyl(t, Orange, new Vector3(-0.36f, 1.62f, -0.12f), 0.264f, 0.07f);
                    Cyl(t, o2, new Vector3(0.4f, 1.48f, -0.12f), 0.194f, 0.06f);
                    Dial(t, new Vector3(-0.36f, 1.45f, -0.383f), 0.12f);
                    Dial(t, new Vector3(0.4f, 1.36f, -0.313f), 0.1f);
                    Pipes(t, Bronze, 0.03f, new Vector3(-0.36f, 2.12f, -0.12f), new Vector3(-0.36f, 2.26f, -0.12f), new Vector3(-0.36f, 2.26f, 0.64f), new Vector3(-0.36f, 0.95f, 0.64f), new Vector3(-0.36f, 0.95f, 0.53f));
                    Pipes(t, Bronze, 0.026f, new Vector3(0.4f, 1.84f, -0.12f), new Vector3(0.4f, 2.0f, -0.12f), new Vector3(0.4f, 2.0f, 0.64f), new Vector3(0.4f, 0.95f, 0.64f), new Vector3(0.4f, 0.95f, 0.53f));
                    Valve(t, new Vector3(-0.36f, 2.26f, 0.22f), 0.03f, Vector3.forward, Vector3.up);
                    Valve(t, new Vector3(0.4f, 2.0f, 0.22f), 0.026f, Vector3.forward, Vector3.up);
                    // ice hopper feeding the melt tank, full of ice
                    Turn(t, Shade, new Vector3(0f, 1.12f, 0.36f), new[] { V(0f, 0f), V(0.1f, 0f), V(0.1f, 0f), V(0.1f, 0.12f), V(0.3f, 0.38f), V(0.33f, 0.4f), V(0.33f, 0.44f), V(0.29f, 0.44f), V(0.29f, 0.44f), V(0.11f, 0.2f), V(0f, 0.2f) }, default, 1f, 32);
                    var ice = Matte(new Color(0.8f, 0.9f, 1f), 0.85f);
                    for (int k = 0; k < 6; k++)
                        Art.MeshObject("Ice", t, Art.Crystal, ice, new Vector3(Mathf.Cos(k * 1.1f) * 0.13f, 1.4f + (k % 2) * 0.03f, 0.36f + Mathf.Sin(k * 1.1f) * 0.13f), new Vector3(0.3f, 0.18f, 0.3f), Quaternion.Euler(k * 30f, k * 70f, k * 15f));
                    // brine drain to a floor gully
                    Hose(t, Rubber, 0.035f, new Vector3(0.75f, 0.4f, 0.3f), new Vector3(1.0f, 0.06f, 0.5f), 0.04f);
                    Cyl(t, Dark, new Vector3(1.0f, 0.03f, 0.5f), 0.08f, 0.06f);
                    SoapFilm.Plume("Steam", t, new Vector3(0f, 1.7f, 0.36f), new Color(1f, 1f, 1f, 0.35f), 5f, 0.35f, 0.6f, 2.5f, -0.04f);
                    h = 2.3f; r = 0.9f;
                    return true;
                }
                case "nitrate_drill":
                {
                    // drilling rig: deck on hydraulic outriggers, mast with the rack the head climbs, auger, spoil bin of nitrate
                    Shell(t, Orange, White, new Vector3(0f, 0.15f, 0f), new Vector3(1.6f, 0.3f, 1.6f), 0.1f, 0.09f);
                    Hazard(t, new Vector3(0f, 0.17f, -0.805f), new Vector2(1.2f, 0.12f), 8);
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            var a = new Vector3(sx * 0.7f, 0.22f, sz * 0.7f);
                            var b = new Vector3(sx * 1.04f, 0.1f, sz * 1.04f);
                            var d = (b - a).normalized;
                            var rot = Quaternion.FromToRotation(Vector3.up, d).eulerAngles;
                            Cyl(t, Orange, a + d * 0.14f, 0.06f, 0.3f, rot);
                            Cyl(t, Steel, a + d * 0.34f, 0.035f, 0.2f, rot);
                            Foot(t, new Vector3(b.x, 0f, b.z), 0.1f);
                        }
                    // bore collar
                    Cyl(t, Dark, new Vector3(0f, 0.3f, 0f), 0.22f, 0.02f);
                    Turn(t, Bronze, new Vector3(0f, 0.29f, 0f), new[] { V(0.2f, 0f), V(0.3f, 0f), V(0.3f, 0f), V(0.3f, 0.05f), V(0.24f, 0.1f), V(0.2f, 0.1f), V(0.2f, 0.1f), V(0.2f, 0f) }, default, 1f, 40);
                    // mast with the climbing rack, braces, ladder
                    Box(t, Orange, new Vector3(0f, 1.5f, 0.5f), new Vector3(0.3f, 2.5f, 0.3f), 0.06f);
                    for (int k = 0; k < 22; k++) Box(t, Steel, new Vector3(0f, 0.55f + k * 0.085f, 0.34f), new Vector3(0.12f, 0.035f, 0.03f), 0.008f);
                    Pipes(t, Bronze, 0.035f, new Vector3(-0.65f, 0.3f, 0.65f), new Vector3(-0.13f, 1.6f, 0.5f));
                    Pipes(t, Bronze, 0.035f, new Vector3(0.65f, 0.3f, 0.65f), new Vector3(0.13f, 1.6f, 0.5f));
                    Ladder(t, new Vector3(0f, 0.32f, 0.69f), new Vector3(0f, 2.45f, 0.69f), 0.22f, 10);
                    Box(t, Shade, new Vector3(0f, 1.7f, 0.29f), new Vector3(0.12f, 0.1f, 0.14f), 0.03f);
                    // drill head: gearbox shell, motor on top, console, vent, hydraulic feed
                    Shell(t, Orange, Orange, new Vector3(0f, 2.75f, 0.15f), new Vector3(0.9f, 0.6f, 0.95f), 0.18f, 0.3f);
                    Panel(t, new Vector3(0f, 2.82f, -0.33f), new Vector2(0.3f, 0.18f));
                    Plate(t, new Vector3(0f, 2.6f, -0.33f), new Vector2(0.3f, 0.07f));
                    Vent(t, new Vector3(0.455f, 2.75f, 0.15f), new Vector2(0.5f, 0.3f), 4, new Vector3(0f, -90f, 0f));
                    Emblem(t, new Vector3(-0.455f, 2.78f, 0.15f), 0.16f, new Vector3(0f, 90f, 0f));
                    Motor(t, new Vector3(0f, 3.04f, 0.15f), 0.17f, 0.42f, Vector3.up, Vector3.back);
                    Lamp(t, new Vector3(0.3f, 3.04f, 0.42f), 0.12f);
                    Hose(t, Rubber, 0.03f, new Vector3(0.34f, 2.45f, 0.05f), new Vector3(0.14f, 1.5f, 0.42f), 0.25f);
                    // the auger (turns): shaft, helical flight, hardened tip, coupling
                    var drill = Node(t, "Drill", Vector3.zero);
                    Cyl(drill, Steel, new Vector3(0f, 1.3f, 0f), 0.07f, 2.3f);
                    Art.MeshObject("Flight", drill, HelixMesh(0.065f, 0.17f, 0.43f, 0.26f, 6.2f, 0.018f), Bronze, Vector3.zero, Vector3.one);
                    Cone(drill, Steel, new Vector3(0f, 0.3f, 0f), 0.12f, 0.4f, new Vector3(180f, 0f, 0f));
                    Turn(drill, White, new Vector3(0f, 2.3f, 0f), SoftCylProfile(0.15f, 0f, 0.16f, 0.03f), default, 1f, 28);
                    spinner = drill;
                    // spoil chute and bin full of nitrate crystals
                    Turn(t, Bronze, new Vector3(-0.48f, 0.3f, -0.42f), new[] { V(0f, 0f), V(0.2f, 0f), V(0.2f, 0f), V(0.22f, 0.18f), V(0.24f, 0.19f), V(0.2f, 0.19f), V(0.2f, 0.19f), V(0.19f, 0.06f), V(0f, 0.06f) }, default, 1f, 28);
                    var nitre = Matte(new Color(0.96f, 0.82f, 0.86f), 0.6f);
                    for (int k = 0; k < 7; k++)
                        Art.MeshObject("Nitrate", t, Art.Crystal, nitre, new Vector3(-0.48f + Mathf.Cos(k * 0.9f) * 0.09f, 0.37f, -0.42f + Mathf.Sin(k * 0.9f) * 0.09f),
                            new Vector3(0.18f, 0.14f, 0.18f) * (0.8f + (k % 3) * 0.15f), Quaternion.Euler(k * 23f, k * 50f, k * 11f));
                    Pipes(t, Steel, 0.04f, new Vector3(-0.22f, 0.34f, -0.15f), new Vector3(-0.38f, 0.47f, -0.33f));
                    // control cabinet, wired to the mast
                    Box(t, White, new Vector3(0.52f, 0.58f, -0.48f), new Vector3(0.36f, 0.56f, 0.3f), 0.08f);
                    Box(t, Orange, new Vector3(0.52f, 0.86f, -0.48f), new Vector3(0.38f, 0.05f, 0.32f), 0.02f);
                    Panel(t, new Vector3(0.52f, 0.7f, -0.64f), new Vector2(0.22f, 0.14f));
                    Buttons(t, new Vector3(0.52f, 0.46f, -0.64f), 3, 1, 0.06f);
                    Conduit(t, 0.025f, new Vector3(0.6f, 0.4f, -0.33f), new Vector3(0.6f, 0.33f, 0.2f), new Vector3(0.16f, 0.33f, 0.45f));
                    Art.Particles("Dust", t, new Vector3(0, 0.3f, 0), new Color(0.8f, 0.5f, 0.35f, 0.4f), 5f, 0.5f, 0.6f, 2f, 0.02f);
                    h = 3.6f; r = 1f;
                    return true;
                }
                case "converter":
                {
                    // MOXIE-style: the fans pull in CO2, the hot ceramic stack (glowing behind the window) splits it, O2 leaves by the two stacks
                    var o2 = Matte(new Color(0.35f, 0.75f, 0.95f), 0.5f);
                    Box(t, Dark, new Vector3(0f, 0.1f, 0f), new Vector3(2.7f, 0.2f, 1.8f), 0.08f);
                    for (int sx = -1; sx <= 1; sx += 2) for (int sz = -1; sz <= 1; sz += 2) Foot(t, new Vector3(sx * 1.3f, 0f, sz * 0.85f), 0.13f);
                    Shell(t, White, Orange, new Vector3(0f, 0.65f, 0f), new Vector3(3f, 1f, 2.1f), 0.45f, 0.22f);
                    var core = Window(t, new Vector3(-0.55f, 0.68f, -1.051f), new Vector2(0.8f, 0.3f));
                    var hot = Glow(new Color(1f, 0.45f, 0.12f), 2.6f);
                    for (int k = 0; k < 14; k++) Box(core, k % 2 == 0 ? hot : Bronze, new Vector3(-0.36f + k * 0.055f, 0f, -0.028f), new Vector3(0.025f, 0.24f, 0.02f), 0.006f);
                    Dial(t, new Vector3(0.45f, 0.72f, -1.05f), 0.24f);
                    Dial(t, new Vector3(0.85f, 0.72f, -1.05f), 0.18f);
                    Buttons(t, new Vector3(-0.55f, 0.44f, -1.04f), 6, 1, 0.08f);
                    Emblem(t, new Vector3(-1.2f, 0.68f, -1.04f), 0.26f);
                    Plate(t, new Vector3(0.65f, 0.46f, -1.04f), new Vector2(0.4f, 0.1f));
                    Vent(t, new Vector3(1.51f, 0.65f, 0f), new Vector2(1.0f, 0.4f), 5, new Vector3(0f, -90f, 0f));
                    Vent(t, new Vector3(-1.51f, 0.65f, 0f), new Vector2(1.0f, 0.4f), 5, new Vector3(0f, 90f, 0f));
                    Hatch(t, new Vector3(-0.6f, 0.65f, 1.06f), new Vector2(0.6f, 0.5f), new Vector3(0f, 180f, 0f), White);
                    Ladder(t, new Vector3(1.15f, 0.0f, 1.07f), new Vector3(1.15f, 1.12f, 1.07f), 0.22f, 5);
                    // upper body (compressor + stack housing)
                    Shell(t, White, White, new Vector3(0f, 1.85f, 0f), new Vector3(1.4f, 1.5f, 1.2f), 0.4f, 0.55f);
                    Panel(t, new Vector3(0f, 2.0f, -0.61f), new Vector2(0.55f, 0.36f));
                    Lamp(t, new Vector3(-0.35f, 1.5f, -0.6f), 0.1f, null, new Vector3(-90f, 0f, 0f));
                    Lamp(t, new Vector3(0.35f, 1.5f, -0.6f), 0.1f, Green, new Vector3(-90f, 0f, 0f));
                    Dial(t, new Vector3(-0.48f, 1.8f, -0.565f), 0.13f);
                    Dial(t, new Vector3(0.48f, 1.8f, -0.565f), 0.13f);
                    Hatch(t, new Vector3(0f, 2.02f, 0.61f), new Vector2(0.5f, 0.46f), new Vector3(0f, 180f, 0f));
                    Lamp(t, new Vector3(-0.15f, 2.58f, 0.05f), 0.14f);
                    // fan ducts: bell-mouthed, dark back plate, blades in the free gap, grille in front, bolted lip
                    Cyl(t, Bronze, new Vector3(0f, 2f, 0f), 0.1f, 2.0f, new Vector3(0f, 0f, 90f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var drot = new Vector3(0f, 0f, -90f * s);
                        Turn(t, White, new Vector3(s * 0.62f, 2f, 0f), new[] { V(0f, 0f), V(0.62f, 0f), V(0.62f, 0f), V(0.62f, 0.3f), V(0.68f, 0.38f), V(0.74f, 0.42f), V(0.74f, 0.45f),
                            V(0.68f, 0.45f), V(0.63f, 0.41f), V(0.6f, 0.37f), V(0.6f, 0.37f), V(0f, 0.37f) }, drot, 1f, 48);
                        Cyl(t, Visor, new Vector3(s * 0.996f, 2f, 0f), 0.58f, 0.008f, new Vector3(0f, 0f, 90f));
                        Hoop(t, Orange, new Vector3(s * 1.06f, 2f, 0f), 0.71f, 0.04f, new Vector3(0f, 0f, 90f));
                        for (int k = 0; k < 12; k++)
                        {
                            float a = k * 30f * Mathf.Deg2Rad;
                            Nut(t, new Vector3(s * 1.075f, 2f + Mathf.Sin(a) * 0.71f, Mathf.Cos(a) * 0.71f), 0.05f, Quaternion.FromToRotation(Vector3.up, new Vector3(s, 0f, 0f)));
                        }
                        for (int g = -2; g <= 2; g++)
                        {
                            float zz = Mathf.Sqrt(Mathf.Max(0.01f, 0.4356f - g * g * 0.0484f));
                            Pipe(t, Shade, new Vector3(s * 1.15f, 2f + g * 0.22f, -zz), new Vector3(s * 1.15f, 2f + g * 0.22f, zz), 0.012f, false);
                        }
                    }
                    var fans = Node(t, "Fans", new Vector3(0f, 2f, 0f), new Vector3(0f, 0f, 90f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        for (int b = 0; b < 5; b++)
                            Box(fans, White, new Vector3(0f, -s * 1.05f, 0f), new Vector3(0.9f, 0.03f, 0.2f), 0.015f, new Vector3(15f, b * 36f, 0f));
                        Ball(fans, Bronze, new Vector3(0f, -s * 1.05f, 0f), new Vector3(0.22f, 0.12f, 0.22f));
                        Ball(fans, Orange, new Vector3(0.05f, -s * 1.09f, 0f), new Vector3(0.05f, 0.03f, 0.05f));
                    }
                    spinner = fans;
                    // O2 stacks: flared, blue band, clamp
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Turn(t, Bronze, new Vector3(s * 0.4f, 2.5f, 0.3f), new[] { V(0f, 0f), V(0.09f, 0f), V(0.09f, 0f), V(0.09f, 0.5f), V(0.13f, 0.58f), V(0.14f, 0.66f),
                            V(0.11f, 0.66f), V(0.11f, 0.66f), V(0.07f, 0.6f), V(0f, 0.6f) }, default, 1f, 24);
                        Cyl(t, o2, new Vector3(s * 0.4f, 2.8f, 0.3f), 0.094f, 0.06f);
                        SoapFilm.Plume("O2", t, new Vector3(s * 0.4f, 3.2f, 0.3f), new Color(0.75f, 0.92f, 1f, 0.45f), 8f, 0.6f, 1.4f, 3f, -0.05f);
                    }
                    h = 3.3f; r = 1.7f;
                    return true;
                }
                case "tree":
                {
                    var g = Node(t, "Growth", Vector3.zero);
                    growth = g;
                    var bark = Matte(new Color(0.72f, 0.24f, 0.26f), 0.4f);
                    var barkDark = Matte(new Color(0.55f, 0.16f, 0.2f), 0.35f);
                    var leaf = Matte(new Color(0.22f, 0.52f, 0.42f), 0.35f);
                    var leaf2 = Matte(new Color(0.3f, 0.64f, 0.48f), 0.35f);
                    for (int i = 0; i < 5; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 72f + 15f, 0f);
                        Taper(g, barkDark, Curve(q * new Vector3(0f, 0.45f, 0.2f), q * new Vector3(0f, 0.3f, 0.45f), q * new Vector3(0f, 0.1f, 0.6f), q * new Vector3(0f, -0.05f, 0.82f), 10), 0.13f, 0.03f);
                    }
                    Cyl(g, bark, new Vector3(0f, 0.35f, 0f), 0.42f, 0.7f);
                    Taper(g, bark, Curve(new Vector3(0f, 0.3f, 0f), new Vector3(0.05f, 1.2f, 0.02f), new Vector3(-0.08f, 2.0f, -0.04f), new Vector3(0.02f, 2.7f, 0f), 16), 0.32f, 0.2f);
                    for (int k = 0; k < 4; k++) Ring(g, barkDark, new Vector3(0f, 0.8f + k * 0.4f, 0f), 0.31f, 0.06f, new Vector3(0f, 0f, 5f + k * 3f));
                    for (int i = 0; i < 5; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 72f + 30f, 0f);
                        Taper(g, bark, Curve(q * new Vector3(0f, 2.3f + (i % 2) * 0.2f, 0.05f), q * new Vector3(0f, 2.7f, 0.35f), q * new Vector3(0f, 3.0f, 0.75f), q * new Vector3(0f, 3.25f, 1.05f), 10), 0.15f, 0.05f);
                    }
                    Ball(g, leaf, new Vector3(0f, 3.4f, 0f), new Vector3(3.2f, 1.7f, 3f));
                    Ball(g, leaf2, new Vector3(0.7f, 3.85f, 0.25f), new Vector3(1.8f, 1.3f, 1.8f));
                    Ball(g, leaf2, new Vector3(-0.75f, 3.7f, -0.4f), new Vector3(1.7f, 1.2f, 1.6f));
                    Ball(g, leaf, new Vector3(0.1f, 4.05f, -0.5f), new Vector3(1.6f, 1.1f, 1.5f));
                    Ball(g, leaf2, new Vector3(-0.3f, 3.2f, 0.9f), new Vector3(1.5f, 1f, 1.3f));
                    var trnd = new System.Random(5);
                    float TR() => (float)trnd.NextDouble();
                    // smaller leaf tufts all over the canopy, twigs poking out underneath
                    for (int i = 0; i < 18; i++)
                    {
                        float a = TR() * Mathf.PI * 2f, e = Mathf.Lerp(-0.4f, 0.9f, TR());
                        var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
                        float sz = 0.45f + TR() * 0.4f;
                        Ball(g, i % 2 == 0 ? leaf : leaf2, new Vector3(0f, 3.45f, 0f) + Vector3.Scale(dir, new Vector3(1.55f, 0.85f, 1.45f)), new Vector3(sz, sz * 0.75f, sz));
                    }
                    for (int i = 0; i < 6; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 60f + 20f, 0f);
                        Taper(g, bark, Curve(q * new Vector3(0f, 2.7f, 0.6f), q * new Vector3(0f, 2.62f, 0.8f), q * new Vector3(0f, 2.55f, 0.95f), q * new Vector3(0f, 2.5f, 1.05f), 6), 0.05f, 0.015f);
                    }
                    // knots and moss on the trunk, extra root nubs, tiny glowing mushrooms
                    var moss = Matte(new Color(0.35f, 0.6f, 0.35f), 0.3f);
                    for (int k = 0; k < 5; k++)
                    {
                        var q = Quaternion.Euler(0f, k * 137f, 0f);
                        Ball(g, barkDark, q * new Vector3(0f, 0.9f + k * 0.32f, 0.28f), new Vector3(0.12f, 0.16f, 0.08f));
                        Ball(g, moss, q * new Vector3(0.12f, 0.6f + k * 0.15f, 0.29f), new Vector3(0.14f, 0.08f, 0.1f));
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 72f + 51f, 0f);
                        Taper(g, bark, Curve(q * new Vector3(0f, 0.2f, 0.35f), q * new Vector3(0f, 0.12f, 0.5f), q * new Vector3(0f, 0.04f, 0.6f), q * new Vector3(0f, -0.03f, 0.7f), 8), 0.08f, 0.02f);
                    }
                    var shroom = Glow(new Color(0.6f, 0.9f, 1f), 2f);
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 90f + 40f, 0f);
                        var b = q * new Vector3(0f, 0f, 0.75f + (i % 2) * 0.15f);
                        Cyl(g, Matte(new Color(0.95f, 0.92f, 0.85f), 0.4f), b + Vector3.up * 0.06f, 0.025f, 0.12f);
                        Ball(g, shroom, b + Vector3.up * 0.13f, new Vector3(0.12f, 0.06f, 0.12f));
                    }
                    var fruit = Glow(new Color(1f, 0.35f, 0.45f), 2.2f);
                    var rnd = new System.Random(7);
                    for (int i = 0; i < 26; i++)
                    {
                        float a = (float)rnd.NextDouble() * Mathf.PI * 2f, e = Mathf.Lerp(-0.7f, 0.5f, (float)rnd.NextDouble());
                        var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Sin(a) * Mathf.Cos(e));
                        Ball(g, fruit, new Vector3(0f, 3.4f, 0f) + Vector3.Scale(dir, new Vector3(1.6f, 0.85f, 1.5f)) * 0.99f, 0.17f);
                    }
                    h = 4f; r = 0.45f;
                    return true;
                }
                case "permafrost":
                {
                    // tracked melter: the heated auger bores the frozen ground, the tower melts the core, the tank stores the water
                    Box(t, Dark, new Vector3(0f, 0.21f, 0f), new Vector3(1.6f, 0.26f, 1.6f), 0.08f);
                    Box(t, Orange, new Vector3(0f, 0.34f, 0f), new Vector3(1.62f, 0.04f, 1.62f), 0.015f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Track(t, s * 0.92f, 0.62f, 0.13f, 0.22f);
                        Box(t, Orange, new Vector3(s * 0.92f, 0.33f, 0f), new Vector3(0.26f, 0.025f, 1.56f), 0.01f);
                    }
                    Hazard(t, new Vector3(0.45f, 0.21f, -0.805f), new Vector2(0.9f, 0.14f), 6);
                    // melter tower
                    Turn(t, Orange, new Vector3(-0.25f, 0.34f, 0.1f), TankProfile(0.45f, 2.1f, 0.32f), default, 1f, 40);
                    foreach (float ry in new[] { 0.85f, 1.25f, 1.95f }) Hoop(t, Bronze, new Vector3(-0.25f, ry, 0.1f), 0.455f, 0.03f);
                    Ball(t, White, new Vector3(-0.25f, 2.42f, 0.1f), new Vector3(0.9f, 0.6f, 0.9f));
                    Lamp(t, new Vector3(-0.25f, 2.68f, 0.1f), 0.15f);
                    Panel(t, new Vector3(-0.25f, 1.5f, -0.355f), new Vector2(0.26f, 0.2f));
                    Dial(t, new Vector3(-0.25f, 1.05f, -0.36f), 0.18f);
                    Buttons(t, new Vector3(-0.25f, 1.78f, -0.36f), 3, 2, 0.06f);
                    Plate(t, new Vector3(-0.25f, 0.72f, -0.36f), new Vector2(0.26f, 0.08f));
                    Emblem(t, At(0.455f, -60f, 1.55f) + new Vector3(-0.25f, 0f, 0.1f), 0.2f, Face(-60f));
                    Ladder(t, new Vector3(-0.25f, 0.4f, 0.57f), new Vector3(-0.25f, 2.1f, 0.57f), 0.3f, 7);
                    // water tank: blue band, level glass, valve on the line into the tower
                    var water = Glow(new Color(0.3f, 0.65f, 1f), 1.3f);
                    Tank(t, White, new Vector3(0.5f, 0.34f, 0.35f), 0.3f, 1.05f);
                    Cyl(t, Matte(new Color(0.3f, 0.55f, 0.9f), 0.5f), new Vector3(0.5f, 0.95f, 0.35f), 0.303f, 0.05f);
                    SightGlass(t, new Vector3(0.787f, 0.56f, 0.264f), 0.6f, 0.6f, water, new Vector3(0.958f, 0f, -0.287f), 0.05f);
                    Pipes(t, Bronze, 0.04f, new Vector3(0.5f, 1.36f, 0.35f), new Vector3(0.5f, 1.62f, 0.35f), new Vector3(0.05f, 1.62f, 0.2f));
                    Valve(t, new Vector3(0.5f, 1.5f, 0.35f), 0.04f, Vector3.up, Vector3.back);
                    // boom, drive motor and the heated auger (turns)
                    Pipes(t, Orange, 0.08f, new Vector3(-0.1f, 1.25f, -0.2f), new Vector3(0.55f, 1.25f, -1.05f));
                    Clamp(t, new Vector3(0.22f, 1.25f, -0.62f), 0.08f, Quaternion.FromToRotation(Vector3.up, new Vector3(0.65f, 0f, -0.85f)).eulerAngles);
                    Motor(t, new Vector3(0.55f, 1.42f, -1.05f), 0.15f, 0.37f, Vector3.down, Vector3.back);
                    Flange(t, new Vector3(0.55f, 1.0f, -1.05f), 0.17f, new Vector3(180f, 0f, 0f));
                    Lamp(t, new Vector3(0.6f, 1.42f, -1.1f), 0.08f, Red);
                    Hose(t, Rubber, 0.035f, new Vector3(0.5f, 0.6f, 0.06f), new Vector3(0.55f, 1.12f, -0.89f), 0.12f);
                    var auger = Node(t, "Auger", new Vector3(0.55f, 0f, -1.05f));
                    Cyl(auger, Steel, new Vector3(0f, 0.55f, 0f), 0.06f, 0.9f);
                    Art.MeshObject("HeatedFlight", auger, HelixMesh(0.055f, 0.15f, 0.2f, 0.17f, 3.6f, 0.03f), Glow(new Color(1f, 0.5f, 0.15f), 3f), Vector3.zero, Vector3.one);
                    Cone(auger, Steel, new Vector3(0f, 0.12f, 0f), 0.1f, 0.25f, new Vector3(180f, 0f, 0f));
                    spinner = auger;
                    SoapFilm.Plume("Frost", t, new Vector3(0.55f, 0.2f, -1.05f), new Color(0.85f, 0.95f, 1f, 0.5f), 6f, 0.4f, 0.5f, 2f, -0.02f);
                    h = 2.8f; r = 1.05f;
                    return true;
                }
                case "humidifier":
                {
                    // boiler tower fed by the side tank; vapour leaves by the three diffusers; level visible in the sight glass
                    var water = Glow(new Color(0.3f, 0.65f, 1f), 1.3f);
                    Turn(t, White, Vector3.zero, new[] { V(0f, 0f), V(0.95f, 0f), V(0.95f, 0f), V(0.95f, 0.18f), V(0.9f, 0.24f), V(0.9f, 0.24f), V(0f, 0.24f) }, default, 1f, 48);
                    Hoop(t, Orange, new Vector3(0f, 0.19f, 0f), 0.935f, 0.025f);
                    Bolts(t, new Vector3(0f, 0.1f, 0f), 0.95f, 16, 0.05f);
                    Turn(t, Orange, new Vector3(0f, 0.24f, 0f), SoftCylProfile(0.6f, 0f, 2.0f, 0.06f), default, 1f, 48);
                    Ball(t, White, new Vector3(0f, 2.24f, 0f), new Vector3(1.2f, 0.6f, 1.2f));
                    foreach (float ry in new[] { 0.5f, 1.17f, 1.8f, 2.12f }) Hoop(t, Bronze, new Vector3(0f, ry, 0f), 0.605f, 0.03f);
                    Panel(t, new Vector3(0f, 1.45f, -0.6f), new Vector2(0.3f, 0.34f));
                    Dial(t, new Vector3(-0.25f, 1.0f, -0.56f), 0.16f, new Vector3(0f, 25f, 0f));
                    Buttons(t, At(0.605f, 30f, 1.0f), 2, 3, 0.06f, Face(30f));
                    Vent(t, new Vector3(0f, 0.75f, -0.6f), new Vector2(0.4f, 0.2f), 3);
                    Plate(t, At(0.605f, 0f, 1.96f), new Vector2(0.3f, 0.08f), Face(0f));
                    Emblem(t, At(0.605f, 180f, 1.4f), 0.32f, Face(180f));
                    Hatch(t, At(0.605f, -90f, 0.84f), new Vector2(0.3f, 0.4f), Face(-90f));
                    Ladder(t, new Vector3(-0.45f, 0.3f, 0.45f), new Vector3(-0.45f, 2.1f, 0.45f), 0.28f, 8);
                    SightGlass(t, At(0.6f, 70f, 0.6f), 1.0f, 0.55f, water, At(1f, 70f, 0f), 0.05f);
                    // feed tank on the side, valve on its line into the tower, drain hose
                    Tank(t, White, new Vector3(0.75f, 0.24f, 0.2f), 0.24f, 1.3f);
                    Cyl(t, Matte(new Color(0.3f, 0.55f, 0.9f), 0.5f), new Vector3(0.75f, 0.9f, 0.2f), 0.243f, 0.05f);
                    Pipes(t, Bronze, 0.04f, new Vector3(0.75f, 1.5f, 0.2f), new Vector3(0.75f, 1.75f, 0.2f), new Vector3(0.5f, 1.75f, 0.15f));
                    Valve(t, new Vector3(0.75f, 1.63f, 0.2f), 0.04f, Vector3.up, Vector3.back);
                    Hose(t, Rubber, 0.03f, new Vector3(0.75f, 0.45f, -0.04f), new Vector3(0.62f, 0.25f, -0.55f), 0.04f);
                    // vapour diffusers
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f, 0f);
                        Vector3 c = q * new Vector3(0f, 2.36f, 0.25f);
                        Turn(t, Bronze, c, new[] { V(0f, 0f), V(0.08f, 0f), V(0.08f, 0f), V(0.08f, 0.22f), V(0.13f, 0.3f), V(0.16f, 0.34f), V(0.16f, 0.36f), V(0.12f, 0.36f), V(0.12f, 0.36f), V(0f, 0.33f) }, default, 1f, 24);
                        Hoop(t, Orange, c + Vector3.up * 0.14f, 0.085f, 0.015f);
                        SoapFilm.Plume("Vapour", t, c + Vector3.up * 0.45f, new Color(0.95f, 0.97f, 1f, 0.45f), 8f, 0.9f, 1.5f, 3.5f, -0.06f);
                    }
                    Lamp(t, new Vector3(0f, 2.52f, -0.1f), 0.13f);
                    h = 2.8f; r = 1f;
                    return true;
                }
                case "ghg_factory":
                {
                    // chemical plant: two reactor spheres feed the building, the gas goes up the stack; lit windows show it is running
                    Box(t, Orange, new Vector3(0f, 0.15f, 0f), new Vector3(3.2f, 0.3f, 2.3f), 0.15f);
                    BoltRow(t, new Vector3(-1.5f, 0.31f, -1.1f), new Vector3(1.5f, 0.31f, -1.1f), 9, 0.05f);
                    Shell(t, White, White, new Vector3(-0.2f, 0.85f, 0.1f), new Vector3(1.8f, 1.1f, 1.3f), 0.28f, 0.42f);
                    Box(t, Orange, new Vector3(-0.2f, 1.36f, 0.1f), new Vector3(1.82f, 0.1f, 1.32f), 0.04f);
                    var lit = Glow(new Color(1f, 0.82f, 0.55f), 1.3f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -0.75f + i * 0.35f;
                        Box(t, Shade, new Vector3(x, 0.98f, -0.555f), new Vector3(0.28f, 0.3f, 0.03f), 0.06f);
                        Box(t, lit, new Vector3(x, 0.98f, -0.568f), new Vector3(0.22f, 0.24f, 0.02f), 0.05f);
                        Box(t, Shade, new Vector3(x, 0.98f, -0.58f), new Vector3(0.015f, 0.24f, 0.01f), 0.005f);
                    }
                    Box(t, Shade, new Vector3(0.45f, 0.65f, -0.56f), new Vector3(0.36f, 0.6f, 0.04f), 0.06f);
                    Ball(t, Bronze, new Vector3(0.58f, 0.65f, -0.59f), 0.05f);
                    Panel(t, new Vector3(0.45f, 1.12f, -0.56f), new Vector2(0.26f, 0.12f));
                    Lamp(t, new Vector3(0.2f, 0.9f, -0.56f), 0.08f, null, new Vector3(-90f, 0f, 0f));
                    Box(t, Dark, new Vector3(0.45f, 0.35f, -0.7f), new Vector3(0.42f, 0.1f, 0.24f), 0.03f);
                    Hazard(t, new Vector3(0.45f, 0.405f, -0.7f), new Vector2(0.36f, 0.18f), 3, new Vector3(90f, 0f, 0f));
                    Plate(t, new Vector3(-0.4f, 1.22f, -0.56f), new Vector2(0.5f, 0.08f));
                    Vent(t, new Vector3(-1.11f, 0.85f, 0.1f), new Vector2(0.8f, 0.4f), 4, new Vector3(0f, 90f, 0f));
                    Emblem(t, new Vector3(-1.105f, 1.15f, 0.1f), 0.18f, new Vector3(0f, 90f, 0f));
                    Hatch(t, new Vector3(-0.55f, 0.8f, 0.76f), new Vector2(0.5f, 0.6f), new Vector3(0f, 180f, 0f));
                    // rooftop fan unit
                    Box(t, Shade, new Vector3(0.1f, 1.5f, -0.1f), new Vector3(0.45f, 0.2f, 0.4f), 0.06f);
                    Ring(t, Dark, new Vector3(0.1f, 1.61f, -0.1f), 0.15f, 0.04f);
                    Cyl(t, Visor, new Vector3(0.1f, 1.6f, -0.1f), 0.13f, 0.01f);
                    Box(t, Dark, new Vector3(0.1f, 1.615f, -0.1f), new Vector3(0.28f, 0.015f, 0.03f), 0.007f, new Vector3(0f, 30f, 0f));
                    Box(t, Dark, new Vector3(0.1f, 1.615f, -0.1f), new Vector3(0.28f, 0.015f, 0.03f), 0.007f, new Vector3(0f, -60f, 0f));
                    Vent(t, new Vector3(0.1f, 1.5f, -0.305f), new Vector2(0.34f, 0.12f), 3);
                    // reactor spheres on legs; gas lines over to the roof with valves
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var c = new Vector3(1.15f, 0f, s * 0.5f);
                        Cyl(t, Bronze, new Vector3(1.15f, 0.38f, s * 0.5f), 0.26f, 0.16f);
                        Ball(t, White, new Vector3(1.15f, 0.85f, s * 0.5f), 0.95f);
                        Hoop(t, Orange, new Vector3(1.15f, 0.85f, s * 0.5f), 0.478f, 0.03f);
                        Bolts(t, new Vector3(1.15f, 1.12f, s * 0.5f), 0.38f, 10, 0.035f);
                        for (int i = 0; i < 3; i++)
                        {
                            Pipe(t, Bronze, c + At(0.36f, i * 120f + 60f, 0.64f), c + At(0.46f, i * 120f + 60f, 0.3f), 0.03f);
                            Box(t, Bronze, c + At(0.46f, i * 120f + 60f, 0.31f), new Vector3(0.1f, 0.03f, 0.1f), 0.01f, Face(i * 120f + 60f));
                        }
                        Turn(t, Bronze, new Vector3(1.15f, 1.28f, s * 0.5f), SoftCylProfile(0.07f, 0f, 0.1f, 0.015f), default, 1f, 20);
                        Pipes(t, Bronze, 0.035f, new Vector3(1.15f, 1.36f, s * 0.5f), new Vector3(1.15f, 1.56f, s * 0.5f), new Vector3(0.52f, 1.56f, s * 0.5f), new Vector3(0.52f, 1.38f, s * 0.5f));
                        Valve(t, new Vector3(0.85f, 1.56f, s * 0.5f), 0.035f, Vector3.left, Vector3.up);
                    }
                    Dial(t, new Vector3(1.15f, 1.0f, -0.955f), 0.14f, new Vector3(18f, 0f, 0f));
                    // stack: flared crown, bands, ladder, red beacons; second vent stack
                    Turn(t, Orange, new Vector3(-0.6f, 1.36f, 0.3f), new[] { V(0f, 0f), V(0.3f, 0f), V(0.3f, 0f), V(0.3f, 0.08f), V(0.22f, 0.16f), V(0.21f, 1.7f), V(0.24f, 1.78f),
                        V(0.27f, 1.86f), V(0.27f, 1.9f), V(0.2f, 1.9f), V(0.2f, 1.9f), V(0.17f, 1.8f), V(0f, 1.8f) }, default, 1f, 32);
                    foreach (float ry in new[] { 1.75f, 2.25f, 2.75f }) Hoop(t, Bronze, new Vector3(-0.6f, ry, 0.3f), 0.215f, 0.025f);
                    Ladder(t, new Vector3(-0.6f, 1.4f, 0.06f), new Vector3(-0.6f, 3.1f, 0.06f), 0.2f, 8);
                    for (int s = -1; s <= 1; s += 2) Ball(t, Red, new Vector3(-0.6f + s * 0.27f, 3.27f, 0.3f), 0.07f);
                    Turn(t, Bronze, new Vector3(0.2f, 1.4f, 0.45f), new[] { V(0f, 0f), V(0.14f, 0f), V(0.14f, 0f), V(0.14f, 0.9f), V(0.17f, 0.95f), V(0.17f, 1f), V(0.12f, 1f), V(0.12f, 1f), V(0f, 0.95f) }, default, 1f, 24);
                    Hoop(t, Orange, new Vector3(0.2f, 2.05f, 0.45f), 0.145f, 0.025f);
                    var gas = new Color(1f, 0.7f, 0.75f, 0.4f);
                    SoapFilm.Plume("Gas", t, new Vector3(-0.6f, 3.3f, 0.3f), gas, 7f, 0.8f, 1.2f, 3.5f, -0.05f);
                    SoapFilm.Plume("Gas", t, new Vector3(0.2f, 2.5f, 0.45f), gas, 5f, 0.6f, 1f, 3f, -0.05f);
                    h = 3.4f; r = 1.6f;
                    return true;
                }
                case "mirror":
                {
                    // solar concentrator: mirror dish on an elevation yoke, on an azimuth bearing turned by a geared motor; receiver at the focus
                    Turn(t, White, Vector3.zero, new[] { V(0f, 0f), V(1.2f, 0f), V(1.2f, 0f), V(1.2f, 0.24f), V(1.14f, 0.3f), V(1.14f, 0.3f), V(0f, 0.3f) }, default, 1f, 56);
                    Hoop(t, Orange, new Vector3(0f, 0.25f, 0f), 1.185f, 0.03f);
                    Bolts(t, new Vector3(0f, 0.12f, 0f), 1.2f, 18, 0.06f);
                    // azimuth bearing with ring gear, drive motor and pinion on a bracket
                    Turn(t, Bronze, new Vector3(0f, 0.3f, 0f), SoftCylProfile(0.5f, 0f, 0.2f, 0.03f), default, 1f, 48);
                    for (int k = 0; k < 36; k++) Box(t, Steel, At(0.51f, k * 10f, 0.42f), new Vector3(0.035f, 0.1f, 0.04f), 0.006f, Face(k * 10f));
                    Box(t, Bronze, new Vector3(0.545f, 0.33f, -0.2f), new Vector3(0.16f, 0.06f, 0.16f), 0.015f);
                    Cyl(t, Steel, new Vector3(0.545f, 0.42f, -0.2f), 0.05f, 0.1f);
                    Motor(t, new Vector3(0.545f, 0.47f, -0.2f), 0.08f, 0.3f, Vector3.up, new Vector3(1f, 0f, -0.4f));
                    // mast, tripod struts, ladder
                    Turn(t, White, new Vector3(0f, 0.5f, 0f), new[] { V(0f, 0f), V(0.3f, 0f), V(0.3f, 0f), V(0.3f, 0.06f), V(0.2f, 0.16f), V(0.17f, 0.3f), V(0.17f, 1.6f), V(0.22f, 1.66f), V(0.22f, 1.72f), V(0f, 1.72f) }, default, 1f, 32);
                    foreach (float ry in new[] { 0.95f, 1.6f, 2.05f }) Hoop(t, Orange, new Vector3(0f, ry, 0f), 0.175f, 0.022f);
                    Ladder(t, new Vector3(0f, 0.55f, 0.21f), new Vector3(0f, 2.05f, 0.21f), 0.16f, 8);
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f + 30f, 0f);
                        Pipe(t, Bronze, q * new Vector3(0f, 0.3f, 1.0f), q * new Vector3(0f, 1.4f, 0.15f), 0.045f);
                        Box(t, Bronze, q * new Vector3(0f, 0.31f, 1.0f), new Vector3(0.18f, 0.04f, 0.18f), 0.015f, q.eulerAngles);
                        Clamp(t, q * new Vector3(0f, 0.85f, 0.575f), 0.045f, Quaternion.FromToRotation(Vector3.up, q * new Vector3(0f, 1.1f, -0.85f)).eulerAngles);
                    }
                    // elevation yoke: turntable, two arms, axle, elevation motor
                    Turn(t, Bronze, new Vector3(0f, 2.22f, 0f), SoftCylProfile(0.26f, 0f, 0.08f, 0.02f), default, 1f, 32);
                    for (int s = -1; s <= 1; s += 2) Box(t, Bronze, new Vector3(s * 0.32f, 2.4f, 0f), new Vector3(0.07f, 0.36f, 0.16f), 0.025f);
                    Cyl(t, Steel, new Vector3(0f, 2.52f, 0f), 0.045f, 0.78f, new Vector3(0f, 0f, 90f));
                    Motor(t, new Vector3(0.36f, 2.52f, 0f), 0.07f, 0.16f, Vector3.right, Vector3.up);
                    // the dish (tilted on the yoke): hub, mirror facets, rim bolts, back truss, receiver on its tripod
                    var dish = Node(t, "Dish", new Vector3(0f, 2.52f, 0f), new Vector3(-35f, 0f, 0f));
                    const float o = 0.36f;
                    Turn(dish, Bronze, new Vector3(0f, -0.06f, 0f), SoftCylProfile(0.14f, 0f, 0.16f, 0.02f), default, 1f, 24);
                    Ball(dish, White, new Vector3(0f, o, 0f), new Vector3(3f, 0.55f, 3f));
                    Ball(dish, Shade, new Vector3(0f, o + 0.09f, 0f), new Vector3(2.7f, 0.42f, 2.7f));
                    Ring(dish, Orange, new Vector3(0f, o + 0.05f, 0f), 1.5f, 0.12f);
                    for (int k = 0; k < 8; k++) Box(dish, White, Quaternion.Euler(0f, k * 45f, 0f) * new Vector3(0f, o + 0.2f, 0.75f), new Vector3(0.04f, 0.03f, 1.3f), 0.012f, new Vector3(-8f, k * 45f, 0f));
                    Ring(dish, Bronze, new Vector3(0f, o + 0.285f, 0f), 0.5f, 0.02f);
                    Ring(dish, Bronze, new Vector3(0f, o + 0.247f, 0f), 0.9f, 0.02f);
                    Ring(dish, Bronze, new Vector3(0f, o + 0.186f, 0f), 1.2f, 0.02f);
                    Bolts(dish, new Vector3(0f, o + 0.09f, 0f), 1.5f, 18, 0.05f);
                    for (int k = 0; k < 8; k++)
                    {
                        var q = Quaternion.Euler(0f, k * 45f + 22.5f, 0f);
                        Pipes(dish, Bronze, 0.025f, new Vector3(0f, o - 0.31f, 0f), q * new Vector3(0f, o - 0.25f, 0.75f), q * new Vector3(0f, o - 0.16f, 1.3f));
                    }
                    Ring(dish, Bronze, new Vector3(0f, o - 0.25f, 0f), 0.75f, 0.035f);
                    for (int s = 0; s < 3; s++)
                        Pipe(dish, Bronze, Quaternion.Euler(0f, s * 120f, 0f) * new Vector3(0f, o + 0.15f, 1.3f), new Vector3(0f, o + 1.05f, 0f), 0.02f, false);
                    Ball(dish, Art.Emissive(new Color(1f, 0.8f, 0.4f), new Color(6f, 4.5f, 1.5f)), new Vector3(0f, o + 1.12f, 0f), 0.3f);
                    Hoop(dish, Bronze, new Vector3(0f, o + 1.05f, 0f), 0.14f, 0.025f);
                    var beamGo = Art.Prim(PrimitiveType.Cylinder, "OrbitalBeam", t, Art.A.glowMaterial, new Vector3(0, 203f, 0), new Vector3(0.9f, 200f, 0.9f));
                    var mpb = new MaterialPropertyBlock();
                    mpb.SetColor("_Color", new Color(2.2f, 1.7f, 0.7f));
                    beamGo.GetComponent<Renderer>().SetPropertyBlock(mpb);
                    Art.NoShadows(beamGo);
                    var lg = new GameObject("Heat").AddComponent<Light>();
                    lg.transform.SetParent(t, false);
                    lg.transform.localPosition = Vector3.up * 3.5f;
                    lg.type = LightType.Point; lg.color = new Color(1f, 0.8f, 0.4f); lg.range = 14f; lg.intensity = 4f;
                    // control box on its pedestal, console
                    Box(t, Dark, new Vector3(0f, 0.36f, -0.55f), new Vector3(0.42f, 0.14f, 0.26f), 0.04f);
                    Box(t, White, new Vector3(0f, 0.65f, -0.55f), new Vector3(0.5f, 0.45f, 0.3f), 0.1f);
                    Panel(t, new Vector3(0f, 0.7f, -0.71f), new Vector2(0.3f, 0.18f));
                    Buttons(t, new Vector3(0f, 0.5f, -0.705f), 4, 1, 0.055f);
                    Dial(t, new Vector3(0.255f, 0.65f, -0.55f), 0.12f, new Vector3(0f, -90f, 0f));
                    Lamp(t, new Vector3(0.15f, 0.875f, -0.6f), 0.07f, Green);
                    Pipes(t, Rubber, 0.03f, new Vector3(0f, 0.85f, -0.45f), new Vector3(0f, 1.2f, -0.17f));
                    Plate(t, At(1.2f, 30f, 0.15f), new Vector2(0.34f, 0.09f), Face(30f));
                    Emblem(t, At(1.2f, -30f, 0.15f), 0.18f, Face(-30f));
                    h = 3.8f; r = 1.6f;
                    return true;
                }
                case "ammonia":
                {
                    Box(t, Dark, new Vector3(0f, 0.12f, 0f), new Vector3(3.2f, 0.24f, 1.8f), 0.1f);
                    Box(t, Orange, new Vector3(0f, 0.06f, 0f), new Vector3(3.22f, 0.05f, 1.82f), 0.02f);
                    BoltRow(t, new Vector3(-1.5f, 0.25f, -0.88f), new Vector3(1.5f, 0.25f, -0.88f), 9, 0.05f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Cyl(t, Bronze, new Vector3(s * 0.95f, 0.35f, 0.1f), 0.35f, 0.25f);
                        Ball(t, White, new Vector3(s * 0.95f, 1.0f, 0.1f), 1.45f);
                        Ring(t, Orange, new Vector3(s * 0.95f, 1.0f, 0.1f), 0.74f, 0.1f);
                        Bolts(t, new Vector3(s * 0.95f, 1.0f, 0.1f), 0.74f, 10, 0.05f);
                        Cyl(t, Bronze, new Vector3(s * 0.95f, 1.75f, 0.1f), 0.08f, 0.12f);
                        HandWheel(t, new Vector3(s * 0.95f, 1.82f, 0.1f), 0.1f);
                        Pipes(t, Bronze, 0.05f, new Vector3(s * 0.4f, 1.3f, -0.1f), new Vector3(s * 0.4f, 1.6f, -0.35f), new Vector3(s * 0.28f, 1.6f, -0.45f));
                        Dial(t, new Vector3(s * 0.95f, 1.15f, -0.62f), 0.2f, new Vector3(25f, 0f, 0f));
                    }
                    Turn(t, White, new Vector3(0f, 0.225f, -0.5f), TankProfile(0.32f, 2.92f, 0.2f), default, 1f, 40);
                    Ring(t, Orange, new Vector3(0f, 0.6f, -0.5f), 0.33f, 0.06f);
                    Ladder(t, new Vector3(0f, 0.0f, -0.95f), new Vector3(0f, 2.7f, -0.95f), 0.22f, 10);
                    Pipe(t, Bronze, new Vector3(0f, 0.8f, -0.8f), new Vector3(0f, 0.8f, -0.82f), 0.04f);
                    var coil = Node(t, "Coil", new Vector3(0f, 2.1f, -0.5f));
                    var hot = Glow(new Color(1f, 0.8f, 0.3f), 3f);
                    for (int k = 0; k < 4; k++) Hoop(coil, hot, new Vector3(0f, k * 0.14f - 0.26f, 0f), 0.375f, 0.03f, new Vector3(8f, k * 90f, 0f));
                    spinner = coil;
                    Cyl(t, Bronze, new Vector3(0f, 3.2f, -0.5f), 0.1f, 0.25f);
                    // control cabinet
                    Box(t, White, new Vector3(1.25f, 0.6f, -0.65f), new Vector3(0.5f, 0.75f, 0.35f), 0.1f);
                    Panel(t, new Vector3(1.25f, 0.72f, -0.83f), new Vector2(0.3f, 0.2f));
                    Vent(t, new Vector3(1.25f, 0.38f, -0.83f), new Vector2(0.3f, 0.12f), 3);
                    Lamp(t, new Vector3(1.25f, 0.98f, -0.65f), 0.1f);
                    SoapFilm.Plume("N2", t, new Vector3(0, 3.35f, -0.5f), new Color(0.8f, 0.92f, 1f, 0.4f), 9f, 0.7f, 1.3f, 3f, -0.05f);
                    // sphere legs with feet, rivet rows, emblem / plate
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var c = new Vector3(s * 0.95f, 0f, 0.1f);
                        for (int i = 0; i < 4; i++)
                        {
                            var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                            Pipe(t, Bronze, c + q * new Vector3(0f, 0.5f, 0.5f), c + q * new Vector3(0f, 0.24f, 0.64f), 0.035f);
                            Foot(t, c + q * new Vector3(0f, 0.2f, 0.66f), 0.07f);
                        }
                        Bolts(t, new Vector3(s * 0.95f, 1.416f, 0.1f), 0.594f, 16, 0.04f);
                        Bolts(t, new Vector3(s * 0.95f, 0.584f, 0.1f), 0.594f, 16, 0.04f);
                    }
                    Emblem(t, new Vector3(-0.95f, 0.75f, -0.58f), 0.22f, new Vector3(-20f, 0f, 0f));
                    Plate(t, new Vector3(0.95f, 0.75f, -0.58f), new Vector2(0.3f, 0.08f), new Vector3(-20f, 0f, 0f));
                    // catwalk round the column with a railing, red beacon on top
                    Cyl(t, Shade, new Vector3(0f, 2.52f, -0.5f), 0.58f, 0.05f);
                    Bolts(t, new Vector3(0f, 2.55f, -0.5f), 0.52f, 12, 0.035f);
                    Ring(t, Orange, new Vector3(0f, 2.8f, -0.5f), 0.56f, 0.04f);
                    for (int i = 0; i < 8; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 45f, 0f);
                        Pipe(t, Orange, new Vector3(0f, 2.52f, -0.5f) + q * new Vector3(0f, 0f, 0.56f), new Vector3(0f, 2.8f, -0.5f) + q * new Vector3(0f, 0f, 0.56f), 0.02f, false);
                        if (i % 2 == 0) Pipe(t, Bronze, new Vector3(0f, 2.5f, -0.5f) + q * new Vector3(0f, 0f, 0.5f), new Vector3(0f, 2.44f, -0.5f) + q * new Vector3(0f, 0f, 0.31f), 0.025f);
                    }
                    Lamp(t, new Vector3(0f, 3.33f, -0.5f), 0.1f, Red);
                    foreach (float ry in new[] { 1.2f, 1.75f }) Ring(t, Orange, new Vector3(0f, ry, -0.5f), 0.33f, 0.05f);
                    // cabinet: keypad, antenna, conduit to the column
                    Buttons(t, new Vector3(1.505f, 0.62f, -0.65f), 2, 3, 0.06f, new Vector3(0f, -90f, 0f));
                    Conduit(t, 0.03f, new Vector3(1.1f, 0.5f, -0.47f), new Vector3(1.1f, 0.27f, -0.45f), new Vector3(0.3f, 0.27f, -0.45f));
                    // compressor skid between the spheres: motor, two-cylinder head, delivery line to both spheres with a valve
                    Box(t, Bronze, new Vector3(0f, 0.3f, 0.55f), new Vector3(0.7f, 0.12f, 0.36f), 0.03f);
                    Motor(t, new Vector3(-0.32f, 0.5f, 0.55f), 0.12f, 0.3f, Vector3.right, Vector3.up);
                    Box(t, White, new Vector3(0.15f, 0.5f, 0.55f), new Vector3(0.24f, 0.28f, 0.28f), 0.05f);
                    for (int k = -1; k <= 1; k += 2)
                        Turn(t, Steel, new Vector3(0.15f, 0.64f, 0.55f + k * 0.07f), new[] { V(0f, 0f), V(0.055f, 0f), V(0.055f, 0f), V(0.055f, 0.03f), V(0.07f, 0.04f), V(0.07f, 0.06f), V(0.055f, 0.07f),
                            V(0.055f, 0.09f), V(0.07f, 0.1f), V(0.07f, 0.12f), V(0.055f, 0.13f), V(0.04f, 0.16f), V(0f, 0.16f) }, default, 1f, 18);
                    Pipes(t, Bronze, 0.03f, new Vector3(0.15f, 0.78f, 0.55f), new Vector3(0.15f, 0.95f, 0.55f), new Vector3(0.62f, 0.95f, 0.4f));
                    Pipes(t, Bronze, 0.03f, new Vector3(0.15f, 0.95f, 0.55f), new Vector3(-0.62f, 0.95f, 0.4f));
                    Valve(t, new Vector3(0.15f, 0.86f, 0.55f), 0.03f, Vector3.up, Vector3.back);
                    h = 3.2f; r = 1.6f;
                    return true;
                }
                case "steam":
                {
                    Box(t, Dark, new Vector3(0f, 0.15f, 0f), new Vector3(3f, 0.3f, 1.8f), 0.12f);
                    Box(t, Orange, new Vector3(0f, 0.07f, 0f), new Vector3(3.02f, 0.05f, 1.82f), 0.02f);
                    BoltRow(t, new Vector3(-1.4f, 0.31f, -0.85f), new Vector3(1.4f, 0.31f, -0.85f), 8, 0.05f);
                    for (int s = -1; s <= 1; s += 2) Box(t, Bronze, new Vector3(-0.3f + s * 0.6f, 0.45f, 0f), new Vector3(0.22f, 0.35f, 1.0f), 0.06f);   // saddles
                    Pill(t, White, new Vector3(-0.3f, 1.05f, 0f), 0.65f, 2.2f, new Vector3(0f, 0f, 90f));
                    for (int b = -1; b <= 1; b++)
                    {
                        Ring(t, Orange, new Vector3(-0.3f + b * 0.55f, 1.05f, 0f), 0.67f, 0.09f, new Vector3(0f, 0f, 90f));
                        Bolts(t, new Vector3(-0.3f + b * 0.55f + 0.06f, 1.05f, 0f), 0.66f, 10, 0.04f, new Vector3(0f, 0f, 90f));
                    }
                    Turn(t, Bronze, new Vector3(-0.8f, 1.5f, 0f), new[] { V(0f, 0f), V(0.17f, 0f), V(0.17f, 0f), V(0.17f, 0.95f), V(0.22f, 1.05f), V(0.24f, 1.14f), V(0.2f, 1.14f), V(0.2f, 1.14f), V(0.15f, 1.08f), V(0f, 1.08f) }, default, 1f, 28);
                    Hoop(t, Orange, new Vector3(-0.8f, 2.48f, 0f), 0.175f, 0.025f);
                    Ring(t, Orange, new Vector3(-0.8f, 1.75f, 0f), 0.19f, 0.05f);
                    Turn(t, Bronze, new Vector3(0.1f, 1.66f, 0f), new[] { V(0f, 0f), V(0.13f, 0f), V(0.13f, 0f), V(0.13f, 0.14f), V(0.15f, 0.16f), V(0.15f, 0.2f), V(0.11f, 0.25f), V(0.06f, 0.32f), V(0.06f, 0.34f), V(0f, 0.35f) }, default, 1f, 28);   // steam dome
                    Pipe(t, Bronze, new Vector3(0.25f, 1.9f, 0f), new Vector3(0.45f, 2.05f, 0f), 0.03f);   // whistle
                    Dial(t, new Vector3(-0.3f, 1.3f, -0.63f), 0.26f, new Vector3(-15f, 0f, 0f));
                    Panel(t, new Vector3(0.2f, 1.25f, -0.6f), new Vector2(0.2f, 0.14f), new Vector3(-20f, 0f, 0f));
                    HandWheel(t, new Vector3(-1.4f, 1.05f, 0f), 0.15f, new Vector3(0f, 0f, 90f));
                    // engine block, pistons, connecting rods, axle and flywheel on its bearings
                    Box(t, White, new Vector3(0.78f, 0.5f, 0f), new Vector3(0.5f, 0.4f, 1.2f), 0.1f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Cyl(t, Bronze, new Vector3(0.78f, 0.95f, s * 0.42f), 0.13f, 0.5f);
                        Ring(t, Orange, new Vector3(0.78f, 1.2f, s * 0.42f), 0.14f, 0.05f);
                        Pipe(t, Steel, new Vector3(0.78f, 1.2f, s * 0.42f), new Vector3(1.35f, 1.1f, s * 0.2f), 0.03f);
                        Box(t, Bronze, new Vector3(1.35f, 0.7f, s * 0.3f), new Vector3(0.14f, 0.8f, 0.14f), 0.04f);
                    }
                    Cyl(t, Steel, new Vector3(1.35f, 1.1f, 0f), 0.06f, 0.75f, new Vector3(90f, 0f, 0f));
                    var wheel = Node(t, "Flywheel", new Vector3(1.35f, 1.1f, 0f), new Vector3(90f, 0f, 0f));
                    Ring(wheel, Orange, Vector3.zero, 0.45f, 0.12f);
                    Bolts(wheel, new Vector3(0f, 0.06f, 0f), 0.37f, 10, 0.03f);
                    for (int k = 0; k < 3; k++) Box(wheel, Bronze, Vector3.zero, new Vector3(0.82f, 0.05f, 0.07f), 0.025f, new Vector3(0f, k * 60f, 0f));
                    Ball(wheel, Bronze, Vector3.zero, new Vector3(0.18f, 0.14f, 0.18f));
                    Ball(wheel, Orange, new Vector3(0f, 0f, 0.3f), new Vector3(0.07f, 0.1f, 0.07f));   // counterweight knob, shows the spin
                    spinner = wheel;
                    SoapFilm.Plume("Steam", t, new Vector3(-0.8f, 2.7f, 0), new Color(1f, 1f, 1f, 0.45f), 10f, 0.7f, 1.4f, 3f, -0.06f);
                    // firebox with a glowing slit, under the boiler
                    Box(t, Dark, new Vector3(-0.3f, 0.45f, -0.45f), new Vector3(0.5f, 0.3f, 0.25f), 0.05f);
                    Box(t, Amber, new Vector3(-0.3f, 0.47f, -0.578f), new Vector3(0.34f, 0.04f, 0.01f), 0.01f);
                    for (int s = -1; s <= 1; s += 2) Cyl(t, Bronze, new Vector3(-0.3f + s * 0.26f, 0.45f, -0.55f), 0.025f, 0.2f);
                    Pipes(t, Bronze, 0.012f, new Vector3(-0.15f, 0.38f, -0.578f), new Vector3(-0.15f, 0.38f, -0.62f), new Vector3(-0.45f, 0.38f, -0.62f), new Vector3(-0.45f, 0.38f, -0.578f));
                    // rivet rows along the boiler, water gauge glass, safety valve lever
                    for (int s = -1; s <= 1; s += 2) BoltRow(t, new Vector3(-0.7f, 1.51f, s * 0.46f), new Vector3(0.1f, 1.51f, s * 0.46f), 9, 0.035f);
                    Cyl(t, Glass, new Vector3(-0.9f, 1.05f, -0.72f), 0.03f, 0.3f);
                    Cyl(t, Screen, new Vector3(-0.9f, 1.0f, -0.72f), 0.018f, 0.18f);
                    foreach (float gy in new[] { 0.9f, 1.2f }) { Ball(t, Bronze, new Vector3(-0.9f, gy, -0.72f), 0.07f); Pipe(t, Bronze, new Vector3(-0.9f, gy, -0.72f), new Vector3(-0.9f, gy, -0.6f), 0.02f, false); }
                    Cyl(t, Bronze, new Vector3(-0.35f, 1.74f, 0f), 0.04f, 0.12f);
                    Pipe(t, Steel, new Vector3(-0.35f, 1.8f, 0f), new Vector3(-0.35f, 1.8f, 0.42f), 0.018f);
                    Ball(t, Bronze, new Vector3(-0.35f, 1.8f, 0.44f), 0.11f);
                    Emblem(t, new Vector3(-0.6f, 0.85f, -0.62f), 0.2f, new Vector3(-18f, 0f, 0f));
                    // feed-water tank at the back
                    Pill(t, White, new Vector3(-0.5f, 0.55f, 0.66f), 0.25f, 1.2f, new Vector3(0f, 0f, 90f));
                    foreach (float tx in new[] { -0.9f, -0.1f }) Ring(t, Orange, new Vector3(tx, 0.55f, 0.66f), 0.26f, 0.05f, new Vector3(0f, 0f, 90f));
                    HandWheel(t, new Vector3(-0.5f, 0.86f, 0.66f), 0.07f);
                    Dial(t, new Vector3(-1.11f, 0.55f, 0.66f), 0.14f, new Vector3(0f, 90f, 0f));
                    // engine: flyball governor, plate, hazard stripes
                    Pipe(t, Steel, new Vector3(0.62f, 0.7f, 0f), new Vector3(0.62f, 1.12f, 0f), 0.02f, false);
                    Ball(t, Bronze, new Vector3(0.62f, 1.14f, 0f), 0.06f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Pipe(t, Steel, new Vector3(0.62f, 1.08f, 0f), new Vector3(0.62f, 0.94f, s * 0.13f), 0.012f, false);
                        Ball(t, Bronze, new Vector3(0.62f, 0.94f, s * 0.13f), 0.09f);
                    }
                    Plate(t, new Vector3(0.78f, 0.5f, -0.605f), new Vector2(0.3f, 0.08f));
                    Hazard(t, new Vector3(0.9f, 0.15f, -0.905f), new Vector2(1.0f, 0.14f), 6);
                    h = 2.6f; r = 1.5f;
                    return true;
                }
                case "reactor":
                {
                    Cyl(t, White, new Vector3(0f, 0.2f, 0f), 1.9f, 0.4f);
                    Ring(t, Orange, new Vector3(0f, 0.4f, 0f), 1.9f, 0.12f);
                    Bolts(t, new Vector3(0f, 0.22f, 0f), 1.9f, 18, 0.08f);
                    Cyl(t, Bronze, new Vector3(0f, 0.55f, 0f), 0.75f, 0.35f);
                    Ring(t, Orange, new Vector3(0f, 0.72f, 0f), 0.76f, 0.07f);
                    Ball(t, Orange, new Vector3(0f, 1.95f, 0f), 2.6f);
                    Ring(t, Glow(new Color(1f, 0.75f, 0.35f), 3f), new Vector3(0f, 1.95f, 0f), 1.32f, 0.08f);
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                        Box(t, Visor, q * new Vector3(0f, 2.15f, -1.24f), new Vector3(0.4f, 0.28f, 0.06f), 0.08f, q.eulerAngles + new Vector3(-8f, 0f, 0f));
                        Pipe(t, Bronze, q * new Vector3(0f, 0.4f, 1.75f), q * new Vector3(0f, 0.97f, 0.85f), 0.07f);
                    }
                    var cage = Node(t, "Cage", new Vector3(0f, 1.95f, 0f));
                    for (int k = 0; k < 3; k++)
                    {
                        var rq = Quaternion.Euler(35f, k * 120f, 0f);
                        Hoop(cage, Bronze, Vector3.zero, 1.42f, 0.045f, rq.eulerAngles);
                        for (int b = 0; b < 3; b++)
                        {
                            float ba = (b * 120f + k * 40f) * Mathf.Deg2Rad;
                            Ball(cage, Glow(new Color(1f, 0.75f, 0.35f), 3f), rq * new Vector3(Mathf.Cos(ba) * 1.42f, 0f, Mathf.Sin(ba) * 1.42f), 0.1f);
                        }
                    }
                    spinner = cage;
                    Cyl(t, White, new Vector3(0f, 3.3f, 0f), 0.48f, 0.4f);
                    Ring(t, Orange, new Vector3(0f, 3.5f, 0f), 0.48f, 0.08f);
                    Bolts(t, new Vector3(0f, 3.3f, 0f), 0.48f, 10, 0.05f);
                    Pill(t, Bronze, new Vector3(0f, 3.85f, 0f), 0.06f, 0.7f);
                    Lamp(t, new Vector3(0f, 4.15f, 0f), 0.2f);
                    for (int s = -1; s <= 1; s += 2)
                        Pipes(t, Bronze, 0.06f, new Vector3(s * 0.35f, 3.45f, 0f), new Vector3(s * 0.35f, 3.7f, 0f), new Vector3(s * 0.7f, 3.7f, 0f));
                    // control desk at the front
                    Box(t, White, new Vector3(0f, 0.75f, -1.45f), new Vector3(0.9f, 0.7f, 0.4f), 0.12f);
                    Panel(t, new Vector3(0f, 0.85f, -1.66f), new Vector2(0.55f, 0.3f), new Vector3(-12f, 0f, 0f));
                    Vent(t, new Vector3(0f, 0.5f, -1.66f), new Vector2(0.6f, 0.12f), 3);
                    SoapFilm.Plume("N2", t, new Vector3(0f, 4.3f, 0f), new Color(1f, 0.95f, 0.85f, 0.35f), 10f, 0.9f, 1.6f, 3.5f, -0.04f);
                    var lgo = new GameObject("Glow");
                    lgo.transform.SetParent(t, false);
                    lgo.transform.localPosition = Vector3.up * 2.5f;
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 12f; l.intensity = 3f;
                    // rivet rows on the sphere, emblem, coolant pipe flanges and clamps
                    Bolts(t, new Vector3(0f, 2.786f, 0f), 0.996f, 24, 0.05f);
                    Bolts(t, new Vector3(0f, 1.114f, 0f), 0.996f, 24, 0.05f);
                    Emblem(t, new Vector3(0f, 1.55f, -1.245f), 0.3f, new Vector3(-18f, 0f, 0f));
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                        Flange(t, q * new Vector3(0f, 0.42f, 1.75f), 0.12f);
                        Clamp(t, q * new Vector3(0f, 0.685f, 1.3f), 0.07f, Quaternion.FromToRotation(Vector3.up, q * new Vector3(0f, 0.57f, -0.9f)).eulerAngles);
                    }
                    Hatch(t, At(0.755f, 0f, 0.55f), new Vector2(0.34f, 0.24f), Face(0f));
                    Hatch(t, At(0.755f, 180f, 0.55f), new Vector2(0.34f, 0.24f), Face(180f));
                    // desk: keypad on top, dials, lamp; hazard zone on the floor in front
                    Buttons(t, new Vector3(0f, 1.105f, -1.45f), 6, 2, 0.07f, new Vector3(80f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2) Dial(t, new Vector3(s * 0.38f, 0.85f, -1.655f), 0.12f);
                    Lamp(t, new Vector3(0.38f, 1.1f, -1.3f), 0.08f, Red);
                    Lamp(t, new Vector3(-0.38f, 1.1f, -1.3f), 0.08f, Green);
                    Hazard(t, new Vector3(0f, 0.405f, -1.72f), new Vector2(1.0f, 0.14f), 6, new Vector3(90f, 0f, 0f));
                    for (int i = 1; i <= 6; i++)
                    {
                        Vector3 c = Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(0f, 0f, 0.26f);
                        Cyl(t, Steel, new Vector3(c.x, 3.66f, c.z), 0.035f, 0.32f);
                        Turn(t, Orange, new Vector3(c.x, 3.81f, c.z), new[] { V(0f, 0f), V(0.05f, 0f), V(0.05f, 0f), V(0.05f, 0.06f), V(0.03f, 0.08f), V(0f, 0.08f) }, default, 1f, 12);
                    }
                    h = 4.3f; r = 1.9f;
                    return true;
                }
            }
            return false;
        }

        // ========================================================= TREASURES
        // ~0.6 m, centred on the origin, front = +Z. Natural colours, the same soft shapes, lots of surface detail.

        public static bool Treasure(string id, Transform t, Color rarity)
        {
            bool ok = BuildTreasure(id, t, rarity);
            if (ok) Bake(t);
            return ok;
        }

        /// Point on the top of an ellipsoid (centre c, full size s) at normalised radius u (0..1) and angle a.
        static Vector3 OnTop(Vector3 c, Vector3 s, float u, float a) =>
            c + new Vector3(Mathf.Cos(a) * u * s.x * 0.5f, s.y * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)), Mathf.Sin(a) * u * s.z * 0.5f);

        /// Rock matrix the fossil sits in: flattened boulder, lumps round the rim, pebbles, grains, cracks.
        static void Matrix(Transform t, Vector3 c, Vector3 s, Material stone, Material dark, Material grain, System.Random rnd)
        {
            float R() => (float)rnd.NextDouble();
            Ball(t, stone, c, s);
            Ball(t, dark, c + Vector3.down * s.y * 0.2f, new Vector3(s.x * 1.03f, s.y * 0.65f, s.z * 1.03f));
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f + R() * 0.4f, k = 0.22f + R() * 0.16f;
                var p = c + new Vector3(Mathf.Cos(a) * s.x * 0.4f, -s.y * 0.12f, Mathf.Sin(a) * s.z * 0.4f);
                Ball(t, i % 2 == 0 ? stone : dark, p, new Vector3(s.x * k, s.y * (0.55f + R() * 0.35f), s.z * k), new Vector3(0f, R() * 360f, 0f));
            }
            for (int i = 0; i < 14; i++)
            {
                float a = R() * Mathf.PI * 2f, u = 0.5f + R() * 0.45f;
                Ball(t, i % 3 == 0 ? grain : (i % 3 == 1 ? dark : stone), OnTop(c, s, u, a), 0.012f + R() * 0.022f);
            }
            var crack = Matte(new Color(0.18f, 0.15f, 0.14f), 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float a = R() * Mathf.PI * 2f;
                var pts = new Vector3[4];
                for (int k = 0; k < 4; k++) pts[k] = OnTop(c, s, 0.55f + k * 0.13f, a + (R() - 0.5f) * 0.25f) + Vector3.up * 0.002f;
                Pipes(t, crack, 0.004f, pts);
            }
        }

        /// Little museum stand: bronze foot with bolts, orange ring, engraved plate at the front.
        static void Stand(Transform t, Vector3 c, float r, Color rarity)
        {
            Cyl(t, Bronze, c, r, 0.05f);
            Cyl(t, Dark, c + Vector3.down * 0.03f, r * 1.08f, 0.015f);
            Ring(t, Orange, c + Vector3.up * 0.025f, r * 0.98f, 0.02f);
            Bolts(t, c + Vector3.up * 0.026f, r * 0.8f, 8, 0.016f);
            Plate(t, c + new Vector3(0f, 0f, r * 1.0f), new Vector2(r * 0.9f, 0.035f), new Vector3(0f, 180f, 0f));
            Ball(t, Glow(rarity, 2.5f), c + new Vector3(r * 0.62f, 0.005f, r * 0.8f), 0.022f);
        }

        static bool BuildTreasure(string id, Transform t, Color rarity)
        {
            if (!Replaces("treasure_" + id)) return false;
            var glow = Glow(rarity, 2.5f);
            var bone = Matte(new Color(0.92f, 0.86f, 0.72f), 0.45f);
            var boneDark = Matte(new Color(0.66f, 0.55f, 0.42f), 0.4f);
            var rust = Matte(new Color(0.7f, 0.36f, 0.22f), 0.35f);
            var rustDark = Matte(new Color(0.5f, 0.24f, 0.15f), 0.3f);
            var stone = Matte(new Color(0.6f, 0.58f, 0.56f), 0.3f);
            var stoneDark = Matte(new Color(0.42f, 0.4f, 0.39f), 0.3f);
            var redStone = Matte(new Color(0.72f, 0.42f, 0.3f), 0.3f);
            var redStoneDark = Matte(new Color(0.5f, 0.28f, 0.2f), 0.3f);
            var gold = Matte(new Color(0.95f, 0.72f, 0.35f), 0.8f, 1f);
            var metal = Matte(new Color(0.7f, 0.72f, 0.75f), 0.85f, 1f);
            var black = Matte(new Color(0.06f, 0.06f, 0.08f), 0.95f, 0.2f);
            var whiteM = Matte(Color.white, 0.7f);
            var rnd = new System.Random(id.GetHashCode());
            float R() => (float)rnd.NextDouble();
            switch (id)
            {
                case "trilobite":
                {
                    Matrix(t, new Vector3(0f, -0.21f, 0f), new Vector3(0.74f, 0.16f, 0.66f), redStone, redStoneDark, bone, rnd);
                    // head shield (cephalon) with central bulge, genal spines, three glowing eyes with facets
                    Ball(t, rust, new Vector3(0f, -0.1f, 0.17f), new Vector3(0.4f, 0.15f, 0.2f));
                    Ball(t, rustDark, new Vector3(0f, -0.06f, 0.18f), new Vector3(0.11f, 0.1f, 0.15f));
                    Ring(t, rustDark, new Vector3(0f, -0.11f, 0.17f), 0.2f, 0.025f);
                    for (int s = -1; s <= 1; s += 2)
                        Taper(t, rust, Curve(new Vector3(s * 0.15f, -0.11f, 0.13f), new Vector3(s * 0.2f, -0.115f, 0.06f), new Vector3(s * 0.22f, -0.12f, -0.02f), new Vector3(s * 0.21f, -0.13f, -0.1f), 10), 0.03f, 0.004f, 12);
                    for (int e = -1; e <= 1; e++)
                    {
                        var ep = new Vector3(e * 0.085f, -0.04f, 0.24f);
                        Ball(t, black, ep, 0.06f);
                        Ball(t, glow, ep + new Vector3(0f, 0.008f, 0.014f), 0.04f);
                        Ring(t, rustDark, ep, 0.034f, 0.014f, new Vector3(70f, 0f, 0f));
                        for (int k = 0; k < 5; k++) Ball(t, whiteM, ep + Quaternion.Euler(0f, 0f, k * 72f) * new Vector3(0.016f, 0f, 0f) + new Vector3(0f, 0.01f, 0.026f), 0.006f);
                    }
                    // thorax: 8 segments, axial rings, side lobes ending in little spines, glowing nodes
                    for (int k = 0; k < 8; k++)
                    {
                        float z = 0.07f - k * 0.04f, w = 0.36f - Mathf.Abs(k - 2f) * 0.012f;
                        Ball(t, k % 2 == 0 ? rust : rustDark, new Vector3(0f, -0.1f, z), new Vector3(w, 0.12f, 0.05f));
                        Ball(t, rustDark, new Vector3(0f, -0.05f, z), new Vector3(0.09f, 0.07f, 0.045f));
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Ball(t, rust, new Vector3(s * w * 0.32f, -0.08f, z), new Vector3(w * 0.3f, 0.07f, 0.042f));
                            Cone(t, rustDark, new Vector3(s * w * 0.46f, -0.12f, z), 0.012f, 0.06f, new Vector3(0f, 0f, -s * 100f));
                        }
                        if (k % 2 == 1) Ball(t, glow, new Vector3(0f, -0.015f, z), 0.025f);
                    }
                    // tail shield and spine
                    Ball(t, rust, new Vector3(0f, -0.1f, -0.29f), new Vector3(0.24f, 0.1f, 0.12f));
                    for (int k = 0; k < 3; k++) Ring(t, rustDark, new Vector3(0f, -0.08f, -0.27f - k * 0.025f), 0.045f - k * 0.008f, 0.012f, new Vector3(90f, 0f, 0f));
                    Taper(t, rustDark, Curve(new Vector3(0f, -0.1f, -0.33f), new Vector3(0f, -0.105f, -0.37f), new Vector3(0f, -0.115f, -0.41f), new Vector3(0f, -0.13f, -0.45f), 8), 0.022f, 0.003f, 10);
                    // antennae and legs
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Pipes(t, rustDark, 0.007f, new Vector3(s * 0.04f, -0.11f, 0.26f), new Vector3(s * 0.09f, -0.09f, 0.33f), new Vector3(s * 0.16f, -0.11f, 0.37f));
                        for (int k = 0; k < 5; k++)
                            Pipes(t, rustDark, 0.01f, new Vector3(s * 0.14f, -0.14f, 0.06f - k * 0.07f), new Vector3(s * 0.23f, -0.15f, 0.05f - k * 0.075f), new Vector3(s * 0.27f, -0.18f, 0.07f - k * 0.075f));
                    }
                    return true;
                }
                case "spiral":
                {
                    // turban shell: one coiled tube whose whorls touch as it grows, growth ribs, knobs on the shoulder,
                    // a lip round the aperture with the glow inside
                    Matrix(t, new Vector3(0f, -0.23f, 0f), new Vector3(0.6f, 0.13f, 0.5f), stone, stoneDark, bone, rnd);
                    var shell = Matte(new Color(0.62f, 0.4f, 0.75f), 0.6f);
                    var shell2 = Matte(new Color(0.88f, 0.55f, 0.32f), 0.55f);
                    const float turns = 3f, g = 1.9f, tanA = 1.19f, k = 0.405f;
                    float R0 = 0.2f / Mathf.Pow(g, turns);
                    var face = Quaternion.Euler(0f, -90f, 0f);
                    const int N = 135;
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int i = 0; i <= N; i++)
                    {
                        float u = turns * i / N, th = u * Mathf.PI * 2f, Rr = R0 * Mathf.Pow(g, u);
                        pts.Add(face * new Vector3(Mathf.Cos(th) * Rr, -0.1f + (0.2f - Rr) / tanA, Mathf.Sin(th) * Rr));
                        rad.Add(k * Rr * (1f + 0.06f * Mathf.Sin(th * 9f)) * (i >= N - 2 ? 1.12f : 1f));
                    }
                    for (int a = 0; a < N; a += 9)
                    {
                        int b = Mathf.Min(N, a + 9);
                        Tube(t, (a / 9) % 2 == 0 ? shell : shell2, pts.GetRange(a, b - a + 1), rad.GetRange(a, b - a + 1), 14);
                    }
                    for (int i = 40; i < N - 2; i += 6)
                    {
                        Vector3 c0 = pts[i], tan = (pts[i + 1] - pts[i - 1]).normalized;
                        Vector3 outw = Vector3.ProjectOnPlane(new Vector3(c0.x, 0f, c0.z), tan).normalized;
                        Vector3 dir = (outw + Vector3.up * 0.8f).normalized;
                        Cone(t, shell2, c0 + dir * rad[i] * 0.85f, rad[i] * 0.16f, rad[i] * 0.5f, Quaternion.FromToRotation(Vector3.up, dir).eulerAngles);
                    }
                    Vector3 endT = (pts[N] - pts[N - 1]).normalized;
                    Hoop(t, bone, pts[N], rad[N] * 1.02f, rad[N] * 0.14f, Quaternion.FromToRotation(Vector3.up, endT).eulerAngles);
                    Ball(t, glow, pts[N] + endT * 0.004f, new Vector3(rad[N] * 1.6f, rad[N] * 1.6f, rad[N] * 0.45f), Quaternion.LookRotation(endT).eulerAngles);
                    return true;
                }
                case "tooth":
                {
                    Matrix(t, new Vector3(0f, -0.24f, 0f), new Vector3(0.52f, 0.11f, 0.36f), stone, stoneDark, bone, rnd);
                    // jaw fragment: thick curved bone, gum ridge, empty sockets
                    var jaw = new List<Vector3>(); var jawR = new List<float>(); var gum = new List<Vector3>();
                    for (int i = 0; i <= 16; i++)
                    {
                        float x = -0.25f + i * (0.5f / 16f);
                        var q = new Vector3(x, -0.17f + Mathf.Abs(x) * 0.12f, -Mathf.Abs(x) * 0.15f);
                        jaw.Add(q); jawR.Add(0.06f * (1f + 0.08f * Mathf.Sin(i * 1.7f)));
                        gum.Add(q + new Vector3(0f, 0.045f, 0.012f));
                    }
                    Tube(t, boneDark, jaw, jawR, 16);
                    Tube(t, bone, gum, 0.032f, 12);
                    foreach (float sx in new[] { -0.225f, -0.135f, 0.135f, 0.225f })
                        Ball(t, black, new Vector3(sx, -0.125f + Mathf.Abs(sx) * 0.12f, -Mathf.Abs(sx) * 0.15f + 0.03f), 0.022f);
                    // five fangs curving back, the big one in the middle; serrated rear edges, growth collar at the root
                    float[] xs = { -0.18f, -0.09f, 0f, 0.09f, 0.18f }, hs = { 0.18f, 0.3f, 0.48f, 0.28f, 0.16f }, lean = { 0.25f, 0.12f, -0.04f, -0.15f, -0.28f };
                    for (int i = 0; i < 5; i++)
                    {
                        float br = i == 2 ? 0.07f : 0.048f;
                        var root = new Vector3(xs[i], -0.13f + Mathf.Abs(xs[i]) * 0.12f, -Mathf.Abs(xs[i]) * 0.15f);
                        Vector3 side = new Vector3(lean[i], 0f, 0f);
                        var fang = Curve(root, root + Vector3.up * hs[i] * 0.4f, root + Vector3.up * hs[i] * 0.75f + side * hs[i] * 0.3f + Vector3.back * hs[i] * 0.12f,
                                         root + Vector3.up * hs[i] + side * hs[i] * 0.55f + Vector3.back * hs[i] * 0.3f, 12);
                        Taper(t, bone, fang, br, 0.004f, 16);
                        for (int k = 3; k < 11; k += 2)
                        {
                            float u = k / 12f;
                            Vector3 tg = (fang[k + 1] - fang[k - 1]).normalized;
                            Vector3 back = Vector3.ProjectOnPlane(Vector3.back, tg).normalized;
                            Ball(t, boneDark, fang[k] + back * br * (1f - u) * 0.95f, Mathf.Max(0.008f, br * 0.28f * (1f - u)));
                        }
                        Hoop(t, boneDark, root + Vector3.up * 0.012f, br * 0.98f, 0.008f);
                    }
                    Taper(t, glow, Curve(new Vector3(0f, -0.1f, 0.052f), new Vector3(0f, 0.04f, 0.05f), new Vector3(0f, 0.16f, 0.02f), new Vector3(0f, 0.26f, -0.02f), 8), 0.022f, 0.004f);
                    return true;
                }
                case "ammonite":
                {
                    // planispiral shell half sunk in its slab: one coiled tube, whorls touching, ribs, gold suture lines, beaded keel
                    Ball(t, stoneDark, new Vector3(0f, -0.02f, -0.06f), new Vector3(0.66f, 0.62f, 0.16f));
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        Ball(t, i % 2 == 0 ? stone : stoneDark, new Vector3(Mathf.Cos(a) * 0.27f, -0.02f + Mathf.Sin(a) * 0.25f, -0.06f), new Vector3(0.14f, 0.14f, 0.15f + R() * 0.04f));
                    }
                    for (int i = 0; i < 12; i++) Ball(t, i % 3 == 0 ? bone : stone, new Vector3(-0.25f + R() * 0.5f, -0.25f + R() * 0.46f, -0.14f), 0.02f + R() * 0.02f);
                    var opal = Art.Emissive(new Color(0.55f, 0.7f, 0.9f), new Color(0.6f, 1.1f, 1.6f));
                    var opal2 = Matte(new Color(0.78f, 0.52f, 0.88f), 0.85f);
                    const float turns = 3f, g = 2.2f, k = 0.375f;
                    float R0 = 0.19f / Mathf.Pow(g, turns);
                    const int N = 160;
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int i = 0; i <= N; i++)
                    {
                        float u = turns * i / N, th = -u * Mathf.PI * 2f, Rr = R0 * Mathf.Pow(g, u);
                        pts.Add(new Vector3(Mathf.Cos(th) * Rr, Mathf.Sin(th) * Rr, 0.01f));
                        rad.Add(k * Rr * (1f + 0.07f * Mathf.Abs(Mathf.Sin(th * 7f))));
                    }
                    for (int a = 0; a < N; a += 10)
                    {
                        int b = Mathf.Min(N, a + 10);
                        Tube(t, (a / 10) % 2 == 0 ? opal : opal2, pts.GetRange(a, b - a + 1), rad.GetRange(a, b - a + 1), 14);
                    }
                    for (int i = 20; i < N; i += 6)
                    {
                        Vector3 tan = (pts[Mathf.Min(N, i + 1)] - pts[i - 1]).normalized;
                        Hoop(t, gold, pts[i], rad[i] * 1.01f, Mathf.Max(0.0025f, rad[i] * 0.05f), Quaternion.FromToRotation(Vector3.up, tan).eulerAngles);
                    }
                    for (int i = N - 50; i <= N; i += 4)
                    {
                        Vector3 outw = new Vector3(pts[i].x, pts[i].y, 0f).normalized;
                        Ball(t, gold, pts[i] + outw * rad[i] * 0.98f, Mathf.Max(0.012f, rad[i] * 0.22f));
                    }
                    Vector3 endT = (pts[N] - pts[N - 1]).normalized;
                    Hoop(t, gold, pts[N], rad[N] * 1.05f, rad[N] * 0.12f, Quaternion.FromToRotation(Vector3.up, endT).eulerAngles);
                    Ball(t, glow, new Vector3(0f, 0f, 0.03f), 0.045f);
                    return true;
                }
                case "skull":
                {
                    Matrix(t, new Vector3(0f, -0.25f, -0.02f), new Vector3(0.5f, 0.1f, 0.5f), stone, stoneDark, bone, rnd);
                    // cranium with sutures, cheekbones, long snout, jaw with teeth rows
                    Ball(t, bone, new Vector3(0f, 0.02f, -0.08f), new Vector3(0.34f, 0.3f, 0.36f));
                    Pipes(t, boneDark, 0.005f, new Vector3(0f, 0.17f, -0.2f), new Vector3(0.02f, 0.17f, -0.1f), new Vector3(-0.01f, 0.165f, 0f), new Vector3(0f, 0.14f, 0.06f));
                    Pipes(t, boneDark, 0.004f, new Vector3(-0.15f, 0.09f, -0.1f), new Vector3(-0.07f, 0.155f, -0.12f), new Vector3(0.07f, 0.155f, -0.11f), new Vector3(0.15f, 0.09f, -0.08f));
                    for (int s = -1; s <= 1; s += 2) Ball(t, bone, new Vector3(s * 0.13f, -0.04f, 0.04f), new Vector3(0.1f, 0.08f, 0.16f));
                    Ball(t, bone, new Vector3(0f, -0.05f, 0.1f), new Vector3(0.22f, 0.15f, 0.22f));
                    Cone(t, bone, new Vector3(0f, -0.05f, 0.14f), 0.075f, 0.22f, new Vector3(90f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2) Ball(t, black, new Vector3(s * 0.025f, -0.03f, 0.3f), new Vector3(0.022f, 0.012f, 0.02f));
                    Cone(t, boneDark, new Vector3(0f, -0.11f, 0.1f), 0.06f, 0.2f, new Vector3(100f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = 0; k < 5; k++)
                        {
                            float z = 0.13f + k * 0.035f, x = s * (0.05f - k * 0.008f);
                            Cone(t, whiteM, new Vector3(x, -0.085f, z), 0.009f, 0.035f, new Vector3(180f, 0f, 0f));
                            Cone(t, whiteM, new Vector3(x * 0.9f, -0.105f, z - 0.01f), 0.008f, 0.03f);
                        }
                    // three eyes per side... no: two big sockets + a third on the brow, glowing
                    for (int e = -1; e <= 1; e += 2)
                    {
                        Ball(t, black, new Vector3(e * 0.085f, 0.07f, 0.08f), 0.08f);
                        Ball(t, glow, new Vector3(e * 0.085f, 0.07f, 0.11f), 0.03f);
                        Ring(t, boneDark, new Vector3(e * 0.085f, 0.07f, 0.095f), 0.042f, 0.014f, new Vector3(80f, 0f, 0f));
                    }
                    Ball(t, black, new Vector3(0f, 0.14f, 0.06f), 0.05f);
                    Ball(t, glow, new Vector3(0f, 0.14f, 0.08f), 0.022f);
                    // crest of spikes and two horns sweeping back
                    Ball(t, boneDark, new Vector3(0f, 0.17f, -0.1f), new Vector3(0.05f, 0.1f, 0.3f));
                    for (int k = 0; k < 5; k++) Cone(t, boneDark, new Vector3(0f, 0.2f, -0.2f + k * 0.055f), 0.018f, 0.08f - Mathf.Abs(k - 2) * 0.012f, new Vector3(-20f, 0f, 0f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var horn = Curve(new Vector3(s * 0.12f, 0.1f, -0.1f), new Vector3(s * 0.2f, 0.16f, -0.13f), new Vector3(s * 0.24f, 0.2f, -0.25f), new Vector3(s * 0.2f, 0.14f, -0.33f), 14);
                        Taper(t, boneDark, horn, 0.04f, 0.003f, 14);
                        for (int k = 2; k < 11; k += 2)
                            Hoop(t, bone, horn[k], Mathf.Lerp(0.04f, 0.003f, k / 14f) * 1.03f, 0.005f, Quaternion.FromToRotation(Vector3.up, horn[k + 1] - horn[k - 1]).eulerAngles);
                    }
                    return true;
                }
                case "olympian":
                {
                    Matrix(t, new Vector3(0f, -0.25f, 0f), new Vector3(0.56f, 0.1f, 0.44f), redStone, redStoneDark, bone, rnd);
                    // vertebra body with growth rings and a dished face
                    Cyl(t, bone, new Vector3(0f, -0.11f, 0f), 0.17f, 0.2f);
                    foreach (float ry in new[] { -0.19f, -0.14f, -0.08f, -0.02f }) Ring(t, boneDark, new Vector3(0f, ry, 0f), 0.172f, 0.025f);
                    Cyl(t, boneDark, new Vector3(0f, -0.005f, 0f), 0.13f, 0.01f);
                    Ball(t, bone, new Vector3(0f, 0.07f, 0f), new Vector3(0.26f, 0.16f, 0.24f));
                    Ring(t, bone, new Vector3(0f, 0.1f, 0.02f), 0.08f, 0.04f, new Vector3(90f, 0f, 0f));
                    Ball(t, black, new Vector3(0f, 0.1f, 0.02f), new Vector3(0.07f, 0.07f, 0.05f));
                    // seven radiating spines, crystal joints, knobbly tips
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (-60f + i * 20f) * Mathf.Deg2Rad;
                        Vector3 root = new Vector3(Mathf.Sin(a) * 0.08f, 0.12f, 0f), tip = new Vector3(Mathf.Sin(a) * 0.3f, 0.12f + Mathf.Cos(a) * 0.22f, -0.04f - Mathf.Abs(a) * 0.03f);
                        Taper(t, bone, Curve(root, Vector3.Lerp(root, tip, 0.35f) + Vector3.back * 0.01f, Vector3.Lerp(root, tip, 0.7f) + Vector3.back * 0.015f, tip, 10), 0.024f, 0.004f, 12);
                        Ball(t, glow, Vector3.Lerp(root, tip, 0.45f), 0.036f);
                        Ring(t, boneDark, Vector3.Lerp(root, tip, 0.45f), 0.024f, 0.01f, Quaternion.FromToRotation(Vector3.up, tip - root).eulerAngles);
                        Ball(t, boneDark, Vector3.Lerp(root, tip, 0.75f), 0.03f);
                    }
                    // transverse processes with knobs and facets
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Pipe(t, bone, new Vector3(s * 0.12f, -0.05f, 0f), new Vector3(s * 0.3f, -0.1f, 0.02f), 0.026f);
                        Ball(t, boneDark, new Vector3(s * 0.31f, -0.1f, 0.02f), 0.06f);
                        Ball(t, boneDark, new Vector3(s * 0.08f, 0.13f, -0.05f), new Vector3(0.05f, 0.03f, 0.05f));
                    }
                    return true;
                }
                case "symbiote":
                {
                    var flesh = Matte(new Color(0.8f, 0.38f, 0.36f), 0.5f);
                    var fleshDark = Matte(new Color(0.6f, 0.24f, 0.24f), 0.4f);
                    Matrix(t, new Vector3(0f, -0.26f, 0f), new Vector3(0.54f, 0.08f, 0.48f), stone, stoneDark, bone, rnd);
                    // one coiled, segmented body rising to the hooded head; tiny legs underneath, glowing spots on the back
                    const int N = 140;
                    var pts = new List<Vector3>(); var rad = new List<float>();
                    for (int i = 0; i <= N; i++)
                    {
                        float u = i / (float)N, th = u * Mathf.PI * 2f * 3.2f;
                        float Rr = 0.2f - 0.12f * u, rr = 0.1f - 0.05f * u;
                        pts.Add(new Vector3(Mathf.Cos(th) * Rr, -0.2f + 0.28f * u, Mathf.Sin(th) * Rr));
                        rad.Add(rr * (1f + 0.12f * Mathf.Abs(Mathf.Sin(th * 6f))));
                    }
                    for (int a = 0; a < N; a += 7)
                    {
                        int b = Mathf.Min(N, a + 7);
                        Tube(t, (a / 7) % 3 == 0 ? fleshDark : flesh, pts.GetRange(a, b - a + 1), rad.GetRange(a, b - a + 1), 14);
                    }
                    for (int i = 4; i < N; i += 6)
                    {
                        Vector3 c0 = pts[i], outw = new Vector3(c0.x, 0f, c0.z).normalized;
                        Taper(t, fleshDark, new[] { c0 + outw * rad[i] * 0.6f + Vector3.down * rad[i] * 0.5f, c0 + outw * rad[i] * 1.1f + Vector3.down * rad[i] * 0.9f,
                            c0 + outw * rad[i] * 1.4f + Vector3.down * rad[i] * 1.3f }, 0.009f, 0.003f);
                        if (i % 18 == 4) Ball(t, glow, c0 + Vector3.up * rad[i] * 0.85f, 0.024f);
                    }
                    // neck, hood with spines, eyes, fangs, mouth
                    Tube(t, flesh, Curve(pts[N], pts[N] + new Vector3(0f, 0.05f, 0f), new Vector3(0f, 0.13f, 0.03f), new Vector3(0f, 0.17f, 0.07f), 8), 0.045f);
                    Ball(t, flesh, new Vector3(0f, 0.18f, 0.08f), new Vector3(0.26f, 0.15f, 0.2f));
                    Ball(t, fleshDark, new Vector3(0f, 0.2f, 0.02f), new Vector3(0.36f, 0.2f, 0.08f));
                    for (int k = 0; k < 7; k++)
                    {
                        float a = (-60f + k * 20f) * Mathf.Deg2Rad;
                        Cone(t, fleshDark, new Vector3(Mathf.Sin(a) * 0.16f, 0.2f + Mathf.Cos(a) * 0.08f, 0.0f), 0.012f, 0.05f, new Vector3(0f, 0f, -a * Mathf.Rad2Deg));
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Ball(t, whiteM, new Vector3(s * 0.06f, 0.21f, 0.15f), 0.06f);
                        Ball(t, glow, new Vector3(s * 0.06f, 0.21f, 0.175f), 0.03f);
                        Ball(t, black, new Vector3(s * 0.06f, 0.215f, 0.183f), 0.012f);
                        Cone(t, whiteM, new Vector3(s * 0.03f, 0.13f, 0.16f), 0.01f, 0.04f, new Vector3(180f, 0f, 0f));
                    }
                    Ball(t, fleshDark, new Vector3(0f, 0.14f, 0.16f), new Vector3(0.08f, 0.02f, 0.03f));
                    return true;
                }
                case "stalker":
                {
                    var carapace = Matte(new Color(0.2f, 0.18f, 0.17f), 0.85f);
                    var carapace2 = Matte(new Color(0.32f, 0.3f, 0.28f), 0.8f);
                    Matrix(t, new Vector3(0f, -0.25f, 0f), new Vector3(0.56f, 0.09f, 0.66f), stone, stoneDark, bone, rnd);
                    Ball(t, carapace, new Vector3(0f, -0.02f, -0.08f), new Vector3(0.28f, 0.22f, 0.5f), new Vector3(-8f, 0f, 0f));
                    for (int k = 0; k < 6; k++)
                    {
                        float z = -0.28f + k * 0.07f;
                        Ring(t, carapace2, new Vector3(0f, 0.0f - k * 0.002f, z), 0.12f - Mathf.Abs(k - 2.5f) * 0.012f, 0.022f, new Vector3(80f, 0f, 0f));
                        Cone(t, carapace2, new Vector3(0f, 0.08f - Mathf.Abs(k - 2.5f) * 0.008f, z), 0.016f, 0.05f, new Vector3(-20f, 0f, 0f));
                    }
                    Ball(t, glow, new Vector3(0f, 0.08f, 0.04f), 0.035f);
                    Ball(t, glow, new Vector3(0f, 0.06f, -0.18f), 0.025f);
                    // six jointed legs
                    for (int s = -1; s <= 1; s += 2)
                        for (int k = 0; k < 3; k++)
                        {
                            float z = 0.0f - k * 0.13f;
                            Taper(t, carapace2, Bends(new[] { new Vector3(s * 0.11f, -0.07f, z), new Vector3(s * 0.21f, -0.02f, z + 0.02f), new Vector3(s * 0.27f, -0.2f, z + 0.04f) }, 0.03f), 0.018f, 0.004f, 10);
                            Ball(t, carapace, new Vector3(s * 0.207f, -0.025f, z + 0.02f), 0.032f);
                        }
                    // skull-like head, jaw of needle teeth, eye cluster, mandibles
                    Ball(t, bone, new Vector3(0f, -0.06f, 0.17f), new Vector3(0.2f, 0.1f, 0.22f));
                    Ball(t, bone, new Vector3(0f, -0.12f, 0.15f), new Vector3(0.17f, 0.07f, 0.2f));
                    for (int i = 0; i < 7; i++)
                    {
                        float a = (-60f + i * 20f) * Mathf.Deg2Rad;
                        Cone(t, whiteM, new Vector3(Mathf.Sin(a) * 0.08f, -0.09f, 0.16f + Mathf.Cos(a) * 0.1f), 0.011f, 0.045f, new Vector3(180f, 0f, 0f));
                        Cone(t, whiteM, new Vector3(Mathf.Sin(a) * 0.075f, -0.1f, 0.15f + Mathf.Cos(a) * 0.09f), 0.01f, 0.04f);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Ball(t, black, new Vector3(s * 0.07f, 0.0f, 0.16f), new Vector3(0.06f, 0.05f, 0.07f));
                        Ball(t, glow, new Vector3(s * 0.075f, 0.008f, 0.19f), 0.015f);
                        Ball(t, black, new Vector3(s * 0.035f, 0.03f, 0.2f), 0.025f);
                        Pipes(t, carapace2, 0.01f, new Vector3(s * 0.07f, -0.1f, 0.24f), new Vector3(s * 0.08f, -0.11f, 0.31f), new Vector3(s * 0.03f, -0.12f, 0.35f));
                    }
                    return true;
                }
                case "stromatolite":
                {
                    var red = Matte(new Color(0.78f, 0.38f, 0.3f), 0.3f);
                    var cream = Matte(new Color(0.88f, 0.8f, 0.66f), 0.35f);
                    for (int k = 0; k < 14; k++)
                        Ball(t, k % 3 == 0 ? stone : (k % 3 == 1 ? red : cream), new Vector3(0f, -0.22f + k * 0.018f, 0f), new Vector3(0.62f - k * 0.036f, 0.3f - k * 0.015f, 0.56f - k * 0.033f));
                    // knobbly columns on top, each with its own layers
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i / 7f * Mathf.PI * 2f, rr = i == 0 ? 0f : 0.12f;
                        var b = new Vector3(Mathf.Cos(a) * rr, 0.0f, Mathf.Sin(a) * rr);
                        for (int k = 0; k < 4; k++) Ball(t, k % 2 == 0 ? red : cream, b + Vector3.up * (0.02f + k * 0.02f), new Vector3(0.1f - k * 0.015f, 0.06f, 0.1f - k * 0.015f));
                    }
                    Ball(t, glow, new Vector3(0f, 0.12f, 0f), 0.05f);
                    // bubbles of trapped oxygen, pebbles round the foot, cracks
                    for (int i = 0; i < 10; i++)
                    {
                        float a = R() * 6.28f, u = 0.3f + R() * 0.6f;
                        Ball(t, Glass, OnTop(new Vector3(0f, -0.15f, 0f), new Vector3(0.5f, 0.26f, 0.46f), u, a), 0.02f + R() * 0.015f);
                    }
                    for (int i = 0; i < 10; i++) { float a = R() * 6.28f; Ball(t, stoneDark, new Vector3(Mathf.Cos(a) * 0.3f, -0.21f, Mathf.Sin(a) * 0.27f), 0.04f + R() * 0.05f); }
                    return true;
                }
                case "biofilm":
                {
                    // chipped stone slab with a glowing mat, branching veins, raised colonies and droplets
                    Box(t, stone, Vector3.zero, new Vector3(0.5f, 0.1f, 0.45f), 0.04f);
                    Box(t, stoneDark, new Vector3(0f, -0.04f, 0f), new Vector3(0.52f, 0.04f, 0.47f), 0.02f);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i / 9f * Mathf.PI * 2f;
                        Ball(t, i % 2 == 0 ? stone : stoneDark, new Vector3(Mathf.Cos(a) * 0.25f, -0.01f, Mathf.Sin(a) * 0.22f), new Vector3(0.1f, 0.08f + R() * 0.04f, 0.1f));
                    }
                    var film = Glow(new Color(0.35f, 0.9f, 0.4f), 1.4f);
                    var vein = Glow(new Color(0.6f, 1f, 0.55f), 2.4f);
                    Box(t, film, new Vector3(0f, 0.052f, 0f), new Vector3(0.36f, 0.01f, 0.32f), 0.005f);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36f * Mathf.Deg2Rad;
                        var mid = new Vector3(Mathf.Cos(a) * 0.09f, 0.06f, Mathf.Sin(a) * 0.08f);
                        var end = new Vector3(Mathf.Cos(a) * 0.16f, 0.06f, Mathf.Sin(a) * 0.14f);
                        Pipe(t, vein, new Vector3(0f, 0.06f, 0f), mid, 0.006f, false);
                        Pipe(t, vein, mid, end, 0.005f, false);
                        Pipe(t, vein, mid, mid + new Vector3(Mathf.Cos(a + 0.6f) * 0.05f, 0f, Mathf.Sin(a + 0.6f) * 0.05f), 0.004f, false);
                        Ball(t, vein, end, 0.014f);
                    }
                    Ball(t, glow, new Vector3(0f, 0.065f, 0f), new Vector3(0.07f, 0.03f, 0.07f));
                    for (int i = 0; i < 9; i++) Ball(t, film, new Vector3(-0.15f + R() * 0.3f, 0.057f, -0.13f + R() * 0.26f), new Vector3(0.035f, 0.02f, 0.035f));
                    for (int i = 0; i < 6; i++) Ball(t, Glass, new Vector3(-0.15f + R() * 0.3f, 0.065f, -0.13f + R() * 0.26f), 0.018f);
                    return true;
                }
                case "salt_microbe":
                {
                    Stand(t, new Vector3(0f, -0.25f, 0f), 0.17f, rarity);
                    Cyl(t, Bronze, new Vector3(0f, -0.21f, 0f), 0.11f, 0.04f);
                    Ring(t, gold, new Vector3(0f, -0.19f, 0f), 0.12f, 0.025f);
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f, 0f);
                        Pipes(t, gold, 0.01f, q * new Vector3(0f, -0.2f, 0.1f), q * new Vector3(0f, -0.12f, 0.17f), q * new Vector3(0f, -0.05f, 0.19f));
                        Ball(t, gold, q * new Vector3(0f, -0.05f, 0.19f), 0.025f);
                    }
                    Ball(t, Glass, new Vector3(0f, -0.02f, 0f), 0.38f);
                    var salt = Matte(new Color(1f, 0.68f, 0.74f), 0.75f);
                    var salt2 = Matte(new Color(1f, 0.85f, 0.88f), 0.8f);
                    for (int i = 0; i < 10; i++)
                        Art.MeshObject("Salt", t, Art.Crystal, i % 3 == 0 ? salt2 : salt, new Vector3(-0.1f + R() * 0.2f, -0.17f, -0.1f + R() * 0.2f),
                            new Vector3(0.18f + R() * 0.1f, 0.12f + R() * 0.15f, 0.18f + R() * 0.1f), Quaternion.Euler(R() * 40f - 20f, R() * 360f, R() * 40f - 20f));
                    // the microbe: glowing cell with a nucleus and cilia
                    Ball(t, Glass, new Vector3(0.03f, 0.04f, 0f), 0.1f);
                    Ball(t, glow, new Vector3(0.03f, 0.04f, 0f), 0.05f);
                    Ball(t, whiteM, new Vector3(0.045f, 0.05f, 0.02f), 0.018f);
                    for (int k = 0; k < 10; k++)
                    {
                        var d = Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up;
                        Pipe(t, glow, new Vector3(0.03f, 0.04f, 0f) + d * 0.045f, new Vector3(0.03f, 0.04f, 0f) + d * 0.075f, 0.004f, false);
                    }
                    return true;
                }
                case "ice_seed":
                {
                    Stand(t, new Vector3(0f, -0.235f, 0f), 0.24f, rarity);
                    Box(t, Glass, Vector3.zero, new Vector3(0.38f, 0.38f, 0.38f), 0.08f);
                    Box(t, Matte(new Color(0.85f, 0.93f, 1f), 0.9f), new Vector3(0f, -0.17f, 0f), new Vector3(0.36f, 0.05f, 0.36f), 0.02f);
                    // frost on the edges and corners
                    var frost = Matte(new Color(0.92f, 0.97f, 1f), 0.6f);
                    for (int sx = -1; sx <= 1; sx += 2)
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Ball(t, frost, new Vector3(sx * 0.15f, 0.15f, sz * 0.15f), 0.06f);
                            Pipe(t, frost, new Vector3(sx * 0.16f, -0.14f, sz * 0.16f), new Vector3(sx * 0.16f, 0.12f, sz * 0.16f), 0.012f, false);
                        }
                    var seed = Matte(new Color(0.55f, 0.3f, 0.75f), 0.4f);
                    var seed2 = Matte(new Color(0.75f, 0.5f, 0.9f), 0.5f);
                    Ball(t, seed, Vector3.zero, 0.14f);
                    for (int i = 0; i < 30; i++)
                    {
                        var d = Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up;
                        Cone(t, i % 3 == 0 ? seed2 : seed, d * 0.05f, 0.012f, 0.07f + R() * 0.05f, Quaternion.FromToRotation(Vector3.up, d).eulerAngles);
                        if (i % 4 == 0) Ball(t, seed2, d * 0.07f, 0.02f);
                    }
                    for (int s = -1; s <= 1; s += 2) { Ball(t, glow, new Vector3(s * 0.025f, 0.02f, 0.065f), 0.03f); Ball(t, black, new Vector3(s * 0.025f, 0.022f, 0.08f), 0.01f); }
                    for (int i = 0; i < 12; i++) Ball(t, Glass, new Vector3(-0.13f + R() * 0.26f, -0.12f + R() * 0.26f, -0.13f + R() * 0.26f), 0.015f + R() * 0.02f);
                    return true;
                }
                case "spore":
                {
                    var cap = Matte(new Color(0.55f, 0.3f, 0.8f), 0.6f);
                    var capDark = Matte(new Color(0.35f, 0.2f, 0.55f), 0.4f);
                    var stem = Matte(new Color(0.4f, 0.42f, 0.78f), 0.5f);
                    Matrix(t, new Vector3(0f, -0.26f, 0f), new Vector3(0.5f, 0.08f, 0.46f), stoneDark, black, bone, rnd);
                    // stem: bulbous foot, fibrous shaft, skirt (annulus) under the cap
                    Turn(t, stem, new Vector3(0f, -0.27f, 0f), new[] { V(0f, 0f), V(0.1f, 0f), V(0.13f, 0.04f), V(0.12f, 0.08f), V(0.085f, 0.12f), V(0.075f, 0.22f), V(0.07f, 0.24f),
                        V(0.13f, 0.2f), V(0.135f, 0.19f), V(0.08f, 0.255f), V(0.068f, 0.3f), V(0.06f, 0.33f), V(0f, 0.33f) }, default, 1f, 32);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        Pipe(t, stem, new Vector3(Mathf.Cos(a) * 0.08f, -0.16f, Mathf.Sin(a) * 0.08f), new Vector3(Mathf.Cos(a) * 0.072f, -0.05f, Mathf.Sin(a) * 0.072f), 0.012f, false);
                        Taper(t, stem, Curve(new Vector3(Mathf.Cos(a) * 0.1f, -0.25f, Mathf.Sin(a) * 0.1f), new Vector3(Mathf.Cos(a) * 0.16f, -0.25f, Mathf.Sin(a) * 0.16f),
                            new Vector3(Mathf.Cos(a + 0.3f) * 0.2f, -0.255f, Mathf.Sin(a + 0.3f) * 0.2f), new Vector3(Mathf.Cos(a + 0.4f) * 0.24f, -0.27f, Mathf.Sin(a + 0.4f) * 0.24f), 8), 0.016f, 0.004f);
                    }
                    // cap: domed, curled rim, gills underneath, spots on top
                    Turn(t, cap, new Vector3(0f, 0.04f, 0f), new[] { V(0f, 0f), V(0.06f, 0f), V(0.18f, 0.01f), V(0.235f, 0.03f), V(0.25f, 0.05f), V(0.24f, 0.08f), V(0.2f, 0.12f), V(0.13f, 0.15f), V(0f, 0.165f) }, default, 1f, 40);
                    for (int i = 0; i < 28; i++)
                    {
                        float a = i * (360f / 28f);
                        Box(t, Matte(new Color(0.75f, 0.6f, 0.9f), 0.5f), Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.035f, 0.15f), new Vector3(0.006f, 0.022f, 0.16f), 0.003f, new Vector3(0f, a, 0f));
                    }
                    Hoop(t, capDark, new Vector3(0f, 0.075f, 0f), 0.245f, 0.012f);
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i * 20f * Mathf.Deg2Rad + (i % 2) * 0.17f, u = i % 3 == 0 ? 0.25f : (i % 3 == 1 ? 0.55f : 0.8f);
                        Ball(t, i % 4 == 0 ? whiteM : glow, OnTop(new Vector3(0f, 0.09f, 0f), new Vector3(0.5f, 0.23f, 0.5f), u, a), 0.03f + (i % 3) * 0.005f);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 90f * Mathf.Deg2Rad + 0.5f;
                        var b = new Vector3(Mathf.Cos(a) * 0.19f, -0.22f, Mathf.Sin(a) * 0.17f);
                        Turn(t, stem, b, new[] { V(0f, 0f), V(0.014f, 0f), V(0.012f, 0.03f), V(0.03f, 0.035f), V(0.032f, 0.05f), V(0.02f, 0.065f), V(0f, 0.068f) }, default, 1f, 16);
                    }
                    return true;
                }
                case "colony":
                {
                    Matrix(t, new Vector3(0f, -0.2f, 0f), new Vector3(0.6f, 0.16f, 0.5f), Matte(new Color(0.75f, 0.62f, 0.5f), 0.3f), stoneDark, bone, rnd);
                    var pod = Art.Emissive(new Color(0.25f, 0.75f, 0.35f), new Color(0.35f, 1.3f, 0.5f));
                    var podDark = Matte(new Color(0.15f, 0.5f, 0.25f), 0.7f);
                    var podLight = Matte(new Color(0.6f, 0.9f, 0.6f), 0.6f);
                    Vector3[] ps = { new Vector3(-0.11f, 0f, 0f), new Vector3(0.12f, 0f, 0.05f), new Vector3(0.02f, 0f, -0.12f), new Vector3(0.16f, 0f, -0.1f), new Vector3(-0.15f, 0f, 0.13f),
                                     new Vector3(0.0f, 0f, 0.12f), new Vector3(-0.2f, 0f, -0.08f), new Vector3(0.21f, 0f, 0.13f), new Vector3(-0.05f, 0f, -0.2f) };
                    float[] hs = { 0.32f, 0.42f, 0.24f, 0.16f, 0.18f, 0.12f, 0.1f, 0.09f, 0.13f };
                    var capProf = new[] { V(0f, -0.02f), V(0.05f, -0.022f), V(0.075f, -0.008f), V(0.08f, 0.005f), V(0.07f, 0.03f), V(0.045f, 0.05f), V(0f, 0.058f) };
                    var gillProf = new[] { V(0f, -0.024f), V(0.066f, -0.024f), V(0.066f, -0.024f), V(0.066f, -0.016f), V(0f, -0.016f) };
                    for (int i = 0; i < ps.Length; i++)
                    {
                        Vector3 b = ps[i] + Vector3.down * 0.15f, top = ps[i] + Vector3.up * (hs[i] - 0.15f);
                        Vector3 lean = new Vector3(ps[i].x, 0f, ps[i].z) * 0.25f;
                        var stalk = Curve(b, b + Vector3.up * (top.y - b.y) * 0.35f, top - Vector3.up * (top.y - b.y) * 0.3f + lean * 0.6f, top + lean, 10);
                        Taper(t, podDark, stalk, 0.032f, 0.02f, 10);
                        for (int k = 3; k < 10; k += 3) Hoop(t, podLight, stalk[k], 0.03f, 0.007f, Quaternion.FromToRotation(Vector3.up, stalk[k + 1] - stalk[k - 1]).eulerAngles);
                        float sc = 0.9f + hs[i] * 1.6f;
                        Turn(t, pod, stalk[10], capProf, default, sc, 24);
                        Turn(t, podDark, stalk[10], gillProf, default, sc, 24);
                        for (int k = 0; k < 5; k++) Ball(t, podLight, stalk[10] + Quaternion.Euler(0f, k * 72f + i * 20f, 0f) * new Vector3(0f, 0.035f * sc, 0.045f * sc), 0.016f * sc);
                        Ball(t, glow, stalk[10] + Vector3.up * 0.058f * sc, 0.02f);
                        for (int k = 0; k < 3; k++)
                        {
                            var d = Quaternion.Euler(0f, k * 120f + i * 30f, 0f) * Vector3.forward;
                            Taper(t, podDark, new[] { b + Vector3.up * 0.02f, b + d * 0.04f + Vector3.up * 0.01f, b + d * 0.08f }, 0.012f, 0.004f);
                        }
                    }
                    return true;
                }
                case "pottery":
                {
                    var clay = Matte(new Color(0.85f, 0.5f, 0.32f), 0.35f);
                    var clayDark = Matte(new Color(0.62f, 0.32f, 0.2f), 0.3f);
                    var paint = Matte(new Color(0.95f, 0.88f, 0.72f), 0.4f);
                    Matrix(t, new Vector3(0f, -0.26f, 0f), new Vector3(0.56f, 0.08f, 0.5f), redStone, redStoneDark, clay, rnd);
                    // amphora thrown on a wheel: foot ring, belly, shoulder, neck, rolled lip round an open mouth
                    Turn(t, clay, new Vector3(0f, -0.23f, 0f), new[] { V(0f, 0f), V(0.07f, 0f), V(0.075f, 0.015f), V(0.06f, 0.03f), V(0.1f, 0.06f), V(0.16f, 0.13f), V(0.175f, 0.2f), V(0.165f, 0.27f),
                        V(0.12f, 0.33f), V(0.065f, 0.37f), V(0.055f, 0.42f), V(0.058f, 0.46f), V(0.075f, 0.47f), V(0.075f, 0.49f), V(0.05f, 0.49f), V(0.045f, 0.45f), V(0f, 0.44f) }, default, 1f, 40);
                    Hoop(t, clayDark, new Vector3(0f, -0.1f, 0f), 0.161f, 0.008f);
                    Hoop(t, clayDark, new Vector3(0f, 0.04f, 0f), 0.166f, 0.008f);
                    Hoop(t, glow, new Vector3(0f, -0.03f, 0f), 0.176f, 0.006f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30f * Mathf.Deg2Rad;
                        Ball(t, paint, new Vector3(Mathf.Cos(a) * 0.169f, -0.062f, Mathf.Sin(a) * 0.169f), 0.02f);
                        Box(t, paint, new Vector3(Mathf.Cos(a + 0.26f) * 0.15f, -0.12f, Mathf.Sin(a + 0.26f) * 0.15f), new Vector3(0.008f, 0.035f, 0.008f), 0.003f, new Vector3(0f, -a * Mathf.Rad2Deg, 25f));
                    }
                    for (int s = -1; s <= 1; s += 2)
                        Pipes(t, clay, 0.014f, new Vector3(s * 0.05f, 0.2f, 0f), new Vector3(s * 0.12f, 0.2f, 0f), new Vector3(s * 0.155f, 0.12f, 0f), new Vector3(s * 0.155f, 0.05f, 0f));
                    for (int i = 0; i < 3; i++)
                        Box(t, i % 2 == 0 ? clay : clayDark, new Vector3(0.17f + i * 0.04f, -0.215f, 0.08f - i * 0.07f), new Vector3(0.07f, 0.012f, 0.05f), 0.005f, new Vector3(R() * 20f, R() * 180f, R() * 20f));
                    return true;
                }
                case "coin":
                {
                    var cg = Matte(new Color(0.75f, 0.75f, 0.35f), 0.8f, 1f);
                    Cyl(t, cg, Vector3.zero, 0.25f, 0.05f, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 48; i++)        // reeded edge
                    {
                        float a = i * 7.5f;
                        Box(t, gold, Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.251f, 0f), new Vector3(0.012f, 0.01f, 0.046f), 0.003f, new Vector3(0f, 0f, a));
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Ring(t, gold, new Vector3(0f, 0f, s * 0.026f), 0.24f, 0.03f, new Vector3(90f, 0f, 0f));
                        Ring(t, gold, new Vector3(0f, 0f, s * 0.026f), 0.18f, 0.015f, new Vector3(90f, 0f, 0f));
                        Bolts(t, new Vector3(0f, 0f, s * 0.027f), 0.205f, 20, 0.014f, new Vector3(90f, 0f, 0f), gold);
                    }
                    // front: two moons, a smiling face, stars
                    Ball(t, gold, new Vector3(-0.06f, 0.05f, 0.03f), new Vector3(0.09f, 0.09f, 0.03f));
                    Ball(t, cg, new Vector3(-0.045f, 0.06f, 0.038f), new Vector3(0.07f, 0.07f, 0.02f));
                    Ball(t, gold, new Vector3(0.07f, 0.06f, 0.03f), new Vector3(0.06f, 0.06f, 0.025f));
                    Ball(t, gold, new Vector3(0f, -0.06f, 0.03f), new Vector3(0.12f, 0.06f, 0.02f));
                    Ball(t, glow, new Vector3(0f, -0.06f, 0.04f), new Vector3(0.03f, 0.03f, 0.01f));
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (30f + i * 30f) * Mathf.Deg2Rad;
                        Ball(t, gold, new Vector3(Mathf.Cos(a) * 0.14f, Mathf.Sin(a) * 0.14f, 0.03f), new Vector3(0.018f, 0.018f, 0.012f));
                    }
                    // back: spiral of beads around a glowing gem
                    for (int i = 0; i < 22; i++)
                    {
                        float a = i * 0.55f, r = 0.02f + i * 0.0068f;
                        Ball(t, gold, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.03f), new Vector3(0.022f, 0.022f, 0.014f));
                    }
                    Ball(t, glow, new Vector3(0f, 0f, -0.035f), new Vector3(0.035f, 0.035f, 0.015f));
                    return true;
                }
                case "tablet":
                {
                    var slab = Node(t, "Slab", Vector3.zero, new Vector3(-10f, 0f, 0f));
                    var blue = Matte(new Color(0.25f, 0.35f, 0.55f), 0.5f);
                    var blueDark = Matte(new Color(0.18f, 0.26f, 0.42f), 0.5f);
                    Box(slab, blue, Vector3.zero, new Vector3(0.34f, 0.46f, 0.06f), 0.03f);
                    Box(slab, blueDark, new Vector3(0f, 0f, 0.025f), new Vector3(0.3f, 0.42f, 0.02f), 0.02f);
                    Ball(slab, blue, new Vector3(0.15f, 0.21f, 0f), new Vector3(0.07f, 0.06f, 0.065f));        // chipped corner lump
                    // border of carved beads, rings and star map, glyph rows
                    for (int i = 0; i < 14; i++)
                    {
                        Ball(slab, blue, new Vector3(-0.135f + i * 0.0208f, 0.19f, 0.035f), 0.012f);
                        Ball(slab, blue, new Vector3(-0.135f + i * 0.0208f, -0.19f, 0.035f), 0.012f);
                    }
                    for (int i = 0; i < 18; i++)
                    {
                        Ball(slab, blue, new Vector3(-0.135f, -0.17f + i * 0.02f, 0.035f), 0.012f);
                        Ball(slab, blue, new Vector3(0.135f, -0.17f + i * 0.02f, 0.035f), 0.012f);
                    }
                    Ring(slab, glow, new Vector3(0f, 0.04f, 0.035f), 0.1f, 0.012f, new Vector3(90f, 0f, 0f));
                    Ring(slab, glow, new Vector3(0f, 0.04f, 0.035f), 0.055f, 0.01f, new Vector3(90f, 0f, 0f));
                    Ball(slab, glow, new Vector3(0f, 0.04f, 0.037f), new Vector3(0.035f, 0.035f, 0.01f));
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        Ball(slab, glow, new Vector3(Mathf.Cos(a) * 0.13f, 0.04f + Mathf.Sin(a) * 0.13f, 0.036f), new Vector3(0.016f, 0.016f, 0.008f));
                        Pipe(slab, blue, new Vector3(Mathf.Cos(a) * 0.06f, 0.04f + Mathf.Sin(a) * 0.06f, 0.036f), new Vector3(Mathf.Cos(a) * 0.095f, 0.04f + Mathf.Sin(a) * 0.095f, 0.036f), 0.004f, false);
                    }
                    for (int k = 0; k < 4; k++)
                        for (int g = 0; g < 6 - k; g++)
                            Box(slab, g % 2 == 0 ? glow : blue, new Vector3(-0.09f + g * 0.036f, -0.11f - k * 0.022f, 0.036f), new Vector3(0.022f, 0.008f, 0.005f), 0.002f, new Vector3(0f, 0f, (g * 37 + k * 23) % 3 * 30f - 30f));
                    // back ribs
                    for (int k = 0; k < 4; k++) Box(slab, blueDark, new Vector3(0f, -0.15f + k * 0.1f, -0.033f), new Vector3(0.28f, 0.03f, 0.012f), 0.008f);
                    // bronze stand with bolts and a plate
                    Box(t, Bronze, new Vector3(0f, -0.25f, 0.02f), new Vector3(0.34f, 0.04f, 0.2f), 0.015f);
                    Box(t, Bronze, new Vector3(0f, -0.2f, 0.08f), new Vector3(0.32f, 0.06f, 0.02f), 0.01f);
                    Box(t, Bronze, new Vector3(0f, -0.19f, -0.06f), new Vector3(0.32f, 0.08f, 0.02f), 0.01f, new Vector3(-10f, 0f, 0f));
                    BoltRow(t, new Vector3(-0.14f, -0.228f, 0.1f), new Vector3(0.14f, -0.228f, 0.1f), 4, 0.016f);
                    Plate(t, new Vector3(0f, -0.25f, 0.122f), new Vector2(0.16f, 0.03f), new Vector3(0f, 180f, 0f));
                    return true;
                }
                case "mask":
                {
                    var pink = Art.Emissive(new Color(1f, 0.5f, 0.7f), new Color(2.4f, 0.8f, 1.3f));
                    var pinkM = Matte(new Color(0.85f, 0.35f, 0.55f), 0.7f);
                    var blackHi = Matte(new Color(0.12f, 0.12f, 0.16f), 0.95f, 0.3f);
                    // mask on a little stand
                    Stand(t, new Vector3(0f, -0.27f, -0.02f), 0.12f, rarity);
                    Pipe(t, Bronze, new Vector3(0f, -0.25f, -0.02f), new Vector3(0f, -0.15f, -0.03f), 0.014f);
                    Ball(t, black, Vector3.zero, new Vector3(0.34f, 0.44f, 0.2f));
                    Ball(t, blackHi, new Vector3(0f, -0.01f, -0.005f), new Vector3(0.36f, 0.46f, 0.16f));
                    Ball(t, black, new Vector3(0f, -0.02f, 0.06f), new Vector3(0.06f, 0.16f, 0.1f));
                    // brow ridge, cheek ridges, chin
                    Ball(t, blackHi, new Vector3(0f, 0.1f, 0.075f), new Vector3(0.26f, 0.04f, 0.05f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Ball(t, pink, new Vector3(s * 0.07f, 0.05f, 0.085f), new Vector3(0.08f, 0.035f, 0.03f));
                        Ring(t, pinkM, new Vector3(s * 0.07f, 0.05f, 0.08f), 0.05f, 0.012f, new Vector3(80f, 0f, 0f));
                        Pipe(t, pinkM, new Vector3(s * 0.15f, -0.02f, 0.05f), new Vector3(s * 0.06f, -0.17f, 0.05f), 0.01f);
                        for (int k = 0; k < 3; k++) Ball(t, pink, new Vector3(s * (0.13f - k * 0.025f), -0.05f - k * 0.04f, 0.06f), 0.014f);
                        Ball(t, blackHi, new Vector3(s * 0.11f, -0.04f, 0.05f), new Vector3(0.05f, 0.1f, 0.05f));
                        // horns with rings
                        Cone(t, black, new Vector3(s * 0.13f, 0.14f, 0f), 0.045f, 0.2f, new Vector3(0f, 0f, -s * 25f));
                        for (int k = 0; k < 3; k++) Ring(t, k == 0 ? pinkM : blackHi, new Vector3(s * (0.13f + k * 0.018f), 0.15f + k * 0.04f, 0f), 0.04f - k * 0.008f, 0.012f, new Vector3(0f, 0f, -s * 25f));
                        // ear discs
                        Cyl(t, blackHi, new Vector3(s * 0.175f, 0.0f, 0f), 0.04f, 0.02f, new Vector3(0f, 0f, 90f));
                        Ring(t, pinkM, new Vector3(s * 0.185f, 0.0f, 0f), 0.04f, 0.01f, new Vector3(0f, 0f, 90f));
                    }
                    Box(t, pink, new Vector3(0f, 0.08f, 0.1f), new Vector3(0.02f, 0.14f, 0.015f), 0.007f);
                    // mouth slit with little teeth
                    Ball(t, pinkM, new Vector3(0f, -0.13f, 0.08f), new Vector3(0.1f, 0.03f, 0.03f));
                    Ball(t, black, new Vector3(0f, -0.13f, 0.09f), new Vector3(0.08f, 0.014f, 0.02f));
                    for (int k = -2; k <= 2; k++) Cone(t, whiteM, new Vector3(k * 0.014f, -0.122f, 0.092f), 0.005f, 0.012f, new Vector3(180f, 0f, 0f));
                    Ball(t, glow, new Vector3(0f, 0.19f, 0.06f), 0.03f);
                    return true;
                }
                case "memory":
                {
                    Stand(t, new Vector3(0f, -0.27f, 0f), 0.17f, rarity);
                    Cyl(t, Bronze, new Vector3(0f, -0.235f, 0f), 0.14f, 0.03f);
                    Ring(t, gold, new Vector3(0f, -0.21f, 0f), 0.13f, 0.03f);
                    for (int i = 0; i < 6; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 60f, 0f);
                        Cone(t, gold, q * new Vector3(0f, -0.21f, 0.1f), 0.015f, 0.1f, (q * Quaternion.Euler(20f, 0f, 0f)).eulerAngles);
                        Ball(t, gold, q * new Vector3(0f, -0.2f, 0.12f), 0.022f);
                    }
                    var crystal = Art.Emissive(new Color(0.6f, 0.3f, 0.9f), new Color(1.6f, 0.7f, 2.6f));
                    var crystal2 = Matte(new Color(0.85f, 0.7f, 1f), 0.9f);
                    Art.MeshObject("Crystal", t, Art.Crystal, crystal, new Vector3(0f, -0.22f, 0f), new Vector3(0.9f, 0.5f, 0.9f));
                    for (int i = 0; i < 7; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 51f, 0f);
                        Art.MeshObject("Shard", t, Art.Crystal, i % 2 == 0 ? crystal : crystal2, q * new Vector3(0f, -0.22f, 0.07f + (i % 3) * 0.015f),
                            new Vector3(0.28f, 0.16f + (i % 3) * 0.05f, 0.28f), q * Quaternion.Euler(25f + (i % 3) * 8f, 0f, 0f));
                    }
                    Ball(t, whiteM, new Vector3(0f, 0.02f, 0f), 0.05f);
                    return true;
                }
                case "key":
                {
                    // the Martian walk-out helmet (internal id "key" kept for the saves): a tiny space helmet, brand
                    // new, pale green shell, a big dark visor ringed with gold, three gold antennae (their three
                    // fingers), ear discs, a three-fingered emblem; on a museum stand
                    var shell = Matte(new Color(0.58f, 0.78f, 0.52f), 0.62f, 0.25f);
                    var shellDark = Matte(new Color(0.32f, 0.47f, 0.32f), 0.5f, 0.25f);
                    Stand(t, new Vector3(0f, -0.27f, 0f), 0.14f, rarity);
                    Pipe(t, Bronze, new Vector3(0f, -0.25f, 0f), new Vector3(0f, -0.19f, 0f), 0.016f);
                    // collar ring and its bolts
                    Ring(t, gold, new Vector3(0f, -0.16f, 0f), 0.13f, 0.04f);
                    Bolts(t, new Vector3(0f, -0.14f, 0f), 0.12f, 10, 0.014f, default, gold);
                    // dome, with a darker band round it
                    Ball(t, shell, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.33f, 0.3f));
                    Ring(t, shellDark, new Vector3(0f, -0.08f, 0f), 0.145f, 0.025f);
                    // the big round visor at the front (+Z), ringed with gold, a light catching it
                    Ball(t, black, new Vector3(0f, 0.03f, 0.075f), new Vector3(0.23f, 0.19f, 0.16f));
                    Ring(t, gold, new Vector3(0f, 0.03f, 0.13f), 0.11f, 0.02f, new Vector3(90f, 0f, 0f));
                    Ball(t, whiteM, new Vector3(-0.05f, 0.08f, 0.148f), new Vector3(0.035f, 0.02f, 0.01f));
                    // three antennae on top, glowing tips
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector3 b0 = new Vector3(k * 0.045f, 0.16f, -0.01f), b1 = new Vector3(k * 0.085f, 0.29f - Mathf.Abs(k) * 0.02f, -0.02f);
                        Pipe(t, gold, b0, b1, 0.008f);
                        Ball(t, glow, b1 + Vector3.up * 0.012f, 0.028f);
                    }
                    // ear discs
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Cyl(t, shellDark, new Vector3(s * 0.15f, 0.02f, 0f), 0.05f, 0.03f, new Vector3(0f, 0f, 90f));
                        Ring(t, gold, new Vector3(s * 0.165f, 0.02f, 0f), 0.05f, 0.012f, new Vector3(0f, 0f, 90f));
                        Ball(t, glow, new Vector3(s * 0.17f, 0.02f, 0f), 0.018f);
                    }
                    // three-fingered emblem on the forehead
                    for (int k = -1; k <= 1; k++)
                        Box(t, gold, new Vector3(k * 0.018f, 0.155f, 0.1f), new Vector3(0.01f, 0.035f, 0.008f), 0.004f, new Vector3(-30f, 0f, k * -18f));
                    Ball(t, gold, new Vector3(0f, 0.13f, 0.112f), 0.02f);
                    return true;
                }
                case "chondrite":
                {
                    Ball(t, stone, Vector3.zero, new Vector3(0.42f, 0.34f, 0.38f), new Vector3(10f, 20f, 0f));
                    Ball(t, stone, new Vector3(0.1f, 0.06f, 0f), new Vector3(0.26f, 0.22f, 0.26f));
                    Ball(t, stoneDark, new Vector3(-0.1f, -0.05f, 0.05f), new Vector3(0.24f, 0.2f, 0.22f));
                    var crust = Matte(new Color(0.22f, 0.18f, 0.16f), 0.5f);
                    var speck = Matte(new Color(0.85f, 0.82f, 0.76f), 0.45f);
                    var chondrule = Matte(new Color(0.7f, 0.55f, 0.4f), 0.45f);
                    // fusion crust patches, thumbprint dents, chondrules, metal flecks
                    for (int i = 0; i < 8; i++) Ball(t, crust, Vector3.Scale(Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up, new Vector3(0.19f, 0.15f, 0.17f)), new Vector3(0.12f, 0.12f, 0.06f) * (0.7f + R() * 0.5f), new Vector3(R() * 360f, R() * 360f, 0f));
                    for (int i = 0; i < 9; i++) Ball(t, stoneDark, Vector3.Scale(Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up, new Vector3(0.205f, 0.165f, 0.185f)), 0.05f + R() * 0.03f);
                    for (int i = 0; i < 28; i++)
                    {
                        var d = Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up;
                        var p = Vector3.Scale(d, new Vector3(0.2f, 0.16f, 0.18f));
                        Ball(t, i % 4 == 0 ? chondrule : speck, p, 0.02f + R() * 0.02f);
                        if (i % 4 == 0) Ring(t, crust, p, 0.016f, 0.006f, Quaternion.FromToRotation(Vector3.up, d).eulerAngles);
                    }
                    for (int i = 0; i < 10; i++) Ball(t, metal, Vector3.Scale(Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up, new Vector3(0.205f, 0.165f, 0.185f)), 0.012f + R() * 0.01f);
                    Ball(t, glow, new Vector3(0.05f, 0.06f, 0.17f), 0.035f);
                    return true;
                }
                case "tektite":
                {
                    Stand(t, new Vector3(0f, -0.27f, 0f), 0.15f, rarity);
                    // teardrop of black glass: flow ridges round it, a few pits, light trapped inside
                    var prof = new List<Vector2> { V(0f, 0f) };
                    for (int i = 1; i <= 30; i++)
                    {
                        float u = i / 30f;
                        float body = u < 0.35f ? Mathf.Sin(u / 0.35f * Mathf.PI * 0.5f) : Mathf.Pow(1f - (u - 0.35f) / 0.65f, 1.25f);
                        prof.Add(V(0.15f * body * (1f + 0.035f * Mathf.Sin(u * 55f)), u * 0.48f));
                    }
                    prof[prof.Count - 1] = V(0f, 0.48f);
                    Turn(t, black, new Vector3(0f, -0.245f, 0f), prof.ToArray(), default, 1f, 40);
                    var pit = Matte(new Color(0.02f, 0.02f, 0.03f), 0.6f);
                    for (int i = 0; i < 14; i++)
                    {
                        float u = 0.1f + R() * 0.45f, a = R() * 6.28f;
                        float body = u < 0.35f ? Mathf.Sin(u / 0.35f * Mathf.PI * 0.5f) : Mathf.Pow(1f - (u - 0.35f) / 0.65f, 1.25f);
                        Ball(t, pit, new Vector3(Mathf.Cos(a) * 0.15f * body, -0.245f + u * 0.48f, Mathf.Sin(a) * 0.15f * body), 0.02f + R() * 0.012f);
                    }
                    Ball(t, glow, new Vector3(0f, -0.1f, 0.14f), 0.035f);
                    Ball(t, glow, new Vector3(0.06f, 0.02f, 0.07f), 0.02f);
                    return true;
                }
                case "siderite":
                case "pallasite":
                {
                    bool pal = id == "pallasite";
                    var slice = Node(t, "Slice", new Vector3(0f, 0.02f, 0f), new Vector3(-12f, 0f, 0f));
                    var face = pal ? Matte(new Color(0.35f, 0.35f, 0.37f), 0.8f, 1f) : metal;
                    Cyl(slice, face, Vector3.zero, 0.24f, 0.05f, new Vector3(90f, 0f, 0f));
                    // rough rind with lumps all round
                    var rind = Matte(pal ? new Color(0.25f, 0.22f, 0.2f) : new Color(0.5f, 0.42f, 0.35f), 0.5f);
                    Ring(slice, rind, Vector3.zero, 0.245f, 0.05f, new Vector3(90f, 0f, 0f));
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 22.5f * Mathf.Deg2Rad;
                        Ball(slice, rind, new Vector3(Mathf.Cos(a) * 0.245f, Mathf.Sin(a) * 0.245f, 0f), new Vector3(0.05f, 0.05f, 0.065f) * (0.8f + R() * 0.5f));
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        if (!pal)
                            for (int dir = 0; dir < 3; dir++)          // Widmanstatten pattern, three directions
                                for (int k = -3; k <= 3; k++)
                                {
                                    float len = Mathf.Sqrt(Mathf.Max(0f, 0.04f - k * k * 0.0009f)) * 2f;
                                    var q = Quaternion.Euler(0f, 0f, dir * 60f + 10f);
                                    Box(slice, Matte(dir == 1 ? new Color(0.55f, 0.57f, 0.6f) : new Color(0.46f, 0.48f, 0.52f), 0.9f, 1f),
                                        q * new Vector3(0f, k * 0.03f, s * 0.026f), new Vector3(len, 0.008f, 0.004f), 0.002f, new Vector3(0f, 0f, dir * 60f + 10f));
                                }
                        else
                        {
                            var olivine = Art.Emissive(new Color(0.75f, 0.85f, 0.25f), new Color(1.6f, 1.8f, 0.4f));
                            var olivine2 = Matte(new Color(0.85f, 0.65f, 0.2f), 0.9f);
                            for (int i = 0; i < 22; i++)
                            {
                                float a = R() * 6.28f, rr = Mathf.Sqrt(R()) * 0.19f;
                                Ball(slice, i % 3 == 0 ? olivine2 : olivine, new Vector3(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, s * 0.022f), new Vector3(0.04f + R() * 0.04f, 0.035f + R() * 0.035f, 0.02f), new Vector3(0f, 0f, R() * 180f));
                            }
                        }
                    }
                    Ball(slice, glow, new Vector3(0.12f, 0.12f, 0.028f), new Vector3(0.03f, 0.03f, 0.01f));
                    // bronze cradle with bolts and a plate
                    Box(t, Bronze, new Vector3(0f, -0.25f, 0.0f), new Vector3(0.3f, 0.04f, 0.18f), 0.015f);
                    for (int s = -1; s <= 1; s += 2) Box(t, Bronze, new Vector3(s * 0.1f, -0.2f, 0.0f), new Vector3(0.04f, 0.08f, 0.1f), 0.012f);
                    BoltRow(t, new Vector3(-0.12f, -0.228f, 0.07f), new Vector3(0.12f, -0.228f, 0.07f), 4, 0.016f);
                    Plate(t, new Vector3(0f, -0.25f, 0.092f), new Vector2(0.16f, 0.03f), new Vector3(0f, 180f, 0f));
                    return true;
                }
                case "core":
                {
                    var iron = Matte(new Color(0.3f, 0.32f, 0.4f), 0.85f, 1f);
                    var ironDark = Matte(new Color(0.18f, 0.19f, 0.24f), 0.7f, 1f);
                    Ball(t, iron, Vector3.zero, new Vector3(0.36f, 0.44f, 0.32f), new Vector3(0f, 0f, 15f));
                    Ball(t, iron, new Vector3(0.08f, 0.1f, 0.05f), new Vector3(0.22f, 0.22f, 0.2f));
                    Ball(t, iron, new Vector3(-0.08f, -0.12f, -0.03f), new Vector3(0.22f, 0.2f, 0.2f));
                    for (int i = 0; i < 10; i++)
                        Ball(t, i % 2 == 0 ? ironDark : iron, Vector3.Scale(Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up, new Vector3(0.17f, 0.21f, 0.15f)), 0.06f + R() * 0.05f);
                    // glowing vein network wrapping the core
                    for (int v = 0; v < 5; v++)
                    {
                        var q = Quaternion.Euler(R() * 360f, R() * 360f, R() * 360f);
                        var pts = new Vector3[6];
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k * 0.45f;
                            pts[k] = Vector3.Scale(q * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.15f * (R() - 0.5f)).normalized, new Vector3(0.185f, 0.225f, 0.165f));
                        }
                        Pipes(t, glow, 0.008f, pts);
                    }
                    for (int i = 0; i < 10; i++) Ball(t, glow, Vector3.Scale(Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up, new Vector3(0.18f, 0.22f, 0.16f)), 0.025f);
                    for (int i = 0; i < 4; i++)
                    {
                        var d = Quaternion.Euler(R() * 360f, R() * 360f, 0f) * Vector3.up;
                        Art.MeshObject("Shard", t, Art.Crystal, glow, Vector3.Scale(d, new Vector3(0.17f, 0.2f, 0.15f)), new Vector3(0.12f, 0.1f, 0.12f), Quaternion.FromToRotation(Vector3.up, d));
                    }
                    return true;
                }
            }
            return false;
        }
    }
}
