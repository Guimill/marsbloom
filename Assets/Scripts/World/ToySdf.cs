using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarsBloom
{
    /// Signed-distance modelling for the hand-built ("PIP style") models.
    /// Parts are blended with smooth unions, so they melt into each other like a sculpted toy instead of meeting at
    /// hard seams; smooth cuts make grooves, recesses and holes; paint regions colour areas without changing the shape
    /// (a screen painted on a curved shell follows the curve). The field is sampled on a grid and polygonised with
    /// surface nets (vertices pulled onto the surface, normals from the field gradient), one sub-mesh per material.
    /// Meshes are cached per key, so a model is only computed once per session.
    public class Sdf
    {
        enum Kind : byte { Cone, Box, Cyl, Torus, Ellip }
        enum Op : byte { Add, Cut, Paint }

        struct Prim
        {
            public Kind kind; public Op op; public int mat;
            public Vector3 c, a, b, size;
            public Quaternion inv;
            public float r1, r2, round, k;
            public Vector3 lo, hi;
        }

        readonly List<Prim> prims = new List<Prim>();
        readonly List<Material> mats = new List<Material>();
        readonly float cell;
        static readonly Dictionary<string, (Mesh mesh, Material[] mats)> cache = new Dictionary<string, (Mesh, Material[])>();

        /// cell = grid step in metres (detail size). Smaller = finer and slower.
        public Sdf(float cell) { this.cell = cell; }

        /// A frozen copy (the parts as they are now), to compute on a worker while the original goes on being used.
        Sdf(Sdf src) { cell = src.cell; prims.AddRange(src.prims); mats.AddRange(src.mats); }

        public static bool Cached(string key) => key != null && cache.TryGetValue(key, out var c) && c.mesh;

        int M(Material m)
        {
            if (!m) return -1;
            int i = mats.IndexOf(m);
            if (i < 0) { mats.Add(m); i = mats.Count - 1; }
            return i;
        }

        void Push(Prim p, Vector3 lo, Vector3 hi)
        {
            float g = (p.op == Op.Paint ? 0f : p.k) + 2f * cell;
            p.lo = lo - Vector3.one * g;
            p.hi = hi + Vector3.one * g;
            prims.Add(p);
        }

        static void Corners(Vector3 c, Quaternion rot, Vector3 half, out Vector3 lo, out Vector3 hi)
        {
            lo = Vector3.one * float.MaxValue; hi = -lo;
            for (int i = 0; i < 8; i++)
            {
                var q = c + rot * Vector3.Scale(half, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q);
            }
        }

        Sdf Shape(Op op, Kind kind, Material m, Vector3 c, Vector3 rot, Vector3 size, float r1, float r2, float round, float k)
        {
            var q = Quaternion.Euler(rot);
            var p = new Prim { kind = kind, op = op, mat = M(m), c = c, inv = Quaternion.Inverse(q), size = size, r1 = r1, r2 = r2, round = round, k = k };
            Vector3 half = kind == Kind.Box || kind == Kind.Ellip ? size
                         : kind == Kind.Cyl ? new Vector3(r1, size.y, r1)
                         : new Vector3(r1 + r2, r2, r1 + r2);
            Corners(c, q, half, out var lo, out var hi);
            Push(p, lo, hi);
            return this;
        }

        Sdf RodOp(Op op, Material m, Vector3 a, Vector3 b, float r1, float r2, float k)
        {
            if ((b - a).sqrMagnitude < 1e-10f) b = a + Vector3.up * 1e-4f;
            var p = new Prim { kind = Kind.Cone, op = op, mat = M(m), a = a, b = b, r1 = r1, r2 = r2, k = k, inv = Quaternion.identity };
            float r = Mathf.Max(r1, r2);
            Push(p, Vector3.Min(a, b) - Vector3.one * r, Vector3.Max(a, b) + Vector3.one * r);
            return this;
        }

        static float Min3(Vector3 v) => Mathf.Min(v.x, Mathf.Min(v.y, v.z));

        // ------------------------------------------------------------------ shapes
        // k = how softly the new part melts into what is already there (0 = hard union)

        public Sdf Box(Material m, Vector3 c, Vector3 size, float round, Vector3 rot = default, float k = 0f) =>
            Shape(Op.Add, Kind.Box, m, c, rot, size * 0.5f, 0f, 0f, Mathf.Min(round, Min3(size) * 0.5f), k);
        /// Cylinder of radius r and height h along local Y (rotated by rot), edges rounded by `round`.
        public Sdf Cyl(Material m, Vector3 c, float r, float h, float round, Vector3 rot = default, float k = 0f) =>
            Shape(Op.Add, Kind.Cyl, m, c, rot, new Vector3(0f, h * 0.5f, 0f), r, 0f, Mathf.Min(round, Mathf.Min(r, h * 0.5f)), k);
        public Sdf Torus(Material m, Vector3 c, float R, float r, Vector3 rot = default, float k = 0f) =>
            Shape(Op.Add, Kind.Torus, m, c, rot, Vector3.zero, R, r, 0f, k);
        public Sdf Ellipsoid(Material m, Vector3 c, Vector3 radii, Vector3 rot = default, float k = 0f) =>
            Shape(Op.Add, Kind.Ellip, m, c, rot, radii, 0f, 0f, 0f, k);
        public Sdf Ball(Material m, Vector3 c, float r, float k = 0f) => Ellipsoid(m, c, Vector3.one * r, default, k);
        /// Capsule / tapered rod from a (radius r1) to b (radius r2).
        public Sdf Rod(Material m, Vector3 a, Vector3 b, float r1, float r2, float k = 0f) => RodOp(Op.Add, m, a, b, r1, r2, k);

        /// Tapered tube through the points (radius r1 at the start to r2 at the end), joints blended.
        public Sdf Path(Material m, IList<Vector3> pts, float r1, float r2, float k = 0f)
        {
            float total = 0f;
            for (int i = 1; i < pts.Count; i++) total += (pts[i] - pts[i - 1]).magnitude;
            float s = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                float l = (pts[i] - pts[i - 1]).magnitude;
                float ra = Mathf.Lerp(r1, r2, total > 0f ? s / total : 0f), rb = Mathf.Lerp(r1, r2, total > 0f ? (s + l) / total : 1f);
                RodOp(Op.Add, m, pts[i - 1], pts[i], ra, rb, i == 1 ? k : Mathf.Min(ra, rb) * 0.3f);
                s += l;
            }
            return this;
        }

        // ------------------------------------------------------------------ cuts (inside = colour of the cut faces)

        public Sdf CutBox(Vector3 c, Vector3 size, float round, Vector3 rot = default, float k = 0f, Material inside = null) =>
            Shape(Op.Cut, Kind.Box, inside, c, rot, size * 0.5f, 0f, 0f, Mathf.Min(round, Min3(size) * 0.5f), k);
        public Sdf CutCyl(Vector3 c, float r, float h, float round, Vector3 rot = default, float k = 0f, Material inside = null) =>
            Shape(Op.Cut, Kind.Cyl, inside, c, rot, new Vector3(0f, h * 0.5f, 0f), r, 0f, Mathf.Min(round, Mathf.Min(r, h * 0.5f)), k);
        public Sdf CutTorus(Vector3 c, float R, float r, Vector3 rot = default, float k = 0f, Material inside = null) =>
            Shape(Op.Cut, Kind.Torus, inside, c, rot, Vector3.zero, R, r, 0f, k);
        public Sdf CutBall(Vector3 c, float r, float k = 0f, Material inside = null) =>
            Shape(Op.Cut, Kind.Ellip, inside, c, default, Vector3.one * r, 0f, 0f, 0f, k);
        public Sdf CutRod(Vector3 a, Vector3 b, float r1, float r2, float k = 0f, Material inside = null) => RodOp(Op.Cut, inside, a, b, r1, r2, k);

        // ------------------------------------------------------------------ paint (colour only)

        public Sdf PaintBox(Material m, Vector3 c, Vector3 size, Vector3 rot = default) =>
            Shape(Op.Paint, Kind.Box, m, c, rot, size * 0.5f, 0f, 0f, 0f, 0f);
        public Sdf PaintCyl(Material m, Vector3 c, float r, float h, Vector3 rot = default) =>
            Shape(Op.Paint, Kind.Cyl, m, c, rot, new Vector3(0f, h * 0.5f, 0f), r, 0f, 0f, 0f);
        public Sdf PaintBall(Material m, Vector3 c, float r) => Shape(Op.Paint, Kind.Ellip, m, c, default, Vector3.one * r, 0f, 0f, 0f, 0f);
        public Sdf PaintRod(Material m, Vector3 a, Vector3 b, float r) => RodOp(Op.Paint, m, a, b, r, r, 0f);

        // ------------------------------------------------------------------ distance

        static float Smin(float a, float b, float k)
        {
            if (k <= 0f) return a < b ? a : b;
            float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }

        static float Smax(float a, float b, float k) => -Smin(-a, -b, k);

        static float RoundCone(Vector3 p, Vector3 a, Vector3 b, float r1, float r2)
        {
            Vector3 ba = b - a;
            float l2 = Vector3.Dot(ba, ba);
            float rr = r1 - r2, a2 = l2 - rr * rr, il2 = 1f / l2;
            Vector3 pa = p - a;
            float y = Vector3.Dot(pa, ba), z = y - l2;
            Vector3 xv = pa * l2 - ba * y;
            float x2 = Vector3.Dot(xv, xv), y2 = y * y * l2, z2 = z * z * l2;
            float kk = (rr >= 0f ? 1f : -1f) * rr * rr * x2;
            if ((z >= 0f ? 1f : -1f) * a2 * z2 > kk) return Mathf.Sqrt(x2 + z2) * il2 - r2;
            if ((y >= 0f ? 1f : -1f) * a2 * y2 < kk) return Mathf.Sqrt(x2 + y2) * il2 - r1;
            return (Mathf.Sqrt(Mathf.Max(0f, x2 * a2 * il2)) + y * rr) * il2 - r1;
        }

        static float Dist(in Prim p, Vector3 x)
        {
            switch (p.kind)
            {
                case Kind.Cone: return RoundCone(x, p.a, p.b, p.r1, p.r2);
                case Kind.Box:
                {
                    Vector3 q = p.inv * (x - p.c);
                    float qx = Mathf.Abs(q.x) - p.size.x + p.round, qy = Mathf.Abs(q.y) - p.size.y + p.round, qz = Mathf.Abs(q.z) - p.size.z + p.round;
                    float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f), oz = Mathf.Max(qz, 0f);
                    return Mathf.Sqrt(ox * ox + oy * oy + oz * oz) + Mathf.Min(Mathf.Max(qx, Mathf.Max(qy, qz)), 0f) - p.round;
                }
                case Kind.Cyl:
                {
                    Vector3 q = p.inv * (x - p.c);
                    float dx = Mathf.Sqrt(q.x * q.x + q.z * q.z) - p.r1 + p.round, dy = Mathf.Abs(q.y) - p.size.y + p.round;
                    float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
                    return Mathf.Min(Mathf.Max(dx, dy), 0f) + Mathf.Sqrt(ox * ox + oy * oy) - p.round;
                }
                case Kind.Torus:
                {
                    Vector3 q = p.inv * (x - p.c);
                    float a = Mathf.Sqrt(q.x * q.x + q.z * q.z) - p.r1;
                    return Mathf.Sqrt(a * a + q.y * q.y) - p.r2;
                }
                default:
                {
                    Vector3 q = p.inv * (x - p.c);
                    float sx = q.x / p.size.x, sy = q.y / p.size.y, sz = q.z / p.size.z;
                    float k0 = Mathf.Sqrt(sx * sx + sy * sy + sz * sz);
                    float tx = sx / p.size.x, ty = sy / p.size.y, tz = sz / p.size.z;
                    float k1 = Mathf.Sqrt(tx * tx + ty * ty + tz * tz);
                    return k1 > 1e-9f ? k0 * (k0 - 1f) / k1 : -Min3(p.size);
                }
            }
        }

        static bool In(in Prim p, Vector3 x) =>
            x.x >= p.lo.x && x.x <= p.hi.x && x.y >= p.lo.y && x.y <= p.hi.y && x.z >= p.lo.z && x.z <= p.hi.z;

        /// Exact field at a point (negative inside).
        public float Eval(Vector3 x)
        {
            float f = 1e3f;
            for (int i = 0; i < prims.Count; i++)
            {
                var p = prims[i];
                if (p.op == Op.Paint || !In(p, x)) continue;
                float d = Dist(p, x);
                f = p.op == Op.Add ? Smin(f, d, p.k) : Smax(f, -d, p.k);
            }
            return f;
        }

        public Vector3 Gradient(Vector3 x)
        {
            float e = cell * 0.5f;
            var g = new Vector3(Eval(x + new Vector3(e, 0f, 0f)) - Eval(x - new Vector3(e, 0f, 0f)),
                                Eval(x + new Vector3(0f, e, 0f)) - Eval(x - new Vector3(0f, e, 0f)),
                                Eval(x + new Vector3(0f, 0f, e)) - Eval(x - new Vector3(0f, 0f, e)));
            return g.sqrMagnitude > 1e-12f ? g.normalized : Vector3.up;
        }

        /// Moves a point onto the surface built so far; gives the outward normal there (to seat dials, screens, bolts).
        public Vector3 Surface(Vector3 x, out Vector3 normal)
        {
            for (int i = 0; i < 12; i++)
            {
                float d = Eval(x);
                normal = Gradient(x);
                x -= normal * d;
                if (Mathf.Abs(d) < cell * 0.05f) break;
            }
            normal = Gradient(x);
            return x;
        }

        /// First point where the segment from -> to enters the surface, with the outward normal there; false if the
        /// segment misses. Unlike Surface it works from far outside the model (out of every part's box the field is
        /// flat and Surface flies off): it steps along the segment until it gets near, sphere-traces, then pins the
        /// crossing down by bisection.
        public bool March(Vector3 from, Vector3 to, out Vector3 hit, out Vector3 normal)
        {
            hit = to; normal = Vector3.up;
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 1e-6f) return false;
            dir /= len;
            float t = 0f, prev = 0f;
            while (t <= len)
            {
                float d = Eval(from + dir * t);
                if (d <= 0f)
                {
                    float a = prev, b = t;
                    for (int i = 0; i < 24; i++)
                    {
                        float m = (a + b) * 0.5f;
                        if (Eval(from + dir * m) > 0f) a = m; else b = m;
                    }
                    hit = from + dir * b;
                    normal = Gradient(hit);
                    return true;
                }
                prev = t;
                t += d >= 1e2f ? cell * 2f : Mathf.Max(d * 0.8f, cell * 0.2f);
            }
            return false;
        }

        int MaterialAt(Vector3 x)
        {
            int cur = 0;
            float best = float.MaxValue;
            for (int i = 0; i < prims.Count; i++)
            {
                var p = prims[i];
                if (!In(p, x)) continue;
                float d = Dist(p, x);
                if (p.op == Op.Add) { if (d < best) { best = d; if (p.mat >= 0) cur = p.mat; } }
                else if (p.op == Op.Paint) { if (d <= 0f && p.mat >= 0) cur = p.mat; }
                else if (p.mat >= 0 && Mathf.Abs(d) < p.k * 0.5f + cell * 1.5f) cur = p.mat;
            }
            return cur;
        }

        // ------------------------------------------------------------------ polygonise

        /// Builds the GameObject (MeshFilter + MeshRenderer with one material per sub-mesh). The mesh is cached by key.
        public GameObject Build(string name, Transform parent, string key = null)
        {
            if (Deferred && key != null && !Cached(key)) { Defer(name, key); return Make(name, parent, null, new Material[0]); }
            Mesh mesh; Material[] materials;
            if (key != null && cache.TryGetValue(key, out var c) && c.mesh) { mesh = c.mesh; materials = c.mats; }
            else
            {
                mesh = ToMesh(Compute(), out materials);
                mesh.name = name;
                if (key != null) cache[key] = (mesh, materials);
            }
            return Make(name, parent, mesh, materials);
        }

        static GameObject Make(string name, Transform parent, Mesh mesh, Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go;
        }

        // ------------------------------------------------------------------ background building

        /// The field and the surface are pure maths on the parts list: they are computed on a worker thread, one
        /// model after another (a big sculpture holds a few tens of MB while it is computed), and only the Mesh is
        /// made on the main thread. Large models (the wrecks out on the plain) are built like this so the map loads
        /// without waiting for them: they appear a moment later. `done` receives the object (cached keys: at once).
        public void BuildAsync(string name, Transform parent, string key, System.Action<GameObject> done = null)
        {
            if (key != null && cache.TryGetValue(key, out var c) && c.mesh)
            {
                var go = Make(name, parent, c.mesh, c.mats);
                done?.Invoke(go);
                return;
            }
            System.Threading.Tasks.Task<Raw> task;
            lock (queueLock)
            {
                // the same model already on its way (hundreds of plants of fifteen kinds): wait for that one
                if (key == null || !inFlight.TryGetValue(key, out task))
                {
                    task = queue.ContinueWith(_ => Compute(), System.Threading.Tasks.TaskScheduler.Default);
                    queue = task;
                    if (key != null) inFlight[key] = task;
                }
            }
            parent.gameObject.AddComponent<SdfAsync>().Begin(this, task, name, key, done);
        }

        // ---- deferred building (the preload at launch)

        /// While on, Build() with a key no longer computes on the main thread: the sculpture is computed on a worker,
        /// several at once (one per spare core), and an empty object comes back at once; the mesh reaches the cache when
        /// PumpDeferred makes it. Only for throwaway builds whose mesh nobody reads (the preload's).
        public static bool Deferred;
        static readonly List<(Sdf sdf, System.Threading.Tasks.Task<Raw> task, string name, string key)> deferredJobs =
            new List<(Sdf, System.Threading.Tasks.Task<Raw>, string, string)>();
        static System.Threading.SemaphoreSlim slots;
        public static int DeferredLeft => deferredJobs.Count;

        void Defer(string name, string key)
        {
            lock (queueLock)
            {
                if (inFlight.ContainsKey(key)) return;                   // already on its way
                if (slots == null) slots = new System.Threading.SemaphoreSlim(Mathf.Max(1, SystemInfo.processorCount - 1));
                var snap = new Sdf(this);
                var task = System.Threading.Tasks.Task.Run(() =>
                {
                    slots.Wait();
                    try { return snap.Compute(); }
                    finally { slots.Release(); }
                });
                inFlight[key] = task;
                deferredJobs.Add((snap, task, name, key));
            }
        }

        /// Makes the meshes of the deferred sculptures that are done, for at most `budget` seconds.
        public static void PumpDeferred(float budget)
        {
            float t0 = Time.realtimeSinceStartup;
            for (int i = 0; i < deferredJobs.Count;)
            {
                var j = deferredJobs[i];
                if (!j.task.IsCompleted) { i++; continue; }
                deferredJobs.RemoveAt(i);
                FinishDeferred(j);
                if (Time.realtimeSinceStartup - t0 > budget) return;
            }
        }

        static void FinishDeferred((Sdf sdf, System.Threading.Tasks.Task<Raw> task, string name, string key) j)
        {
            lock (queueLock) inFlight.Remove(j.key);
            if (j.task.IsFaulted) { Debug.LogException(j.task.Exception); return; }
            if (Cached(j.key)) return;
            var mesh = j.sdf.ToMesh(j.task.Result, out var materials);
            mesh.name = j.name;
            cache[j.key] = (mesh, materials);
        }

        /// Are background builds (BuildAsync) still being computed?
        public static bool PendingComputing => pending.Exists(a => a && !a.Ready);

        static readonly Dictionary<string, System.Threading.Tasks.Task<Raw>> inFlight = new Dictionary<string, System.Threading.Tasks.Task<Raw>>();
        static readonly object queueLock = new object();
        static System.Threading.Tasks.Task queue = System.Threading.Tasks.Task.CompletedTask;
        static readonly List<SdfAsync> pending = new List<SdfAsync>();

        /// Finishes every background build now, waiting for the worker if it is not done yet. At load time (Preload)
        /// the big sculptures are computed on the worker while the main thread builds everything else; this is
        /// called before anything needs their meshes (capsule sizes, thumbnails).
        public static void FinishPending()
        {
            pending.RemoveAll(a => !a);
            foreach (var a in pending.ToArray()) a.Finish(true);
            pending.Clear();
        }

        /// Waits (on the main thread, without blocking it) for a background build, then makes the mesh.
        class SdfAsync : MonoBehaviour
        {
            Sdf sdf;
            System.Threading.Tasks.Task<Raw> task;
            string meshName, key;
            System.Action<GameObject> done;
            bool finished;

            public void Begin(Sdf s, System.Threading.Tasks.Task<Raw> t, string n, string k, System.Action<GameObject> d)
            {
                sdf = s; task = t; meshName = n; key = k; done = d;
                pending.Add(this);
            }

            public bool Ready => task == null || task.IsCompleted;

            void Update() => Finish(false);

            public void Finish(bool wait)
            {
                if (finished || task == null || (!task.IsCompleted && !wait)) return;
                try { task.Wait(); } catch (System.AggregateException) { }
                finished = true;
                pending.Remove(this);
                if (task.IsFaulted) { Debug.LogException(task.Exception); Destroy(this); return; }
                Mesh mesh; Material[] materials;
                if (key != null && cache.TryGetValue(key, out var c) && c.mesh) { mesh = c.mesh; materials = c.mats; }   // built meanwhile
                else
                {
                    mesh = sdf.ToMesh(task.Result, out materials);
                    mesh.name = meshName;
                    if (key != null) cache[key] = (mesh, materials);
                }
                if (key != null) lock (queueLock) inFlight.Remove(key);
                var go = Make(meshName, transform, mesh, materials);
                done?.Invoke(go);
                Destroy(this);
            }
        }

        /// Box round every added part (local space), e.g. to seat a beacon on top before the mesh exists.
        public Bounds LocalBounds()
        {
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            foreach (var p in prims) if (p.op == Op.Add) { lo = Vector3.Min(lo, p.lo); hi = Vector3.Max(hi, p.hi); }
            var b = new Bounds();
            b.SetMinMax(lo + Vector3.one * 2f * cell, hi - Vector3.one * 2f * cell);
            return b;
        }

        /// The surface as plain arrays (thread-safe to compute): vertices, normals, triangles per material.
        class Raw
        {
            public List<Vector3> verts;
            public Vector3[] normals;
            public List<int>[] subs;
            public List<int> used;
        }

        Mesh ToMesh(Raw r, out Material[] materials)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(r.verts);
            mesh.SetNormals(r.normals);
            mesh.subMeshCount = r.used.Count;
            materials = new Material[r.used.Count];
            for (int s = 0; s < r.used.Count; s++)
            {
                mesh.SetTriangles(r.subs[r.used[s]], s, false);
                materials[s] = r.used[s] < mats.Count ? mats[r.used[s]] : null;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        Raw Compute()
        {
            Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            foreach (var p in prims) if (p.op == Op.Add) { lo = Vector3.Min(lo, p.lo); hi = Vector3.Max(hi, p.hi); }
            float h = cell;
            int nx = Mathf.CeilToInt((hi.x - lo.x) / h) + 2, ny = Mathf.CeilToInt((hi.y - lo.y) / h) + 2, nz = Mathf.CeilToInt((hi.z - lo.z) / h) + 2;
            var F = new float[nx * ny * nz];
            for (int i = 0; i < F.Length; i++) F[i] = 1e3f;
            int I(int i, int j, int k) => (k * ny + j) * nx + i;

            foreach (var p in prims)
            {
                if (p.op == Op.Paint) continue;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((p.lo.x - lo.x) / h)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((p.hi.x - lo.x) / h));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((p.lo.y - lo.y) / h)), j1 = Mathf.Min(ny - 1, Mathf.CeilToInt((p.hi.y - lo.y) / h));
                int k0 = Mathf.Max(0, Mathf.FloorToInt((p.lo.z - lo.z) / h)), k1 = Mathf.Min(nz - 1, Mathf.CeilToInt((p.hi.z - lo.z) / h));
                bool add = p.op == Op.Add;
                for (int k = k0; k <= k1; k++)
                    for (int j = j0; j <= j1; j++)
                    {
                        int row = (k * ny + j) * nx;
                        for (int i = i0; i <= i1; i++)
                        {
                            var x = new Vector3(lo.x + i * h, lo.y + j * h, lo.z + k * h);
                            float d = Dist(p, x);
                            F[row + i] = add ? Smin(F[row + i], d, p.k) : Smax(F[row + i], -d, p.k);
                        }
                    }
            }

            float Tri(Vector3 q)
            {
                float gx = (q.x - lo.x) / h, gy = (q.y - lo.y) / h, gz = (q.z - lo.z) / h;
                int i = Mathf.Clamp((int)gx, 0, nx - 2), j = Mathf.Clamp((int)gy, 0, ny - 2), k = Mathf.Clamp((int)gz, 0, nz - 2);
                float fx = Mathf.Clamp01(gx - i), fy = Mathf.Clamp01(gy - j), fz = Mathf.Clamp01(gz - k);
                float c00 = Mathf.Lerp(F[I(i, j, k)], F[I(i + 1, j, k)], fx), c10 = Mathf.Lerp(F[I(i, j + 1, k)], F[I(i + 1, j + 1, k)], fx);
                float c01 = Mathf.Lerp(F[I(i, j, k + 1)], F[I(i + 1, j, k + 1)], fx), c11 = Mathf.Lerp(F[I(i, j + 1, k + 1)], F[I(i + 1, j + 1, k + 1)], fx);
                return Mathf.Lerp(Mathf.Lerp(c00, c10, fy), Mathf.Lerp(c01, c11, fy), fz);
            }
            Vector3 Grad(Vector3 q)
            {
                float e = h * 0.5f;
                var g = new Vector3(Tri(q + new Vector3(e, 0, 0)) - Tri(q - new Vector3(e, 0, 0)), Tri(q + new Vector3(0, e, 0)) - Tri(q - new Vector3(0, e, 0)),
                                    Tri(q + new Vector3(0, 0, e)) - Tri(q - new Vector3(0, 0, e)));
                return g.sqrMagnitude > 1e-14f ? g.normalized : Vector3.up;
            }

            // one vertex per cell crossing the surface
            int cx = nx - 1, cy = ny - 1, cz = nz - 1;
            var cellVert = new int[cx * cy * cz];
            var verts = new List<Vector3>();
            var cv = new float[8];
            int[] e0 = { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 }, e1 = { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };
            for (int k = 0; k < cz; k++)
                for (int j = 0; j < cy; j++)
                    for (int i = 0; i < cx; i++)
                    {
                        int ci = (k * cy + j) * cx + i;
                        cellVert[ci] = -1;
                        int mask = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            cv[c] = F[I(i + (c & 1), j + ((c >> 1) & 1), k + ((c >> 2) & 1))];
                            if (cv[c] < 0f) mask |= 1 << c;
                        }
                        if (mask == 0 || mask == 255) continue;
                        Vector3 sum = Vector3.zero;
                        int n = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int a = e0[e], b = e1[e];
                            if (((mask >> a) & 1) == ((mask >> b) & 1)) continue;
                            float t = cv[a] / (cv[a] - cv[b]);
                            var pa = new Vector3(a & 1, (a >> 1) & 1, (a >> 2) & 1);
                            var pb = new Vector3(b & 1, (b >> 1) & 1, (b >> 2) & 1);
                            sum += pa + (pb - pa) * t;
                            n++;
                        }
                        var corner = new Vector3(lo.x + i * h, lo.y + j * h, lo.z + k * h);
                        Vector3 v = corner + sum / n * h;
                        for (int it = 0; it < 2; it++)
                        {
                            float d = Tri(v);
                            v -= Grad(v) * d;
                        }
                        v = Vector3.Max(corner - Vector3.one * 0.25f * h, Vector3.Min(corner + Vector3.one * 1.25f * h, v));
                        cellVert[ci] = verts.Count;
                        verts.Add(v);
                    }

            // quads round every grid edge where the sign flips
            var tris = new List<int>();
            int C(int i, int j, int k) => cellVert[(k * cy + j) * cx + i];
            void Quad(int a, int b, int c, int d)
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(a); tris.Add(c); tris.Add(d);
            }
            for (int k = 1; k < cz; k++)
                for (int j = 1; j < cy; j++)
                    for (int i = 0; i < cx; i++)
                        if ((F[I(i, j, k)] < 0f) != (F[I(i + 1, j, k)] < 0f)) Quad(C(i, j - 1, k - 1), C(i, j, k - 1), C(i, j, k), C(i, j - 1, k));
            for (int k = 1; k < cz; k++)
                for (int j = 0; j < cy; j++)
                    for (int i = 1; i < cx; i++)
                        if ((F[I(i, j, k)] < 0f) != (F[I(i, j + 1, k)] < 0f)) Quad(C(i - 1, j, k - 1), C(i, j, k - 1), C(i, j, k), C(i - 1, j, k));
            for (int k = 0; k < cz; k++)
                for (int j = 1; j < cy; j++)
                    for (int i = 1; i < cx; i++)
                        if ((F[I(i, j, k)] < 0f) != (F[I(i, j, k + 1)] < 0f)) Quad(C(i - 1, j - 1, k), C(i, j - 1, k), C(i, j, k), C(i - 1, j, k));

            // normals from the field; triangles turned to face out; one sub-mesh per material
            var normals = new Vector3[verts.Count];
            var vmat = new int[verts.Count];
            for (int v = 0; v < verts.Count; v++)
            {
                normals[v] = Grad(verts[v]);
                vmat[v] = MaterialAt(verts[v]);
            }
            int nm = Mathf.Max(1, mats.Count);
            var subs = new List<int>[nm];
            for (int m = 0; m < nm; m++) subs[m] = new List<int>();
            // Colour boundaries: a triangle whose corners carry different materials is cut exactly along the
            // boundary (found by bisection on each edge, the cut points shared with the neighbouring triangle),
            // so painted edges and recesses read as clean lines instead of a saw-tooth of whole triangles.
            var vlist = new List<Vector3>(verts);
            var nlist = new List<Vector3>(normals);
            var cutPoints = new Dictionary<long, int>();
            int Cut(int i, int j)
            {
                int lo2 = Mathf.Min(i, j), hi2 = Mathf.Max(i, j);
                long key = ((long)lo2 << 32) | (uint)hi2;
                if (cutPoints.TryGetValue(key, out int idx)) return idx;
                Vector3 pa = vlist[lo2], pb = vlist[hi2];
                int ma = vmat[lo2];
                float t0 = 0f, t1 = 1f;
                for (int it = 0; it < 8; it++)
                {
                    float tm = (t0 + t1) * 0.5f;
                    if (MaterialAt(Vector3.Lerp(pa, pb, tm)) == ma) t0 = tm; else t1 = tm;
                }
                Vector3 q = Vector3.Lerp(pa, pb, (t0 + t1) * 0.5f);
                q -= Grad(q) * Tri(q);                    // back onto the surface
                idx = vlist.Count;
                vlist.Add(q);
                nlist.Add(Grad(q));
                cutPoints[key] = idx;
                return idx;
            }
            void Add(int m, int x, int y, int z) { subs[m].Add(x); subs[m].Add(y); subs[m].Add(z); }
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                var fn = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
                if (fn.sqrMagnitude < 1e-16f) continue;
                if (Vector3.Dot(fn, normals[a] + normals[b] + normals[c]) < 0f) (b, c) = (c, b);
                int ma = vmat[a], mb = vmat[b], mc = vmat[c];
                if (ma == mb && mb == mc) { Add(ma, a, b, c); continue; }
                if (ma != mb && mb != mc && ma != mc)
                {
                    // three materials: split round the centre
                    int ab = Cut(a, b), bc = Cut(b, c), ca = Cut(c, a);
                    Vector3 g = (verts[a] + verts[b] + verts[c]) / 3f;
                    int gi = vlist.Count;
                    vlist.Add(g); nlist.Add(Grad(g));
                    Add(ma, a, ab, gi); Add(ma, a, gi, ca);
                    Add(mb, b, bc, gi); Add(mb, b, gi, ab);
                    Add(mc, c, ca, gi); Add(mc, c, gi, bc);
                    continue;
                }
                // two materials: rotate so that `o` is the odd corner, (o, n1, n2) keeps the winding
                int o, n1, n2;
                if (mb == mc) { o = a; n1 = b; n2 = c; }
                else if (ma == mc) { o = b; n1 = c; n2 = a; }
                else { o = c; n1 = a; n2 = b; }
                int p1 = Cut(o, n1), p2 = Cut(o, n2);
                Add(vmat[o], o, p1, p2);
                Add(vmat[n1], p1, n1, n2);
                Add(vmat[n1], p1, n2, p2);
            }
            var used = new List<int>();
            for (int m = 0; m < nm; m++) if (subs[m].Count > 0) used.Add(m);
            return new Raw { verts = vlist, normals = nlist.ToArray(), subs = subs, used = used };
        }

        /// Simple colliders for the bigger parts (boxes, capsules) under `holder`.
        public void Colliders(Transform holder, float minSize = 0.15f)
        {
            foreach (var p in prims)
            {
                if (p.op != Op.Add) continue;
                var go = new GameObject("Col");
                go.transform.SetParent(holder, false);
                switch (p.kind)
                {
                    case Kind.Box:
                    case Kind.Ellip:
                        if (2f * Mathf.Max(p.size.x, Mathf.Max(p.size.y, p.size.z)) < minSize) { Object.Destroy(go); continue; }
                        go.transform.localPosition = p.c;
                        go.transform.localRotation = Quaternion.Inverse(p.inv);
                        go.AddComponent<BoxCollider>().size = p.size * (p.kind == Kind.Box ? 2f : 1.6f);
                        break;
                    case Kind.Cyl:
                    case Kind.Torus:
                    {
                        float r = p.kind == Kind.Cyl ? p.r1 : p.r1 + p.r2, hh = p.kind == Kind.Cyl ? p.size.y : p.r2;
                        if (2f * Mathf.Max(r, hh) < minSize) { Object.Destroy(go); continue; }
                        go.transform.localPosition = p.c;
                        go.transform.localRotation = Quaternion.Inverse(p.inv);
                        var cc = go.AddComponent<CapsuleCollider>();
                        cc.direction = r > hh ? 0 : 1;
                        cc.radius = r > hh ? hh : r;
                        cc.height = r > hh ? 2f * r : 2f * hh;
                        if (r > hh) { var b2 = go.AddComponent<CapsuleCollider>(); b2.direction = 2; b2.radius = hh; b2.height = 2f * r; }
                        break;
                    }
                    default:
                    {
                        float r = Mathf.Max(p.r1, p.r2);
                        if ((p.b - p.a).magnitude + 2f * r < minSize) { Object.Destroy(go); continue; }
                        go.transform.localPosition = (p.a + p.b) * 0.5f;
                        go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, p.b - p.a);
                        var cc = go.AddComponent<CapsuleCollider>();
                        cc.direction = 1; cc.radius = r; cc.height = (p.b - p.a).magnitude + 2f * r;
                        break;
                    }
                }
            }
        }
    }
}
