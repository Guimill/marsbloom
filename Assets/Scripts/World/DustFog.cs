using UnityEngine;

namespace MarsBloom
{
    /// Fog of war: a wall of dust storm all round the lander. Only the area near the base is clear at first; the
    /// storm recedes as the terraforming (and the mission) progresses, and fades away near the end.
    /// Going into it takes the UN headlamps (you see a few metres, enough to walk) or the vacuum, which digs a
    /// path through the dust; the path fills back in slowly. Without either, the storm pushes you back out.
    public class DustFog : MonoBehaviour
    {
        public static DustFog I;
        public Transform player;

        const float Cell = 18f;
        const float RefillSeconds = 150f;           // a path dug with the vacuum is gone after ~2.5 min
        static readonly Color DustColor = new Color(0.62f, 0.42f, 0.3f);

        WorldBuilder world;
        int n;
        float[] cleared;                             // 0..1 dug out by the vacuum
        Vector3[] centre;                            // cell centre on the ground
        float[] spin, jitter;
        ParticleSystem ps;
        ParticleSystem.Particle[] parts;
        Light lamp;
        float warnCooldown, murk, gustCooldown;
        ParticleSystem gusts;                        // inside the wall: dust blowing past, all round the camera
        Vector3 gustWind = new Vector3(1f, 0f, 0.3f);

        /// How deep the camera is in the dust (0 = clear air, 1 = thick storm): drives the scene fog.
        public static float Murk => I ? I.murk : 0f;
        public static bool HasLamps => Game.I && Game.I.Level("headlamp") > 0;

        /// 0..1: how far the game has gone (terraforming, or the mission steps early on).
        public static float Progress
        {
            get
            {
                var g = Game.I;
                if (!g) return 0f;
                float steps = (float)g.Data.objective / Mathf.Max(1, Objectives.Steps.Count);
                return Mathf.Clamp01(Mathf.Max(g.TerraformIndex, steps * 0.45f));
            }
        }

        /// Radius (m) of the clear area round the lander.
        public static float Radius => Mathf.Lerp(100f, 680f, Mathf.SmoothStep(0f, 1f, Progress));
        /// Overall strength of the storm: fades out at the end of the game.
        public static float Strength => 1f - Mathf.InverseLerp(0.8f, 1f, Progress);

        /// Storm density at a point, before the vacuum's paths (0..1).
        public static float BaseDensity(Vector3 p)
        {
            Vector3 c = WorldBuilder.Center;
            float d = new Vector2(p.x - c.x, p.z - c.z).magnitude;
            float edge = (Mathf.PerlinNoise(p.x * 0.011f + 3.1f, p.z * 0.011f + 7.7f) - 0.5f) * 70f;
            float r = Radius;
            // a clear limit: a dozen metres from clear air to the thick of it
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(r - 3f, r + 12f, d + edge)) * Strength;
        }

        /// Density including the paths dug with the vacuum.
        public float Density(Vector3 p)
        {
            int i = CellOf(p);
            return BaseDensity(p) * (i >= 0 ? 1f - cleared[i] : 1f);
        }

        int CellOf(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x / Cell), z = Mathf.FloorToInt(p.z / Cell);
            return x < 0 || z < 0 || x >= n || z >= n ? -1 : z * n + x;
        }

        void Awake() => I = this;

        void Start()
        {
            world = World.I.Builder;
            n = Mathf.CeilToInt(WorldBuilder.Size / Cell);
            cleared = new float[n * n];
            centre = new Vector3[n * n];
            spin = new float[n * n];
            jitter = new float[n * n];
            var rng = new System.Random(4242);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                {
                    int i = z * n + x;
                    float px = (x + 0.5f) * Cell + (float)(rng.NextDouble() - 0.5) * Cell * 0.6f;
                    float pz = (z + 0.5f) * Cell + (float)(rng.NextDouble() - 0.5) * Cell * 0.6f;
                    centre[i] = world.Ground(Mathf.Clamp(px, 1f, WorldBuilder.Size - 1f), Mathf.Clamp(pz, 1f, WorldBuilder.Size - 1f));
                    spin[i] = (float)rng.NextDouble() * 360f;
                    jitter[i] = (float)rng.NextDouble();
                }

            var go = new GameObject("DustStorm");
            go.transform.SetParent(transform, false);
            ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = n * n;
            main.startLifetime = 1e6f;
            main.startSpeed = 0f;
            var em = ps.emission;
            em.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Art.A.particleMaterial;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 10f;
            parts = new ParticleSystem.Particle[n * n];
            ps.Play();
        }

        /// Vacuum: digs a path through the dust in front of the nozzle. Returns true if there was dust to suck.
        public bool Suck(Vector3 from, Vector3 dir, float range, float dt)
        {
            bool any = false;
            Vector2 f = new Vector2(dir.x, dir.z).normalized;
            int r = Mathf.CeilToInt(range / Cell) + 1;
            int cx = Mathf.FloorToInt(from.x / Cell), cz = Mathf.FloorToInt(from.z / Cell);
            for (int z = cz - r; z <= cz + r; z++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || z < 0 || x >= n || z >= n) continue;
                    int i = z * n + x;
                    Vector2 to = new Vector2(centre[i].x - from.x, centre[i].z - from.z);
                    float d = to.magnitude;
                    if (d > range) continue;
                    bool inCone = d < Cell * 0.9f || Vector2.Angle(f, to) < 32f;
                    if (!inCone) continue;
                    if (BaseDensity(centre[i]) < 0.05f) continue;
                    any |= cleared[i] < 0.98f;
                    cleared[i] = Mathf.Min(1f, cleared[i] + dt * 1.4f * (1f - 0.5f * d / range));
                }
            return any;
        }

        void Update()
        {
            if (cleared == null) return;
            float dt = Time.deltaTime;
            var cam = Camera.main;
            Vector3 eye = cam ? cam.transform.position : (player ? player.position : WorldBuilder.Center);
            float day = EventDirector.I ? EventDirector.I.Daylight : 1f;
            Color tint = DustColor * Mathf.Lerp(0.12f, 1f, day);

            // the vacuum's paths fill back in, slowly
            for (int i = 0; i < cleared.Length; i++) if (cleared[i] > 0f) cleared[i] = Mathf.Max(0f, cleared[i] - dt / RefillSeconds);

            // the storm wall: one big soft billboard per cell (thinned out right round the camera: the scene fog takes over)
            int count = 0;
            for (int i = 0; i < centre.Length; i++)
            {
                float dens = BaseDensity(centre[i]) * (1f - cleared[i]);
                if (dens < 0.02f) continue;
                float camD = Vector3.Distance(eye, centre[i]);
                float a = dens * 0.88f * Mathf.InverseLerp(9f, 36f, camD) * (IntroSequence.Playing ? Mathf.InverseLerp(40f, 90f, camD) : 1f);
                if (a < 0.01f) continue;
                var p = new ParticleSystem.Particle
                {
                    position = centre[i] + Vector3.up * (11f + jitter[i] * 5f),
                    startSize = 40f + jitter[i] * 10f,
                    rotation = spin[i],
                    startColor = new Color(tint.r, tint.g, tint.b, a),
                    remainingLifetime = 1e6f,
                    startLifetime = 1e6f,
                };
                parts[count++] = p;
            }
            ps.SetParticles(parts, count);

            // inside the storm: thick air (scene fog), the headlamps cut through it
            float here = IntroSequence.Playing ? 0f : Density(eye);      // the landing cinematic flies through the edge
            murk = Mathf.MoveTowards(murk, here, dt * 1.5f);
            UpdateLamp(cam, day);
            UpdateGusts(cam, tint, dt);

            // without headlamps the storm can't be crossed: its gusts throw the astronaut back towards the base. Not
            // a wall to lean on: a real shove, metres back, the legs gone from under him, dust in the face, the
            // helmet rattled; the deeper in, the harder and the more often.
            gustCooldown -= dt;
            if (player && !HasLamps && !IntroSequence.Playing)
            {
                float d = Density(player.position);
                if (d > 0.3f && gustCooldown <= 0f)
                {
                    Vector3 back = WorldBuilder.Center - player.position; back.y = 0f;
                    var motor = player.GetComponent<PlayerMotor>();
                    if (motor && back.sqrMagnitude > 1f)
                    {
                        float k = Mathf.InverseLerp(0.3f, 0.9f, d);
                        // mostly back towards the base, a little sideways (a gust, not a rail)
                        Vector3 dir = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * back.normalized;
                        motor.Shove(dir * Mathf.Lerp(11f, 17f, k));
                        gustCooldown = Mathf.Lerp(1.1f, 0.5f, k);
                        Vector3 face = player.position + Vector3.up * 1.5f - dir * 1.2f;
                        Juice.Dust(face, dir, new Color(DustColor.r, DustColor.g, DustColor.b, 0.7f), 14, 4f, 1.6f);
                        Juice.Shake(Mathf.Lerp(0.12f, 0.25f, k), 0.35f);
                        Sfx.Play(Sfx.Whoosh, Mathf.Lerp(0.45f, 0.8f, k), 0.15f);
                    }
                }
                if (d > 0.3f)
                {
                    warnCooldown -= dt;
                    if (warnCooldown <= 0f)
                    {
                        warnCooldown = 8f;
                        Game.I.Notify(Discoveries.Found("vacuum")
                            ? (L.En ? "Dust storm too thick: buy the headlamps (UN) or vacuum the dust (vacuum) to clear a path." : "Tempête de poussière trop dense : achète les lampes frontales (ONU) ou aspire la poussière (aspirateur) pour t'ouvrir un chemin.")
                            : (L.En ? "Dust storm too thick: its gusts throw you back. The UN headlamps would get you through." : "Tempête de poussière trop dense : ses rafales te repoussent. Les lampes frontales de l'ONU te permettraient de passer."), UI.Orange);
                    }
                }
            }
        }

        /// In the wall: streaks of dust racing past on the wind, thick enough to feel the storm (none outside it).
        void UpdateGusts(Camera cam, Color tint, float dt)
        {
            if (!cam) return;
            if (!gusts)
            {
                gusts = Art.Particles("StormGusts", null, Vector3.zero, new Color(tint.r, tint.g, tint.b, 0.5f), 0f, 0.9f, 0f, 1.6f, 0f);
                var sh = gusts.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 8f, 26f);
                var main = gusts.main; main.maxParticles = 1500; main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
                var vel = gusts.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            }
            // the wind turns slowly
            gustWind = Quaternion.Euler(0f, dt * 4f, 0f) * gustWind;
            gusts.transform.position = cam.transform.position + Vector3.up * 1.5f;
            float k = Mathf.InverseLerp(0.4f, 1f, murk) * (IntroSequence.Playing || (ShipInterior.I && ShipInterior.I.Inside) ? 0f : 1f);
            var em = gusts.emission; em.rateOverTime = k * 520f;
            var m2 = gusts.main; m2.startColor = new Color(tint.r, tint.g, tint.b, 0.45f);
            var v = gusts.velocityOverLifetime;
            v.x = gustWind.x * 14f; v.y = 0.4f; v.z = gustWind.z * 14f;
        }

        void UpdateLamp(Camera cam, float day)
        {
            if (!cam) return;
            if (!lamp)
            {
                var go = new GameObject("Headlamps");
                go.transform.SetParent(cam.transform, false);
                go.transform.localPosition = new Vector3(0f, 0.05f, 0.1f);
                lamp = go.AddComponent<Light>();
                lamp.type = LightType.Spot;
                lamp.spotAngle = 70f;
                lamp.innerSpotAngle = 35f;
                lamp.range = 32f;
                lamp.color = new Color(1f, 0.95f, 0.85f);
                lamp.shadows = LightShadows.None;
            }
            bool on = HasLamps && (murk > 0.08f || day < 0.35f) && !UI.Title;
            lamp.intensity = Mathf.MoveTowards(lamp.intensity, on ? 3.2f : 0f, Time.deltaTime * 8f);
            lamp.enabled = lamp.intensity > 0.01f;
        }
    }
}
