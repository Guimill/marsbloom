using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// The big explosions, seen from the base: a warhead on a polar cap, a comet or an asteroid striking out on the
    /// plain. Mars is small and its air is thin: it all shows. The flash lights the whole landscape from the horizon,
    /// a fireball swells and climbs, a shock shell races out, glowing ejecta arc across the sky and fall back trailing
    /// smoke, a wall of dust rolls out along the ground, and the smoke (a mushroom cloud for the warhead, a towering
    /// plume for an impact) keeps rising and drifting for minutes. The blast wave reaches the base a few seconds later.
    /// Also: the smoke trail of what falls from the sky, the diving warhead, and the smoke / fire materials (the
    /// orbital scanner's blasts use them too).
    public class Blast : MonoBehaviour
    {
        public enum Kind { Nuke, Comet, Asteroid }

        // ------------------------------------------------------------------ materials

        static Material smoke, fire;
        static Texture2D puff;

        /// Alpha-blended smoke and dust.
        public static Material Smoke => smoke ? smoke : (smoke = Make(false));
        /// Additive fire (bright, fading to nothing).
        public static Material Fire => fire ? fire : (fire = Make(true));

        static Material Make(bool additive)
        {
            var src = Resources.Load<Material>("Fx/Smoke");
            var m = src ? new Material(src) : new Material(Shader.Find("MarsBloom/Smoke") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.name = additive ? "BlastFire" : "BlastSmoke";
            m.SetTexture("_MainTex", Puff);
            m.SetFloat("_SrcBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_Boost", additive ? 3f : 1f);
            m.SetFloat("_FogAmount", additive ? 0.15f : 0.25f);
            m.renderQueue = additive ? 3005 : 3000;
            return m;
        }

        /// A billowy puff (128x128): fractal noise eating into a soft ball (a cauliflower edge), lit from above.
        static Texture2D Puff
        {
            get
            {
                if (puff) return puff;
                const int N = 128;
                var px = new Color[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f;
                        float r = Mathf.Sqrt(u * u + v * v);
                        float n = 0f, amp = 0.5f, f = 2.2f;
                        for (int o = 0; o < 5; o++) { n += amp * Mathf.PerlinNoise(31.7f + u * f, 57.3f + v * f); amp *= 0.5f; f *= 2.1f; }
                        float body = Mathf.Clamp01(1f - r * r);
                        float a = Mathf.Clamp01((body * 1.35f - (1f - n) * 0.75f) * 2.2f) * Mathf.Clamp01((1f - r) * 4f);
                        float light = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(0.5f + v * 0.45f + (n - 0.5f) * 0.6f));
                        px[y * N + x] = new Color(light, light, light, a);
                    }
                puff = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "BlastPuff" };
                puff.SetPixels(px);
                puff.Apply(true);
                return puff;
            }
        }

        // ------------------------------------------------------------------ particle helpers (also for the orbital scanner)

        /// A particle system emitted by hand (Puff), world space unless `local`.
        public static ParticleSystem Emitter(string name, Transform parent, Material m, int max, float gravity = 0f, bool local = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.gravityModifier = gravity;
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.45f, 0.45f);
            var em = ps.emission;
            em.rateOverTime = 0f;
            var sh = ps.shape;
            sh.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 3f;
            r.sortMode = ParticleSystemSortMode.Distance;
            ps.Play();
            return ps;
        }

        public static void Puff1(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c)
        {
            ps.Emit(new ParticleSystem.EmitParams { position = pos, velocity = vel, startSize = size, startLifetime = life, startColor = c, applyShapeToPosition = false }, 1);
        }

        public static void Fade(ParticleSystem ps, Gradient g) { var c = ps.colorOverLifetime; c.enabled = true; c.color = g; }
        public static void Grow(ParticleSystem ps, AnimationCurve k) { var s = ps.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1f, k); }

        public static void Drag(ParticleSystem ps, float drag)
        {
            var l = ps.limitVelocityOverLifetime;
            l.enabled = true;
            l.limit = 1e5f;
            l.dampen = 0f;
            l.drag = drag;
            l.multiplyDragByParticleSize = false;
            l.multiplyDragByParticleVelocity = false;
        }

        static void Drift(ParticleSystem ps, Vector3 v)
        {
            var vo = ps.velocityOverLifetime;
            vo.enabled = true;
            vo.space = ParticleSystemSimulationSpace.World;
            vo.x = v.x; vo.y = 0f; vo.z = v.z;
        }

        public static Gradient Grad(Color[] cols, float[] colAt, float[] alphas, float[] alphaAt)
        {
            var ck = new GradientColorKey[cols.Length];
            for (int i = 0; i < cols.Length; i++) ck[i] = new GradientColorKey(cols[i], colAt[i]);
            var ak = new GradientAlphaKey[alphas.Length];
            for (int i = 0; i < alphas.Length; i++) ak[i] = new GradientAlphaKey(alphas[i], alphaAt[i]);
            var g = new Gradient();
            g.SetKeys(ck, ak);
            return g;
        }

        /// Smoke: appears quickly, holds, thins out.
        public static Gradient SmokeFade => Grad(new[] { Color.white, Color.white }, new[] { 0f, 1f }, new[] { 0f, 1f, 0.85f, 0f }, new[] { 0f, 0.05f, 0.55f, 1f });
        /// Fire: white-hot, orange, deep red, gone.
        public static Gradient FireFade => Grad(new[] { new Color(1f, 0.97f, 0.88f), new Color(1f, 0.68f, 0.3f), new Color(0.85f, 0.3f, 0.09f), new Color(0.3f, 0.08f, 0.03f) },
            new[] { 0f, 0.2f, 0.5f, 1f }, new[] { 1f, 0.95f, 0.6f, 0f }, new[] { 0f, 0.3f, 0.6f, 1f });

        public static AnimationCurve Curve(params float[] tv)
        {
            var k = new Keyframe[tv.Length / 2];
            for (int i = 0; i < k.Length; i++) k[i] = new Keyframe(tv[i * 2], tv[i * 2 + 1]);
            var c = new AnimationCurve(k);
            for (int i = 0; i < k.Length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        static Vector3 Disc(float r) { var d = Random.insideUnitCircle * r; return new Vector3(d.x, 0f, d.y); }

        /// A smoke trail (or, `flames`, a short burning one) left in the sky behind something that moves `parent`:
        /// puffs laid every few metres, lingering and spreading. To stop it: its emission off.
        public static ParticleSystem Trail(Transform parent, float size, Color c, float life, bool flames)
        {
            var go = new GameObject(flames ? "FireTrail" : "SmokeTrail");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1200;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size * 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, size * 0.1f);
            main.startColor = c;
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.rateOverDistance = 1f / (size * (flames ? 0.25f : 0.35f));
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = size * 0.15f;
            if (flames)
            {
                Fade(ps, FireFade);
                Grow(ps, Curve(0f, 1f, 1f, 0.3f));
            }
            else
            {
                Fade(ps, Grad(new[] { Color.white, Color.white }, new[] { 0f, 1f }, new[] { 0f, 0.9f, 0.6f, 0f }, new[] { 0f, 0.04f, 0.45f, 1f }));
                Grow(ps, Curve(0f, 0.45f, 0.12f, 1f, 1f, 3.2f));
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = flames ? Fire : Smoke;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 3f;
            ps.Play();
            return ps;
        }

        static float Lit => 0.45f + 0.55f * (EventDirector.I ? EventDirector.I.Daylight : 1f);

        // ------------------------------------------------------------------ the warhead diving onto its target

        /// A warhead coming down: a burning point in the sky diving onto `to` in `duration` seconds, its smoke trail
        /// left hanging behind it.
        public static void Dive(Vector3 from, Vector3 to, float duration)
        {
            var b = new GameObject("Warhead").AddComponent<Blast>();
            b.StartCoroutine(b.DiveRun(from, to, duration));
        }

        IEnumerator DiveRun(Vector3 from, Vector3 to, float duration)
        {
            transform.position = from;
            var head = Art.Prim(PrimitiveType.Sphere, "Head", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one * 24f);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", new Color(10f, 6.5f, 3f));
            head.GetComponent<Renderer>().SetPropertyBlock(mpb);
            Art.NoShadows(head);
            var flames = Trail(transform, 36f, new Color(1f, 0.62f, 0.3f), 1.6f, true);
            float lit = Lit;
            var trail = Trail(transform, 46f, new Color(0.8f * lit, 0.76f * lit, 0.72f * lit, 0.75f), 45f, false);
            Sfx.Play(Sfx.Whoosh, 0.55f, 0f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.position = Vector3.Lerp(from, to, k * k * 0.5f + k * 0.5f);
                yield return null;
            }
            Destroy(head);
            var e1 = flames.emission; e1.enabled = false;
            var e2 = trail.emission; e2.enabled = false;
            yield return new WaitForSeconds(50f);
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------ the blast

        Kind kind;
        Vector3 ground;
        float S;

        /// The explosion at `ground` (out on the plain); the blast wave reaches the base `waveDelay` seconds later.
        public static void Far(Vector3 ground, Kind kind, float waveDelay)
        {
            var b = new GameObject("Blast" + kind).AddComponent<Blast>();
            b.kind = kind;
            b.ground = ground;
            b.S = kind == Kind.Nuke ? 1.25f : kind == Kind.Comet ? 1f : 0.62f;
            b.StartCoroutine(b.Run(waveDelay));
        }

        IEnumerator Run(float waveDelay)
        {
            var cam = Camera.main;
            Vector3 eye = cam ? cam.transform.position : World.I.Builder.ShipPos;
            Vector3 dir = ground - eye;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1f ? dir.normalized : Vector3.forward;
            bool nuke = kind == Kind.Nuke, comet = kind == Kind.Comet;
            float lit = Lit;
            Color hot = nuke ? new Color(1f, 0.82f, 0.55f) : comet ? new Color(0.75f, 0.88f, 1f) : new Color(1f, 0.78f, 0.55f);
            Vector3 wind = Bubbles.I ? Bubbles.I.Wind : new Vector3(0.8f, 0f, 0.5f);
            Vector3 drift = new Vector3(wind.x, 0f, wind.z) * 5f;
            float g = Mathf.Max(0.1f, -Physics.gravity.y);

            // ---- the flash: the sky and the lens, and the whole landscape lit from the horizon
            if (TerraformVisuals.I) TerraformVisuals.I.Flash(dir);
            var lightGo = new GameObject("BlastLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.rotation = Quaternion.LookRotation((-dir + Vector3.down * 0.15f).normalized);
            var flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Directional;
            flash.color = hot;
            flash.shadows = LightShadows.None;
            flash.intensity = 0f;
            float peak = nuke ? 9f : comet ? 6f : 3.5f;
            Sfx.Play(Sfx.Boom, 0.3f, 0f);

            var core = Art.Prim(PrimitiveType.Sphere, "Core", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one);
            core.transform.position = ground;
            var coreR = core.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            var shellMat = new Material(Art.A.glowMaterial);
            shellMat.SetFloat("_Rim", 1f);
            var shell = Art.MeshObject("ShockShell", transform, SoapFilm.FineSphere, shellMat, Vector3.zero, Vector3.one);
            shell.transform.position = ground;
            Art.NoShadows(gameObject);

            // ---- the particles
            var fireball = Emitter("Fireball", transform, Fire, 260);
            Fade(fireball, FireFade);
            Grow(fireball, Curve(0f, 0.55f, 0.25f, 1.15f, 1f, 1.7f));
            Drag(fireball, 0.9f);

            var body = Emitter("Smoke", transform, Smoke, 700);
            Fade(body, SmokeFade);
            Grow(body, Curve(0f, 0.45f, 0.2f, 1f, 1f, 1.9f));
            Drag(body, comet || kind == Kind.Asteroid ? 0.18f : 0.35f);
            Drift(body, drift);

            var surge = Emitter("DustWall", transform, Smoke, 200);
            Fade(surge, SmokeFade);
            Grow(surge, Curve(0f, 0.6f, 0.3f, 1.1f, 1f, 1.8f));
            Drag(surge, 0.12f);
            Drift(surge, drift * 0.6f);

            const float ejectaG = 22f;
            var ejecta = Emitter("Ejecta", transform, Fire, 140, ejectaG / g);
            Fade(ejecta, Grad(new[] { new Color(1f, 0.85f, 0.55f), new Color(1f, 0.45f, 0.15f), new Color(0.5f, 0.12f, 0.04f) }, new[] { 0f, 0.3f, 1f },
                              new[] { 1f, 0.9f, 0f }, new[] { 0f, 0.7f, 1f }));
            Grow(ejecta, Curve(0f, 1f, 1f, 0.55f));
            var tr = ejecta.trails;
            tr.enabled = true;
            tr.lifetime = 0.5f;
            tr.minVertexDistance = 10f * S;
            tr.widthOverTrail = new ParticleSystem.MinMaxCurve(1.4f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            tr.inheritParticleColor = false;
            tr.colorOverTrail = Grad(new[] { new Color(0.62f * lit, 0.56f * lit, 0.52f * lit), new Color(0.45f * lit, 0.4f * lit, 0.38f * lit) }, new[] { 0f, 1f },
                                     new[] { 0.75f, 0f }, new[] { 0f, 1f });
            tr.dieWithParticles = false;
            tr.textureMode = ParticleSystemTrailTextureMode.Stretch;
            ejecta.GetComponent<ParticleSystemRenderer>().trailMaterial = Smoke;

            // the first instant: the fireball, the ejecta thrown out
            int nFire = nuke ? 48 : comet ? 36 : 24;
            for (int i = 0; i < nFire; i++)
                Puff1(fireball, ground + Vector3.up * Random.Range(20f, 140f) * S + Random.insideUnitSphere * 90f * S,
                    Random.onUnitSphere * Random.Range(10f, 40f) * S + Vector3.up * Random.Range(15f, 45f) * S,
                    Random.Range(150f, 280f) * S, Random.Range(nuke ? 4f : 3f, nuke ? 7f : 5.5f), hot);
            int nEj = nuke ? 70 : comet ? 60 : 36;
            for (int i = 0; i < nEj; i++)
            {
                float az = Random.Range(0f, Mathf.PI * 2f), el = Random.Range(25f, 78f) * Mathf.Deg2Rad, sp = Random.Range(100f, 200f) * S;
                var v = new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el)) * sp;
                float flight = Mathf.Min(14f, 2f * v.y / ejectaG);
                Puff1(ejecta, ground + Vector3.up * 25f * S, v, Random.Range(16f, 34f) * S, flight, Color.white);
            }

            // ---- the timeline: flash, shell, smoke; the blast wave reaches the base
            Color smokeDark = new Color(0.38f * lit, 0.31f * lit, 0.28f * lit, 0.85f);
            Color capGrey = new Color(0.62f * lit, 0.54f * lit, 0.49f * lit, 0.88f);       // the cap catches the light
            Color fireLit = new Color(0.62f * lit + 0.2f, 0.34f * lit + 0.08f, 0.18f * lit, 0.85f);
            Color dust = new Color(0.62f * lit, 0.45f * lit, 0.34f * lit, 0.75f);
            Color steam = new Color(0.86f * lit, 0.88f * lit, 0.9f * lit, 0.8f);
            bool waved = false, surged = false;
            float acc = 0f;
            for (float t = 0f; t < 14f; t += Time.deltaTime)
            {
                float dt = Time.deltaTime;
                // the light: up in a blink, then fading
                flash.intensity = peak * (t < 0.06f ? t / 0.06f : Mathf.Exp(-(t - 0.06f) * 1.8f));
                // the white-hot core
                if (core)
                {
                    float cr = 40f + 260f * S * (1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.3f), 3f));
                    core.transform.localScale = Vector3.one * cr;
                    mpb.SetColor("_Color", new Color(hot.r, hot.g, hot.b) * 30f * Mathf.Exp(-t * 2.5f));
                    coreR.SetPropertyBlock(mpb);
                    if (t > 2.2f) Destroy(core);
                }
                // the shock shell racing out
                if (shell)
                {
                    float k = Mathf.Clamp01(t / 2.4f);
                    shell.transform.localScale = Vector3.one * (60f + 1700f * S * (1f - Mathf.Pow(1f - k, 3f)));
                    shellMat.SetColor("_Color", new Color(1f, 0.9f, 0.8f) * 2.4f * Mathf.Pow(1f - k, 1.5f));
                    if (k >= 1f) Destroy(shell);
                }
                if (!surged && t > 0.3f)
                {
                    surged = true;
                    int n = nuke ? 80 : comet ? 64 : 40;
                    for (int i = 0; i < n; i++)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        var out1 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Puff1(surge, ground + out1 * 120f * S + Vector3.up * 30f * S, out1 * Random.Range(110f, 170f) * S + Vector3.up * 5f,
                            Random.Range(140f, 260f) * S, Random.Range(35f, 55f), dust);
                    }
                }
                // the smoke: a mushroom over the warhead, a plume over an impact
                acc += dt;
                if (nuke)
                {
                    float capY = 1150f * S * (1f - Mathf.Exp(-t / 3.6f)), ringR = Mathf.Min(650f * S, (150f + 45f * t) * S);
                    while (acc >= 1f / 24f)
                    {
                        acc -= 1f / 24f;
                        bool cap = Random.value < 0.67f;
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Color c = Color.Lerp(fireLit, cap ? capGrey : smokeDark, Mathf.Clamp01(t / 4f));
                        if (cap)
                            Puff1(body, ground + Vector3.up * (capY + Random.Range(-80f, 80f) * S) + o * ringR * Random.Range(0.4f, 1f),
                                o * Random.Range(10f, 26f) * S + Vector3.up * Random.Range(4f, 16f) * S, Random.Range(240f, 420f) * S, Random.Range(70f, 110f), c);
                        else
                            Puff1(body, ground + Vector3.up * capY * Random.Range(0.05f, 0.85f) + Disc(55f * S), Vector3.up * Random.Range(6f, 18f) * S,
                                Random.Range(110f, 190f) * S, Random.Range(55f, 85f), c * new Color(0.9f, 0.9f, 0.9f, 0.88f));
                        if (t < 4.5f && Random.value < 0.4f)
                            Puff1(fireball, ground + Vector3.up * capY * Random.Range(0.6f, 1.05f) + Disc(ringR * 0.6f), Vector3.up * 15f * S,
                                Random.Range(160f, 280f) * S, Random.Range(2.5f, 4.5f), hot);
                    }
                }
                else if (t < 5.5f)
                {
                    while (acc >= 1f / 26f)
                    {
                        acc -= 1f / 26f;
                        Color c = comet ? Color.Lerp(steam, dust, Random.value * 0.6f) : dust * Random.Range(0.85f, 1.05f);
                        c.a = 0.8f;
                        Vector3 side = Disc(1f);
                        Puff1(body, ground + Vector3.up * Random.Range(10f, 160f) * S + side * 70f * S,
                            Vector3.up * Random.Range(70f, 150f) * S + side * Random.Range(10f, 40f) * S, Random.Range(170f, 330f) * S, Random.Range(45f, 75f), c);
                        if (t < 1.5f && Random.value < 0.35f)
                            Puff1(fireball, ground + Vector3.up * Random.Range(30f, 200f) * S + Disc(60f * S), Vector3.up * 40f * S,
                                Random.Range(140f, 240f) * S, Random.Range(2f, 3.5f), hot);
                    }
                }
                // the blast wave reaches the base
                if (!waved && t >= waveDelay)
                {
                    waved = true;
                    if (CameraFx.I) CameraFx.I.Shake(nuke ? 1.6f : comet ? 1.2f : 0.75f, nuke ? 3.5f : comet ? 2.8f : 2f);
                    Sfx.Play(Sfx.Boom, 1f, 0f);
                    Sfx.Play(Sfx.Thud, 0.9f, 0f);
                    var c2 = Camera.main;
                    if (c2 && !(ShipInterior.I && ShipInterior.I.Inside)) HelmetView.Kick(c2.transform.position, nuke ? 5f : comet ? 3.5f : 2f);
                }
                yield return null;
            }
            if (lightGo) Destroy(lightGo);
            if (core) Destroy(core);
            if (shell) Destroy(shell);
            if (!waved && CameraFx.I) CameraFx.I.Shake(1f, 2f);
            yield return new WaitForSeconds(115f);
            Destroy(shellMat);
            Destroy(gameObject);
        }
    }
}
