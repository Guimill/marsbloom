using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Pooled membrane bubbles: they drift with the Martian wind, pop, and release the gas they carry. Oxygen
    /// bubbles are tinted blue, nitrogen bubbles violet.
    public class Bubbles : MonoBehaviour
    {
        public static Bubbles I;
        public static readonly Color O2Tint = new Color(0.62f, 0.85f, 1f), N2Tint = new Color(0.86f, 0.68f, 1f);

        class B
        {
            public Transform t;
            public MeshRenderer r;
            public Vector3 vel;
            public float life, maxLife, size, o2, n2, seed;
            public Color tint;
        }

        readonly List<B> live = new List<B>();
        readonly Stack<B> pool = new Stack<B>();
        ParticleSystem popFx;
        MaterialPropertyBlock mpb;
        float popSoundCooldown;
        static readonly int TintId = Shader.PropertyToID("_Tint");

        public Vector3 Wind { get; private set; }

        void Awake()
        {
            I = this;
            mpb = new MaterialPropertyBlock();
            popFx = Art.Particles("BubblePops", transform, Vector3.zero, new Color(0.7f, 0.95f, 1f, 0.9f), 0f, 0.05f, 1.2f, 0.5f, -0.1f);
            var sh = popFx.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.1f;
        }

        public void Spawn(Vector3 pos, Vector3 vel, float size, float o2, float n2 = 0f, Color? tint = null)
        {
            var b = pool.Count > 0 ? pool.Pop() : Create();
            b.t.gameObject.SetActive(true);
            b.t.position = pos;
            b.vel = vel;
            b.size = size;
            b.o2 = o2;
            b.n2 = n2;
            b.tint = tint ?? (n2 > o2 ? N2Tint : o2 > 0f ? O2Tint : Color.white);
            b.life = 0f;
            b.maxLife = Random.Range(3.5f, 7f);
            b.seed = Random.value * 100f;
            live.Add(b);
        }

        B Create()
        {
            var go = Art.Prim(PrimitiveType.Sphere, "Bubble", transform, Art.A.bubbleMaterial, Vector3.zero, Vector3.one);
            Art.NoShadows(go);
            return new B { t = go.transform, r = go.GetComponent<MeshRenderer>() };
        }

        void Update()
        {
            float time = Time.time;
            Wind = new Vector3(Mathf.Sin(time * 0.05f) * 1.2f + 0.6f, 0f, Mathf.Cos(time * 0.037f) * 1.2f)
                   + (EventDirector.I ? EventDirector.I.StormWind : Vector3.zero);
            float dt = Time.deltaTime;
            popSoundCooldown -= dt;

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var b = live[i];
                b.life += dt;
                b.vel += (Wind - b.vel) * (0.6f * dt);
                b.vel.y += (0.35f - b.vel.y * 0.4f) * dt;
                Vector3 prev = b.t.position, p = prev + b.vel * dt;
                b.t.position = p;
                // into something solid (the lander, a machine, a rock): it bursts there (the ground is tested below)
                if (b.life > 0.08f && Physics.Linecast(prev, p + b.vel.normalized * (b.size * 0.4f), out var solid, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !(solid.collider is TerrainCollider))
                {
                    Pop(i, b);
                    continue;
                }

                float wob = Mathf.Sin(b.life * 9f + b.seed) * 0.06f;
                float grow = Mathf.Min(1f, b.life * 6f);
                b.t.localScale = new Vector3(b.size * (1f + wob), b.size * (1f - wob), b.size * (1f + wob)) * grow;

                float fade = Mathf.Clamp01((b.maxLife - b.life) * 2f);
                mpb.SetColor(TintId, new Color(b.tint.r, b.tint.g, b.tint.b, fade));
                b.r.SetPropertyBlock(mpb);

                // walking into a bubble: it bursts on the helmet's visor (soap film)
                var cam = Camera.main;
                if (cam && b.life > 0.4f && Vector3.Distance(cam.transform.position, p) < b.size * 0.5f + 0.3f)
                {
                    HelmetView.Splash(0.05f + b.size * 0.12f);
                    Pop(i, b);
                    continue;
                }
                bool hitGround = World.I && p.y < World.I.Builder.Terrain.SampleHeight(p) + b.size * 0.4f && b.life > 0.3f;
                if (b.life >= b.maxLife || hitGround) Pop(i, b);
            }
            UpdateGiants(dt);
        }

        // ------------------------------------------------------------ giant bubbles (the bazooka, the wind turbines)

        class G
        {
            public Transform t;
            public Vector3 vel;
            public float life, maxLife, size, o2, n2, seed, lift, drag;
            public bool born;
            public Transform ignore;
        }

        readonly List<G> giants = new List<G>();
        static readonly RaycastHit[] hits = new RaycastHit[12];

        /// A giant bubble: from the bazooka (a few seconds' flight) or a bubble wind turbine (it drifts on the wind
        /// for half a minute). It flies wobbling and bursts on whatever it meets (or at the end of its life) in a big
        /// pop: a shower of small bubbles, a flash, and all its gas at once. `ignore`: colliders it may touch (the
        /// turbine it leaves); `grown`: already full size (a turbine's bubble is blown when it lets go).
        public void Launch(Vector3 pos, Vector3 vel, float size, float o2, float n2, float life = 3.2f, float lift = 0.2f,
            float drag = 0.3f, Transform ignore = null, bool grown = false)
        {
            var go = Art.MeshObject("GiantBubble", transform, SoapFilm.FineSphere, Art.A.bubbleMaterial, Vector3.zero, Vector3.one * 0.03f);
            go.transform.position = pos;
            Art.NoShadows(go);
            giants.Add(new G { t = go.transform, vel = vel, size = size, o2 = o2, n2 = n2, seed = Random.value * 100f, maxLife = life,
                               lift = lift, drag = drag, ignore = ignore, born = grown });
        }

        void UpdateGiants(float dt)
        {
            var cam = Camera.main;
            for (int i = giants.Count - 1; i >= 0; i--)
            {
                var g = giants[i];
                g.life += dt;
                g.vel += (Wind - g.vel) * (g.drag * dt);
                g.vel.y += g.lift * dt;
                Vector3 from = g.t.position, step = g.vel * dt, to = from + step;
                float grow = g.born ? 1f : Mathf.Min(1f, g.life * 3f), r = g.size * 0.5f * grow;
                bool hit = g.life > 0.15f && step.sqrMagnitude > 1e-8f && Blocked(from, Mathf.Max(0.05f, r * 0.6f), step, g.ignore);
                g.t.position = to;
                // the big ones sway slowly, heavily
                bool big = g.size > 3f;
                float wob = Mathf.Sin(g.life * (big ? 2.2f : 6f) + g.seed) * (big ? 0.035f : 0.07f);
                g.t.localScale = new Vector3(r * (1f + wob), r * (1f - wob), r * (1f + wob));      // (unit-radius sphere)
                bool ground = World.I && g.life > 0.2f && to.y < World.I.Builder.Terrain.SampleHeight(to) + r * 0.5f;
                bool visor = cam && g.life > 0.3f && Vector3.Distance(cam.transform.position, to) < r + 0.3f;
                if (hit || ground || visor || g.life > g.maxLife) Burst(i, g, visor);
            }
        }

        /// Something solid in the bubble's way, other than what it may touch (overlaps at the start don't count).
        static bool Blocked(Vector3 from, float radius, Vector3 step, Transform ignore)
        {
            int n = Physics.SphereCastNonAlloc(from, radius, step.normalized, hits, step.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++)
            {
                var h = hits[k];
                if (h.distance <= 0f && h.point == Vector3.zero) continue;
                if (ignore && h.collider.transform.IsChildOf(ignore)) continue;
                return true;
            }
            return false;
        }

        void Burst(int index, G g, bool onVisor)
        {
            BurstAt(g.t.position, g.size * 0.5f, g.o2, g.n2, onVisor);
            Destroy(g.t.gameObject);
            giants.RemoveAt(index);
        }

        /// A big soap film bursting at p (radius r): its gas let go at once, a shower of small bubbles, the film's spray,
        /// a flash, the pop. (A giant bursting, or a wind turbine's bubble shot by the laser before it was blown.)
        public void BurstAt(Vector3 p, float r, float o2, float n2, bool onVisor = false)
        {
            Game.I.Apply(MachineEffect.AddO2, o2);
            Game.I.Apply(MachineEffect.AddN2, n2);
            HUD.Bubbled();
            // a shower of small bubbles flung out of the burst (empty: the gas is released all at once)
            int n = 12 + Mathf.RoundToInt(r * 10f);
            for (int k = 0; k < n; k++)
            {
                Vector3 d = Random.onUnitSphere;
                Spawn(p + d * r * 0.6f, d * Random.Range(1.5f, 4f) + Vector3.up * 0.6f, Random.Range(0.12f, 0.32f), 0f, 0f, k % 4 == 0 ? O2Tint : N2Tint);
            }
            // the film's spray, a soft flash, the pop (and a jolt when it bursts close by)
            for (int k = 0; k < 40; k++)
            {
                Vector3 d = Random.onUnitSphere;
                popFx.Emit(new ParticleSystem.EmitParams { position = p + d * r, velocity = d * Random.Range(1f, 3f), startColor = new Color(0.9f, 0.95f, 1f, 0.9f) }, 1);
            }
            Juice.Flash(p, new Color(0.7f, 0.85f, 1f), 1.5f, 0.12f);
            var cam = Camera.main;
            float dist = cam ? Vector3.Distance(cam.transform.position, p) : 99f;
            if (dist < 45f) Sfx.BubblePop(r, Mathf.Clamp01(1.1f - dist / 45f));
            if (dist < 14f) Juice.Shake(0.05f * (1f - dist / 14f), 0.25f);
            if (onVisor) HelmetView.Splash(0.35f);
        }

        // ------------------------------------------------------------ the laser

        /// The nearest bubble the ray meets within maxDist, small or giant: its distance along the ray (-1: none).
        /// `which` >= 0: a small one's index; < 0: a giant's (-1 - index). PopAt bursts it.
        public float Nearest(Ray ray, float maxDist, out int which)
        {
            which = 0;
            float best = -1f;
            for (int i = 0; i < live.Count; i++)
            {
                float d = RaySphere(ray, live[i].t.position, live[i].size * 0.5f);
                if (d >= 0f && d <= maxDist && (best < 0f || d < best)) { best = d; which = i; }
            }
            for (int i = 0; i < giants.Count; i++)
            {
                float d = RaySphere(ray, giants[i].t.position, giants[i].t.localScale.x);       // (unit sphere scaled by its radius)
                if (d >= 0f && d <= maxDist && (best < 0f || d < best)) { best = d; which = -1 - i; }
            }
            return best;
        }

        public void PopAt(int which)
        {
            if (which >= 0) { if (which < live.Count) Pop(which, live[which]); }
            else { int i = -1 - which; if (i < giants.Count) Burst(i, giants[i], false); }
        }

        /// Distance along the ray to a sphere's surface (0 from inside it), or -1 if it misses.
        public static float RaySphere(Ray ray, Vector3 c, float r)
        {
            Vector3 oc = c - ray.origin;
            float t = Vector3.Dot(oc, ray.direction);
            float d2 = oc.sqrMagnitude - t * t;
            if (d2 > r * r) return -1f;
            float h = Mathf.Sqrt(r * r - d2);
            if (t + h < 0f) return -1f;
            return Mathf.Max(0f, t - h);
        }


        void Pop(int index, B b)
        {
            Game.I.Apply(MachineEffect.AddO2, b.o2);
            Game.I.Apply(MachineEffect.AddN2, b.n2);
            HUD.Bubbled();
            popFx.transform.position = b.t.position;
            var c = b.tint; c.a = 0.9f;
            popFx.Emit(new ParticleSystem.EmitParams { startColor = c, applyShapeToPosition = true }, Mathf.RoundToInt(6 + b.size * 10));
            if (popSoundCooldown <= 0f && Camera.main && Vector3.Distance(Camera.main.transform.position, b.t.position) < 12f)
            {
                Sfx.BubblePop(b.size, 0.4f);
                popSoundCooldown = 0.05f;
            }
            b.t.gameObject.SetActive(false);
            live.RemoveAt(index);
            pool.Push(b);
        }
    }
}
