using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarsBloom
{
    /// Material cache + primitive helpers + procedural low-poly rock meshes.
    public static class Art
    {
        public static GameBootstrap A;   // asset references (set by the bootstrap)
        static readonly Dictionary<(Color, float, float), Material> lit = new Dictionary<(Color, float, float), Material>();
        static readonly Dictionary<(Color, Color), Material> emissive = new Dictionary<(Color, Color), Material>();
        static readonly List<Mesh> rockMeshes = new List<Mesh>();

        public static void Reset()
        {
            lit.Clear();
            panels.Clear();
            emissive.Clear();
            rockMeshes.Clear();
        }

        public static Material Lit(Color c, float smoothness = 0.25f, float metallic = 0f)
        {
            var key = (c, smoothness, metallic);
            if (lit.TryGetValue(key, out var m)) return m;
            m = new Material(A.litMaterial);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            lit[key] = m;
            return m;
        }

        static readonly Dictionary<(Color, float, float), Material> panels = new Dictionary<(Color, float, float), Material>();

        /// Lit material with a painted-metal-panel PBR texture (falls back to plain Lit).
        public static Material Panel(Color c, float smoothness = 0.4f, float metallic = 0.2f)
        {
            if (!A.panelMaterial) return Lit(c, smoothness, metallic);
            var key = (c, smoothness, metallic);
            if (panels.TryGetValue(key, out var m)) return m;
            m = new Material(A.panelMaterial);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            panels[key] = m;
            return m;
        }

        public static Material Emissive(Color c, Color emission)
        {
            var key = (c, emission);
            if (emissive.TryGetValue(key, out var m)) return m;
            m = new Material(A.litEmissiveMaterial);
            m.SetColor("_BaseColor", c);
            m.SetColor("_EmissionColor", emission);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            emissive[key] = m;
            return m;
        }

        public static GameObject Prim(PrimitiveType t, string name, Transform parent, Material m, Vector3 localPos,
            Vector3 localScale, bool collider = false, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.GetComponent<Renderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        // ------------------------------------------------------------ rocks

        public static Mesh Rock(int variant)
        {
            while (rockMeshes.Count <= variant) rockMeshes.Add(BuildRock(rockMeshes.Count * 7919 + 13));
            return rockMeshes[variant];
        }

        /// Flat-shaded, noise-displaced icosphere.
        static Mesh BuildRock(int seed)
        {
            var rng = new System.Random(seed);
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            int[] f =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            // one subdivision
            var mid = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long k = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (mid.TryGetValue(k, out int i)) return i;
                v.Add((v[a] + v[b]) * 0.5f);
                mid[k] = v.Count - 1;
                return v.Count - 1;
            }
            var tris = new List<int>();
            for (int i = 0; i < f.Length; i += 3)
            {
                int a = f[i], b = f[i + 1], c = f[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                tris.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            float sx = 0.8f + (float)rng.NextDouble() * 0.5f, sy = 0.55f + (float)rng.NextDouble() * 0.4f, sz = 0.8f + (float)rng.NextDouble() * 0.5f;
            for (int i = 0; i < v.Count; i++)
            {
                var n = v[i].normalized;
                float disp = 0.8f + (float)rng.NextDouble() * 0.35f;
                v[i] = Vector3.Scale(n * disp, new Vector3(sx, sy, sz)) * 0.5f;
            }
            // un-share vertices for flat shading
            var fv = new Vector3[tris.Count];
            var ft = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++) { fv[i] = v[tris[i]]; ft[i] = i; }
            var mesh = new Mesh { name = "Rock" };
            mesh.vertices = fv;
            mesh.triangles = ft;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject RockObject(string name, Transform parent, int variant, Material m, bool collider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Rock(variant);
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (collider)
            {
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = Rock(variant);
                mc.convex = true;
            }
            return go;
        }

        // ------------------------------------------------- procedural shapes

        static Mesh cone, crystal, torus;

        /// Cone: base radius 0.5 at y=0, tip at y=1.
        public static Mesh Cone
        {
            get
            {
                if (cone) return cone;
                const int n = 16;
                var v = new List<Vector3>(); var tr = new List<int>();
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f);
                    int b = v.Count;
                    v.Add(p0); v.Add(Vector3.up); v.Add(p1);       // side
                    tr.Add(b); tr.Add(b + 1); tr.Add(b + 2);
                    v.Add(p0); v.Add(p1); v.Add(Vector3.zero);     // base
                    tr.Add(b + 3); tr.Add(b + 4); tr.Add(b + 5);
                }
                cone = Build("Cone", v, tr);
                return cone;
            }
        }

        /// Elongated hexagonal crystal (bipyramid), height 1, centred at y=0.5.
        public static Mesh Crystal
        {
            get
            {
                if (crystal) return crystal;
                const int n = 6;
                var v = new List<Vector3>(); var tr = new List<int>();
                Vector3 top = new Vector3(0, 1f, 0), bot = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                    var u0 = new Vector3(Mathf.Cos(a0) * 0.22f, 0.75f, Mathf.Sin(a0) * 0.22f);
                    var u1 = new Vector3(Mathf.Cos(a1) * 0.22f, 0.75f, Mathf.Sin(a1) * 0.22f);
                    var d0 = new Vector3(u0.x, 0.15f, u0.z);
                    var d1 = new Vector3(u1.x, 0.15f, u1.z);
                    void Tri(Vector3 a, Vector3 b, Vector3 c) { int k = v.Count; v.Add(a); v.Add(b); v.Add(c); tr.Add(k); tr.Add(k + 1); tr.Add(k + 2); }
                    Tri(u0, top, u1);
                    Tri(d0, u0, u1); Tri(d0, u1, d1);
                    Tri(d1, bot, d0);
                }
                crystal = Build("Crystal", v, tr);
                return crystal;
            }
        }

        /// Torus in the XZ plane, major radius 0.5, minor radius 0.12.
        public static Mesh Torus
        {
            get
            {
                if (torus) return torus;
                const int n = 24, m = 10;
                var v = new List<Vector3>(); var tr = new List<int>();
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= m; j++)
                    {
                        float a = i * Mathf.PI * 2f / n, b = j * Mathf.PI * 2f / m;
                        var c = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        v.Add(c * (0.5f + 0.12f * Mathf.Cos(b)) + Vector3.up * 0.12f * Mathf.Sin(b));
                    }
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < m; j++)
                    {
                        int a = i * (m + 1) + j, b = a + m + 1;
                        tr.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                    }
                var mesh = new Mesh { name = "Torus" };
                mesh.SetVertices(v); mesh.SetTriangles(tr, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                torus = mesh;
                return torus;
            }
        }

        static Mesh Build(string name, List<Vector3> v, List<int> tr)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetTriangles(tr, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material m, Vector3 localPos, Vector3 scale, Quaternion? rot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        // -------------------------------------------------------- particles

        public static ParticleSystem Particles(string name, Transform parent, Vector3 localPos, Color color,
            float rate, float size, float speed, float lifetime, float gravity = -0.05f, bool world = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startColor = color;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.gravityModifier = gravity;
            main.simulationSpace = world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.maxParticles = 500;
            var em = ps.emission;
            em.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.15f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = A.particleMaterial;
            r.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }
    }
}
