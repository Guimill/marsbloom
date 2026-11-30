using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    public enum PlaceKind { Ship, Obelisk, Sanctuary, Canyon, Geysers, Glacier, Lake, Wreck }

    /// A named point of interest: shown on the compass and the map once discovered.
    public class Place
    {
        public string id, name, blurb;
        public PlaceKind kind;
        public Vector3 pos;
        public List<Vector3> extra = new List<Vector3>();   // more points (e.g. along the canyon) that also count for discovery
        public float radius = 35f;

        public bool Discovered => kind == PlaceKind.Ship || Game.I.Data.places.Contains(id);
        public Color Color => kind switch
        {
            PlaceKind.Ship => UI.Orange,
            PlaceKind.Obelisk or PlaceKind.Sanctuary => new Color(0.45f, 1f, 0.75f),
            PlaceKind.Wreck => new Color(0.85f, 0.85f, 0.85f),
            PlaceKind.Glacier or PlaceKind.Lake => UI.Blue,
            _ => UI.Gold,
        };
        public string Icon => kind switch
        {
            PlaceKind.Ship => "◆",
            PlaceKind.Obelisk => "▲",
            PlaceKind.Sanctuary => "◎",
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

        // fixed landmark locations (relative to the map centre), also used by the terrain generator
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
                Game.I.ShowBanner("LIEU DÉCOUVERT : " + p.name.ToUpperInvariant(), p.blurb + "  ·  ajouté à ta carte [M]", p.Color);
                Sfx.Play(Sfx.Found, 0.6f, 0f);
                Game.I.RaiseChanged();
            }
        }

        // ============================================================ build

        public static void Build(WorldBuilder w, System.Random rng)
        {
            All.Clear();
            var root = new GameObject("Landmarks").transform;
            root.SetParent(w.Root);

            All.Add(new Place { id = "ship", name = "Vaisseau", kind = PlaceKind.Ship, pos = w.ShipPos, blurb = "Ta base." });

            // the crater lake
            var lake = new Place { id = "lake", name = "Cratère du lac", kind = PlaceKind.Lake, radius = WorldBuilder.LakeRadius,
                blurb = "Un immense cratère. Un jour, il sera rempli d'eau.", pos = w.Ground(WorldBuilder.LakeCenter.x, WorldBuilder.LakeCenter.y) };
            All.Add(lake);

            // canyon
            var canyon = new Place { id = "canyon", name = "Gouffre d'Éos", kind = PlaceKind.Canyon, radius = 45f,
                blurb = "Une faille profonde. La glace s'accumule à l'ombre de ses parois." };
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
            var glacier = new Place { id = "glacier", name = "Glacier enfoui", kind = PlaceKind.Glacier, radius = 70f, pos = w.Ground(g.x, g.y),
                blurb = "De la glace de comète affleure partout ici. Une réserve d'eau énorme." };
            All.Add(glacier);
            BuildGlacier(w, root, glacier.pos, rng);

            // geysers
            var gy = Abs(GeysersOff);
            var geysers = new Place { id = "geysers", name = "Champ de geysers", kind = PlaceKind.Geysers, radius = 55f, pos = w.Ground(gy.x, gy.y),
                blurb = "Du CO₂ gelé sous le sol jaillit en colonnes quand le soleil le chauffe." };
            All.Add(geysers);
            BuildGeysers(w, root, geysers.pos, rng);

            // sanctuary
            var sc = Abs(SanctuaryOff);
            var sanctuary = new Place { id = "sanctuary", name = "Sanctuaire", kind = PlaceKind.Sanctuary, radius = 50f, pos = w.Ground(sc.x, sc.y),
                blurb = "Des ruines. Elles ne sont pas humaines." };
            All.Add(sanctuary);
            Sanctuary.Build(root, sanctuary.pos, w.ShipPos);

            // four obelisks on high ground, one per quadrant
            string[] names = { "Obélisque de Cydonia", "Obélisque d'Arsia", "Obélisque de Tharsis", "Obélisque d'Elysium" };
            for (int q = 0; q < 4; q++)
            {
                Vector3 best = Vector3.zero; float bestH = float.MinValue;
                for (int t = 0; t < 260; t++)
                {
                    float a = (45f + q * 90f + (float)(rng.NextDouble() * 70.0 - 35.0)) * Mathf.Deg2Rad;
                    float dist = 140f + (float)rng.NextDouble() * 190f;
                    float x = WorldBuilder.Center.x + Mathf.Cos(a) * dist, z = WorldBuilder.Center.z + Mathf.Sin(a) * dist;
                    if (w.Normal(x, z).y < 0.9f) continue;
                    var p = new Vector2(x, z);
                    if (CanyonDistance(p) < 60f || Vector2.Distance(p, WorldBuilder.LakeCenter) < WorldBuilder.LakeRadius + 20f) continue;
                    if (Vector2.Distance(p, sc) < 90f || Vector2.Distance(p, gy) < 60f || Vector2.Distance(p, g) < 60f) continue;
                    float h = w.Ground(x, z).y;
                    if (h > bestH) { bestH = h; best = w.Ground(x, z); }
                }
                if (bestH == float.MinValue) continue;
                var ob = new Place { id = "obelisk" + q, name = names[q], kind = PlaceKind.Obelisk, radius = 30f, pos = best,
                    blurb = "Une pierre noire couverte de glyphes. Ils luisent faiblement." };
                All.Add(ob);
                Obelisk.Build(root, ob, w);
            }

            // wrecks count as places too
            foreach (var wr in w.Wrecks)
                All.Add(new Place { id = "wreck_" + wr.def.id, name = wr.def.name, kind = PlaceKind.Wreck, radius = 25f, pos = wr.transform.position, blurb = wr.def.lore });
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

    /// Black obelisk covered in glyphs: hold E to scan them and decode the next fragment of the Martian text.
    public class Obelisk : MonoBehaviour, IInteractable
    {
        Place place;
        readonly List<Renderer> glyphs = new List<Renderer>();
        MaterialPropertyBlock mpb;
        Light glow;

        string ScanKey => "scan:" + place.id;
        bool Scanned => Game.I.Data.places.Contains(ScanKey);

        public string Prompt => Scanned ? $"{place.name} — glyphes déchiffrés (voir le carnet [J])" : $"[E maintenu] Scanner les glyphes — {place.name}";
        public bool HoldToUse => !Scanned;
        public float HoldDuration => 2.5f;

        public void Interact()
        {
            if (Scanned) return;
            var d = Game.I.Data;
            d.places.Add(ScanKey);
            if (!d.places.Contains(place.id)) d.places.Add(place.id);
            int n = 0;
            foreach (var p in d.places) if (p.StartsWith("scan:obelisk")) n++;
            Clues.Unlock("glyph" + Mathf.Clamp(n, 1, 4));
            d.subsidies += 40;
            Game.I.Notify("Relevé archéologique transmis à l'ONU : +40 subventions", UI.Blue);
            Sfx.Play(Sfx.Sonar, 0.7f, 0f);
            Game.I.RaiseChanged();
        }

        public static void Build(Transform root, Place place, WorldBuilder w)
        {
            var go = new GameObject(place.name);
            go.transform.SetParent(root);
            go.transform.position = place.pos - Vector3.up * 0.3f;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var o = go.AddComponent<Obelisk>();
            o.place = place;
            var stone = Art.Panel(new Color(0.11f, 0.1f, 0.13f), 0.55f, 0.2f);
            var t = go.transform;
            Art.Prim(PrimitiveType.Cube, "Base", t, stone, new Vector3(0f, 0.5f, 0f), new Vector3(2.8f, 1f, 2.8f), true);
            Art.Prim(PrimitiveType.Cube, "Shaft", t, stone, new Vector3(0f, 5.5f, 0f), new Vector3(1.5f, 9f, 1.5f), true);
            Art.MeshObject("Tip", t, Art.Cone, stone, new Vector3(0f, 10f, 0f), new Vector3(1.6f, 1.4f, 1.6f), Quaternion.Euler(0f, 45f, 0f));
            var glyphMat = Art.Emissive(new Color(0.3f, 0.9f, 0.7f), new Color(0.3f, 1.6f, 1f));
            for (int f = 0; f < 4; f++)
            {
                var q = Quaternion.Euler(0f, f * 90f, 0f);
                for (int i = 0; i < 9; i++)
                {
                    float y = 2f + i * 0.85f;
                    float wdt = 0.25f + Mathf.PerlinNoise(f * 3.1f, i * 1.7f) * 0.7f;
                    var g = Art.Prim(PrimitiveType.Cube, "Glyph", t, glyphMat, q * new Vector3((Mathf.PerlinNoise(i, f) - 0.5f) * 0.6f, 0f, 0.76f) + Vector3.up * y,
                        new Vector3(wdt, 0.12f, 0.02f), false, q);
                    o.glyphs.Add(g.GetComponent<Renderer>());
                }
            }
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(t, false);
            l.transform.localPosition = Vector3.up * 6f;
            l.type = LightType.Point; l.range = 16f; l.color = new Color(0.4f, 1f, 0.75f); l.intensity = 0.8f;
            l.shadows = LightShadows.None;
            o.glow = l;
            o.mpb = new MaterialPropertyBlock();
        }

        void Update()
        {
            float night = EventDirector.I ? 1f - EventDirector.I.Daylight : 0f;
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * 1.3f + transform.position.x);
            Color c = Scanned ? new Color(1.6f, 1.2f, 0.3f) : new Color(0.3f, 1.6f, 1f);
            mpb.SetColor("_EmissionColor", c * pulse * (1f + 2f * night));
            foreach (var r in glyphs) r.SetPropertyBlock(mpb);
            glow.intensity = (0.6f + 2.4f * night) * pulse;
        }
    }

    /// The Martian sanctuary: a ring of basalt pillars around a sealed gate whose glyphs wake up as the
    /// planet is terraformed (8 segments = terraformation index).
    public class Sanctuary : MonoBehaviour, IInteractable
    {
        readonly List<Renderer> seals = new List<Renderer>();
        Renderer ring;
        MaterialPropertyBlock mpb;
        Light glow;
        int Lit => Mathf.Clamp(Mathf.FloorToInt(Game.I.TerraformIndex * 8.5f), 0, 8);

        public string Prompt => $"Porte du Sanctuaire — scellée  ·  glyphes éveillés : {Lit}/8   [E] examiner";
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            int lit = Lit;
            Clues.Unlock("gate0");
            if (lit >= 3) Clues.Unlock("gate3");
            if (lit >= 6) Clues.Unlock("gate6");
            Sfx.Play(Sfx.Sonar, 0.5f, 0f);
            Juice.Shake(0.04f, 0.4f);
        }

        public static void Build(Transform root, Vector3 pos, Vector3 facing)
        {
            var go = new GameObject("Sanctuary");
            go.transform.SetParent(root);
            go.transform.position = pos;
            Vector3 to = facing - pos; to.y = 0f;
            go.transform.rotation = Quaternion.LookRotation(to.normalized);
            var t = go.transform;
            var basalt = Art.Panel(new Color(0.17f, 0.14f, 0.18f), 0.35f, 0.1f);
            var basalt2 = Art.Panel(new Color(0.24f, 0.18f, 0.2f), 0.3f, 0.1f);
            var glyph = Art.Emissive(new Color(0.3f, 0.9f, 0.7f), new Color(0.2f, 1.2f, 0.8f));

            Art.Prim(PrimitiveType.Cylinder, "Platform", t, basalt2, new Vector3(0f, -0.2f, 0f), new Vector3(30f, 0.6f, 30f), true);
            Art.Prim(PrimitiveType.Cylinder, "Step", t, basalt, new Vector3(0f, 0.2f, 0f), new Vector3(22f, 0.4f, 22f), true);
            var rnd = new System.Random(77);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f + 15f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 20f) continue;   // keep the approach to the gate open
                var q = Quaternion.Euler(0f, a, 0f);
                bool broken = rnd.NextDouble() < 0.35;
                float h = broken ? 2.5f + (float)rnd.NextDouble() * 2f : 7f + (float)rnd.NextDouble() * 2.5f;
                var p = Art.Prim(PrimitiveType.Cube, "Pillar", t, i % 2 == 0 ? basalt : basalt2, q * Vector3.forward * 12f + Vector3.up * h * 0.5f,
                    new Vector3(1.4f, h, 1.4f), true, q * Quaternion.Euler(broken ? (float)rnd.NextDouble() * 8f : 0f, 0f, broken ? 6f : 0f));
                Art.Prim(PrimitiveType.Cube, "Glyph", p.transform, glyph, new Vector3(0f, 0.1f, -0.51f), new Vector3(0.25f, 0.6f, 0.02f));
                if (broken)
                {
                    var chunk = Art.RockObject("Rubble", t, rnd.Next(0, 12), basalt, true);
                    chunk.transform.localPosition = q * Vector3.forward * 13.5f + Vector3.up * 0.4f;
                    chunk.transform.localScale = Vector3.one * 1.3f;
                }
            }

            // the gate, at the far side of the ring, facing the lander
            var gate = new GameObject("Gate").transform;
            gate.SetParent(t, false);
            gate.localPosition = new Vector3(0f, 0f, -4f);
            Art.Prim(PrimitiveType.Cube, "PylonL", gate, basalt, new Vector3(-3.4f, 5f, 0f), new Vector3(1.8f, 10f, 1.8f), true);
            Art.Prim(PrimitiveType.Cube, "PylonR", gate, basalt, new Vector3(3.4f, 5f, 0f), new Vector3(1.8f, 10f, 1.8f), true);
            Art.Prim(PrimitiveType.Cube, "Lintel", gate, basalt2, new Vector3(0f, 10.6f, 0f), new Vector3(9f, 1.4f, 2.2f), true);
            var door = Art.Prim(PrimitiveType.Cube, "Door", gate, basalt2, new Vector3(0f, 4.5f, 0f), new Vector3(5f, 9f, 0.8f), true);
            var s = go.AddComponent<Sanctuary>();
            door.AddComponent<SanctuaryDoor>().owner = s;
            var ringGo = Art.MeshObject("SealRing", gate, Art.Torus, glyph, new Vector3(0f, 5f, 0.45f), new Vector3(2.6f, 0.4f, 2.6f), Quaternion.Euler(90f, 0f, 0f));
            s.ring = ringGo.GetComponent<Renderer>();
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(0f, 0f, i * 45f);
                var seal = Art.Prim(PrimitiveType.Cube, "Seal", gate, glyph, new Vector3(0f, 5f, 0.45f) + q * Vector3.up * 1.9f,
                    new Vector3(0.35f, 0.7f, 0.05f), false, q);
                s.seals.Add(seal.GetComponent<Renderer>());
            }
            var l = new GameObject("GateGlow").AddComponent<Light>();
            l.transform.SetParent(gate, false);
            l.transform.localPosition = new Vector3(0f, 5f, 2f);
            l.type = LightType.Point; l.range = 18f; l.color = new Color(0.4f, 1f, 0.7f); l.shadows = LightShadows.None;
            s.glow = l;
            s.mpb = new MaterialPropertyBlock();
        }

        void Update()
        {
            int lit = Lit;
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * (1f + lit * 0.4f));
            for (int i = 0; i < seals.Count; i++)
            {
                mpb.SetColor("_EmissionColor", i < lit ? new Color(0.4f, 2.6f, 1.6f) * pulse : new Color(0.02f, 0.05f, 0.04f));
                seals[i].SetPropertyBlock(mpb);
            }
            mpb.SetColor("_EmissionColor", new Color(0.2f, 1.2f, 0.8f) * (0.2f + 0.8f * lit / 8f) * pulse);
            ring.SetPropertyBlock(mpb);
            glow.intensity = (0.3f + lit * 0.45f) * pulse;
        }
    }

    /// Collider proxy so the door slab itself can be interacted with.
    public class SanctuaryDoor : MonoBehaviour, IInteractable
    {
        public Sanctuary owner;
        public string Prompt => owner.Prompt;
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        public void Interact() => owner.Interact();
    }
}
