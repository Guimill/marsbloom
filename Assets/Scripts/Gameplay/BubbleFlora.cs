using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Parts made once a machine's colliders and mesh merging are done (Toy.Machine): living soap films and bubbles
    /// must stay out of both.
    public interface IAfterBake { void AfterBake(); }

    /// Shared soap-film meshes and tinted film materials (no property blocks: the renderers batch).
    public static class SoapFilm
    {
        static Mesh sphere, fine, dome;
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();

        /// Unit-radius spheres: a light one for leaves, a fine one for the big bubbles.
        public static Mesh Sphere => sphere ? sphere : (sphere = TitleScreen.SphereMesh(20, 12));
        public static Mesh FineSphere => fine ? fine : (fine = TitleScreen.SphereMesh(48, 24));

        /// Unit hemisphere bulging towards +Z, its rim in the XY plane: a film pushed out of a ring.
        public static Mesh Dome
        {
            get
            {
                if (dome) return dome;
                const int cols = 40, rows = 12;
                var v = new Vector3[(cols + 1) * (rows + 1)];
                for (int i = 0; i <= rows; i++)
                {
                    float lat = Mathf.PI * 0.5f * i / rows;
                    for (int j = 0; j <= cols; j++)
                    {
                        float lon = 2f * Mathf.PI * j / cols;
                        v[i * (cols + 1) + j] = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Cos(lat) * Mathf.Sin(lon), Mathf.Sin(lat));
                    }
                }
                var tris = new int[cols * rows * 6];
                int n = 0;
                for (int i = 0; i < rows; i++)
                    for (int j = 0; j < cols; j++)
                    {
                        int a = i * (cols + 1) + j, b = a + cols + 1;
                        tris[n++] = a; tris[n++] = b + 1; tris[n++] = b;          // wound to face outwards
                        tris[n++] = a; tris[n++] = a + 1; tris[n++] = b + 1;
                    }
                dome = new Mesh { name = "SoapDome", vertices = v, triangles = tris, normals = v };
                dome.RecalculateBounds();
                return dome;
            }
        }

        public static Material Tinted(Color c)
        {
            if (mats.TryGetValue(c, out var m) && m) return m;
            m = new Material(Art.A.bubbleMaterial) { name = "SoapFilm" };
            m.SetColor("_Tint", c);
            mats[c] = m;
            return m;
        }

        /// A machine's plume of steam or gas, blown as soap bubbles (the bubble art direction): little bubbles rise from
        /// the vent, swell, wobble and drift, and pop in a spray of droplets. Takes the arguments of the smoke puff it
        /// replaces (Art.Particles): its colour tints the film, its puff size sets the bubbles' size. A ParticleSystem,
        /// so a machine switches it off with its other effects when it stops.
        public static ParticleSystem Plume(string name, Transform parent, Vector3 localPos, Color color, float rate, float size, float speed,
            float lifetime, float gravity = -0.05f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            float r = Mathf.Clamp(size * 0.16f, 0.045f, 0.15f);                 // the puff's size -> the bubbles' radius
            main.startSize = new ParticleSystem.MinMaxCurve(r * 0.55f, r * 1.25f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(Mathf.Max(0.35f, speed * 0.55f), Mathf.Max(0.6f, speed));
            main.startLifetime = new ParticleSystem.MinMaxCurve(Mathf.Max(2f, lifetime * 0.8f), Mathf.Max(2.6f, lifetime * 1.3f));
            main.gravityModifier = -0.02f;                                     // the warm gas inside lifts them
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;
            var em = ps.emission;
            em.rateOverTime = Mathf.Clamp(rate * 0.8f, 2f, 8f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.07f;
            // blown (they swell in the first instant), then wobbling up; at the end of their life they pop
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.1f, 1f), new Keyframe(0.96f, 1.06f), new Keyframe(1f, 0f)));
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.55f;
            noise.scrollSpeed = 0.25f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Mesh;
            rend.mesh = Sphere;
            rend.sharedMaterial = Tinted(new Color(Mathf.Lerp(1f, color.r, 0.55f), Mathf.Lerp(1f, color.g, 0.55f), Mathf.Lerp(1f, color.b, 0.55f)));
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            // the pop: a little spray of droplets where each one bursts
            var popGo = new GameObject("Pop");
            popGo.transform.SetParent(go.transform, false);
            var pop = popGo.AddComponent<ParticleSystem>();
            pop.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var pm = pop.main;
            pm.playOnAwake = false;
            pm.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            pm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            pm.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            pm.startColor = new Color(0.9f, 0.97f, 1f, 0.85f);
            pm.simulationSpace = ParticleSystemSimulationSpace.World;
            pm.gravityModifier = 0.25f;
            pm.maxParticles = 160;
            var pe = pop.emission;
            pe.rateOverTime = 0f;
            pe.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });
            var psh = pop.shape;
            psh.shapeType = ParticleSystemShapeType.Sphere;
            psh.radius = r * 0.8f;
            var prend = popGo.GetComponent<ParticleSystemRenderer>();
            prend.sharedMaterial = Art.A.particleMaterial;
            prend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var subs = ps.subEmitters;
            subs.enabled = true;
            subs.AddSubEmitter(pop, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing);
            ps.Play();
            return ps;
        }

        public static readonly Color[] LeafTints =
        {
            new Color(0.78f, 0.93f, 1f), new Color(0.9f, 0.84f, 1f), new Color(1f, 0.86f, 0.95f), new Color(1f, 0.9f, 0.86f), new Color(0.95f, 0.97f, 1f),
        };
    }

    /// The leaves of a GMO bubble tree (or sprout): its sap is water and fatty acids, a soap, so a film forms in the
    /// calyx at the end of every twig and the tree breathes its oxygen into it. Close by the bubbles quiver in the
    /// wind; now and then one lets go and drifts off, and a new one swells in its calyx. Walking into one pops it.
    public class BubbleFoliage : MonoBehaviour, IAfterBake
    {
        public Vector3[] at, dir;          // calyx mouths (local) and the way they open
        public float[] size;               // grown diameter of each bubble
        public float releaseEvery = 6f;    // seconds between two bubbles letting go, close to the player

        Transform[] leaves;
        float[] grow, phase;
        int[] tintOf;
        Machine machine;
        float releaseIn;

        public void AfterBake()
        {
            if (leaves != null || at == null) return;
            int n = at.Length;
            leaves = new Transform[n];
            grow = new float[n];
            phase = new float[n];
            tintOf = new int[n];
            var rnd = new System.Random(at.Length * 31 + 7);
            for (int i = 0; i < n; i++)
            {
                tintOf[i] = rnd.Next(SoapFilm.LeafTints.Length);
                var go = Art.MeshObject("Leaf", transform, SoapFilm.Sphere, SoapFilm.Tinted(SoapFilm.LeafTints[tintOf[i]]), Vector3.zero, Vector3.one);
                Art.NoShadows(go);
                leaves[i] = go.transform;
                grow[i] = 1f;
                phase[i] = (float)rnd.NextDouble() * 50f;
                Pose(i, 0f);
            }
        }

        void Start()
        {
            AfterBake();
            machine = GetComponentInParent<Machine>();
            releaseIn = Random.Range(1f, releaseEvery);
        }

        /// The bubble sits in its calyx, its back on the film: it swells along the twig's direction.
        void Pose(int i, float time)
        {
            float g = grow[i];
            float d = size[i] * Mathf.Lerp(0.15f, 1f, g);
            float wob = Mathf.Sin(time * 2.3f + phase[i]) * 0.045f;
            float r = d * 0.5f;
            leaves[i].localPosition = at[i] + dir[i] * (r * 0.9f);
            leaves[i].localRotation = Quaternion.FromToRotation(Vector3.forward, dir[i]);
            leaves[i].localScale = new Vector3(r * (1f + wob), r * (1f - wob), r * (1f + wob * 0.6f));
        }

        void Update()
        {
            if (leaves == null) return;
            var cam = Camera.main;
            if (!cam) return;
            float dist = Vector3.Distance(cam.transform.position, transform.position);
            if (dist > 70f) return;                                // far away they hold still
            float time = Time.time, dt = Time.deltaTime;
            float scale = transform.lossyScale.x;
            for (int i = 0; i < leaves.Length; i++)
            {
                if (grow[i] < 1f) grow[i] = Mathf.Min(1f, grow[i] + dt / 5f);
                Pose(i, time);
            }
            if (!machine) return;                                  // the placement ghost, a preview
            // walking into a leaf pops it on the visor
            if (dist < 7f)
            {
                Vector3 eye = cam.transform.position;
                for (int i = 0; i < leaves.Length; i++)
                {
                    if (grow[i] < 0.5f) continue;
                    float r = size[i] * 0.5f * grow[i] * scale;
                    if ((leaves[i].position - eye).sqrMagnitude < (r + 0.25f) * (r + 0.25f))
                    {
                        grow[i] = 0f;
                        HelmetView.Splash(0.04f + r * 0.15f);
                        Juice.Puff(leaves[i].position, Vector3.up, new Color(0.85f, 0.95f, 1f, 0.7f), 6, 1.2f);
                        Sfx.Play(Sfx.Pop, 0.35f, 0.3f);
                    }
                }
            }
            // now and then a grown bubble lets go and drifts away on the wind
            releaseIn -= dt;
            if (releaseIn > 0f || !Bubbles.I) return;
            releaseIn = releaseEvery * Random.Range(0.6f, 1.4f);
            int pick = Random.Range(0, leaves.Length);
            if (grow[pick] < 1f) return;
            Vector3 p = leaves[pick].position;
            float diameter = size[pick] * scale;
            Vector3 v = transform.TransformDirection(dir[pick]) * 0.4f + Vector3.up * 0.3f;
            Bubbles.I.Spawn(p, v, diameter, 0f, 0f, SoapFilm.LeafTints[tintOf[pick]]);
            grow[pick] = 0f;
        }
    }

    /// The steam engine's chimney: its boiler boils soapy water, so it puffs bubbles instead of a plume of steam,
    /// as long as it runs (fewer when it is short of ergols).
    public class BubbleChimney : MonoBehaviour
    {
        Machine machine;
        float acc;
        static readonly Color[] Tints = { new Color(0.95f, 0.97f, 1f), new Color(0.85f, 0.94f, 1f), new Color(1f, 0.92f, 0.86f) };

        void Start() => machine = GetComponentInParent<Machine>();

        void Update()
        {
            if (!machine || !machine.Powered || !Bubbles.I) return;
            var cam = Camera.main;
            if (!cam || (cam.transform.position - transform.position).sqrMagnitude > 90f * 90f) return;
            acc += Time.deltaTime * 7f * machine.Efficiency * (machine.Fueled ? 1f : 0.4f);
            while (acc >= 1f)
            {
                acc -= 1f;
                Vector3 p = transform.position + Random.insideUnitSphere * 0.09f;
                Vector3 v = Vector3.up * Random.Range(1.5f, 2.6f) + Random.insideUnitSphere * 0.4f;
                Bubbles.I.Spawn(p, v, Random.Range(0.12f, 0.42f), 0f, 0f, Tints[Random.Range(0, Tints.Length)]);
            }
        }
    }

    /// The bubble wind turbine: a giant v1 bubble wand planted in the ground. Its yaw drive turns the ring to face
    /// the wind, soap climbs the mast and seeps out of the pores of the hollow ring to wet the film, and the wind
    /// blowing through the ring blows a gigantic bubble. Near the player the film is a real membrane (SoapMembrane,
    /// Position Based Dynamics): it bulges, swells downwind on its neck and sways in the gusts; full, its neck closes,
    /// the bubble lets go of the ring, wobbles back into a sphere and drifts away with the O2 and N2 made meanwhile
    /// (a giant of Bubbles then carries it on until it bursts), and a new film forms in the ring. Far away, and in the
    /// catalogue's picture, the film, the dome and the bubble are simply posed.
    public class BubbleTurbine : MonoBehaviour, IAfterBake
    {
        public const string Id = "bubble_wind";
        /// The launcher's mix: one part of O2 for 3.7 of N2.
        public const float O2PerN2 = 0.27f;
        public const float FilmR = 1.94f, MaxR = 3.4f;
        public Transform head;               // the part that yaws (set by the model)
        public Vector3 ringCenter;           // the film's centre, local to the head

        Machine machine;
        Transform film, dome, bubble;
        float yaw, progress = 0.55f, rest, o2, n2;

        public float Progress => progress;
        public float WindSpeed { get; private set; }
        public static readonly List<BubbleTurbine> All = new List<BubbleTurbine>();

        // ---- the membrane, near the player
        const float SimRange = 170f, PinchTime = 0.8f, LooseTime = 4.5f;
        SoapMembrane bag, loose;              // the bubble being blown on the ring; the one that just let go
        GameObject bagGo, looseGo;
        float pinch = -1f, looseAge, looseO2, looseN2, looseV;
        MaterialPropertyBlock mpb;
        static Vector3[] shapeA, shapeB;
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly Color FilmTint = new Color(0.86f, 0.95f, 1f);

        public void AfterBake()
        {
            if (film || !head) return;
            var mat = SoapFilm.Tinted(FilmTint);
            film = Art.MeshObject("Film", head, SoapFilm.Sphere, mat, ringCenter, new Vector3(FilmR, FilmR, 0.012f)).transform;
            dome = Art.MeshObject("Dome", head, SoapFilm.Dome, mat, ringCenter, Vector3.one * 0.01f).transform;
            bubble = Art.MeshObject("Bubble", head, SoapFilm.FineSphere, mat, ringCenter, Vector3.one * 0.01f).transform;
            foreach (var t in new[] { film, dome, bubble }) Art.NoShadows(t.gameObject);
            Pose(0f);                              // a bubble half blown: what the catalogue shows
        }

        void Start()
        {
            AfterBake();
            machine = GetComponent<Machine>();
            yaw = head ? head.eulerAngles.y : 0f;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void OnDestroy()
        {
            Discard(ref bagGo);
            Discard(ref looseGo);
        }

        static float EqRadius(float volume) => Mathf.Pow(3f * volume / (4f * Mathf.PI), 1f / 3f);

        /// Where the laser meets this turbine's soap: the bubble that just let go, or the film being blown in the
        /// ring at any stage (flat, a dome, a bubble on its neck). The distance along the ray, or -1.
        public float LaserHit(Ray ray, float maxDist, out bool looseOne)
        {
            looseOne = false;
            float best = -1f;
            if (!machine) return best;
            if (loose != null)
            {
                float d = Bubbles.RaySphere(ray, loose.Centroid(), EqRadius(looseV));
                if (d >= 0f && d <= maxDist) { best = d; looseOne = true; }
            }
            if (bag != null && rest <= 0f)
            {
                Vector3 c = bag.Centroid();
                float d = Bubbles.RaySphere(ray, c, bag.Radius(c) * 0.92f);
                if (d >= 0f && d <= maxDist && (best < 0f || d < best)) { best = d; looseOne = false; }
            }
            return best;
        }

        /// Shot by the laser: the soap film bursts and its gas goes into the air at once; a new film forms in the ring.
        public void LaserPop(bool looseOne)
        {
            if (looseOne)
            {
                if (loose == null) return;
                if (Bubbles.I) Bubbles.I.BurstAt(loose.Centroid(), EqRadius(looseV), looseO2, looseN2);
                loose = null;
                Discard(ref looseGo);
                return;
            }
            if (bag == null) return;
            Vector3 c = bag.Centroid();
            if (Bubbles.I) Bubbles.I.BurstAt(c, Mathf.Max(0.6f, bag.Radius(c)), o2, n2);
            o2 = n2 = 0f;
            Discard(ref bagGo);
            float R = FilmR * head.lossyScale.x;
            bag = NewMembrane(out bagGo);
            SoapMembrane.CapShape(R, 0.05f * R, shapeA);
            bag.Place(shapeA, head.TransformPoint(ringCenter), head.right, head.up, head.forward);
            progress = 0f;
            rest = RestTime;
            pinch = -1f;
        }

        /// Film, dome and bubble for the current progress (0 = flat film, 1 = full bubble about to let go).
        void Pose(float time)
        {
            float p = progress;
            float wob = Mathf.Sin(time * 2.6f) * 0.02f + Mathf.Sin(time * 4.1f) * 0.012f;
            if (rest > 0f)
            {
                // the film forming again after a bubble left: it closes from the rim and trembles
                float k = 1f - rest / RestTime;
                film.gameObject.SetActive(true);
                film.localScale = new Vector3(FilmR * Mathf.Lerp(0.3f, 1f, k), FilmR * Mathf.Lerp(0.3f, 1f, k), 0.012f);
                dome.gameObject.SetActive(false);
                bubble.gameObject.SetActive(false);
                return;
            }
            film.gameObject.SetActive(true);
            film.localScale = new Vector3(FilmR, FilmR, 0.012f);
            // the film bulges into a dome (first quarter), then the bubble swells out of it, the dome left as its neck
            float h = FilmR * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.25f));
            dome.gameObject.SetActive(h > 0.02f);
            dome.localPosition = ringCenter;
            dome.localScale = new Vector3(FilmR * (1f + wob * 0.3f), FilmR * (1f - wob * 0.3f), Mathf.Max(0.01f, h * (1f + wob)));
            float g = Mathf.Clamp01((p - 0.18f) / 0.82f);
            float rho = MaxR * Mathf.Pow(Mathf.SmoothStep(0f, 1f, g), 0.85f);
            bubble.gameObject.SetActive(rho > 0.05f);
            float stretch = 1f + 0.06f * g;            // pulled downwind on its neck
            bubble.localPosition = ringCenter + Vector3.forward * (FilmR * 0.62f + rho * 0.92f);
            bubble.localScale = new Vector3(rho * (1f + wob), rho * (1f - wob), rho * stretch);
        }

        const float RestTime = 1.6f;

        void Update()
        {
            if (!head || !film) return;
            float dt = Time.deltaTime, time = Time.time;
            Vector3 wind = Bubbles.I ? Bubbles.I.Wind : new Vector3(0.8f, 0f, 0.6f);
            wind.y = 0f;
            WindSpeed = wind.magnitude;
            // the yaw drive turns the ring to face the wind (the bubble grows downwind)
            if (WindSpeed > 0.05f)
            {
                float target = Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg;
                float next = Mathf.MoveTowardsAngle(yaw, target, 10f * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(next, yaw)) > 0.02f) { yaw = next; head.rotation = Quaternion.Euler(0f, yaw, 0f); }
            }
            bool running = machine && machine.Powered;
            if (running)
            {
                // the gas made meanwhile goes into the bubble being blown
                float n = machine.def.rate * machine.Multiplier * dt;
                n2 += n;
                o2 += n * O2PerN2;
            }
            // a stronger wind blows faster; a dead calm holds the bubble on its ring
            float windK = WindSpeed < 0.25f ? 0f : Mathf.Clamp(WindSpeed / 1.3f, 0.3f, 2.5f);
            if (Simulated())
            {
                Membrane(dt, time, wind, running, windK);
                return;
            }
            DropMembrane();
            if (rest > 0f)
            {
                rest -= dt;
                Pose(time);
                return;
            }
            if (running) progress += dt / 11f * windK;
            Pose(time);
            if (progress < 1f) return;
            Release();
        }

        /// The membrane only near the player, once the turbine stands (not in its capsule).
        bool Simulated()
        {
            if (!machine || Mathf.Abs(transform.localScale.y - 1f) > 0.001f) return false;
            var cam = Camera.main;
            return cam && (cam.transform.position - head.position).sqrMagnitude < SimRange * SimRange;
        }

        void Membrane(float dt, float time, Vector3 wind, bool running, float windK)
        {
            float s = head.lossyScale.x, R = FilmR * s, maxR = MaxR * s;
            Vector3 c = head.TransformPoint(ringCenter), ex = head.right, ey = head.up, ez = head.forward;
            float hFull = maxR + Mathf.Sqrt(Mathf.Max(0f, maxR * maxR - R * R));
            float vFull = SoapMembrane.CapVolume(R, hFull), vMin = SoapMembrane.CapVolume(R, 0.05f * R);
            if (shapeA == null) { shapeA = new Vector3[SoapMembrane.Count]; shapeB = new Vector3[SoapMembrane.Count]; }
            if (mpb == null) mpb = new MaterialPropertyBlock();
            film.gameObject.SetActive(false);
            dome.gameObject.SetActive(false);
            bubble.gameObject.SetActive(false);
            if (bag == null)
            {
                bag = NewMembrane(out bagGo);
                SoapMembrane.CapShape(R, SoapMembrane.CapHeight(R, Mathf.Lerp(vMin, vFull, Mathf.Clamp01(progress))), shapeA);
                bag.Place(shapeA, c, ex, ey, ez);
                pinch = -1f;
            }
            // the gusts: the film sways across the wind and bobs a little
            Vector3 gust = wind + (ex * (Mathf.Sin(time * 0.7f) * 0.25f) + ey * (Mathf.Sin(time * 1.13f + 1f) * 0.12f)) * WindSpeed;
            float h = Mathf.Min(dt, 1f / 30f) * 0.5f;             // two sub-steps per frame
            if (pinch < 0f)
            {
                // blowing: the air the wind pushes in swells the film into a dome, then into a bubble on its neck
                if (rest > 0f) rest -= dt;
                else if (running) progress = Mathf.Min(1f, progress + dt / 11f * windK);
                float vol = Mathf.Lerp(vMin, vFull, progress);
                SoapMembrane.CapShape(R, SoapMembrane.CapHeight(R, vol), shapeA);
                bag.SetRest(shapeA);
                bag.SetPins(c, ex, ey, R);
                for (int j = 0; j < 2; j++) bag.Step(h, gust, 0.9f, -0.12f, 1.2f, vol, 8);
                if (progress >= 1f && rest <= 0f) pinch = 0f;
            }
            else
            {
                // full: the neck closes round the air (its edge drawn in and downwind), the film becoming a sphere
                pinch += dt;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pinch / PinchTime));
                SoapMembrane.CapShape(R, hFull, shapeA);
                SoapMembrane.SphereShape(Mathf.Pow(3f * vFull / (4f * Mathf.PI), 1f / 3f), shapeB);
                bag.SetRest(shapeA, shapeB, k);
                bag.SetPins(c + ez * (0.9f * R * k), ex, ey, Mathf.Lerp(R, 0.03f * R, k));
                for (int j = 0; j < 2; j++) bag.Step(h, gust, 0.9f, -0.12f, 1.2f, vFull, 8);
                if (pinch >= PinchTime) LetGo(vFull);
            }
            // the new film fades in while it forms again
            float alpha = rest > 0f ? 1f - rest / RestTime : 1f;
            mpb.SetColor(TintId, new Color(FilmTint.r, FilmTint.g, FilmTint.b, Mathf.Clamp01(alpha)));
            bagGo.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            bag.UpdateMesh();

            // the one that let go: free, it wobbles into a sphere and drifts off; then a giant of Bubbles carries it on
            if (loose != null)
            {
                looseAge += dt;
                for (int j = 0; j < 2; j++) loose.Step(h, wind, 0.5f, 0.05f, 0.45f, looseV, 8);
                loose.UpdateMesh();
                Vector3 lc = loose.Centroid();
                float ground = World.I ? World.I.Builder.Terrain.SampleHeight(lc) + World.I.Builder.Terrain.transform.position.y : -1e9f;
                if (looseAge >= LooseTime || loose.LowestY() < ground + 0.2f) HandOver();
            }
        }

        /// The neck has closed: the bubble lets go of the ring with its gas; a new film forms in the ring.
        void LetGo(float vFull)
        {
            if (loose != null) HandOver();
            loose = bag;
            looseGo = bagGo;
            loose.Release();
            looseAge = 0f;
            looseV = vFull;
            looseO2 = o2;
            looseN2 = n2;
            o2 = n2 = 0f;
            mpb.SetColor(TintId, FilmTint);
            looseGo.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            float R = FilmR * head.lossyScale.x;
            bag = NewMembrane(out bagGo);
            SoapMembrane.CapShape(R, 0.05f * R, shapeA);
            bag.Place(shapeA, head.TransformPoint(ringCenter), head.right, head.up, head.forward);
            progress = 0f;
            rest = RestTime;
            pinch = -1f;
            var cam = Camera.main;
            if (cam)
            {
                float d = Vector3.Distance(cam.transform.position, loose.Centroid());
                if (d < 45f) Sfx.Play(Sfx.Whoosh, 0.35f * (1f - d / 45f), 0.15f);
            }
        }

        /// The loose bubble goes on as a giant of Bubbles (a sphere drifting on the wind until it bursts).
        void HandOver()
        {
            if (loose == null) return;
            float size = 2f * Mathf.Pow(3f * looseV / (4f * Mathf.PI), 1f / 3f);
            if (Bubbles.I)
                Bubbles.I.Launch(loose.Centroid(), loose.MeanVelocity(), size, looseO2, looseN2,
                    Random.Range(24f, 38f), Random.Range(0.02f, 0.1f), Random.Range(0.2f, 0.32f), transform, true);
            loose = null;
            Discard(ref looseGo);
        }

        /// Far from the player: the membranes give way to the posed film (a bubble already loose flies on as a giant).
        void DropMembrane()
        {
            if (loose != null) HandOver();
            if (bagGo) Discard(ref bagGo);
            bag = null;
            if (pinch >= 0f) { pinch = -1f; Release(); }
        }

        SoapMembrane NewMembrane(out GameObject go)
        {
            var m = new SoapMembrane();
            go = new GameObject("SoapBubble");
            go.AddComponent<MeshFilter>().sharedMesh = m.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = SoapFilm.Tinted(FilmTint);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return m;
        }

        static void Discard(ref GameObject go)
        {
            if (!go) { go = null; return; }
            var mf = go.GetComponent<MeshFilter>();
            if (mf && mf.sharedMesh) Destroy(mf.sharedMesh);
            Destroy(go);
            go = null;
        }

        /// Far away: the posed bubble lets go at once as a giant.
        void Release()
        {
            Vector3 wind = Bubbles.I ? Bubbles.I.Wind : head.forward;
            float scale = head.lossyScale.x;
            Vector3 c = bubble.position;
            float size = 2f * MaxR * scale;
            if (Bubbles.I)
                Bubbles.I.Launch(c, new Vector3(wind.x, 0f, wind.z) * Random.Range(0.6f, 0.95f) + Vector3.up * Random.Range(0.05f, 0.6f), size, o2, n2,
                    Random.Range(26f, 40f), Random.Range(0.02f, 0.1f), Random.Range(0.2f, 0.32f), transform, true);
            o2 = n2 = 0f;
            progress = 0f;
            rest = RestTime;
            Pose(Time.time);
        }
    }
}
