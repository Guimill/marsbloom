using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// Shared "game feel" effects: pooled particle bursts (sparks, debris, ice chips, dust, steam, flash),
    /// impact light flashes and hit-stop. Everything is created lazily, in world space.
    public class Juice : MonoBehaviour
    {
        static Juice inst;
        ParticleSystem sparks, debris, chips, dust, flash, embers, muzzle;
        Light[] lights;
        float[] lightLife, lightMax, lightPeak;
        int nextLight;
        float hitStopUntil;

        static Juice I
        {
            get
            {
                if (!inst) inst = new GameObject("Juice").AddComponent<Juice>();
                return inst;
            }
        }

        void Awake()
        {
            inst = this;
            var glow = new Material(Art.A.particleMaterial);
            glow.SetColor("_BaseColor", new Color(4f, 2.6f, 1.3f, 1f));   // HDR so the bloom picks it up
            glow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);   // additive
            var hot = new Material(glow);
            hot.SetColor("_BaseColor", new Color(6f, 6f, 6f, 1f));

            sparks = Make("Sparks", glow, 0.025f, 0.35f, 1.4f, true);
            embers = Make("Embers", glow, 0.05f, 1.1f, -0.05f, false);
            flash = Make("Flash", hot, 0.6f, 0.08f, 0f, false);
            muzzle = Make("Muzzle", Art.A.particleMaterial, 0.25f, 0.45f, -0.02f, false);
            debris = Make("Debris", Art.A.particleMaterial, 0.07f, 0.9f, 2.2f, false, true);
            chips = Make("IceChips", glow, 0.05f, 0.7f, 1.8f, false, true);
            dust = Make("Dust", Art.A.particleMaterial, 0.5f, 1.4f, -0.03f, false);

            lights = new Light[4];
            lightLife = new float[4];
            lightMax = new float[4];
            lightPeak = new float[4];
            for (int i = 0; i < lights.Length; i++)
            {
                var go = new GameObject("ImpactLight");
                go.transform.SetParent(transform, false);
                lights[i] = go.AddComponent<Light>();
                lights[i].type = LightType.Point;
                lights[i].shadows = LightShadows.None;
                lights[i].enabled = false;
            }
        }

        ParticleSystem Make(string name, Material mat, float size, float life, float gravity, bool stretch, bool collide = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startSize = size;
            main.startLifetime = life;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 600;
            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, name == "Dust" || name == "Muzzle" ? AnimationCurve.Linear(0f, 0.5f, 1f, 1.8f)
                                                         : AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            if (collide)
            {
                var c = ps.collision;
                c.enabled = true;
                c.type = ParticleSystemCollisionType.World;
                c.mode = ParticleSystemCollisionMode.Collision3D;
                c.quality = ParticleSystemCollisionQuality.Low;
                c.bounce = 0.35f;
                c.dampen = 0.4f;
                c.lifetimeLoss = 0.15f;
                c.collidesWith = Physics.DefaultRaycastLayers;
            }
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.05f;
                r.lengthScale = 1.5f;
            }
            ps.Play();
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 normal, int count, float speed, float spread, Color color, float sizeMul = 1f)
        {
            var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            float baseSize = ps.main.startSize.constant;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = (normal + Random.insideUnitSphere * spread).normalized;
                p.position = pos + Random.insideUnitSphere * 0.05f;
                p.velocity = dir * speed * Random.Range(0.4f, 1.1f);
                p.startSize = baseSize * sizeMul * Random.Range(0.6f, 1.4f);
                p.startColor = color;
                p.rotation = Random.Range(0f, 360f);
                ps.Emit(p, 1);
            }
        }

        // ---------------------------------------------------------------- public API

        /// Metal striking rock/ice: bright stretched sparks + a short light flash.
        public static void Sparks(Vector3 pos, Vector3 normal, int count = 14, float speed = 6f)
        {
            Emit(I.sparks, pos, normal, count, speed, 0.9f, new Color(1f, Random.Range(0.55f, 0.8f), 0.25f));
            Emit(I.flash, pos + normal * 0.05f, normal, 1, 0f, 0f, new Color(1f, 0.85f, 0.6f, 0.8f), 0.6f);
            Flash(pos + normal * 0.3f, new Color(1f, 0.65f, 0.3f), 2.5f, 0.12f);
        }

        /// Rock fragments that bounce on the ground.
        public static void Debris(Vector3 pos, Vector3 normal, Color color, int count = 8, float speed = 3.5f)
        {
            Emit(I.debris, pos, normal + Vector3.up * 0.6f, count, speed, 0.8f, color);
        }

        /// Glittering ice shards.
        public static void IceChips(Vector3 pos, Vector3 normal, int count = 12, float speed = 4f)
        {
            Emit(I.chips, pos, normal + Vector3.up * 0.5f, count, speed, 0.9f, new Color(0.7f, 0.9f, 1f, 0.9f));
        }

        /// `visor`: how much of it lands on the helmet's visor when close (the rover's own wheels: hardly any).
        public static void Dust(Vector3 pos, Vector3 normal, Color color, int count = 5, float speed = 0.8f, float sizeMul = 1f, float visor = 1f)
        {
            HelmetView.Kick(pos, count * visor);     // close enough, it lands on the visor
            Emit(I.dust, pos, normal + Vector3.up * 0.4f, count, speed, 0.7f, color, sizeMul);
        }

        /// Glowing molten droplets (laser impact).
        public static void Embers(Vector3 pos, Vector3 normal, int count = 3)
        {
            Emit(I.embers, pos, normal, count, 1.5f, 1f, new Color(1f, 0.45f, 0.15f));
        }

        public static void Puff(Vector3 pos, Vector3 dir, Color color, int count = 6, float speed = 2f)
        {
            Emit(I.muzzle, pos, dir, count, speed, 0.5f, color);
        }

        /// Short point-light flash that fades out.
        public static void Flash(Vector3 pos, Color color, float intensity, float duration)
        {
            var j = I;
            int i = j.nextLight = (j.nextLight + 1) % j.lights.Length;
            var l = j.lights[i];
            l.transform.position = pos;
            l.color = color;
            l.range = 4f;
            l.enabled = true;
            j.lightLife[i] = duration;
            j.lightMax[i] = duration;
            j.lightPeak[i] = intensity;
        }

        /// Freezes the game for a few hundredths of a second to sell the impact.
        public static void HitStop(float seconds = 0.045f)
        {
            if (Time.timeScale < 0.99f) return;   // paused, slowed or already stopped
            I.StartCoroutine(I.DoHitStop(seconds));
        }

        IEnumerator DoHitStop(float seconds)
        {
            const float slow = 0.05f;
            Time.timeScale = slow;
            yield return new WaitForSecondsRealtime(seconds);
            if (Mathf.Approximately(Time.timeScale, slow)) Time.timeScale = 1f;   // a menu may have paused meanwhile
        }

        public static void Shake(float amplitude, float duration) => CameraFx.I?.Shake(amplitude, duration);

        void Update()
        {
            for (int i = 0; i < lights.Length; i++)
            {
                if (!lights[i].enabled) continue;
                lightLife[i] -= Time.unscaledDeltaTime;
                if (lightLife[i] <= 0f) { lights[i].enabled = false; continue; }
                float k = lightLife[i] / lightMax[i];
                lights[i].intensity = lightPeak[i] * k * k;
            }
        }
    }
}
