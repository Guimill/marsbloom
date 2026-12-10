using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// Keeps the world alive: day/night cycle (one sol), dust storms, meteor showers
    /// and ancient signals. Everything here is what makes two play sessions feel different.
    public class EventDirector : MonoBehaviour
    {
        public static EventDirector I;
        public const float SolLength = 840f;     // 14 real minutes per sol
        /// When the suit's life support came online this session (the HUD gauge plays its boot sequence).
        public static float SuitOnlineAt = -100f;

        public Light sun, moon, headlamp;
        public Transform player;

        public float Daylight { get; private set; } = 1f;
        public float Storm { get; private set; }
        /// A dust storm announced or blowing.
        public bool StormComing => storm != StormState.Calm;
        public Vector3 StormWind { get; private set; }
        public string Status { get; private set; } = "";
        public DigSite Signal { get; private set; }

        enum StormState { Calm, Warning, Active }
        StormState storm = StormState.Calm;
        float stormTimer = 1600f, stormLength, stormPeak;          // the first one after a good while
        Vector3 stormDir;
        /// Ergols in the lander's tanks at landing: one standard suit refill (2 kg), so a first outing that goes
        /// too far can still be saved at the socket.
        public const float StartReserve = 2f;
        float meteorTimer = 1150f, meteorEnd = -1f, nextMeteor;
        float signalTimer = 200f;
        ParticleSystem stormFx;
        AudioSource windLoop;

        void Awake() => I = this;

        void Start()
        {
            stormFx = Art.Particles("StormDust", player, Vector3.up * 3f, new Color(0.7f, 0.45f, 0.3f, 0.5f), 0f, 0.9f, 1f, 2.5f, 0f);
            var sh = stormFx.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(50f, 14f, 50f);
            var main = stormFx.main; main.maxParticles = 2500; main.startSpeed = 0f;
            var vel = stormFx.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;

            windLoop = gameObject.AddComponent<AudioSource>();
            windLoop.clip = Sfx.WindLoop;
            windLoop.loop = true;
            windLoop.volume = 0f;
            windLoop.Play();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var d = Game.I.Data;

            // ------------------------------------------------ the suit's life support and the lander's ergols plant
            // (StartReserve: kg of ergols in the lander at landing, one standard suit refill)
            // The suit's life support runs from the landing: a full tank, burnt outside, refilled at a socket (the
            // gauge boots up as the commander steps out). The first ergols ever made restart the lander's own plant,
            // which then produces a little ergols day and night (the 50 m leash is off: PlayerMotor.StartLeashOn).
            if (!d.suitLive && !d.suitOnline && !IntroSequence.Playing && !UI.Cinematic && !UI.Title)
            {
                d.suitLive = true;
                // a small reserve in the lander's tanks: one suit refill at the socket, while the first ice is found
                if (d.hydrogen < StartReserve) { d.hydrogen = StartReserve; d.startErgols = StartReserve; }
                d.suitErgols = -1f;         // a full suit tank to start with
                var m = FindAnyObjectByType<PlayerMotor>();
                if (m) m.FillSuit();
                SuitOnlineAt = Time.time;
                Game.I.ShowBanner((L.En ? "LIFE SUPPORT ONLINE" : "SYSTÈME DE SURVIE EN LIGNE"), (L.En ? "Your suit now makes your oxygen from propellant: watch the gauge at the bottom left. To recharge it, plug it into a socket (the lander's cabin, or the post near the cable inlet)." : "Ta combinaison fabrique désormais ton oxygène avec des ergols : surveille la jauge en bas à gauche. Pour la recharger, branche-la à une prise (cabine du vaisseau, ou la borne près de l'entrée de câble)."), UI.Orange);
            }
            if (!d.suitOnline) d.startErgols = Mathf.Min(d.startErgols, d.hydrogen);     // what is used of it no longer counts
            if (!d.suitOnline && (d.hydrogen > d.startErgols + 0.001f || d.steamDelivered || d.roverFueled) && !IntroSequence.Playing)
            {
                d.suitOnline = true;
                Game.I.Notify((L.En ? $"The lander has restarted its propellant plant (Sabatier reactor): +{Game.ShipErgolsPerSol:0.#} kg per sol, even at night." : $"Le vaisseau a redémarré son usine d'ergols (réacteur Sabatier) : +{Game.ShipErgolsPerSol:0.#} kg par sol, même la nuit."), new Color(1f, 0.8f, 0.5f));
            }
            if (d.suitOnline) Game.I.AddErgols(Game.ShipErgolsPerSol / SolLength * dt);

            // ------------------------------------------------ day / night
            // the night goes by faster: about 2.5x the day's pace once the sun is well down
            float elevNow = Mathf.Sin((d.dayTime - 0.25f) * Mathf.PI * 2f) * 62f;
            float pace = Mathf.Lerp(2.5f, 1f, Mathf.InverseLerp(-8f, 0f, elevNow));
            d.dayTime += dt * pace / SolLength;
            if (d.dayTime >= 1f)
            {
                d.dayTime -= 1f;
                d.sol++;
                Game.I.ShowBanner($"SOL {d.sol}", (L.En ? "A new day rises over Mars." : "Un nouveau jour se lève sur Mars."), UI.Orange);
            }
            float elev = Mathf.Sin((d.dayTime - 0.25f) * Mathf.PI * 2f) * 62f;
            sun.transform.rotation = Quaternion.Euler(Mathf.Max(elev, -10f), d.dayTime * 360f + 120f, 0f);
            Daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-6f, 12f, elev));
            moon.transform.rotation = Quaternion.Euler(40f, d.dayTime * 360f - 60f, 0f);
            moon.intensity = (1f - Daylight) * 0.22f;
            headlamp.intensity = ShipInterior.I && ShipInterior.I.Inside ? 0f : Mathf.Clamp01(1f - Daylight + Storm * 0.8f) * 4f;

            UpdateStorm(dt);
            UpdateMeteors(dt);
            UpdateSignal(dt);
            UpdateClouds(dt);

            Status = StatusText();
        }

        // ------------------------------------------------------- storms

        void UpdateStorm(float dt)
        {
            stormTimer -= dt;
            float target = 0f;
            switch (storm)
            {
                case StormState.Calm:
                    if (stormTimer <= 0f && Busy(ref stormTimer, ref forcedStorm)) break;
                    if (stormTimer <= 0f)
                    {
                        storm = StormState.Warning;
                        stormTimer = StormWarning;
                        lastMajor = Time.time;
                        float a = Random.Range(0f, 360f);
                        stormDir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                        stormPeak = Mathf.Lerp(0.8f, 0.3f, Game.I.TerraformIndex) * Random.Range(0.7f, 1f);
                        Sfx.Play(Sfx.Alarm, 0.55f, 0f);
                        Game.I.ShowBanner((L.En ? "DUST STORM INCOMING" : "TEMPÊTE DE POUSSIÈRE EN APPROCHE"), (L.En ? "It will drain your suit very fast! Get into the lander and shut the hatch (panel by the door). Afterwards, it unearths treasures." : "Elle videra ta combinaison très vite ! Rentre dans le vaisseau et ferme le sas (panneau près de la porte). Après, elle déterre des trésors."), UI.Red);
                    }
                    break;
                case StormState.Warning:
                    if (stormTimer <= 0f)
                    {
                        storm = StormState.Active;
                        stormLength = stormTimer = Random.Range(35f, 55f);        // short: not stuck in the lander for long
                    }
                    break;
                case StormState.Active:
                    float k = 1f - stormTimer / stormLength;
                    target = stormPeak * Mathf.Clamp01(Mathf.Min(k * 5f, (1f - k) * 4f));
                    if (stormTimer <= 0f)
                    {
                        storm = StormState.Calm;
                        stormTimer = Random.Range(2200f, 3400f);                  // rare: one every three or four sols
                        int n = Random.Range(3, 6);
                        DigSiteSpawner.I.SpawnBonus(n, player.position, 150f);
                        Game.I.ShowBanner((L.En ? "THE STORM IS DYING DOWN" : "LA TEMPÊTE SE CALME"), (L.En ? $"The wind has stirred the regolith: new treasures are showing, sweep the scanner. Remember to dust off your machines!" : $"Le vent a remué le régolithe : de nouveaux trésors affleurent, passe le scanner. Pense à dépoussiérer tes machines !"), UI.Gold);
                    }
                    break;
            }
            Storm = Mathf.MoveTowards(Storm, target, dt * 0.15f);
            StormWind = stormDir * (Storm * 9f);

            var em = stormFx.emission;
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            em.rateOverTime = inside ? 0f : Storm * 900f;
            var vel = stormFx.velocityOverLifetime;
            vel.x = StormWind.x * 3f; vel.y = 0.5f; vel.z = StormWind.z * 3f;
            windLoop.volume = Mathf.Lerp(windLoop.volume, Storm * (inside ? 0.15f : 0.7f) + (storm == StormState.Warning ? 0.08f : 0f), dt * 2f);
            if (Storm > 0.3f && Random.value < dt * Storm) CameraFx.I?.Shake(0.05f * Storm, 0.4f);
        }

        // ------------------------------------------------------ meteors

        void UpdateMeteors(float dt)
        {
            meteorTimer -= dt;
            if (meteorEnd < 0f && meteorTimer <= 0f && Busy(ref meteorTimer, ref forcedMeteors)) return;
            if (meteorEnd < 0f && meteorTimer <= 0f)
            {
                lastMajor = Time.time;
                meteorEnd = Time.time + Random.Range(18f, 28f);
                nextMeteor = Time.time + 2f;
                Game.I.ShowBanner((L.En ? "METEOR SHOWER" : "PLUIE DE MÉTÉORITES"), (L.En ? "Fragments are crashing around you: the impact points hold rare meteorites!" : "Des fragments s'écrasent autour de toi : les points d'impact contiennent des météorites rares !"), new Color(1f, 0.55f, 0.3f));
            }
            if (meteorEnd > 0f)
            {
                if (Time.time > meteorEnd)
                {
                    meteorEnd = -1f;
                    meteorTimer = Random.Range(1300f, 2200f);
                }
                else if (Time.time > nextMeteor)
                {
                    nextMeteor = Time.time + Random.Range(1.2f, 3.5f);
                    Vector2 off = Random.insideUnitCircle.normalized * Random.Range(40f, 320f);
                    var b = World.I.Builder;
                    float x = Mathf.Clamp(player.position.x + off.x, 40f, WorldBuilder.Size - 40f);
                    float z = Mathf.Clamp(player.position.z + off.y, 40f, WorldBuilder.Size - 40f);
                    Meteor.Launch(b.Ground(x, z), Random.value < 0.4f);
                }
            }
        }

        // ------------------------------------------------- ancient signal

        void UpdateSignal(float dt)
        {
            if (Signal) return;
            signalTimer -= dt;
            if (signalTimer > 0f) return;
            signalTimer = Random.Range(300f, 560f);
            if (!World.I.Builder.RandomSitePosition(player.position, out var p)) return;
            if (Vector3.Distance(p, player.position) < 120f)
            {
                Vector3 dir = (p - player.position); dir.y = 0f;
                dir = dir.sqrMagnitude < 1f ? Vector3.forward : dir.normalized;
                var q = player.position + dir * Random.Range(150f, 300f);
                q.x = Mathf.Clamp(q.x, 60f, WorldBuilder.Size - 60f);
                q.z = Mathf.Clamp(q.z, 60f, WorldBuilder.Size - 60f);
                p = World.I.Builder.Ground(q.x, q.z);
            }
            Signal = DigSiteSpawner.I.SpawnAt(p, GameDB.RandomDigCategory(), true);
            Game.I.ShowBanner((L.En ? "ANCIENT SIGNAL DETECTED" : "SIGNAL ANCIEN DÉTECTÉ"), (L.En ? "It shows on your compass and your map: a golden glow on the ground marks the spot. An epic or legendary treasure awaits you." : "Il apparaît sur ta boussole et ta carte : une lueur dorée au sol marque l'endroit. Un trésor épique ou légendaire t'attend."), UI.Gold);
            Sfx.Play(Sfx.Sonar, 0.8f, 0f);
        }

        float cloudTimer = 150f;

        void UpdateClouds(float dt)
        {
            cloudTimer -= dt;
            if (cloudTimer > 0f) return;
            if (Busy(ref cloudTimer, ref forcedCloud)) return;
            cloudTimer = Random.Range(200f, 380f);
            if (GasCloud.All.Count >= 2) return;
            bool co = Random.value < 0.6f;
            Vector2 off = Random.insideUnitCircle.normalized * Random.Range(70f, 160f);
            var p = World.I.Builder.Ground(Mathf.Clamp(player.position.x + off.x, 80f, WorldBuilder.Size - 80f),
                                           Mathf.Clamp(player.position.z + off.y, 80f, WorldBuilder.Size - 80f));
            var c = GasCloud.Spawn(p + Vector3.up * 5f, co);
            lastMajor = Time.time;
            Game.I.ShowBanner(co ? (L.En ? "CARBON MONOXIDE CLOUD" : "NUAGE DE MONOXYDE DE CARBONE") : (L.En ? "CO₂ POCKET OUTGASSED" : "POCHE DE CO₂ DÉGAZÉE"),
                (co ? (L.En ? "It destroys the oxygen you produce!" : "Il détruit l'oxygène que tu produis !") : (L.En ? "It releases CO₂ into the atmosphere!" : "Elle relâche du CO₂ dans l'atmosphère !")) + (L.En ? " Bring out the atmospheric vacuum (key 3)." : " Sors l'aspirateur atmosphérique (touche 3)."), new Color(0.7f, 1f, 0.5f));
        }

        public void ForceCloud() { cloudTimer = 0f; forcedCloud = true; }
        public void ForceStorm() { if (storm == StormState.Calm) { stormTimer = 0f; forcedStorm = true; } }
        public void ForceMeteors() { if (meteorEnd < 0f) { meteorTimer = 0f; forcedMeteors = true; } }

        // ------------------------------------------------- one big event at a time

        /// Warning before a storm hits (s): enough to walk back to the lander from the near surroundings.
        public const float StormWarning = 35f;
        /// Calm kept between two big events (storm, meteor shower, gas cloud), so they never pile up on screen.
        const float MajorGap = 60f;
        float lastMajor = -1000f;
        bool forcedStorm, forcedMeteors, forcedCloud;

        bool MajorRunning => storm != StormState.Calm || meteorEnd > 0f || Time.time - lastMajor < MajorGap;

        /// True (and the timer pushed back) when another big event is under way; forced events (debug) always go.
        bool Busy(ref float timer, ref bool forced)
        {
            if (forced) { forced = false; return false; }
            if (!MajorRunning) return false;
            timer = Random.Range(40f, 90f);
            return true;
        }
        public void ForceSignal() { if (!Signal) signalTimer = 0f; }

        string StatusText()
        {
            var d = Game.I.Data;
            int minutes = Mathf.FloorToInt(d.dayTime * 24f * 60f);
            string clock = $"Sol {d.sol} · {minutes / 60:00}:{minutes % 60:00}";
            if (storm == StormState.Warning) return (L.En ? $"{clock}   ·   {UI.Col($"STORM IN {Mathf.CeilToInt(stormTimer)} s", UI.Red)}" : $"{clock}   ·   {UI.Col($"TEMPÊTE DANS {Mathf.CeilToInt(stormTimer)} s", UI.Red)}");
            if (storm == StormState.Active) return $"{clock}   ·   {UI.Col(L.T("TEMPÊTE DE POUSSIÈRE", "DUST STORM"), UI.Red)}";
            if (meteorEnd > 0f) return $"{clock}   ·   {UI.Col(L.T("PLUIE DE MÉTÉORITES", "METEOR SHOWER"), UI.Orange)}";
            return clock + (Daylight < 0.3f ? "   ·   nuit" : "");
        }
    }

    /// A falling meteor: streak, impact flash, shockwave; sometimes leaves a meteorite dig site.
    public class Meteor : MonoBehaviour
    {
        public static void Launch(Vector3 target, bool leavesSite)
        {
            var go = new GameObject("Meteor");
            var m = go.AddComponent<Meteor>();
            m.StartCoroutine(m.Fall(target, leavesSite));
        }

        IEnumerator Fall(Vector3 target, bool leavesSite)
        {
            Vector3 dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 start = target - dir * 380f + Vector3.up * 520f;
            transform.position = start;

            var head = Art.Prim(PrimitiveType.Sphere, "Head", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one * 2.4f);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Color", new Color(6f, 3f, 1.2f));
            head.GetComponent<Renderer>().SetPropertyBlock(mpb);
            var rock = ModelLibrary.Spawn("fx_meteor", transform);
            if (rock) rock.localPosition = Vector3.down * 1f;
            var trail = Art.Particles("Trail", transform, Vector3.zero, new Color(1f, 0.6f, 0.3f, 0.7f), 120f, 3f, 0.5f, 1.6f, 0f);
            Art.NoShadows(gameObject);

            const float speed = 230f;
            float dist = Vector3.Distance(start, target);
            for (float t = 0f; t < dist / speed; t += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, target, t * speed / dist);
                yield return null;
            }
            transform.position = target;
            Destroy(head);
            if (rock) Destroy(rock.gameObject);
            var em = trail.emission; em.rateOverTime = 0f;

            // impact
            var flash = Art.Prim(PrimitiveType.Sphere, "Flash", transform, Art.A.glowMaterial, Vector3.up, Vector3.one * 4f);
            var l = new GameObject("ImpactLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = Vector3.up * 3f;
            l.type = LightType.Point; l.color = new Color(1f, 0.6f, 0.3f); l.range = 60f;
            var dust = Art.Particles("Impact", transform, Vector3.up * 0.5f, new Color(0.7f, 0.45f, 0.3f, 0.8f), 0f, 3f, 12f, 3.5f, 0.06f);
            var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 1.5f;
            dust.Emit(120);

            var player = EventDirector.I.player;
            float pd = Vector3.Distance(player.position, target);
            Sfx.Play(pd < 120f ? Sfx.Boom : Sfx.Thud, Mathf.Clamp01(1.2f - pd / 350f), 0.2f);
            if (pd < 160f) CameraFx.I?.Shake(Mathf.Lerp(1f, 0.1f, pd / 160f), 1.2f);
            if (leavesSite) DigSiteSpawner.I.SpawnAt(target, TreasureCategory.Meteorite, false);

            var fmpb = new MaterialPropertyBlock();
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = t / 1.5f;
                flash.transform.localScale = Vector3.one * Mathf.Lerp(4f, 26f, k);
                fmpb.SetColor("_Color", new Color(8f, 4f, 1.5f) * (1f - k) * (1f - k));
                flash.GetComponent<Renderer>().SetPropertyBlock(fmpb);
                l.intensity = (1f - k) * 25f;
                yield return null;
            }
            Destroy(flash);
            Destroy(l.gameObject);
            yield return new WaitForSeconds(4f);
            Destroy(gameObject);
        }
    }
}
