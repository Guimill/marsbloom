using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Ice and water on the helmet visor, at -60 °C under a heated suit:
    ///  - outside, the vapour of the machines freezes on the glass: ferns of frost grow in from the rim;
    ///  - inside, each breath out frosts the bottom of the visor round the mouth;
    ///  - the suit heats the visor, so the frost thaws (the middle first, in uneven holes; the breath frost from its
    ///    thin edge back to the mouth), leaving a wet film for a moment, and the water beads into drops;
    ///  - the drops sit on a sphere round the head (the visor's real curvature): they slide with the true gravity
    ///    (which follows the head's tilt) - sitting still near the top of the dome, sliding fastest in the middle,
    ///    slowing and dripping off at the bottom - look squashed towards the rim, merge when they touch, leave tiny
    ///    droplets behind them, and evaporate.
    /// Frost growth/thaw is done by a shader (Resources/VisorFrost.shader) from baked order maps; the drops are a
    /// small pool of images moved every frame.
    public class VisorIce : MonoBehaviour
    {
        class Layer
        {
            public int w, h;
            public Color32[] col, maps;
            public Vector4[] samples;        // (u, v, growth order, thaw order), sorted by thaw order
        }

        RectTransform root, dropRoot;
        RawImage outer, inner;
        Material outerMat, innerMat;
        Layer outerL, innerL;
        System.Threading.Tasks.Task<Layer> outerJob, innerJob;
        Texture2D dropTex;

        // frost state: how far it grew (F) and how far it thawed (M); the breath frost's target and last breath
        float oF, oM, iF, iFTarget, iM, lastBreath = -99f, lastVapour = -99f;

        // the visor: a sphere of radius R round the head, the eye a little in front of its centre (metres)
        const float R = 0.17f;
        static readonly Vector3 Eye = new Vector3(0f, 0f, 0.06f);
        const float SlideRadius = 0.0017f;      // drops smaller than this stick
        const int MaxDrops = 170;

        class Drop
        {
            public Vector3 p;
            public float r, shed, speed;
            public bool residue;
            public Vector2 dir;
            public RawImage img;
        }
        readonly List<Drop> drops = new List<Drop>();
        readonly Stack<RawImage> pool = new Stack<RawImage>();

        public void Build(Transform overlay)
        {
            root = (RectTransform)overlay;
            var shader = Resources.Load<Shader>("VisorFrost");
            outer = MakeLayer(overlay, "FrostOutside", shader, out outerMat, 0.9f);
            inner = MakeLayer(overlay, "FrostBreath", shader, out innerMat, 0.6f);
            dropRoot = UI.Rect("VisorDrops", overlay);
            dropRoot.anchorMin = Vector2.zero; dropRoot.anchorMax = Vector2.one;
            dropRoot.offsetMin = dropRoot.offsetMax = Vector2.zero;
            dropTex = DropTexture();
            outerJob = System.Threading.Tasks.Task.Run(() => OuterFrost(768, 432));
            innerJob = System.Threading.Tasks.Task.Run(() => BreathFrost(512, 288));
        }

        static RawImage MakeLayer(Transform parent, string name, Shader shader, out Material mat, float opacity)
        {
            var img = UI.Rect(name, parent).gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            mat = shader && shader.isSupported ? new Material(shader) : null;
            if (mat) { mat.SetFloat("_Opacity", opacity); img.material = mat; }
            img.enabled = false;
            return img;
        }

        /// A breath out, frosting the inside of the visor round the mouth (`amount`: how much, 0 when warm).
        public void Breath(float amount)
        {
            if (amount <= 0.004f) return;
            lastBreath = Time.time;
            iFTarget = Mathf.Min(0.8f, Mathf.Max(iFTarget, iF) + amount);
        }

        /// vapour: how much machine vapour reaches the visor (0..1); frostiness: 1 when it is cold enough to freeze.
        public void Tick(bool on, float dt, float vapour, float frostiness, Camera cam, bool warm)
        {
            Finish(ref outerJob, ref outerL, outer, outerMat);
            Finish(ref innerJob, ref innerL, inner, innerMat);
            dropRoot.gameObject.SetActive(on);
            if (!on) { outer.enabled = inner.enabled = false; return; }
            float heat = warm ? 3f : 1f;           // in the cabin it all thaws much faster

            // ---- outside frost: grows slowly towards what the vapour gives, otherwise the heated visor thaws it.
            // `vapour` already carries how long one has stayed there: a light frost at first; after a long stay right
            // at a steaming machine in the cold, the whole visor ends up frozen over (the climax)
            float target = warm ? 0f : Mathf.Clamp01(vapour * 1.05f) * frostiness;
            if (target > 0.02f) lastVapour = Time.time;
            if (target > 0.02f && target >= oF - 0.02f)
            {
                if (oM > 0f) oM = Mathf.Max(0f, oM - 0.1f * dt);          // the thawed part freezes again first
                else oF = Mathf.MoveTowards(oF, target, 0.015f * dt);
            }
            else if (oF > 0f && Time.time - lastVapour > 1.5f)
            {
                float before = oM;
                oM = Mathf.Min(1.1f, oM + 0.17f * heat * dt);
                Thaw(outerL, oF, before, oM, 0.08f, false);
                if (oM >= 1.1f) oF = oM = 0f;
            }

            // ---- breath frost: forms with each breath out, thaws in between
            iF = Mathf.MoveTowards(iF, iFTarget, 0.9f * dt);
            if (Time.time - lastBreath < 0.9f) iM = Mathf.MoveTowards(iM, 0f, 0.9f * dt);
            else if (iF > 0f)
            {
                float before = iM;
                iM = Mathf.Min(1.1f, iM + 0.7f * heat * dt);
                Thaw(innerL, iF, before, iM, 0.035f, true);
                if (iM >= 1.1f) iF = iFTarget = iM = 0f;
            }

            Show(outer, outerMat, oF, oM);
            Show(inner, innerMat, iF, iM);
            UpdateDrops(dt, cam, heat);
        }

        static void Show(RawImage img, Material mat, float f, float m)
        {
            f = Settings.VisorFx * (0.5f * f + 0.4f * f * f);   // options: visor effects intensity; light frost stays light, the climax is thick
            img.enabled = mat && img.texture && f > 0.003f;
            if (!img.enabled) return;
            mat.SetFloat("_Frost", f);
            mat.SetFloat("_Melt", m);
        }

        void Finish(ref System.Threading.Tasks.Task<Layer> job, ref Layer layer, RawImage img, Material mat)
        {
            if (job == null || !job.IsCompleted) return;
            if (job.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
            {
                layer = job.Result;
                var t = new Texture2D(layer.w, layer.h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = img.name };
                t.SetPixels32(layer.col);
                t.Apply(true, true);
                img.texture = t;
                var m = new Texture2D(layer.w, layer.h, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = img.name + "_Maps" };
                m.SetPixels32(layer.maps);
                m.Apply(false, true);
                if (mat) mat.SetTexture("_Maps", m);
            }
            job = null;
        }

        /// The thaw front moved from m0 to m1: water beads where ice was (some of the thawed points become drops).
        void Thaw(Layer l, float f, float m0, float m1, float chance, bool fine)
        {
            if (l == null || m1 <= m0) return;
            var s = l.samples;
            int lo = 0, hi = s.Length;
            while (lo < hi) { int mid = (lo + hi) / 2; if (s[mid].w < m0) lo = mid + 1; else hi = mid; }
            for (int i = lo; i < s.Length && s[i].w < m1; i++)
            {
                if (s[i].z > f || Random.value > chance) continue;
                float r = fine ? Random.Range(0.0004f, 0.001f) : Random.value < 0.1f ? Random.Range(0.0018f, 0.0026f) : Random.Range(0.0006f, 0.0016f);
                Spawn(new Vector2(s[i].x, s[i].y), r, fine);          // fine: tiny beads inside the warm visor, they just dry
            }
        }

        // ------------------------------------------------------------------ drops on the sphere

        float aspect = 16f / 9f, tanV = 0.577f;
        const float MaxDropRadius = 0.0026f;

        Vector3 OnVisor(Vector2 uv)
        {
            var dir = new Vector3((uv.x * 2f - 1f) * aspect * tanV, (uv.y * 2f - 1f) * tanV, 1f).normalized;
            float b = Vector3.Dot(Eye, dir), c = Eye.sqrMagnitude - R * R;
            float t = -b + Mathf.Sqrt(Mathf.Max(0f, b * b - c));
            return Eye + dir * t;
        }

        bool ToScreen(Vector3 p, out Vector2 uv)
        {
            var d = p - Eye;
            uv = default;
            if (d.z < 0.02f) return false;
            uv = new Vector2(d.x / d.z / (aspect * tanV) * 0.5f + 0.5f, d.y / d.z / tanV * 0.5f + 0.5f);
            return uv.x > -0.05f && uv.x < 1.05f && uv.y > -0.05f && uv.y < 1.05f;
        }

        void Spawn(Vector2 uv, float r, bool residue) => SpawnAt(OnVisor(uv), r, residue);

        void SpawnAt(Vector3 p, float r, bool residue)
        {
            if (drops.Count >= MaxDrops) return;
            var img = pool.Count > 0 ? pool.Pop() : NewImage();
            img.gameObject.SetActive(true);
            drops.Add(new Drop { p = p, r = r, residue = residue, img = img, dir = Vector2.down });
        }

        RawImage NewImage()
        {
            var img = UI.Rect("Drop", dropRoot).gameObject.AddComponent<RawImage>();
            img.texture = dropTex;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            return img;
        }

        void Kill(int i)
        {
            var d = drops[i];
            d.img.gameObject.SetActive(false);
            pool.Push(d.img);
            drops.RemoveAt(i);
        }

        void UpdateDrops(float dt, Camera cam, float heat)
        {
            if (drops.Count == 0) return;
            if (cam) { aspect = cam.aspect; tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad); }
            Vector3 g = cam ? cam.transform.InverseTransformDirection(Vector3.down) : Vector3.down;     // gravity in the helmet
            Vector2 size = root.rect.size;

            // merge the drops that touch
            for (int i = drops.Count - 1; i >= 0; i--)
                for (int j = i - 1; j >= 0; j--)
                {
                    var a = drops[i]; var b = drops[j];
                    if ((a.p - b.p).sqrMagnitude > (a.r + b.r) * (a.r + b.r) * 0.7f) continue;
                    // (merged drops stay drop-sized: a big one slides off instead of swelling into a blob)
                    float r = Mathf.Min(MaxDropRadius, Mathf.Pow(a.r * a.r * a.r + b.r * b.r * b.r, 1f / 3f));
                    if (a.r > b.r) b.p = a.p;
                    b.r = r;
                    b.residue = false;
                    Kill(i);
                    break;
                }

            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                // the tangential part of gravity on the sphere moves the drop (big drops slide, small ones stick)
                Vector3 n = d.p / R;
                Vector3 t = g - Vector3.Dot(g, n) * n;
                float tm = t.magnitude;
                float over = d.residue ? 0f : Mathf.Clamp((d.r - SlideRadius) / SlideRadius, 0f, 3f);
                float want = 0.035f * tm * over;
                d.speed = Mathf.MoveTowards(d.speed, want, dt * (want > d.speed ? 0.08f : 0.2f));
                Vector3 before = d.p;
                if (d.speed > 0.0003f && tm > 1e-4f)
                {
                    d.p = (d.p + t / tm * d.speed * dt).normalized * R;
                    d.shed += d.speed * dt;
                    if (d.shed > 0.005f && d.r > SlideRadius * 0.9f)
                    {
                        // a tiny droplet left behind on the track
                        d.shed = 0f;
                        float rr = d.r * Random.Range(0.25f, 0.4f);
                        d.r = Mathf.Pow(Mathf.Max(1e-12f, d.r * d.r * d.r - rr * rr * rr), 1f / 3f);
                        SpawnAt(before, rr, true);
                    }
                }
                // the heated visor dries them (the tiny ones go first)
                d.r -= (d.residue ? 0.00035f : 0.0001f) * heat * dt;
                if (d.r < 0.00035f || !ToScreen(d.p, out var uv)) { Kill(i); continue; }

                // drawn: size from the distance to the eye, squashed where the glass turns away (towards the rim),
                // stretched along its track while sliding
                Vector3 view = (d.p - Eye);
                float dist = view.magnitude;
                float px = d.r / dist / tanV * size.y * 0.5f;
                float facing = Mathf.Abs(Vector3.Dot(n, view / dist));
                float squash = Mathf.Lerp(0.35f, 1f, facing);
                Vector2 radial = uv - new Vector2(0.5f, 0.5f);
                radial.x *= aspect;
                Vector2 axis = radial.sqrMagnitude > 1e-5f ? radial.normalized : Vector2.up;
                float w = 2f * px * squash, h = 2f * px;
                if (d.speed > 0.0008f && ToScreen(before, out var uv0))
                {
                    Vector2 mv = (uv - uv0); mv.x *= aspect;
                    if (mv.sqrMagnitude > 1e-10f) { d.dir = mv.normalized; axis = d.dir; }
                    float stretch = 1f + Mathf.Min(0.7f, d.speed * 25f);
                    w = 2f * px * stretch * Mathf.Lerp(squash, 1f, 0.5f);
                    h = 2f * px / Mathf.Sqrt(stretch);
                }
                var rt = d.img.rectTransform;
                rt.anchoredPosition = new Vector2((uv.x - 0.5f) * size.x, (uv.y - 0.5f) * size.y);
                rt.sizeDelta = new Vector2(Mathf.Max(1.5f, w), Mathf.Max(1.5f, h));
                rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg);
                d.img.color = new Color(1f, 1f, 1f, d.residue ? 0.75f : 1f);
            }
        }

        // ------------------------------------------------------------------ textures

        /// A water drop on glass, as seen against a bright sky (64×64, drawn along local X): almost clear inside,
        /// a darker refracting edge on top, a bright caustic along the bottom, a sharp highlight up and left.
        static Texture2D DropTexture()
        {
            const int S = 64;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "VisorDrop" };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    if (d > 1f) { px[y * S + x] = Color.clear; continue; }
                    float edge = Mathf.SmoothStep(0.55f, 1f, d);
                    float soft = Mathf.Clamp01((1f - d) * 12f);
                    // body: a faint darkening that thickens towards the top edge (refraction of the darker ground)
                    float top = Mathf.Clamp01(v * 0.5f + 0.5f);
                    Color c = new Color(0.12f, 0.13f, 0.15f, (0.06f + 0.32f * edge * top) * soft);
                    // caustic: light focused along the bottom inside edge
                    float caustic = Mathf.Exp(-Mathf.Pow((d - 0.78f) * 7f, 2f)) * Mathf.Clamp01(-v * 1.4f);
                    c = Blend(c, new Color(1f, 0.98f, 0.94f, caustic * 0.55f * soft));
                    // specular highlight, up and to the left
                    float hl = Mathf.Clamp01(1f - Mathf.Sqrt((u + 0.32f) * (u + 0.32f) + (v - 0.42f) * (v - 0.42f)) / 0.2f);
                    c = Blend(c, new Color(1f, 1f, 1f, Mathf.Pow(hl, 1.5f) * 0.95f));
                    px[y * S + x] = c;
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static Color Blend(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a < 1e-5f) return Color.clear;
            return new Color((src.r * src.a + dst.r * dst.a * (1f - src.a)) / a, (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a,
                             (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a, a);
        }

        // value noise (thread-safe: the frost is made off the main thread)
        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + s * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
            }
        }

        static float VNoise(float x, float y, int s)
        {
            int xi = (int)System.Math.Floor(x), yi = (int)System.Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        static float Fbm(float x, float y, int s, int oct = 4)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < oct; i++) { sum += amp * VNoise(x, y, s + i * 31); norm += amp; amp *= 0.5f; x *= 2.03f; y *= 2.03f; }
            return sum / norm;
        }

        /// Ice ferns: a branch grows from (x, y) along `dir`, throwing side branches at 60° (hexagonal ice).
        static void Fern(float[] I, int W, int H, System.Random rnd, float x, float y, float dir, float len, float width, int depth)
        {
            int steps = Mathf.Max(2, (int)(len / 1.2f));
            float nextSide = 6f + (float)rnd.NextDouble() * 9f;
            for (int k = 0; k < steps; k++)
            {
                x += Mathf.Cos(dir) * 1.2f;
                y += Mathf.Sin(dir) * 1.2f;
                dir += ((float)rnd.NextDouble() - 0.5f) * 0.07f;
                float w = width * (1f - 0.75f * k / steps);
                Plot(I, W, H, x, y, w, 1f - 0.4f * k / steps);
                if (depth < 2 && k * 1.2f > nextSide)
                {
                    nextSide = k * 1.2f + 5f + (float)rnd.NextDouble() * 10f;
                    float rest = len - k * 1.2f;
                    float side = ((float)rnd.NextDouble() < 0.5f ? 1f : -1f) * 1.047f;
                    Fern(I, W, H, rnd, x, y, dir + side, rest * (0.22f + 0.2f * (float)rnd.NextDouble()), w * 0.65f, depth + 1);
                    if ((float)rnd.NextDouble() < 0.5f)
                        Fern(I, W, H, rnd, x, y, dir - side, rest * (0.18f + 0.18f * (float)rnd.NextDouble()), w * 0.6f, depth + 1);
                }
            }
        }

        static void Plot(float[] I, int W, int H, float cx, float cy, float r, float k)
        {
            int ri = Mathf.CeilToInt(r + 1f);
            for (int dy = -ri; dy <= ri; dy++)
                for (int dx = -ri; dx <= ri; dx++)
                {
                    int X = (int)cx + dx, Y = (int)cy + dy;
                    if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
                    float d = Mathf.Sqrt((X + 0.5f - cx) * (X + 0.5f - cx) + (Y + 0.5f - cy) * (Y + 0.5f - cy));
                    float v = Mathf.Clamp01(r + 0.7f - d) * k;
                    int i = Y * W + X;
                    if (v > I[i]) I[i] = v;
                }
        }

        static float[] Blur(float[] src, int W, int H, int r)
        {
            var tmp = new float[W * H];
            var dst = new float[W * H];
            for (int y = 0; y < H; y++)
            {
                float s = 0f; int n = 0;
                for (int x = -r; x < W + r; x++)
                {
                    int xa = x + r, xr = x - r - 1;
                    if (xa >= 0 && xa < W) { s += src[y * W + xa]; n++; }
                    if (xr >= 0 && xr < W) { s -= src[y * W + xr]; n--; }
                    if (x >= 0 && x < W) tmp[y * W + x] = n > 0 ? s / n : 0f;
                }
            }
            for (int x = 0; x < W; x++)
            {
                float s = 0f; int n = 0;
                for (int y = -r; y < H + r; y++)
                {
                    int ya = y + r, yr = y - r - 1;
                    if (ya >= 0 && ya < H) { s += tmp[ya * W + x]; n++; }
                    if (yr >= 0 && yr < H) { s -= tmp[yr * W + x]; n--; }
                    if (y >= 0 && y < H) dst[y * W + x] = n > 0 ? s / n : 0f;
                }
            }
            return dst;
        }

        /// Frost from the machines' vapour, on the outside of the visor: ferns grow in from the rim over a frosty
        /// bloom and fine crystal grain. Grows from the rim inwards; thaws from the middle outwards, in holes.
        static Layer OuterFrost(int W, int H)
        {
            // the whole visor freezes (Metro-style): ferns creep in from every edge and corner of the view, over a
            // frosted sheet that ends up covering everything; the middle is the last to freeze, the first to thaw
            var rnd = new System.Random(17);
            var I = new float[W * H];
            for (int s = 0; s < 320; s++)
            {
                // a seed on the border of the picture (corners favoured)
                float t = (float)rnd.NextDouble();
                float x, y;
                int side = rnd.Next(4);
                float along = Mathf.Pow(t, 0.7f);
                if (rnd.NextDouble() < 0.5) along = 1f - along;
                if (side == 0) { x = along * W; y = -2f; }
                else if (side == 1) { x = along * W; y = H + 2f; }
                else if (side == 2) { x = -2f; y = along * H; }
                else { x = W + 2f; y = along * H; }
                float toCentre = Mathf.Atan2(H * 0.5f - y, W * 0.5f - x) + ((float)rnd.NextDouble() - 0.5f) * 1.3f;
                Fern(I, W, H, rnd, x, y, toCentre, 60f + (float)rnd.NextDouble() * 320f, 1.1f + (float)rnd.NextDouble() * 1.4f, 0);
            }
            // a few crystals that start anywhere on the glass (on dust specks), growing in all directions
            for (int s = 0; s < 45; s++)
            {
                float x = (float)rnd.NextDouble() * W, y = (float)rnd.NextDouble() * H;
                for (int arm = 0; arm < 6; arm++)
                    Fern(I, W, H, rnd, x, y, arm * Mathf.PI / 3f + (float)rnd.NextDouble() * 0.3f, 12f + (float)rnd.NextDouble() * 40f, 0.8f, 1);
            }
            var bloom = Blur(Blur(I, W, H, 4), W, H, 4);
            return Pack(W, H, I, bloom, (x, y) =>
            {
                float u = x / (W - 1f) * 2f - 1f, v = y / (H - 1f) * 2f - 1f;
                // 0 at the border of the view (corners lowest), 1 in the middle
                float inward = Mathf.Clamp01(Mathf.Min(1f - Mathf.Abs(u), 1f - Mathf.Abs(v)) * 1.25f + (1f - Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))) * 0.25f);
                float n1 = Fbm(x * 0.01f, y * 0.01f, 3), n2 = Fbm(x * 0.02f + 40f, y * 0.02f, 9);
                float grow = Mathf.Clamp01(inward * 0.95f + (n1 - 0.5f) * 0.32f);
                float thaw = Mathf.Clamp01((1f - inward) * 0.85f + (n2 - 0.5f) * 0.45f);
                // the frosted sheet: thick at the borders, still a milky film in the middle once all is frozen
                float sheet = (0.32f + 0.38f * (1f - inward)) * (0.6f + 0.4f * n1);
                return (grow, thaw, sheet, true);
            }, rnd);
        }

        /// Frost from the breath, on the inside of the visor round the mouth (bottom middle): finer ferns spreading
        /// out from the mouth; it thaws from its thin outer edge back towards the mouth.
        static Layer BreathFrost(int W, int H)
        {
            var rnd = new System.Random(29);
            var I = new float[W * H];
            float D(float x, float y) { float dx = (x / W - 0.5f) / 0.27f, dy = (y / H) / 0.42f; return Mathf.Sqrt(dx * dx + dy * dy); }
            for (int s = 0; s < 60; s++)
            {
                float x = W * (0.5f + ((float)rnd.NextDouble() - 0.5f) * 0.18f), y = H * (float)rnd.NextDouble() * 0.06f;
                float dir = Mathf.PI * (0.08f + (float)rnd.NextDouble() * 0.84f);
                Fern(I, W, H, rnd, x, y, dir, 30f + (float)rnd.NextDouble() * 110f, 0.8f + (float)rnd.NextDouble() * 0.7f, 0);
            }
            var bloom = Blur(Blur(I, W, H, 3), W, H, 3);
            return Pack(W, H, I, bloom, (x, y) =>
            {
                float d = D(x, y);
                float n1 = Fbm(x * 0.02f, y * 0.02f, 5), n2 = Fbm(x * 0.03f + 7f, y * 0.03f, 11);
                float grow = Mathf.Clamp01(d * 0.95f + (n1 - 0.5f) * 0.2f);
                float thaw = Mathf.Clamp01((1f - d) * 0.9f + (n2 - 0.5f) * 0.3f);
                float sheet = Mathf.Clamp01(1f - d) * 0.3f * n1;
                return (grow, thaw, sheet, d < 1.05f);
            }, rnd);
        }

        static Layer Pack(int W, int H, float[] I, float[] bloom, System.Func<float, float, (float grow, float thaw, float sheet, bool inside)> field, System.Random rnd)
        {
            var l = new Layer { w = W, h = H, col = new Color32[W * H], maps = new Color32[W * H] };
            var alpha = new float[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    var (grow, thaw, sheet, inside) = field(x, y);
                    if (!inside) { l.col[i] = new Color32(255, 255, 255, 0); l.maps[i] = new Color32(255, 0, 0, 255); continue; }
                    float grain = Hash(x, y, 5) > 0.93f ? 0.35f : 0f;
                    // fine crystalline texture inside the sheet (so a full freeze still reads as ice, not fog)
                    float crystal = (Fbm(x * 0.09f, y * 0.09f, 23, 2) - 0.5f) * 0.25f;
                    float a = Mathf.Clamp01(I[i] * 0.85f + bloom[i] * 1.4f + sheet + crystal * sheet + (bloom[i] + sheet > 0.05f ? grain : 0f));
                    float bright = Mathf.Clamp01(0.82f + I[i] * 0.18f + grain * 0.4f);
                    l.col[i] = new Color32((byte)(bright * 0.93f * 255f), (byte)(bright * 0.97f * 255f), (byte)(bright * 255f), (byte)(a * 0.8f * 255f));
                    // the ferns lead the growth a little
                    grow = Mathf.Clamp01(grow - I[i] * 0.06f);
                    l.maps[i] = new Color32((byte)(grow * 255f), (byte)(thaw * 255f), 0, 255);
                    alpha[i] = a;
                }
            // sample points for the drops (where there is ice), sorted by thaw order
            var samples = new List<Vector4>();
            for (int k = 0; k < 40000 && samples.Count < 2600; k++)
            {
                int x = rnd.Next(W), y = rnd.Next(H), i = y * W + x;
                if (alpha[i] < 0.15f) continue;
                samples.Add(new Vector4((x + 0.5f) / W, (y + 0.5f) / H, l.maps[i].r / 255f, l.maps[i].g / 255f));
            }
            samples.Sort((a, b) => a.w.CompareTo(b.w));
            l.samples = samples.ToArray();
            return l;
        }
    }
}
