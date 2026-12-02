using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// A machine ordered from Earth: the capsule (size picked from the machine's size) comes in from orbit on a
    /// slanted line behind its glowing heat shield, drops the shield, brakes on its retro-rockets, lands on its
    /// legs in a ring of dust, opens its petals like a flower and the machine unfolds out of it. The empty
    /// capsule then settles into the regolith and disappears.
    public class CapsuleDrop : MonoBehaviour
    {
        ItemDef def;
        Vector3 target;
        float yaw;
        static readonly Dictionary<string, int> sizes = new Dictionary<string, int>();
        static readonly Dictionary<string, int> inFlight = new Dictionary<string, int>();

        /// Orders paid and not landed yet: they are kept in the save's stock until touchdown, so quitting during
        /// the descent loses nothing (the order can be sent again, already paid).
        public static int InFlight(string id) => inFlight.TryGetValue(id, out int n) ? n : 0;
        public static int Prepaid(string id) => Mathf.Max(0, Game.I.Stock(id) - InFlight(id));

        /// Capsules on their way down (and empty ones still standing): their landing spots are taken.
        static readonly List<CapsuleDrop> all = new List<CapsuleDrop>();
        public static int Approaching { get { int n = 0; foreach (var c in all) if (c && !c.landed) n++; return n; } }
        bool landed;

        /// Whether a capsule needing `room` metres could land at `p` without touching one already coming.
        public static bool SpotFree(Vector3 p, float room)
        {
            foreach (var c in all)
            {
                if (!c) continue;
                float other = Toy.Capsules[SizeFor(c.def)].R * 1.5f;
                if (Vector3.Distance(p.Flat(), c.target.Flat()) < room + other) return false;
            }
            return true;
        }

        void OnDestroy()
        {
            all.Remove(this);
            // gone before touchdown (game left mid-flight): the order stays paid, in the save's stock
            if (!landed && def != null) inFlight[def.id] = Mathf.Max(0, InFlight(def.id) - 1);
        }

        /// Capsule size (index into Toy.Capsules) for a machine, from its footprint and height.
        public static int SizeFor(ItemDef d)
        {
            if (d == null) return 0;
            if (sizes.TryGetValue(d.id, out int v)) return v;
            var go = Machine.BuildModel(d, null, out _, out _);
            go.transform.position = new Vector3(0f, -6000f, 0f);
            bool any = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (Thumbs.IsFx(r)) continue;          // not the mirror's sunbeam
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            float fr = Mathf.Max(b.extents.x, b.extents.z), h = b.max.y - go.transform.position.y;
            go.SetActive(false);
            Destroy(go);
            v = Toy.Capsules.Length - 1;
            for (int i = 0; i < Toy.Capsules.Length; i++)
                if (fr <= Toy.Capsules[i].maxR && h <= Toy.Capsules[i].maxH) { v = i; break; }
            sizes[d.id] = v;
            return v;
        }

        public static void Launch(ItemDef def, Vector3 pos, float yaw)
        {
            var go = new GameObject("Capsule_" + def.id);
            inFlight[def.id] = InFlight(def.id) + 1;
            var c = go.AddComponent<CapsuleDrop>();
            c.def = def;
            c.target = pos;
            c.yaw = yaw;
            all.Add(c);
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        IEnumerator Start()
        {
            int v = SizeFor(def);
            var spec = Toy.Capsules[v];
            var parts = Toy.Capsule(v, transform);
            float R = spec.R;
            var upright = Machine.OnGround(target, yaw, Mathf.Max(1.3f, R * 0.8f));      // it lands on its legs, on the slope

            // ---- entry: a long slanted fall, heat shield first, glowing
            Vector3 side = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 entry = target + side * 140f + Vector3.up * 460f;
            float brakeH = 30f + R * 9f;
            Vector3 brake = target + Vector3.up * brakeH;
            var heat = Art.Prim(PrimitiveType.Sphere, "Plasma", transform, Art.A.glowMaterial, Vector3.up * (-R * 0.1f), new Vector3(R * 2.4f, R * 0.9f, R * 2.4f));
            Art.NoShadows(heat);
            var trail = Art.Particles("Trail", transform, Vector3.zero, new Color(1f, 0.6f, 0.3f, 0.6f), 70f, R * 1.1f, 0.5f, 2.2f, 0f);
            Sfx.Play(Sfx.Whoosh, 0.7f, 0.05f);
            Vector3 dir = (brake - entry).normalized;
            Quaternion tilt = Quaternion.FromToRotation(Vector3.down, dir) * upright;
            const float entryTime = 3.6f;
            for (float t = 0f; t < entryTime; t += Time.deltaTime)
            {
                float k = t / entryTime;
                transform.position = Vector3.Lerp(entry, brake, k * (2f - k));
                transform.rotation = Quaternion.Slerp(tilt, upright, Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f));
                heat.transform.localScale = new Vector3(R * 2.4f, R * 0.9f, R * 2.4f) * Mathf.Lerp(1.1f, 0.2f, k);
                yield return null;
            }
            transform.SetPositionAndRotation(brake, upright);
            Destroy(heat);
            var tem = trail.emission; tem.rateOverTime = 0f;
            Destroy(trail.gameObject, 3f);

            // ---- the heat shield drops away, the retro-rockets light up
            parts.shield.SetParent(null, true);
            parts.shield.gameObject.AddComponent<Falling>().vel = Vector3.down * 6f + Random.insideUnitSphere * 2f;
            Sfx.Play(Sfx.Clink, 0.5f, 0.1f);
            var flames = new List<ParticleSystem>();
            foreach (var n in parts.nozzles)
            {
                var f = Art.Particles("Retro", transform, n, new Color(1f, 0.62f, 0.3f, 0.95f), 90f, R * 0.22f, 9f, 0.28f, 0f);
                f.transform.localRotation = Quaternion.LookRotation((Vector3.down * 3f + new Vector3(n.x, 0f, n.z).normalized).normalized);
                flames.Add(f);
            }
            // the roar has its own object on the capsule (NOT Sfx.Loop, whose source lives on the game camera)
            var roar = Sfx.Loop3D(Sfx.JetLoop, transform, 0.9f);
            if (roar) roar.pitch = 0.7f;
            const float brakeTime = 3f;
            for (float t = 0f; t < brakeTime; t += Time.deltaTime)
            {
                float k = t / brakeTime;
                float h = brakeH * (1f - k) * (1f - k);
                transform.position = target + Vector3.up * h;
                if (h < 8f && Random.value < Time.deltaTime * 30f)
                    Juice.Dust(target + Random.insideUnitSphere.Flat() * R * 1.8f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 2, 3f, 1.5f);
                yield return null;
            }
            transform.position = target;
            foreach (var f in flames) { var em = f.emission; em.rateOverTime = 0f; Destroy(f.gameObject, 1f); }
            if (roar) Destroy(roar.gameObject);

            // ---- touchdown
            Juice.Dust(target + Vector3.up * 0.3f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.7f), 18 + v * 8, 3.5f, 1f + v * 0.5f);
            Sfx.Play(Sfx.Thud, 0.9f);
            var player = ToolBelt.I ? ToolBelt.I.transform.position : target;
            if (!DeployView.Active && CameraFx.I) CameraFx.I.Shake(Mathf.Lerp(0.35f, 0.04f, Vector3.Distance(player, target) / 60f), 0.4f);
            landed = true;
            inFlight[def.id] = Mathf.Max(0, InFlight(def.id) - 1);
            SaveData.Add(Game.I.Data.stock, def.id, -1);
            GameObject m;
            if (def.id == LunarRover.Id) m = LunarRover.Deliver(target, yaw).gameObject;      // the rover is a vehicle, not a machine
            else
            {
                var rec = new PlacedMachine { id = def.id, pos = target, yaw = yaw };
                Game.I.RegisterMachine(rec);
                m = Machine.Spawn(rec, World.I.MachinesRoot).gameObject;
            }
            m.SetActive(false);
            yield return new WaitForSeconds(0.7f);

            // ---- the petals open, the machine unfolds out of the capsule
            Sfx.Play(Sfx.Hiss, 0.6f, 0.1f);
            Juice.Puff(target + Vector3.up * spec.H * 0.6f, Vector3.up, new Color(1f, 1f, 1f, 0.5f), 10, 2f);
            m.SetActive(true);
            m.transform.localScale = new Vector3(0.8f, 0.05f, 0.8f);
            const float openTime = 1.6f, openAngle = 96f;
            for (float t = 0f; t < openTime + 0.9f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / openTime);
                float ang = openAngle * (1f - (1f - k) * (1f - k) * (1f - k));
                for (int i = 0; i < parts.petals.Length; i++)
                    parts.petals[i].localRotation = parts.petalYaw[i] * Quaternion.Euler(ang, 0f, 0f);
                float g = EaseOutBack((t - 0.35f) / 1.3f);
                m.transform.localScale = new Vector3(Mathf.Lerp(0.8f, 1f, g), Mathf.Max(0.05f, g), Mathf.Lerp(0.8f, 1f, g));
                yield return null;
            }
            m.transform.localScale = Vector3.one;
            Sfx.Play(Sfx.Thud, 0.35f, 0.15f);
            Game.I.Notify((L.En ? $"{def.name} deployed" : $"{def.name} déployé"), UI.Green);

            // ---- the empty capsule settles into the ground and is gone
            yield return new WaitForSeconds(7f);
            Vector3 p0 = transform.position;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                transform.position = p0 - Vector3.up * (spec.H * 0.5f) * (t / 3f) * (t / 3f);
                if (Random.value < Time.deltaTime * 8f)
                    Juice.Dust(target + Random.insideUnitSphere.Flat() * R * 1.6f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.5f), 2, 1f);
                yield return null;
            }
            Destroy(gameObject);
        }

        /// The dropped heat shield: falls, tumbles, digs into the ground, vanishes.
        class Falling : MonoBehaviour
        {
            public Vector3 vel;
            Vector3 spin;
            float life;

            void Start() => spin = Random.insideUnitSphere * 90f;

            void Update()
            {
                life += Time.deltaTime;
                vel += Vector3.down * 3.71f * Time.deltaTime;
                transform.position += vel * Time.deltaTime;
                transform.Rotate(spin * Time.deltaTime, Space.World);
                var g = World.I.Builder.Ground(transform.position.x, transform.position.z);
                if (transform.position.y < g.y - 0.5f || life > 12f)
                {
                    if (life <= 12f) Juice.Dust(g + Vector3.up * 0.3f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.7f), 8, 2f);
                    Destroy(gameObject);
                }
            }
        }
    }

    static class VecExt
    {
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
