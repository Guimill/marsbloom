using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MarsBloom
{
    /// Maps the atmosphere state onto everything you see: HDRI sky grade, fog, sun,
    /// URP post-processing, vegetation and terrain greening.
    public class TerraformVisuals : MonoBehaviour
    {
        public static TerraformVisuals I;

        public Light sun;
        public Material sky;
        [System.NonSerialized] public WorldBuilder world;
        public ParticleSystem dust;

        Volume volume;
        Bloom bloom;
        ColorAdjustments color;
        WhiteBalance wb;
        ChromaticAberration ca;
        LensDistortion lens;
        Vignette vignette;
        ReflectionProbe probe;

        float shown = -1f;
        /// Mars inside its giant bubble (free play after the ending), 0..1: the sky shows the film, the Sun's
        /// light and the visor's flare take its colours.
        public static float Bubble { get; private set; }
        bool bubbleSet;
        float lastEnv = -1f, envTimer;
        float lastGreen = -1f;
        float vegTimer;
        float flash;
        float sunAdapt;              // the eye stopping down while the Sun is in view (0..1)
        Vector3 flashDir = Vector3.forward;

        static readonly Color MarsFog = new Color(0.78f, 0.52f, 0.36f);
        static readonly Color EarthFog = new Color(0.66f, 0.77f, 0.92f);

        void Awake() => I = this;

        /// Thin-film interference colour for a film "thickness" x (one cycle per unit), as in the sky shader.
        public static Color FilmColor(float x)
        {
            const float Tau = Mathf.PI * 2f;
            return new Color(0.5f + 0.5f * Mathf.Cos(Tau * x), 0.5f + 0.5f * Mathf.Cos(Tau * (x + 0.33f)), 0.5f + 0.5f * Mathf.Cos(Tau * (x + 0.67f)));
        }

        public void Init()
        {
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.sun = sun;

            var pgo = new GameObject("SkyReflection");
            probe = pgo.AddComponent<ReflectionProbe>();
            probe.transform.position = world.ShipPos + Vector3.up * 20f;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;   // spread the 6 faces over several frames
            probe.size = new Vector3(4000f, 2000f, 4000f);
            probe.cullingMask = 0;        // sky only
            probe.resolution = 128;
            probe.hdr = true;

            var vgo = new GameObject("PostProcess");
            volume = vgo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            var tm = profile.Add<Tonemapping>();
            tm.mode.Override(TonemappingMode.ACES);
            bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.8f);
            bloom.threshold.Override(1.1f);
            bloom.scatter.Override(0.62f);
            // the Sun's disk is 30x white in the sky: unclamped, its glow spread over the whole screen and washed the
            // view out whenever the Sun was in sight. Clamped, it keeps a halo without drowning everything.
            bloom.clamp.Override(14f);
            color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(0.15f);
            color.contrast.Override(14f);
            color.saturation.Override(0f);
            color.colorFilter.Override(Color.white);
            wb = profile.Add<WhiteBalance>();
            wb.temperature.Override(15f);
            wb.tint.Override(0f);
            vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.3f);
            vignette.smoothness.Override(0.45f);
            var grain = profile.Add<FilmGrain>();
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.2f);
            ca = profile.Add<ChromaticAberration>();
            ca.intensity.Override(0.06f);
            lens = profile.Add<LensDistortion>();
            lens.intensity.Override(0f);

            Update();
        }

        public void Flash(Vector3 dir)
        {
            flash = 1f;
            flashDir = dir;
        }

        void Update()
        {
            var g = Game.I;
            float target = g.TerraformIndex;
            shown = shown < 0f ? target : Mathf.Lerp(shown, target, 1f - Mathf.Exp(-Time.deltaTime * 0.8f));
            float b = shown;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 0.85f, b));
            float dt = Time.deltaTime;
            flash = Mathf.MoveTowards(flash, 0f, dt * 0.22f);
            float f2 = flash * flash;
            float day = EventDirector.I ? EventDirector.I.Daylight : 1f;
            float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
            float night = 1f - day;

            // Sky
            sky.SetFloat("_Terraform", t);
            sky.SetVector("_SunDir", -sun.transform.forward);
            Color fog = Color.Lerp(MarsFog, EarthFog, t);
            fog = Color.Lerp(fog, new Color(0.62f, 0.4f, 0.26f), storm * 0.85f);
            fog = Color.Lerp(fog, fog * 0.07f + new Color(0.01f, 0.012f, 0.03f), night * 0.95f);
            fog = Color.Lerp(fog, new Color(1f, 0.7f, 0.45f), f2 * 0.6f);
            sky.SetColor("_GroundColor", fog * 0.8f);
            sky.SetColor("_Flash", new Color(1f, 0.75f, 0.45f) * (f2 * 3f));
            sky.SetVector("_FlashDir", flashDir + Vector3.up * 0.15f);
            sky.SetFloat("_Exposure", Mathf.Lerp(1f, 0.85f, t));
            sky.SetFloat("_Night", night);
            sky.SetFloat("_Storm", storm);
            float bubbleTarget = g.Data.endingSeen ? 1f : 0f;
            Bubble = bubbleSet ? Mathf.MoveTowards(Bubble, bubbleTarget, dt * 0.25f) : bubbleTarget;
            bubbleSet = true;
            sky.SetFloat("_Bubble", Bubble);

            // inside the dust storm round the base (fog of war): thick brown air, the headlamps let you see a bit
            float murk = DustFog.Murk;
            fog = Color.Lerp(fog, new Color(0.62f, 0.42f, 0.3f) * Mathf.Lerp(0.12f, 1f, day), murk);
            // a dust storm is a wall of dust (a few tens of metres at its height); inside a gas cloud, a thick fog
            float density = Mathf.Lerp(Mathf.Lerp(0.0027f, 0.0012f, t) * (1f + storm * 26f), DustFog.HasLamps ? 0.035f : 0.075f, murk);
            var cam = Camera.main;
            bool cabin = ShipInterior.I && ShipInterior.I.Inside;
            float gas = 0f;
            Color gasTint = Color.grey;
            if (cam && !cabin) gas = GasCloud.FogAt(cam.transform.position, out gasTint, out _);
            if (gas > 0f)
            {
                fog = Color.Lerp(fog, gasTint * Mathf.Lerp(0.15f, 1f, day), Mathf.Clamp01(gas * 1.4f));
                density = Mathf.Lerp(density, 0.16f, Mathf.SmoothStep(0f, 1f, gas));
            }
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;
            RenderSettings.ambientIntensity = Mathf.Lerp(0.18f, 1.1f, day) * (1f - storm * 0.35f);

            // Sun
            sun.color = Color.Lerp(new Color(1f, 0.88f, 0.76f), new Color(1f, 0.96f, 0.9f), t) + new Color(1f, 0.6f, 0.3f) * f2 * 2f;
            sun.intensity = Mathf.Lerp(1.5f, 1.9f, t) * day * (1f - storm * 0.65f) + f2 * 4f;
            sun.shadowStrength = Mathf.Lerp(0.9f, 0.4f, storm);
            // through the bubble's film the sunlight slowly takes its colours (a light shimmer)
            if (Bubble > 0f) sun.color = Color.Lerp(sun.color, sun.color * (FilmColor(Time.time * 0.004f) * 0.5f + Color.white * 0.75f), Bubble * 0.5f);

            // Post
            wb.temperature.value = Mathf.Lerp(16f, 2f, t);
            color.saturation.value = Mathf.Lerp(-4f, 14f, t);
            // glare: the higher the Sun, the harsher the light outside (thin air); the visor's UV filter
            // (yellow-grey, [V]) takes it down. Inside the lander there is no glare.
            float noon = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.9f, -sun.transform.forward.y)) * day * (1f - storm);
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            if (inside) noon = 0f;
            bool uv = HelmetView.UVFilter;
            // looking towards the Sun, the eye stops down (more so behind the visor): less exposure, less glow
            var view = Settings.GameCamera ? Settings.GameCamera.transform : null;
            float sunView = view && !inside ? Mathf.Pow(Mathf.Clamp01(Vector3.Dot(view.forward, -sun.transform.forward)), 6f) * day * (1f - storm) : 0f;
            sunAdapt = Mathf.MoveTowards(sunAdapt, sunView, Time.unscaledDeltaTime * (sunView > sunAdapt ? 1.6f : 0.8f));
            Color graded = Color.Lerp(new Color(1f, 0.95f, 0.9f), Color.white, t);
            color.colorFilter.value = uv ? graded * new Color(0.95f, 0.88f, 0.62f) : graded;
            color.postExposure.value = 0.15f + f2 * 3.5f + noon * 0.7f - (uv ? 0.45f + noon * 0.8f : 0f) - sunAdapt * (uv ? 0.7f : 0.45f);
            bloom.intensity.value = (0.8f + f2 * 6f + noon * (uv ? 0.1f : 0.9f)) * (1f - sunAdapt * (uv ? 0.6f : 0.35f));
            ca.intensity.value = 0.06f + f2 * 0.9f;
            lens.intensity.value = -0.35f * f2;
            vignette.intensity.value = 0.3f + f2 * 0.2f;

            // Ambient + reflections follow the sky (throttled).
            envTimer -= dt;
            float envKey = t + day * 3f + storm * 7f;
            // (the probe re-renders the whole scene 6 times: never during a flash, at most every 2 s otherwise)
            if (envTimer <= 0f && flash <= 0.05f && Mathf.Abs(envKey - lastEnv) > 0.02f)
            {
                envTimer = 2f;
                lastEnv = envKey;
                DynamicGI.UpdateEnvironment();
                probe.RenderProbe();
            }

            // (the big crater is the ice quarry now: no lake fills it)
            float temp = g.TemperatureC;

            // Vegetation and terrain greening need oxygen AND warmth.
            float warmth = Mathf.InverseLerp(-55f, 5f, temp);
            float life = Mathf.Clamp01(b * 1.1f) * Mathf.Lerp(0.35f, 1f, warmth);
            vegTimer -= dt;
            if (vegTimer <= 0f)
            {
                vegTimer = 1f;
                foreach (var (go, th) in world.Vegetation)
                    if (go.activeSelf != life >= th) go.SetActive(life >= th);
            }
            float green = Mathf.InverseLerp(0.2f, 1f, life);
            if (Mathf.Abs(green - lastGreen) > 0.03f)
            {
                lastGreen = green;
                world.PaintTerrain(world.Terrain.terrainData, green * 0.55f);     // the bubble foam spreads in patches, never everywhere
            }

            if (dust)
            {
                var main = dust.main;
                main.startColor = new Color(0.85f, 0.6f, 0.45f, Mathf.Lerp(0.35f, 0.05f, t));
            }
        }
    }

    /// Screen shake on the camera.
    public class CameraFx : MonoBehaviour
    {
        public static CameraFx I;
        float amp, until, total;
        Vector3 basePos;

        void Awake() { I = this; basePos = transform.localPosition; }

        public void Shake(float amplitude, float duration)
        {
            amp = Mathf.Max(amp * Mathf.Clamp01((until - Time.time) / Mathf.Max(0.01f, total)), amplitude);
            total = duration;
            until = Time.time + duration;
        }

        void LateUpdate()
        {
            float k = Mathf.Clamp01((until - Time.time) / Mathf.Max(0.01f, total));
            float a = Settings.CameraShake ? amp * k * k : 0f;
            float t = Time.time * 30f;
            transform.localPosition = basePos + new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * a;
        }
    }
}
