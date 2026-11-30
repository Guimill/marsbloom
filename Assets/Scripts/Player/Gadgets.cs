using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// SF gadgets: sonar pulse [F], seed cannon (hotbar), autonomous prospecting drones.
    public class Gadgets : MonoBehaviour
    {
        public static Gadgets I;
        public Camera cam;

        public float SonarCooldown { get; private set; }
        public float SonarMaxCooldown => 22f - 4f * Game.I.Level("sonar");
        public float SonarRange => 90f + 70f * Game.I.Level("sonar");
        public bool HasSonar => Game.I.Level("sonar") > 0;

        public int SeedMax => 6 + 5 * Game.I.Level("seedgun");
        public float Seeds { get; private set; } = 6f;
        float fireCooldown;

        readonly List<Drone> drones = new List<Drone>();
        Material sonarMat;

        void Awake() => I = this;

        void Start()
        {
            sonarMat = new Material(Art.A.glowMaterial);
            sonarMat.SetFloat("_Rim", 1f);
            sonarMat.SetFloat("_Cull", 0f);
            Seeds = SeedMax;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            SonarCooldown = Mathf.Max(0f, SonarCooldown - dt);
            fireCooldown -= dt;
            int lvl = Game.I.Level("seedgun");
            if (lvl > 0) Seeds = Mathf.Min(SeedMax, Seeds + dt / (2.6f - 0.6f * lvl));

            if (!UI.Blocking && Input.GetKeyDown(KeyCode.F))
            {
                if (!HasSonar) Game.I.Notify("Achète le Sonar à impulsion au musée pour utiliser [F].", UI.Dim);
                else if (SonarCooldown <= 0f) Pulse();
            }

            // keep the drone count in sync with the upgrade level
            int want = Game.I.Level("drone");
            while (drones.Count < want)
            {
                var d = Drone.Create(transform, drones.Count);
                drones.Add(d);
                Game.I.Notify("Drone de prospection activé.", UI.Blue);
            }
        }

        // ------------------------------------------------------------ sonar

        void Pulse()
        {
            SonarCooldown = SonarMaxCooldown;
            Sfx.Play(Sfx.Sonar, 0.8f, 0f);
            int found = 0;
            foreach (var s in DigSite.All)
                if (Vector3.Distance(s.transform.position, transform.position) <= SonarRange) { s.Reveal(30f); found++; }
            Game.I.Notify(found > 0 ? $"Sonar : {found} site{(found > 1 ? "s" : "")} révélé{(found > 1 ? "s" : "")}" : "Sonar : aucun site à portée", UI.Green);
            StartCoroutine(PulseFx());
        }

        System.Collections.IEnumerator PulseFx()
        {
            var shell = Art.Prim(PrimitiveType.Sphere, "SonarPulse", null, sonarMat, transform.position, Vector3.one);
            Art.NoShadows(shell);
            var r = shell.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            Vector3 origin = transform.position + Vector3.up;
            for (float t = 0f; t < 1.6f; t += Time.deltaTime)
            {
                float k = t / 1.6f;
                shell.transform.position = origin;
                shell.transform.localScale = Vector3.one * (SonarRange * 2f * Mathf.Sqrt(k));
                mpb.SetColor("_Color", new Color(0.4f, 3f, 2.6f) * (1f - k));
                r.SetPropertyBlock(mpb);
                yield return null;
            }
            Destroy(shell);
        }

        // ------------------------------------------------------- seed cannon

        public bool TryFireSeed()
        {
            if (fireCooldown > 0f || Seeds < 1f) return false;
            Seeds -= 1f;
            fireCooldown = 0.35f - 0.06f * Game.I.Level("seedgun");
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.8f + cam.transform.right * 0.25f - cam.transform.up * 0.15f;
            SeedPod.Fire(origin, cam.transform.forward * 26f + Vector3.up * 2f);
            Sfx.Play(Sfx.Pop, 0.7f, 0.1f);
            CameraFx.I?.Shake(0.03f, 0.12f);
            return true;
        }
    }

    /// Ballistic seed capsule: plants a sprout where it lands.
    public class SeedPod : MonoBehaviour
    {
        Vector3 vel;
        float life;

        public static void Fire(Vector3 pos, Vector3 velocity)
        {
            var go = Art.Prim(PrimitiveType.Sphere, "SeedPod", null, Art.Emissive(new Color(0.4f, 1f, 0.3f), new Color(1f, 4f, 0.8f)), pos, Vector3.one * 0.18f);
            Art.NoShadows(go);
            go.AddComponent<SeedPod>().vel = velocity;
            var trail = Art.Particles("Trail", go.transform, Vector3.zero, new Color(0.6f, 1f, 0.5f, 0.6f), 40f, 0.12f, 0.1f, 0.5f, 0f);
            trail.transform.SetParent(go.transform, false);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            life += dt;
            vel += Vector3.down * 3.71f * dt;
            Vector3 step = vel * dt;
            if (Physics.Raycast(transform.position, step.normalized, out var hit, step.magnitude + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Land(hit);
                return;
            }
            transform.position += step;
            if (life > 8f) Destroy(gameObject);
        }

        void Land(RaycastHit hit)
        {
            if (hit.collider is TerrainCollider && hit.normal.y > 0.6f)
            {
                var rec = new PlacedMachine { id = "sprout", pos = hit.point, yaw = Random.Range(0f, 360f) };
                Game.I.RegisterMachine(rec);
                Machine.Spawn(rec, World.I.MachinesRoot);
            }
            var burst = Art.Particles("Burst", null, Vector3.zero, new Color(0.6f, 1f, 0.5f, 0.8f), 0f, 0.15f, 2f, 0.8f, 0.3f);
            burst.transform.position = hit.point + Vector3.up * 0.2f;
            burst.Emit(20);
            Destroy(burst.gameObject, 2f);
            Destroy(gameObject);
        }
    }

    /// Autonomous prospecting drone: orbits the player, flies to nearby dig sites and excavates them.
    public class Drone : MonoBehaviour
    {
        enum State { Follow, Travel, Dig }
        State state;
        Transform player;
        int index;
        DigSite target;
        float digTime, searchTimer;
        Transform beam;
        ParticleSystem digFx;
        readonly List<Transform> rotors = new List<Transform>();

        public static Drone Create(Transform player, int index)
        {
            var go = new GameObject("Drone " + (index + 1));
            go.transform.position = player.position + Vector3.up * 4f;
            var d = go.AddComponent<Drone>();
            d.player = player;
            d.index = index;
            d.Build();
            return d;
        }

        void Build()
        {
            var custom = ModelLibrary.Spawn("tool_drone", transform);
            if (custom)
            {
                custom.localPosition = Vector3.down * 0.2f;
                custom.localRotation = Quaternion.Euler(0f, 180f, 0f);   // the camera eye faced the viewer in the source image
            }
            else if (Toy.Drone(transform, rotors)) { }
            else
            {
                var white = Art.Lit(new Color(0.9f, 0.9f, 0.92f), 0.6f, 0.3f);
                var dark = Art.Lit(new Color(0.12f, 0.12f, 0.15f), 0.5f, 0.5f);
                Art.Prim(PrimitiveType.Sphere, "Body", transform, white, Vector3.zero, new Vector3(0.7f, 0.25f, 0.7f));
                Art.Prim(PrimitiveType.Sphere, "Eye", transform, Art.Emissive(Color.cyan, new Color(0.5f, 3f, 3f)), new Vector3(0f, -0.05f, 0.3f), Vector3.one * 0.14f);
                for (int i = 0; i < 4; i++)
                {
                    var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                    Art.Prim(PrimitiveType.Cube, "Arm", transform, dark, q * Vector3.forward * 0.4f, new Vector3(0.06f, 0.05f, 0.45f), false, q);
                    var rotor = Art.Prim(PrimitiveType.Cylinder, "Rotor", transform, dark, q * Vector3.forward * 0.62f + Vector3.up * 0.08f, new Vector3(0.38f, 0.01f, 0.38f));
                    rotors.Add(rotor.transform);
                }
            }
            beam = Art.Prim(PrimitiveType.Cylinder, "Beam", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one).transform;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", new Color(0.4f, 2.5f, 2f));
            beam.GetComponent<Renderer>().SetPropertyBlock(mpb);
            beam.gameObject.SetActive(false);
            digFx = Art.Particles("DigFx", transform, Vector3.zero, new Color(0.75f, 0.5f, 0.35f, 0.7f), 0f, 0.4f, 2f, 1.2f, 0.1f);
            Art.NoShadows(gameObject);
            Art.SetLayer(gameObject, 2);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            foreach (var r in rotors) r.Rotate(0f, 1800f * dt, 0f, Space.Self);
            float bob = Mathf.Sin(Time.time * 2f + index) * 0.15f;
            var em = digFx.emission;

            switch (state)
            {
                case State.Follow:
                {
                    Vector3 anchor = ShipInterior.I && ShipInterior.I.Inside ? World.I.Builder.ShipPos : player.position;
                    Vector3 goal = anchor + Quaternion.Euler(0f, Time.time * 35f + index * 120f, 0f) * Vector3.forward * 3.2f + Vector3.up * (3.4f + bob);
                    Fly(goal, 9f, dt);
                    searchTimer -= dt;
                    if (searchTimer <= 0f)
                    {
                        searchTimer = 2f;
                        target = FindTarget();
                        if (target) { target.claimedByDrone = true; state = State.Travel; }
                    }
                    break;
                }
                case State.Travel:
                    if (!target) { state = State.Follow; break; }
                    if (target.IsDone) { target = null; state = State.Follow; break; }
                    Vector3 p = target.transform.position + Vector3.up * (4f + bob);
                    Vector3 flatTo = p - transform.position; flatTo.y = 0f;
                    if (flatTo.magnitude > 8f) p.y = Mathf.Max(p.y, World.I.Builder.Terrain.SampleHeight(transform.position) + 6f);
                    Fly(p, 14f, dt);
                    if (Vector3.Distance(transform.position, target.transform.position + Vector3.up * 4f) < 1.5f) { state = State.Dig; digTime = 0f; }
                    break;
                case State.Dig:
                    if (!target || target.IsDone) { target = null; state = State.Follow; beam.gameObject.SetActive(false); em.rateOverTime = 0f; break; }
                    digTime += dt;
                    beam.gameObject.SetActive(true);
                    Vector3 down = target.transform.position + Vector3.up * 0.3f;
                    beam.position = (transform.position + down) * 0.5f;
                    beam.rotation = Quaternion.identity;
                    beam.localScale = new Vector3(0.08f, (transform.position.y - down.y) * 0.5f, 0.08f);
                    digFx.transform.position = down;
                    em.rateOverTime = 25f;
                    if (digTime >= 12f / (1f + 0.4f * Game.I.Level("excavator")))
                    {
                        target.CollectByDrone();
                        Game.I.Notify($"{name} a terminé une fouille.", UI.Blue);
                        target = null;
                        state = State.Follow;
                        beam.gameObject.SetActive(false);
                        em.rateOverTime = 0f;
                    }
                    break;
            }
        }

        void Fly(Vector3 goal, float speed, float dt)
        {
            Vector3 to = goal - transform.position;
            transform.position += Vector3.ClampMagnitude(to, speed * dt) * Mathf.Clamp01(to.magnitude);
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            if (flat.sqrMagnitude > 0.5f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat) * Quaternion.Euler(Mathf.Clamp(to.magnitude * 2f, 0f, 20f), 0f, 0f), dt * 4f);
        }

        DigSite FindTarget()
        {
            DigSite best = null;
            float bd = 140f;
            foreach (var s in DigSite.All)
            {
                if (s.claimedByDrone || s.IsDone) continue;
                float d = Vector3.Distance(s.transform.position, player.position);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }
    }
}
