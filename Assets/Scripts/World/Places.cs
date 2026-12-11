using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    public enum PlaceKind { Ship, Canyon, Geysers, Glacier, Lake, Wreck }

    /// A named point of interest: shown on the compass and the map once discovered.
    public class Place
    {
        public string id, name, blurb;
        public PlaceKind kind;
        public Vector3 pos;
        public List<Vector3> extra = new List<Vector3>();   // more points (e.g. along the canyon) that also count for discovery
        public float radius = 35f;

        public bool Discovered => kind == PlaceKind.Ship || (Game.I && Game.I.Data.places.Contains(id));
        public Color Color => kind switch
        {
            PlaceKind.Ship => UI.Orange,
            PlaceKind.Wreck => new Color(0.85f, 0.85f, 0.85f),
            PlaceKind.Glacier or PlaceKind.Lake => UI.Blue,
            _ => UI.Gold,
        };
        public string Icon => kind switch
        {
            PlaceKind.Ship => "◆",
            PlaceKind.Wreck => "✕",
            _ => "●",
        };

        public float Distance(Vector3 p)
        {
            float d = Flat(pos - p).magnitude;
            foreach (var e in extra) d = Mathf.Min(d, Flat(e - p).magnitude);
            return d;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }

    /// Builds the landmarks and discovers them when the player gets close.
    public class Places : MonoBehaviour
    {
        public static readonly List<Place> All = new List<Place>();
        public static Place Find(string id) => All.Find(p => p.id == id);
        public static IEnumerable<Place> OfKind(PlaceKind k) { foreach (var p in All) if (p.kind == k) yield return p; }

        public Transform player;
        float tick;

        // fixed landmark locations (relative to the map centre), also used by the terrain generator (the old sanctuary's
        // plaza stays flat: the terrain of the saves does not change)
        public static readonly Vector2 SanctuaryOff = new Vector2(45f, 290f);
        public static readonly Vector2 GeysersOff = new Vector2(250f, -190f);
        public static readonly Vector2 GlacierOff = new Vector2(-200f, 250f);
        public static readonly Vector2[] CanyonOff = { new Vector2(-355f, -30f), new Vector2(-250f, -145f), new Vector2(-175f, -320f) };

        public static Vector2 Abs(Vector2 off) => new Vector2(WorldBuilder.Center.x + off.x, WorldBuilder.Center.z + off.y);

        /// Distance from a point to the canyon's centre line (XZ).
        public static float CanyonDistance(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < CanyonOff.Length - 1; i++)
            {
                Vector2 a = Abs(CanyonOff[i]), b = Abs(CanyonOff[i + 1]);
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        void Update()
        {
            tick -= Time.deltaTime;
            if (tick > 0f || !player || UI.Title || UI.Cinematic) return;
            tick = 0.5f;
            var d = Game.I.Data;
            foreach (var p in All)
            {
                if (p.Discovered || p.Distance(player.position) > p.radius) continue;
                d.places.Add(p.id);
                Game.I.ShowBanner((L.En ? "PLACE DISCOVERED: " : "LIEU DÉCOUVERT : ") + p.name.ToUpperInvariant(), p.blurb + (L.En ? "  ·  added to your map [M]" : "  ·  ajouté à ta carte [M]"), p.Color);
                Sfx.Play(Sfx.Found, 0.6f, 0f);
                Game.I.RaiseChanged();
            }
        }

        // ============================================================ build

        /// Gives every place its name and its few words, in the current language (at build, and when it changes).
        public static void Relocalize()
        {
            foreach (var p in All)
            {
                if (p.kind == PlaceKind.Wreck)
                {
                    var d = Wreck.Defs.Find(x => "wreck_" + x.id == p.id);
                    if (d != null) { p.name = d.name; p.blurb = d.lore; }
                    continue;
                }
                switch (p.id)
                {
                    case "ship": p.name = L.T("Vaisseau", "Lander"); p.blurb = L.T("Ta base.", "Your base."); break;
                    case "lake":
                        p.name = L.T("Cratère de glace", "Ice crater");
                        p.blurb = L.T("La plus grande lentille de glace d'Arcadia Planitia, repérée par le radar orbital, affleure sur ses pentes : c'est pour elle que l'ONU a posé la base ici. Tire sur la pente pour en extraire la glace.",
                                      "The largest ice lens in Arcadia Planitia, spotted by orbital radar, crops out on its slopes: it is why the UN set the base down here. Fire at the slope to extract the ice.");
                        break;
                    case "canyon":
                        p.name = L.T("Gouffre d'Éos", "Eos Chasm");
                        p.blurb = L.T("Une faille profonde. La glace s'accumule à l'ombre de ses parois.", "A deep rift. Ice builds up in the shade of its walls.");
                        break;
                    case "glacier":
                        p.name = L.T("Glacier enfoui", "Buried glacier");
                        p.blurb = L.T("De la glace de comète affleure partout ici. Une réserve d'eau énorme.", "Comet ice crops out everywhere here. A huge water reserve.");
                        break;
                    case "geysers":
                        p.name = L.T("Champ de geysers", "Geyser field");
                        p.blurb = L.T("Du CO₂ gelé sous le sol jaillit en colonnes quand le soleil le chauffe.", "Frozen CO₂ under the ground bursts out in columns when the sun warms it.");
                        break;
                }
            }
        }

        public static void Build(WorldBuilder w, System.Random rng)
        {
            All.Clear();
            var root = new GameObject("Landmarks").transform;
            root.SetParent(w.Root);

            All.Add(new Place { id = "ship", kind = PlaceKind.Ship, pos = w.ShipPos });

            // the ice crater (id kept as "lake" for the saves and the objective)
            var lake = new Place { id = "lake", kind = PlaceKind.Lake, radius = WorldBuilder.LakeRadius,
                pos = w.Ground(WorldBuilder.LakeCenter.x, WorldBuilder.LakeCenter.y) };
            All.Add(lake);

            // canyon
            var canyon = new Place { id = "canyon", kind = PlaceKind.Canyon, radius = 45f };
            for (int i = 0; i < CanyonOff.Length - 1; i++)
                for (int k = 0; k <= 4; k++)
                {
                    var p = Vector2.Lerp(Abs(CanyonOff[i]), Abs(CanyonOff[i + 1]), k / 4f);
                    canyon.extra.Add(w.Ground(p.x, p.y));
                }
            canyon.pos = canyon.extra[canyon.extra.Count / 2];
            All.Add(canyon);

            // glacier field
            var g = Abs(GlacierOff);
            var glacier = new Place { id = "glacier", kind = PlaceKind.Glacier, radius = 70f, pos = w.Ground(g.x, g.y) };
            All.Add(glacier);
            BuildGlacier(w, root, glacier.pos, rng);

            // geysers
            var gy = Abs(GeysersOff);
            var geysers = new Place { id = "geysers", kind = PlaceKind.Geysers, radius = 55f, pos = w.Ground(gy.x, gy.y) };
            All.Add(geysers);
            BuildGeysers(w, root, geysers.pos, rng);

            // wrecks count as places too
            foreach (var wr in w.Wrecks)
                All.Add(new Place { id = "wreck_" + wr.def.id, kind = PlaceKind.Wreck, radius = 25f, pos = wr.transform.position });
            Relocalize();
        }

        static void BuildGlacier(WorldBuilder w, Transform root, Vector3 c, System.Random rng)
        {
            var frost = Art.Lit(new Color(0.85f, 0.92f, 1f), 0.7f);
            var dirty = Art.Lit(new Color(0.62f, 0.68f, 0.74f), 0.45f);
            var parent = new GameObject("Glacier").transform;
            parent.SetParent(root);
            for (int i = 0; i < 46; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rng.NextDouble()) * 75f;
                float x = c.x + Mathf.Cos(a) * d, z = c.z + Mathf.Sin(a) * d;
                float s = 2f + (float)rng.NextDouble() * 6f;
                var plate = Art.RockObject("IcePlate", parent, rng.Next(0, 12), i % 3 == 0 ? dirty : frost, false);
                plate.transform.localScale = new Vector3(s, s * 0.08f, s * (0.6f + (float)rng.NextDouble() * 0.6f));
                w.SeatOnSlope(plate.transform, x, z, s * 0.08f, (float)rng.NextDouble() * 360f, 0.3f, 1f, 0f);
            }
        }

        static void BuildGeysers(WorldBuilder w, Transform root, Vector3 c, System.Random rng)
        {
            var parent = new GameObject("Geysers").transform;
            parent.SetParent(root);
            for (int i = 0; i < 8; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rng.NextDouble()) * 45f;
                float x = c.x + Mathf.Cos(a) * d, z = c.z + Mathf.Sin(a) * d;
                var vent = new GameObject("Geyser").transform;
                vent.SetParent(parent);
                w.SeatOnSlope(vent, x, z, 0f, 0f, 0f, 1f, 0f);
                float mouth = BuildCone(vent, rng, 0.8f + (float)rng.NextDouble() * 0.5f);
                vent.gameObject.AddComponent<Geyser>().mouth = mouth;
            }
        }

        /// The chunky scanned boulders a cone is piled from (the flat slabs and the pale moon rocks don't stack).
        static readonly string[] ConeStones = { "namaqualand_boulder_03", "namaqualand_boulder_04", "namaqualand_boulder_06" };

        /// A geyser's cone, built from the map's own scanned boulders (Poly Haven; the faceted rocks without them)
        /// laid on a mathematical cone: base radius 1.5 k, height 1 k, an open mouth of 0.35 k at the top. Each stone
        /// sits on the cone's surface at its height h, at the radius r(h) = lerp(base, mouth, h), turned so its top
        /// faces the surface's normal (it lies along the slope like a scale) and half sunk into it; the stones get
        /// smaller towards the top (three rows: big at the foot, a rim of small ones round the mouth), each row just
        /// closed round the circle. Under them a dark core cone fills the gaps, and a dark throat sits in the mouth.
        /// Two stone models per cone so it reads as one formation, a few chips round the foot. About twenty stones.
        /// Returns the height of the mouth (where the jet starts). One collider for the whole cone (a capsule under
        /// the mouth): none on the stones, or the eruption's bubbles would burst on them as they come out.
        static float BuildCone(Transform vent, System.Random rng, float k)
        {
            float R(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            var lib = ModelLibrary.Current;
            var all = lib != null ? lib.rocks.FindAll(r => r) : new List<GameObject>();
            var pool = all.FindAll(r => System.Array.Exists(ConeStones, n => r.name.StartsWith(n)));
            if (pool.Count == 0) pool = all;
            var pick = new List<GameObject>();
            if (pool.Count > 0) { pick.Add(pool[rng.Next(pool.Count)]); pick.Add(pool[rng.Next(pool.Count)]); }
            var faceted = new[] { Art.Lit(new Color(0.45f, 0.22f, 0.14f), 0.15f), Art.Lit(new Color(0.32f, 0.17f, 0.12f), 0.2f) };
            Transform Stone(float size, Quaternion rot, float flat)
            {
                Transform t;
                if (pick.Count > 0) t = ModelFit.Spawn(pick[rng.Next(pick.Count)], vent, size, false, Quaternion.Euler(0f, R(0f, 360f), 0f), 0.01f, size > 0.5f, true);
                else
                {
                    t = Art.RockObject("Stone", vent, rng.Next(0, 12), faceted[rng.Next(faceted.Length)], false).transform;
                    t.localScale = Vector3.one * size * 0.5f;
                }
                t.localRotation = rot;
                t.localScale = Vector3.Scale(t.localScale, new Vector3(1f, flat, 1f));
                return t;
            }
            float baseR = 1.5f * k, mouthR = 0.35f * k, height = 1f * k;
            var dark = Art.Lit(new Color(0.24f, 0.14f, 0.1f), 0.25f);
            // the core: a dark cone a little inside the surface, so no daylight shows between the stones
            Art.MeshObject("Core", vent, Art.Cone, dark, Vector3.down * 0.05f, new Vector3(baseR * 1.85f, height * 0.9f, baseR * 1.85f), Quaternion.identity);
            Art.MeshObject("Throat", vent, Toy.SphereMesh, Art.Lit(new Color(0.05f, 0.035f, 0.03f), 0.05f), Vector3.up * height * 0.84f, new Vector3(mouthR * 2.1f, 0.08f * k, mouthR * 2.1f), Quaternion.identity);
            // the rows: (height on the cone 0..1, stone size, how flat)
            var rows = new[] { (0.12f, 1.2f, 0.8f), (0.5f, 0.85f, 0.85f), (0.84f, 0.48f, 0.95f) };
            Vector3 slopeUp = new Vector3(height, baseR - mouthR, 0f).normalized;          // the surface normal, in (out, up)
            foreach (var (h, size, flat) in rows)
            {
                float r = Mathf.Lerp(baseR, mouthR, h), y = h * height;
                float sz = size * k;
                int n = Mathf.Max(5, Mathf.CeilToInt(2f * Mathf.PI * r / (sz * 0.88f)));
                float phase = R(0f, 360f);
                for (int st = 0; st < n; st++)
                {
                    float ang = phase + st * 360f / n + R(-6f, 6f);
                    var outward = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                    var normal = outward * slopeUp.x + Vector3.up * slopeUp.y;
                    var along = Vector3.Cross(Vector3.up, outward);                        // round the cone
                    var rot = Quaternion.LookRotation(along, normal) * Quaternion.Euler(R(-8f, 8f), R(-25f, 25f), R(-8f, 8f));
                    var t = Stone(sz * R(0.88f, 1.12f), rot, flat);
                    // the stone's foot point on the surface, sunk along the normal by a third of its thickness
                    t.localPosition = outward * r + Vector3.up * y - normal * sz * 0.22f;
                }
            }
            // chips round the foot, half sunk
            for (int st = 0; st < 6; st++)
            {
                var t = Stone(R(0.15f, 0.35f) * k, Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f)), 1f);
                t.localPosition = Quaternion.Euler(0f, R(0f, 360f), 0f) * Vector3.forward * R(1.8f, 2.6f) * k + Vector3.down * 0.06f;
            }
            var col = vent.gameObject.AddComponent<CapsuleCollider>();
            col.radius = 1.3f * k;                      // its top (0.55 k) stays under the mouth
            col.height = 2.6f * k;
            col.center = Vector3.down * 0.75f * k;
            return height * 0.95f;
        }
    }

    /// A CO2 vent that erupts every few seconds. Its water is soapy, like everything the terraforming touches: each
    /// eruption throws up a fountain of bubbles with the gas, and as the air thickens the plume of CO2 thins while the
    /// bubbles grow more and bigger, the biggest ones carried off by the wind. Between eruptions the vent simmers, a
    /// few bubbles wobbling up out of it. (They carry no gas: the geysers are a sight, not a free O2 factory.)
    public class Geyser : MonoBehaviour
    {
        ParticleSystem jet;
        float timer, simmer;
        /// Height of the cone's mouth above the vent's foot (the jet and the bubbles come out there).
        public float mouth = 0.2f;
        Vector3 Mouth => transform.position + transform.up * mouth;
        static readonly Color[] Films = { new Color(0.95f, 0.97f, 1f), new Color(0.86f, 0.94f, 1f), new Color(1f, 0.9f, 0.86f), new Color(0.92f, 0.86f, 1f) };

        /// How far the terraforming has gone, as the geysers show it (0 = raw Mars, 1 = breathable).
        static float Progress => Game.I ? Mathf.Clamp01(Game.I.TerraformIndex / 0.7f) : 0f;
        bool Near(float range) { var cam = Camera.main; return cam && (cam.transform.position - transform.position).sqrMagnitude < range * range; }

        void Start()
        {
            timer = Random.Range(2f, 12f);
            jet = Art.Particles("Jet", transform, Vector3.up * mouth, new Color(0.85f, 0.85f, 0.88f, 0.5f), 0f, 1.4f, 16f, 2.6f, 0.35f);
            jet.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var sh = jet.shape; sh.angle = 6f; sh.radius = 0.4f;
            var main = jet.main; main.maxParticles = 400;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            // simmering: a bubble every second or so, more as the planet wakes up
            if (Bubbles.I && Near(60f))
            {
                simmer += Time.deltaTime * Mathf.Lerp(0.8f, 3f, Progress);
                while (simmer >= 1f)
                {
                    simmer -= 1f;
                    var p = Mouth + Vector3.up * 0.1f + Random.insideUnitSphere * 0.2f;
                    Bubbles.I.Spawn(p, Vector3.up * Random.Range(0.6f, 1.4f), Random.Range(0.15f, 0.4f), 0f, 0f, Films[Random.Range(0, Films.Length)]);
                }
            }
            if (timer > 0f) return;
            Erupt();
        }

        public void Erupt()
        {
            timer = Random.Range(7f, 16f);
            float f = Progress;
            jet.Emit(Mathf.RoundToInt(Mathf.Lerp(140f, 45f, f)));
            if (Bubbles.I && Near(120f)) StartCoroutine(Fountain(f));
            var cam = Camera.main;
            if (!cam) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            if (d < 70f) Sfx.Play(Sfx.Hiss, Mathf.Lerp(0.6f, 0.05f, d / 70f), 0.15f);
            if (d < 18f) Juice.Shake(0.08f * (1f - d / 18f), 0.6f);
        }

        /// The eruption's bubbles, thrown up over a second and a half: a column of small ones, then the big ones.
        System.Collections.IEnumerator Fountain(float f)
        {
            int small = Mathf.RoundToInt(Mathf.Lerp(26f, 60f, f));
            for (int i = 0; i < small; i++)
            {
                var v = Vector3.up * Random.Range(6f, 13f) + Random.insideUnitSphere * 1.6f;
                Bubbles.I.Spawn(Mouth + Vector3.up * 0.3f + Random.insideUnitSphere * 0.2f, v,
                    Random.Range(0.35f, 0.9f) * Mathf.Lerp(0.85f, 1.3f, f), 0f, 0f, Films[Random.Range(0, Films.Length)]);
                if (i % 2 == 1) yield return null;               // spread over the burst: a column, not a puff
            }
            int big = 1 + Mathf.FloorToInt(f * 2.5f);
            for (int i = 0; i < big; i++)
            {
                yield return new WaitForSeconds(Random.Range(0.15f, 0.4f));
                var v = Vector3.up * Random.Range(4f, 7f) + Random.insideUnitSphere * 0.8f;
                Bubbles.I.Launch(Mouth + Vector3.up * 0.5f, v, Random.Range(1.5f, 2.5f) * Mathf.Lerp(0.85f, 1.5f, f), 0f, 0f,
                    Random.Range(6f, 11f), 0.5f, 0.25f);
            }
        }
    }
}
