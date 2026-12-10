using System;
using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// UN supply capsule: falls from orbit near the lander, then delivers the order.
    public class DropPod : MonoBehaviour
    {
        Action onLanded;

        public static void Launch(Action delivered)
        {
            var w = World.I;
            Vector2 off = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(14f, 22f);
            Vector3 target = w.Builder.Ground(w.Builder.ShipPos.x + off.x, w.Builder.ShipPos.z + off.y);
            var go = new GameObject("DropPod");
            go.transform.position = target + new Vector3(60f, 380f, 40f);
            var pod = go.AddComponent<DropPod>();
            pod.onLanded = delivered;
            pod.StartCoroutine(pod.Fall(target));
        }

        IEnumerator Fall(Vector3 target)
        {
            var shell = Art.Lit(new Color(0.9f, 0.9f, 0.92f), 0.5f, 0.3f);
            var blue = Art.Lit(new Color(0.25f, 0.5f, 0.9f), 0.4f);
            if (!ModelLibrary.Spawn("ship_droppod", transform))
            {
                Art.Prim(PrimitiveType.Capsule, "Body", transform, shell, Vector3.up * 1.2f, new Vector3(1.4f, 1.2f, 1.4f));
                Art.Prim(PrimitiveType.Cylinder, "UNBand", transform, blue, Vector3.up * 1.3f, new Vector3(1.45f, 0.2f, 1.45f));
            }
            var fire = Art.Prim(PrimitiveType.Sphere, "Heat", transform, Art.A.glowMaterial, Vector3.zero, new Vector3(1.6f, 2.4f, 1.6f));
            var trail = Art.Particles("Trail", transform, Vector3.zero, new Color(1f, 0.6f, 0.3f, 0.6f), 60f, 1.2f, 0.5f, 2.5f, 0f);
            Sfx.Play(Sfx.Whoosh, 0.6f);

            Vector3 start = transform.position;
            const float dur = 4f;
            for (float t = 0f; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                transform.position = Vector3.Lerp(start, target, k * k * (2f - k));
                fire.transform.localScale = new Vector3(1.6f, 2.4f, 1.6f) * (1f - k * 0.6f);
                yield return null;
            }
            transform.position = target;
            Destroy(fire);
            var em = trail.emission; em.rateOverTime = 0f;

            var dust = Art.Particles("Impact", transform, Vector3.up * 0.3f, new Color(0.75f, 0.48f, 0.32f, 0.7f), 0f, 1.6f, 6f, 2.5f, 0.05f);
            var sh = dust.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 1f;
            dust.Emit(80);
            Sfx.Play(Sfx.Thud, 0.9f);
            CameraFx.I?.Shake(0.4f, 0.5f);
            onLanded?.Invoke();

            yield return new WaitForSeconds(6f);
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                transform.position = target - Vector3.up * t * 3f;
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// Thermonuclear warhead on a polar cap: horizon flash, mushroom, shockwave, greenhouse.
    public class NukeSequence : MonoBehaviour
    {
        public static bool Running { get; private set; }
        public static float Countdown { get; private set; }

        public static void Launch(bool north)
        {
            var go = new GameObject("NukeSequence");
            go.AddComponent<NukeSequence>().StartCoroutine(go.GetComponent<NukeSequence>().Run(north));
        }

        IEnumerator Run(bool north)
        {
            Running = true;
            string pole = north ? (L.En ? "North" : "Nord") : (L.En ? "South" : "Sud");
            Game.I.ShowBanner((L.En ? "WARHEAD LAUNCHED" : "OGIVE LANCÉE"), (L.En ? $"Impact on the {pole} Pole cap in 10 seconds. Look {(north ? "north" : "south")}!" : $"Impact sur la calotte du pôle {pole} dans 10 secondes. Regarde vers le {(north ? "nord" : "sud")} !"), UI.Red);
            Vector3 dir = north ? Vector3.forward : Vector3.back;
            Vector3 ground = Vector3.zero;
            bool diving = false;
            for (Countdown = 10f; Countdown > 0f; Countdown -= Time.deltaTime)
            {
                // the last six seconds: the warhead dives out of the sky towards the pole, burning, trailing smoke
                if (!diving && Countdown <= 6f)
                {
                    diving = true;
                    ground = Target(dir);
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    Blast.Dive(ground + Vector3.up * 2600f + dir * 700f + side * 500f, ground, Countdown);
                }
                yield return null;
            }
            Countdown = 0f;
            if (!diving) ground = Target(dir);

            // the blast: the flash, the fireball, the mushroom cloud; the blast wave reaches the base 7,5 s later
            Blast.Far(ground, Blast.Kind.Nuke, 7.5f);
            yield return new WaitForSeconds(14f);

            Game.I.ShowBanner((L.En ? $"{pole} Pole cap vaporised" : $"Calotte du pôle {pole} vaporisée"),
                (L.En ? "The cap's ice and nitrates cracked open: water vapour, O₂ and N₂ pour into the air." : "La glace et les nitrates de la calotte craquent : vapeur d'eau, O₂ et N₂ se déversent dans l'air."), UI.Orange);

            // Release the cap over 25 seconds.
            const float release = 25f;
            for (float t = 0f; t < release; t += Time.deltaTime)
            {
                float d = Time.deltaTime / release;
                Game.I.Apply(MachineEffect.AddO2, 90f * d);
                Game.I.Apply(MachineEffect.AddN2, 180f * d);
                Game.I.AddAtmosphere(0f, 45f * d, 0f);
                yield return null;
            }
            Running = false;
            Game.I.Save();
            Destroy(gameObject);
        }

        /// Where the warhead strikes: the cap, out on the horizon in that direction (as seen from the player).
        static Vector3 Target(Vector3 dir)
        {
            Vector3 cam = Camera.main ? Camera.main.transform.position : World.I.Builder.ShipPos;
            return new Vector3(cam.x, World.I.Builder.ShipPos.y - 20f, cam.z) + dir * 2600f;
        }
    }

    /// Ammonia-rich comet steered onto Mars by the UN: it streaks across the sky, hits beyond the horizon
    /// and releases a large amount of nitrogen (plus vapour and a little heat).
    /// (also the smaller ammonia-ice asteroids from the Kuiper belt: less nitrogen, cheaper, sent more often)
    public class CometSequence : MonoBehaviour
    {
        bool asteroid;

        public static void Launch(bool asteroid = false)
        {
            var go = new GameObject(asteroid ? "AsteroidSequence" : "CometSequence");
            var c = go.AddComponent<CometSequence>();
            c.asteroid = asteroid;
            c.StartCoroutine(c.Run());
        }

        IEnumerator Run()
        {
            float yaw = UnityEngine.Random.Range(0f, 360f);
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            string[] names = { (L.En ? "north" : "le nord"), (L.En ? "north-east" : "le nord-est"), (L.En ? "east" : "l'est"), (L.En ? "south-east" : "le sud-est"), (L.En ? "south" : "le sud"), (L.En ? "south-west" : "le sud-ouest"), (L.En ? "west" : "l'ouest"), (L.En ? "north-west" : "le nord-ouest") };
            string where = names[Mathf.RoundToInt(yaw / 45f) % 8];
            float k0 = asteroid ? 0.5f : 1f;                    // the asteroid: a smaller, whiter, dimmer streak
            Game.I.ShowBanner(asteroid ? (L.En ? "ASTEROID INCOMING" : "ASTÉROÏDE EN APPROCHE") : (L.En ? "COMET INCOMING" : "COMÈTE EN APPROCHE"),
                asteroid ? (L.En ? $"A block of ammonia ice from the Kuiper belt is about to fall. Look {where}!" : $"Un bloc de glace d'ammoniac de la ceinture de Kuiper va tomber. Regarde vers {where} !")
                         : (L.En ? $"An ammonia comet is about to cross the sky. Look {where}!" : $"Une comète d'ammoniac va traverser le ciel. Regarde vers {where} !"), UI.Blue);
            yield return new WaitForSeconds(4f);

            Vector3 cam = Camera.main ? Camera.main.transform.position : World.I.Builder.ShipPos;
            Vector3 impact = new Vector3(cam.x, World.I.Builder.ShipPos.y - 30f, cam.z) + dir * 2300f;
            Vector3 start = impact + Vector3.up * 1700f - side * 1900f + dir * 500f;

            var head = Art.Prim(PrimitiveType.Sphere, "CometHead", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one * 34f * k0);
            var coma = Art.Prim(PrimitiveType.Sphere, "Coma", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one * 90f * k0);
            var tail = Art.Prim(PrimitiveType.Cylinder, "Tail", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one);
            var tail2 = Art.Prim(PrimitiveType.Cylinder, "IonTail", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one);
            var trail = Art.Particles("Trail", transform, Vector3.zero, new Color(0.7f, 0.9f, 1f, 0.5f), 35f, 45f, 4f, 5f, 0f);
            var tm = trail.main; tm.maxParticles = 250;
            // the smoke it leaves hanging in the sky: steam and dust boiled off the ice
            float lit = 0.3f + 0.7f * (EventDirector.I ? EventDirector.I.Daylight : 1f);
            var smoke = Blast.Trail(transform, 70f * k0, asteroid ? new Color(0.6f * lit, 0.54f * lit, 0.5f * lit, 0.75f) : new Color(0.82f * lit, 0.86f * lit, 0.9f * lit, 0.7f), 40f, false);
            Art.NoShadows(gameObject);
            var mpb = new MaterialPropertyBlock();
            void Tint(GameObject g, Color c) { mpb.SetColor("_Color", c); g.GetComponent<Renderer>().SetPropertyBlock(mpb); }
            Tint(head, asteroid ? new Color(9f, 9f, 9f) : new Color(6f, 8f, 10f));
            Tint(coma, asteroid ? new Color(0.8f, 0.85f, 0.9f) : new Color(0.5f, 0.9f, 1.4f));
            Tint(tail, asteroid ? new Color(0.5f, 0.55f, 0.6f) : new Color(0.35f, 0.6f, 0.9f));
            Tint(tail2, asteroid ? new Color(0.3f, 0.35f, 0.45f) : new Color(0.2f, 0.45f, 1.2f));
            Sfx.Play(Sfx.Whoosh, 0.8f, 0f);

            const float fly = 9f;
            for (float t = 0f; t < fly; t += Time.deltaTime)
            {
                float k = t / fly;
                Vector3 p = Vector3.Lerp(start, impact, k * k * 0.6f + k * 0.4f);
                Vector3 vel = (impact - start).normalized;
                transform.position = p;
                trail.transform.position = p;
                float len = Mathf.Lerp(500f, 900f, k);
                tail.transform.position = p - vel * len * 0.5f;
                tail.transform.up = -vel;
                tail.transform.localScale = new Vector3(55f * k0, len * 0.5f * k0, 55f * k0);
                Vector3 ion = (-vel + Vector3.up * 0.25f).normalized;
                tail2.transform.position = p + ion * len * 0.6f;
                tail2.transform.up = ion;
                tail2.transform.localScale = new Vector3(18f * k0, len * 0.6f * k0, 18f * k0);
                head.transform.localPosition = coma.transform.localPosition = Vector3.zero;
                if (Mathf.Repeat(t, 2.2f) < Time.deltaTime) Sfx.Play(Sfx.Whoosh, 0.35f, 0.2f);
                yield return null;
            }

            Destroy(head); Destroy(coma); Destroy(tail); Destroy(tail2);
            var em = trail.emission; em.rateOverTime = 0f;
            var sem = smoke.emission; sem.enabled = false;
            // the impact: flash, fireball, ejecta, a towering plume of steam and dust; the blast wave 3,5 s later
            Blast.Far(impact, asteroid ? Blast.Kind.Asteroid : Blast.Kind.Comet, 3.5f);
            yield return new WaitForSeconds(7f);
            Game.I.ShowBanner(asteroid ? (L.En ? "ASTEROID IMPACT" : "IMPACT DE L'ASTÉROÏDE") : (L.En ? "COMET IMPACT" : "IMPACT DE LA COMÈTE"),
                asteroid ? (L.En ? "The ammonia ice melts and breaks down: nitrogen joins the atmosphere." : "La glace d'ammoniac fond et se décompose : de l'azote rejoint l'atmosphère.") : (L.En ? "The ammonia breaks down: tons of nitrogen join the atmosphere." : "L'ammoniac se décompose : des tonnes d'azote rejoignent l'atmosphère."), UI.Blue);
            Sfx.Play(Sfx.Fanfare, 0.6f);

            const float release = 20f;
            float n2 = asteroid ? 100f : 300f, vapour = asteroid ? 8f : 25f;
            for (float t = 0f; t < release; t += Time.deltaTime)
            {
                float d = Time.deltaTime / release;
                Game.I.Data.n2 += n2 * d;
                Game.I.AddAtmosphere(0f, 0f, (asteroid ? 0.8f : 2f) * d);
                Game.I.AddVapour(vapour * d);       // like the machines' steam: in the cold most of it freezes out as frost
                yield return null;
            }
            Game.I.Save();
            Destroy(gameObject, 6f);
        }
    }
}
