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
            var dark = Art.Lit(new Color(0.12f, 0.1f, 0.1f), 0.2f);
            for (int i = 0; i < 8; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = Mathf.Sqrt((float)rng.NextDouble()) * 45f;
                float x = c.x + Mathf.Cos(a) * d, z = c.z + Mathf.Sin(a) * d;
                var vent = new GameObject("Geyser").transform;
                vent.SetParent(parent);
                w.SeatOnSlope(vent, x, z, 0f, 0f, 0f, 1f, 0f);
                // dark "spider" scar around the vent, as seen on Mars' south pole
                var disc = Art.RockObject("Scar", vent, rng.Next(0, 12), dark, false);
                disc.transform.localScale = new Vector3(3.2f, 0.06f, 3.2f);
                for (int k = 0; k < 7; k++)
                {
                    var leg = Art.Prim(PrimitiveType.Cube, "Streak", vent, dark, Vector3.zero, new Vector3(0.35f, 0.04f, 3f + (float)rng.NextDouble() * 4f));
                    float la = k * 51f + (float)rng.NextDouble() * 20f;
                    leg.transform.localRotation = Quaternion.Euler(0f, la, 0f);
                    leg.transform.localPosition = Quaternion.Euler(0f, la, 0f) * Vector3.forward * (leg.transform.localScale.z * 0.5f);
                }
                Art.NoShadows(vent.gameObject);
                vent.gameObject.AddComponent<Geyser>();
            }
        }
    }

    /// A CO2 vent that erupts every few seconds.
    public class Geyser : MonoBehaviour
    {
        ParticleSystem jet;
        float timer;

        void Start()
        {
            timer = Random.Range(2f, 12f);
            jet = Art.Particles("Jet", transform, Vector3.up * 0.2f, new Color(0.85f, 0.85f, 0.88f, 0.5f), 0f, 1.4f, 16f, 2.6f, 0.35f);
            jet.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var sh = jet.shape; sh.angle = 6f; sh.radius = 0.4f;
            var main = jet.main; main.maxParticles = 400;
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f) return;
            Erupt();
        }

        public void Erupt()
        {
            timer = Random.Range(7f, 16f);
            jet.Emit(140);
            var cam = Camera.main;
            if (!cam) return;
            float d = Vector3.Distance(cam.transform.position, transform.position);
            if (d < 70f) Sfx.Play(Sfx.Hiss, Mathf.Lerp(0.6f, 0.05f, d / 70f), 0.15f);
            if (d < 18f) Juice.Shake(0.08f * (1f - d / 18f), 0.6f);
        }
    }
}
