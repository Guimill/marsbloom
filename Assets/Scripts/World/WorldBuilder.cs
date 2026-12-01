using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarsBloom
{
    /// Procedurally builds the Martian landscape: terrain with craters, rocks, the lander,
    /// the crater lake, dormant vegetation and dust.
    public class WorldBuilder
    {
        public const float Size = 900f;
        public const float Height = 160f;
        public static readonly Vector3 Center = new Vector3(Size * 0.5f, 0f, Size * 0.5f);
        public static readonly Vector2 LakeCenter = new Vector2(Size * 0.5f + 160f, Size * 0.5f + 115f);
        public const float LakeRadius = 90f;

        public Terrain Terrain { get; private set; }
        public Transform Root { get; private set; }
        public Vector3 ShipPos { get; private set; }
        public Vector3 SpawnPos { get; private set; }
        public float LakeBottom { get; private set; }
        /// How much of the ice quarry's ice shows at each splatmap texel (0..1).
        public float[,] IceMask { get; private set; }
        public readonly List<(GameObject go, float threshold)> Vegetation = new List<(GameObject, float)>();

        // Data kept for re-painting the terrain greener as Mars blooms.
        public float[,] Steepness { get; private set; }
        public float[,] GreenNoise { get; private set; }
        public float[,] MacroNoise { get; private set; }
        public const int AlphaRes = 512;

        struct Crater { public Vector2 c; public float r, depth; }
        readonly List<Crater> craters = new List<Crater>();
        readonly System.Random rng = new System.Random(4242);

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        /// The builder at work: things placed while the world is still being built (the wrecks laying their debris on
        /// the terrain) run before World.I exists.
        public static WorldBuilder Current { get; private set; }

        public void Build()
        {
            Current = this;
            Root = new GameObject("World").transform;
            plantPrewarm = Toy.PrewarmBubblePlants();       // the fifteen bubble plants, sculpted meanwhile in the background
            BuildTerrain();
            ShipPos = Ground(Center.x, Center.z);
            SpawnPos = ShipPos + new Vector3(0f, 0.2f, -14f);
            Ship.Build(ShipPos, Root);
            BuildRocks();
            BuildQuarryWalls();
            BuildVegetation();
            BuildDecor();
            BuildWrecksAndCrystals();
            Places.Build(this, rng);
        }

        ModelLibrary Lib => ModelLibrary.Current;

        /// Scanned boulders, petrified trunks and camp props from the model library.
        void BuildDecor()
        {
            var lib = Lib;
            if (!lib) return;
            var parent = new GameObject("Decor").transform;
            parent.SetParent(Root);
            Vector2 c = new Vector2(Center.x, Center.z);

            for (int i = 0; lib.rocks.Count > 0 && i < 95; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(35f, 420f);
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                float size = Mathf.Lerp(1.2f, 9f, Mathf.Pow((float)rng.NextDouble(), 2.2f));
                var rock = ModelFit.Spawn(lib.rocks[rng.Next(lib.rocks.Count)], parent, size, false,
                    Quaternion.Euler(R(-6f, 6f), 0f, R(-6f, 6f)), 0.012f, true, true);
                if (!SeatOnSlope(rock, x, z, size, R(0f, 360f), 0.12f)) { Object.Destroy(rock.gameObject); continue; }
                ModelFit.AddBoxCollider(rock, 0.7f);                 // every rock is solid now (exact mesh collision)
            }

            for (int i = 0; lib.petrified.Count > 0 && i < 20; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(40f, 375f);
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                if (Normal(x, z).y < 0.88f) continue;
                var trunk = ModelFit.Spawn(lib.petrified[rng.Next(lib.petrified.Count)], parent, R(1.5f, 3.5f), true,
                    Quaternion.identity, 0.01f);
                SeatOnSlope(trunk, x, z, 0.5f, R(0f, 360f), 0.2f, 0.6f, 0f);
                ModelFit.AddBoxCollider(trunk, 0.6f);
            }

            // Camp: props in a ring around the lander, leaving the ramp side (-Z) clear.
            var camp = new GameObject("Camp").transform;
            camp.SetParent(parent);
            int campCount = Mathf.Min(16, lib.campProps.Count);
            for (int i = 0; i < campCount; i++)
            {
                float ang = Mathf.Lerp(40f, 320f, i / Mathf.Max(1f, campCount - 1f)) + R(-6f, 6f);
                float rad = R(9f, 16f);
                Vector3 off = Quaternion.Euler(0f, ang + 180f, 0f) * Vector3.forward * rad;
                var prefab = lib.campProps[i % lib.campProps.Count];
                string n = prefab.name.ToLowerInvariant();
                float h = n.Contains("hangar") ? 4f : n.Contains("structure") ? 3.2f : n.Contains("wireless") ? 2.6f
                    : n.Contains("flood") ? 2.6f : n.Contains("large") ? 1.8f : n.Contains("generator") ? 1.1f
                    : n.Contains("instrument") ? 1.3f : n.Contains("container") ? 1.1f : 1f;
                var prop = ModelFit.Spawn(prefab, camp, h, true, Quaternion.Euler(0f, R(0f, 360f), 0f));
                prop.position = Ground(ShipPos.x + off.x, ShipPos.z + off.z);
                ModelFit.AddBoxCollider(prop, 0.9f);
                // Camp props are hidden until the "base extension" upgrade reaches their tier.
                int tier = 1 + Mathf.Min(2, i * 3 / Mathf.Max(1, campCount));
                CampUnlocker.Register(prop.gameObject, tier);
            }
        }

        /// Seats an object on the terrain: tilted to follow the slope, sunk a little more on steep ground
        /// so no side floats. Returns false (and does nothing) on cliffs.
        public bool SeatOnSlope(Transform t, float x, float z, float size, float yaw, float sink = 0.12f, float follow = 0.85f, float maxSlope = 0.55f)
        {
            var n = Normal(x, z);
            if (n.y < maxSlope) return false;
            var up = Vector3.Slerp(Vector3.up, n, follow);
            t.rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, yaw, 0f) * t.rotation;
            t.position = Ground(x, z) - up * size * (sink + 0.35f * (1f - n.y));
            return true;
        }

        public Vector3 Ground(float x, float z) => new Vector3(x, Terrain.SampleHeight(new Vector3(x, 0f, z)), z);

        public Vector3 Normal(float x, float z) =>
            Terrain.terrainData.GetInterpolatedNormal(x / Size, z / Size);

        // ---------------------------------------------------------- terrain

        float Fbm(float x, float z, int oct)
        {
            float a = 0.5f, f = 1f, s = 0f, n = 0f;
            for (int i = 0; i < oct; i++)
            {
                s += a * Mathf.PerlinNoise(x * f + 31.7f * i, z * f - 17.3f * i);
                n += a; a *= 0.5f; f *= 2.03f;
            }
            return s / n;
        }

        float CraterHeight(Vector2 p)
        {
            float h = 0f;
            foreach (var c in craters)
            {
                float d = Vector2.Distance(p, c.c) / c.r;
                if (d > 1.8f) continue;
                float rim = Mathf.Exp(-Mathf.Pow((d - 1f) / 0.22f, 2f)) * c.depth * 0.35f;
                // big craters have a flat floor, small ones a simple bowl
                float floorK = c.r > 25f ? 0.45f : 0f;
                float bd = Mathf.Max(0f, (d - floorK) / (1f - floorK));
                float bowl = d < 1f ? Mathf.Lerp(-c.depth, 0f, bd * bd) : 0f;
                // faint ejecta blanket around the rim
                if (d > 1f) rim += Mathf.Exp(-(d - 1f) * 3f) * c.depth * 0.06f;
                h += bowl + rim;
            }
            return h;
        }

        void BuildTerrain()
        {
            craters.Add(new Crater { c = LakeCenter, r = LakeRadius, depth = 28f });
            Vector2 mid = new Vector2(Center.x, Center.z);
            bool Free(Vector2 c, float r) =>
                Vector2.Distance(c, mid) > 70f + r && Vector2.Distance(c, LakeCenter) > LakeRadius + 20f + r
                && Vector2.Distance(c, Places.Abs(Places.SanctuaryOff)) > 70f + r && Vector2.Distance(c, Places.Abs(Places.GeysersOff)) > 60f + r
                && Places.CanyonDistance(c) > 40f + r;
            // a few big old craters (flat floors), more medium ones
            for (int i = 0; i < 30; i++)
            {
                var c = new Vector2(R(60f, Size - 60f), R(60f, Size - 60f));
                float r = i < 9 ? R(26f, 60f) : R(9f, 24f);
                if (!Free(c, r)) continue;
                craters.Add(new Crater { c = c, r = r, depth = r * (i < 9 ? R(0.14f, 0.22f) : R(0.22f, 0.32f)) });
            }
            // fields of small fresh impacts (secondary craters)
            for (int f = 0; f < 7; f++)
            {
                var fc = new Vector2(R(100f, Size - 100f), R(100f, Size - 100f));
                int n = rng.Next(5, 11);
                for (int i = 0; i < n; i++)
                {
                    var c = fc + new Vector2(R(-45f, 45f), R(-45f, 45f));
                    float r = R(2.5f, 8f);
                    if (!Free(c, r)) continue;
                    craters.Add(new Crater { c = c, r = r, depth = r * R(0.28f, 0.38f) });
                }
            }

            const int res = 513;
            var td = new TerrainData { heightmapResolution = res };
            td.size = new Vector3(Size, Height, Size);
            var h = new float[res, res];
            float flatH = -1f;
            Vector2 center = new Vector2(Center.x, Center.z);

            for (int iz = 0; iz < res; iz++)
            for (int ix = 0; ix < res; ix++)
            {
                float wx = ix / (res - 1f) * Size, wz = iz / (res - 1f) * Size;
                var p = new Vector2(wx, wz);
                // regions: smooth plains vs. rough highlands
                float plain = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.62f, Mathf.PerlinNoise(wx * 0.0017f + 500f, wz * 0.0017f + 80f)));
                float m = 45f + 38f * Fbm(wx * 0.0022f, wz * 0.0022f, 5);
                m = Mathf.Lerp(m, 50f + 8f * Fbm(wx * 0.0012f + 7f, wz * 0.0012f, 2), plain * 0.75f);
                float ridge = 1f - Mathf.Abs(2f * Mathf.PerlinNoise(wx * 0.004f + 100f, wz * 0.004f) - 1f);
                m += ridge * ridge * 26f * (1f - plain * 0.85f);
                // mesas: terraced, flat-topped buttes in some highland spots
                float mesa = Mathf.InverseLerp(0.68f, 0.8f, Mathf.PerlinNoise(wx * 0.006f + 230f, wz * 0.006f - 40f)) * (1f - plain);
                if (mesa > 0f)
                {
                    float top = m + mesa * 14f;
                    float step = 7f, q = top / step, f = Mathf.Floor(q);
                    m = Mathf.Lerp(m, (f + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.8f, q - f))) * step, Mathf.Clamp01(mesa * 1.5f));
                }
                // wind ripples on the plains, small bumps elsewhere
                float dunes = Mathf.Sin((wx * 0.6f + wz * 0.35f) * 0.09f + Mathf.PerlinNoise(wx * 0.01f, wz * 0.01f) * 6f);
                m += dunes * (0.5f + 0.9f * plain);
                m += (Fbm(wx * 0.03f, wz * 0.03f, 3) - 0.5f) * 2.2f * (1f - plain * 0.6f);
                m += CraterHeight(p);
                m = Quarry(p, m);
                // the Eos chasm: a long flat-floored canyon with steep walls
                float cd = Places.CanyonDistance(p);
                if (cd < 48f)
                {
                    float wall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(48f, 16f, cd + (Mathf.PerlinNoise(wx * 0.05f, wz * 0.05f) - 0.5f) * 8f));
                    m -= wall * 24f;
                }
                // distant mountains framing the play area
                float edge = Mathf.Max(Mathf.Abs(wx - Center.x), Mathf.Abs(wz - Center.z)) / (Size * 0.5f);
                m += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 1f, edge)) * 60f * (0.6f + 0.8f * Mathf.PerlinNoise(wx * 0.01f, wz * 0.01f));
                h[iz, ix] = m;
            }

            // flatten the landing zone and the sanctuary plaza
            int ci = (res - 1) / 2;
            flatH = h[ci, ci];
            Vector2 sanct = Places.Abs(Places.SanctuaryOff);
            int si = Mathf.RoundToInt(sanct.y / Size * (res - 1)), sj = Mathf.RoundToInt(sanct.x / Size * (res - 1));
            float sanctH = h[si, sj];
            for (int iz = 0; iz < res; iz++)
            for (int ix = 0; ix < res; ix++)
            {
                float wx = ix / (res - 1f) * Size, wz = iz / (res - 1f) * Size;
                float d = Vector2.Distance(new Vector2(wx, wz), center);
                float k = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(22f, 55f, d));
                float ks = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(22f, 50f, Vector2.Distance(new Vector2(wx, wz), sanct)));
                float v = Mathf.Lerp(h[iz, ix], sanctH, ks);
                h[iz, ix] = Mathf.Clamp01(Mathf.Lerp(v, flatH, k) / Height);
            }
            td.SetHeights(0, 0, h);

            // texture layers: 0 dust, 1 rock, 2 green (painted later), 3 cliff (steep slopes), 4 the quarry's ice
            td.terrainLayers = new[] { Art.A.dustLayer, SlopeLayer(Art.A.rockLayer), FoamLayer(), CliffLayer() ?? SlopeLayer(Art.A.rockLayer), IceLayer() };
            td.alphamapResolution = AlphaRes;
            Steepness = new float[AlphaRes, AlphaRes];
            GreenNoise = new float[AlphaRes, AlphaRes];
            MacroNoise = new float[AlphaRes, AlphaRes];
            IceMask = new float[AlphaRes, AlphaRes];
            for (int y = 0; y < AlphaRes; y++)
            for (int x = 0; x < AlphaRes; x++)
            {
                float nx = x / (AlphaRes - 1f), ny = y / (AlphaRes - 1f);
                Steepness[y, x] = td.GetSteepness(nx, ny);
                GreenNoise[y, x] = Fbm(nx * 14f, ny * 14f, 3);
                MacroNoise[y, x] = Fbm(nx * 6f + 31.7f, ny * 6f - 12.3f, 3);
                var wp = new Vector2(nx * Size, ny * Size);
                float qd = Vector2.Distance(wp, LakeCenter) / LakeRadius + (Fbm(nx * 40f, ny * 40f, 2) - 0.5f) * 0.12f;
                IceMask[y, x] = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.6f, 0.84f, qd)) * (1f - 0.85f * QuarryRoad(wp));
            }
            PaintTerrain(td, 0f);

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Mars Terrain";
            go.transform.SetParent(Root);
            Terrain = go.GetComponent<Terrain>();
            Terrain.materialTemplate = Art.A.terrainMaterial;
            Terrain.heightmapPixelError = 5f;
            Terrain.basemapDistance = 1500f;
            Terrain.drawInstanced = true;

            LakeBottom = Ground(LakeCenter.x, LakeCenter.y).y;
        }

        /// Repaints the splatmap; `green` 0..1 spreads vegetation over gentle slopes.
        public void PaintTerrain(TerrainData td, float green)
        {
            var map = new float[AlphaRes, AlphaRes, 5];
            for (int y = 0; y < AlphaRes; y++)
            for (int x = 0; x < AlphaRes; x++)
            {
                float steep = Steepness[y, x];
                float rock = Mathf.InverseLerp(18f, 34f, steep);
                rock = Mathf.Max(rock, Mathf.InverseLerp(0.62f, 0.75f, GreenNoise[y, x]) * 0.6f);
                float g = Mathf.Clamp01((green * 1.6f - GreenNoise[y, x]) * 3f) * (1f - rock);
                float dust = Mathf.Max(0f, 1f - rock - g);
                // slopes: two rock textures mixed over large patches (no visible tiling), the layered cliff
                // texture taking over on the steepest faces
                float cliffK = Mathf.Clamp01(Mathf.InverseLerp(30f, 48f, steep) * 0.7f + Mathf.InverseLerp(0.42f, 0.62f, MacroNoise[y, x]) * 0.75f);
                map[y, x, 0] = dust;
                map[y, x, 1] = rock * (1f - cliffK);
                map[y, x, 2] = g;
                map[y, x, 3] = rock * cliffK;
                // the quarry: its benches and cut faces are bare ice
                float ice = IceMask != null ? IceMask[y, x] : 0f;
                for (int l = 0; l < 4; l++) map[y, x, l] *= 1f - ice;
                map[y, x, 4] = ice;
            }
            td.SetAlphamaps(0, 0, map);
        }

        /// The boulder texture at a larger scale for the slopes (less repetition at a distance).
        static TerrainLayer SlopeLayer(TerrainLayer src)
        {
            if (!src) return src;
            var l = Object.Instantiate(src);
            l.tileSize = new Vector2(13f, 13f);
            return l;
        }

        /// Layered desert cliff (Poly Haven "cliff_side", CC0) for the steep faces, from Resources/Terrain.
        static TerrainLayer CliffLayer()
        {
            var diff = Resources.Load<Texture2D>("Terrain/cliff_side_diff_2k");
            if (!diff) return null;
            return new TerrainLayer
            {
                diffuseTexture = diff,
                normalMapTexture = Resources.Load<Texture2D>("Terrain/cliff_side_nor_gl_2k"),
                normalScale = 1.2f,
                tileSize = new Vector2(17f, 17f),
                tileOffset = new Vector2(3.1f, 7.4f),
                smoothness = 0.12f,
                metallic = 0f,
                diffuseRemapMax = new Vector4(0.92f, 0.78f, 0.7f, 1f),   // warmed towards the Martian red
            };
        }

        // ------------------------------------------------------------ props

        public readonly List<Wreck> Wrecks = new List<Wreck>();

        /// Crashed probes and ships (searchable) + alien crystal outcrops.
        void BuildWrecksAndCrystals()
        {
            var lib = Lib;
            var parent = new GameObject("Wrecks").transform;
            parent.SetParent(Root);
            // eight places round the base, as before the bubble art direction: the sixth (the alien saucer's) stays
            // empty, its draw still taken, so every other wreck keeps its place on the map
            const int slots = 8, emptySlot = 5;
            for (int s = 0, i = 0; s < slots && i < Wreck.Defs.Count; s++)
            {
                bool empty = s == emptySlot;
                for (int tries = 0; tries < 30; tries++)
                {
                    float a = (s / (float)slots) * Mathf.PI * 2f + R(-0.3f, 0.3f), d = R(100f, 350f);
                    float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                    if (Normal(x, z).y < 0.88f) continue;
                    if (Vector2.Distance(new Vector2(x, z), LakeCenter) < LakeRadius) continue;
                    if (empty) break;
                    GameObject model = lib && lib.wrecks.Count > 0 ? lib.wrecks[i % lib.wrecks.Count] : null;
                    Wrecks.Add(Wreck.Spawn(Wreck.Defs[i], Ground(x, z), parent, model, rng));
                    break;
                }
                if (!empty) i++;
            }

            // (the brown rocks with green crystals were removed from the map at the user's request)
        }

        void BuildRocks()
        {
            var parent = new GameObject("Rocks").transform;
            parent.SetParent(Root);
            var mats = new[]
            {
                Art.Lit(new Color(0.45f, 0.22f, 0.14f), 0.15f), Art.Lit(new Color(0.32f, 0.17f, 0.12f), 0.2f),
                Art.Lit(new Color(0.58f, 0.33f, 0.2f), 0.12f), Art.Lit(new Color(0.22f, 0.13f, 0.1f), 0.3f),
            };
            bool scanned = Lib && Lib.rocks.Count > 0;   // big rocks come from scanned models instead
            for (int i = 0; i < 800; i++)
            {
                float x, z;
                if (i % 3 == 0 && craters.Count > 1)
                {
                    // ejecta: blocks thrown around the rim of a crater
                    var c = craters[1 + rng.Next(craters.Count - 1)];
                    float a = R(0f, Mathf.PI * 2f), d = c.r * R(0.95f, 1.7f);
                    x = c.c.x + Mathf.Cos(a) * d; z = c.c.y + Mathf.Sin(a) * d;
                }
                else { x = R(20f, Size - 20f); z = R(20f, Size - 20f); }
                if (x < 20f || z < 20f || x > Size - 20f || z > Size - 20f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(Center.x, Center.z)) < 30f) continue;
                float s = 0.25f + Mathf.Pow((float)rng.NextDouble(), 3.2f) * (scanned ? 1.2f : 7f);
                var rock = Art.RockObject("Rock", parent, rng.Next(0, 12), mats[rng.Next(mats.Length)], s > 1.4f);
                rock.transform.rotation = Quaternion.Euler(R(-6f, 6f), 0f, R(-6f, 6f));
                if (!SeatOnSlope(rock.transform, x, z, s, R(0f, 360f), 0.15f)) { Object.Destroy(rock); continue; }
                rock.transform.localScale = new Vector3(s * R(0.8f, 1.3f), s, s * R(0.8f, 1.3f));
                if (s < 0.6f) rock.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---------------------------------------------------------- the ice quarry

        /// The big crater by the base hides the largest ice lens of Arcadia Planitia (seen by the orbital radar): it is
        /// why the UN put the lander down here. The UN's robot precursors opened it as a quarry before the crew came:
        /// the bowl is cut into benches 4 m high down to a deeper central pit, with a haul road going straight down
        /// from the rim on the base's side (no benches across it, so the rover and the commander can walk down).
        float Quarry(Vector2 p, float m)
        {
            float qd = Vector2.Distance(p, LakeCenter) / LakeRadius;
            if (qd >= 0.97f) return m;
            m -= 10f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.5f, qd)));         // the central pit
            float k = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.72f, 0.97f, qd)) * (1f - QuarryRoad(p));
            if (k <= 0f) return m;
            const float step = 4f;
            float q = m / step, f = Mathf.Floor(q);
            float bench = (f + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 0.97f, q - f))) * step;
            return Mathf.Lerp(m, bench, k);
        }

        /// 1 on the quarry's haul road (8 m wide, from the rim on the base's side down to the pit), 0 off it.
        public static float QuarryRoad(Vector2 p)
        {
            Vector2 dir = (new Vector2(Center.x, Center.z) - LakeCenter).normalized;
            Vector2 o = p - LakeCenter;
            float t = Vector2.Dot(o, dir);
            if (t < -8f || t > LakeRadius * 1.15f) return 0f;
            float side = (o - dir * t).magnitude;
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4f, 7f, side));
        }

        /// The quarry's benches get their cut ice faces: walking out from the centre along 720 rays, wherever the
        /// ground climbs from one bench to the next a stretch of sculpted wall (Toy.IceWallSculpture) is set at the
        /// foot of the riser, facing the pit, its top flush with the upper bench; one every ~4.3 m along each bench
        /// (they overlap), each turned and set back a little.
        /// The copies are merged into a few meshes (by sector and material); each stretch keeps a box collider and an
        /// inexhaustible IceRock (the walls are the quarry's ice: lasered or picked straight from the face).
        void BuildQuarryWalls()
        {
            var parent = new GameObject("QuarryWalls").transform;
            parent.SetParent(Root);
            const int Variants = Toy.IceWallVariants, Rays = 720, Sectors = 12;
            const float Step = 4f, Spacing = 4.3f;
            var meshes = new Mesh[Variants];
            var mats = new Material[Variants][];
            for (int v = 0; v < Variants; v++)
            {
                var src = Toy.IceWallSculpture(v).Build("Sdf_IceWall", parent, "ice_wall_" + v);
                meshes[v] = src.GetComponent<MeshFilter>().sharedMesh;
                mats[v] = src.GetComponent<MeshRenderer>().sharedMaterials;
                Object.Destroy(src);
            }
            var groups = new Dictionary<(int, Material), List<CombineInstance>>();
            var lastArc = new Dictionary<int, float>();
            Matrix4x4 inv = parent.worldToLocalMatrix;
            for (int i = 0; i < Rays; i++)
            {
                float th = i * Mathf.PI * 2f / Rays;
                var dir = new Vector2(Mathf.Cos(th), Mathf.Sin(th));
                int prev = int.MinValue;
                for (float r = LakeRadius * 0.1f; r < LakeRadius * 0.97f; r += 0.5f)
                {
                    Vector2 p = LakeCenter + dir * r;
                    float h = Ground(p.x, p.y).y;
                    int level = Mathf.FloorToInt(h / Step - 0.5f);     // benches lie at whole steps: a riser crosses the half
                    bool riser = prev != int.MinValue && level > prev;
                    prev = level;
                    if (!riser || QuarryRoad(p) > 0.05f) continue;
                    Vector2 pl = LakeCenter + dir * (r - 3f), ph = LakeCenter + dir * (r + 3f);
                    float low = Ground(pl.x, pl.y).y, high = Ground(ph.x, ph.y).y;
                    if (high - low < 2.2f) continue;                   // the benches fade out near the rim
                    // the foot of the riser: back down towards the pit while the ground is still above the lower bench
                    float foot = r;
                    for (int k = 0; k < 14; k++)
                    {
                        Vector2 q = LakeCenter + dir * (foot - 0.25f);
                        if (Ground(q.x, q.y).y <= low + 0.25f) break;
                        foot -= 0.25f;
                    }
                    float faceR = foot + 0.15f;
                    float arc = th * faceR;
                    if (lastArc.TryGetValue(level, out float last) && arc - last < Spacing) continue;
                    lastArc[level] = arc;

                    Vector2 fp = LakeCenter + dir * faceR;
                    float wallH = high - low + 0.5f;
                    var pos = new Vector3(fp.x, low - 0.35f, fp.y);
                    var rot = Quaternion.LookRotation(new Vector3(-dir.x, 0f, -dir.y)) * Quaternion.Euler(0f, R(-7f, 7f), 0f);
                    pos -= new Vector3(dir.x, 0f, dir.y) * R(0f, 0.35f);          // a ragged line, not a fence
                    float sx = R(0.95f, 1.1f);
                    var scale = new Vector3(sx, wallH / Toy.IceWallH, 1f);
                    int v = rng.Next(Variants);
                    int sector = Mathf.Min(Sectors - 1, (int)(th / (Mathf.PI * 2f) * Sectors));
                    var m = inv * Matrix4x4.TRS(pos, rot, scale);
                    for (int sm = 0; sm < meshes[v].subMeshCount && sm < mats[v].Length; sm++)
                    {
                        var key = (sector, mats[v][sm]);
                        if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = meshes[v], subMeshIndex = sm, transform = m });
                    }
                    // the stretch's collider and its ice
                    var face = new GameObject("IceFace");
                    face.transform.SetParent(parent, false);
                    face.transform.SetPositionAndRotation(pos, rot);
                    var col = face.AddComponent<BoxCollider>();
                    col.size = new Vector3(Toy.IceWallW * sx, wallH, Toy.IceWallT);
                    col.center = new Vector3(0f, wallH * 0.5f, -Toy.IceWallT * 0.5f);
                    IceRock.AddFace(face);
                }
            }
            foreach (var kv in groups)
            {
                var mesh = new Mesh { name = "QuarryWall_" + kv.Key.Item2.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                var g = new GameObject("QuarryWallMesh");
                g.transform.SetParent(parent, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                g.AddComponent<MeshRenderer>().sharedMaterial = kv.Key.Item2;
            }
        }

        /// True inside the quarry's ice (benches and pit), off its haul road.
        public static bool InQuarry(Vector2 p, float inner = 0.8f) =>
            Vector2.Distance(p, LakeCenter) < LakeRadius * inner && QuarryRoad(p) < 0.05f;

        static TerrainLayer iceLayer;

        /// The quarry's ice seen from above: blue-white water ice, dust caught in it in drifts and old layers, a net
        /// of fine cracks. Procedural and seamless (periodic value noise).
        static TerrainLayer IceLayer()
        {
            if (iceLayer) return iceLayer;
            const int N = 256;
            var rnd = new System.Random(777);
            float[][] grids = new float[3][];
            int[] periods = { 8, 16, 32 };
            for (int g = 0; g < 3; g++) { grids[g] = new float[periods[g] * periods[g]]; for (int i = 0; i < grids[g].Length; i++) grids[g][i] = (float)rnd.NextDouble(); }
            float Vn(int g, float u, float v)
            {
                int P = periods[g];
                float x = u * P, y = v * P;
                int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
                float fx = x - x0, fy = y - y0;
                fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
                float A(int xx, int yy) => grids[g][((yy % P + P) % P) * P + ((xx % P + P) % P)];
                return Mathf.Lerp(Mathf.Lerp(A(x0, y0), A(x0 + 1, y0), fx), Mathf.Lerp(A(x0, y0 + 1), A(x0 + 1, y0 + 1), fx), fy);
            }
            var col = new Color[N * N];
            var height = new float[N * N];
            Color clear = new Color(0.86f, 0.9f, 0.94f), deep = new Color(0.66f, 0.76f, 0.85f), dust = new Color(0.6f, 0.47f, 0.38f), crack = new Color(0.42f, 0.53f, 0.63f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n1 = Vn(0, u, v) * 0.6f + Vn(1, u, v) * 0.4f;
                    float n2 = Vn(1, u + 0.37f, v + 0.11f) * 0.5f + Vn(2, u, v) * 0.5f;
                    float n3 = Vn(2, u + 0.5f, v + 0.25f) * 0.65f + Vn(1, u + 0.2f, v + 0.6f) * 0.35f;
                    Color c = Color.Lerp(deep, clear, n1);
                    float d = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.72f, n2));
                    c = Color.Lerp(c, dust, d * 0.55f);
                    float k = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.006f, 0.03f, Mathf.Abs(n3 - 0.5f)));
                    c = Color.Lerp(c, crack, k * 0.6f);
                    c.a = 1f;
                    col[y * N + x] = c;
                    height[y * N + x] = n1 * 1.5f + d * 0.8f - k * 1.2f;
                }
            var nrm = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float hx = height[y * N + (x + 1) % N] - height[y * N + (x - 1 + N) % N];
                    float hy = height[((y + 1) % N) * N + x] - height[((y - 1 + N) % N) * N + x];
                    var v = new Vector3(-hx * 0.5f, -hy * 0.5f, 1f).normalized;
                    nrm[y * N + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f);
                }
            var diff = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "QuarryIce" };
            diff.SetPixels(col);
            diff.Apply(true);
            var nor = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, name = "QuarryIceNormal" };
            nor.SetPixels(nrm);
            nor.Apply(true);
            iceLayer = new TerrainLayer
            {
                diffuseTexture = diff,
                normalMapTexture = nor,
                normalScale = 0.5f,
                tileSize = new Vector2(7f, 7f),
                smoothness = 0.62f,
                metallic = 0f,
            };
            return iceLayer;
        }

        GameObject plantPrewarm;

        /// The plants that wake up as life spreads: the fifteen GMO bubble plants, no green one on this Mars. The
        /// draws taken from the world's random stream are the same as when they were scanned plants (so nothing else
        /// on the map moves); the kind of each plant and the little clumps round it come from their own stream.
        void BuildVegetation()
        {
            var parent = new GameObject("DormantVegetation").transform;
            parent.SetParent(Root);
            Sdf.FinishPending();                            // (the sculptures started at the beginning of the build)
            if (plantPrewarm) Object.Destroy(plantPrewarm);
            bool scans = Lib && Lib.plants.Count > 0;
            for (int i = 0; i < 450; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = Mathf.Sqrt((float)rng.NextDouble()) * 360f;
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                var n = Normal(x, z);
                if (n.y < 0.9f) continue;
                float size, threshold;
                Quaternion rot;
                if (scans)
                {
                    rng.Next(Lib.plants.Count);
                    size = R(0.3f, 1.1f);
                    rot = Quaternion.Euler(R(-4f, 4f), R(0f, 360f), R(-4f, 4f));
                    threshold = R(0.12f, 0.95f);
                }
                else
                {
                    rng.Next(0, 12); rng.Next(4);
                    size = Mathf.Lerp(0.3f, 1.1f, Mathf.InverseLerp(0.4f, 1.6f, R(0.4f, 1.6f)));
                    R(0.6f, 1.2f);
                    rot = Quaternion.Euler(0f, R(0f, 360f), 0f);
                    threshold = R(0.12f, 0.95f);
                }
                var own = new System.Random(i * 7919 + 17);
                int kind = own.Next(Toy.PlantVariants);
                float scale = Mathf.Lerp(0.75f, 1.35f, Mathf.InverseLerp(0.3f, 1.1f, size));
                Plant(parent, kind, Ground(x, z), rot, scale, threshold);
                // a few of its kind round it
                int extra = own.Next(0, 3);
                for (int k = 0; k < extra; k++)
                {
                    float ca = (float)own.NextDouble() * Mathf.PI * 2f, cd = 0.5f + (float)own.NextDouble() * 1.1f;
                    float cx = x + Mathf.Cos(ca) * cd, cz = z + Mathf.Sin(ca) * cd;
                    float yaw = (float)own.NextDouble() * 360f, sc = scale * (0.55f + 0.35f * (float)own.NextDouble());
                    if (Normal(cx, cz).y < 0.9f) continue;
                    Plant(parent, kind, Ground(cx, cz), Quaternion.Euler(0f, yaw, 0f), sc, Mathf.Min(0.97f, threshold + 0.03f * (k + 1)));
                }
            }
        }

        /// One dormant bubble plant, culled when it gets small on screen.
        void Plant(Transform parent, int kind, Vector3 at, Quaternion rot, float scale, float threshold)
        {
            var plant = Toy.BubblePlant(kind, parent, 25f, true);
            plant.SetPositionAndRotation(at + Vector3.down * 0.01f, rot);
            plant.localScale = Vector3.one * scale;
            var rends = plant.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                var lod = plant.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.012f, rends) });
                lod.RecalculateBounds();
            }
            plant.gameObject.SetActive(false);
            Vegetation.Add((plant.gameObject, threshold));
        }

        static TerrainLayer foamLayer;

        /// The bubble art direction's "mousse" in place of the green grass: as life spreads, the soap of the GMO plants
        /// foams over the regolith in a carpet of little pearly bubbles. A tile made once in code: colour and normals.
        static TerrainLayer FoamLayer()
        {
            if (foamLayer) return foamLayer;
            const int N = 256;
            var height = new float[N * N];
            var col = new Color[N * N];
            Color ground = new Color(0.5f, 0.35f, 0.33f);                  // damp regolith between the bubbles
            for (int i = 0; i < col.Length; i++) col[i] = ground;
            // soft pastel films, not white: in full sun anything brighter reads as snow
            Color[] pastel = { new Color(0.7f, 0.6f, 0.76f), new Color(0.78f, 0.58f, 0.64f), new Color(0.8f, 0.64f, 0.54f),
                               new Color(0.62f, 0.66f, 0.78f), new Color(0.76f, 0.7f, 0.64f) };
            float S(float e0, float e1, float v) { float t = Mathf.Clamp01((v - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
            var rnd = new System.Random(4242);
            for (int b = 0; b < 300; b++)
            {
                float cx = (float)rnd.NextDouble() * N, cy = (float)rnd.NextDouble() * N;
                float r = 2f + (float)System.Math.Pow(rnd.NextDouble(), 2.4) * 8f;
                Color c = pastel[rnd.Next(pastel.Length)];
                int r0 = Mathf.CeilToInt(r);
                for (int dy = -r0; dy <= r0; dy++)
                    for (int dx = -r0; dx <= r0; dx++)
                    {
                        float dd = Mathf.Sqrt(dx * dx + dy * dy) / r;
                        if (dd > 1f) continue;
                        int px = (((int)cx + dx) % N + N) % N, py = (((int)cy + dy) % N + N) % N;     // wrapped: the tile repeats
                        int idx = py * N + px;
                        float dome = Mathf.Sqrt(1f - dd * dd) * r;
                        if (dome <= height[idx]) continue;                   // the nearer bubble wins
                        height[idx] = dome;
                        // a soap bubble seen from above: tinted in the middle, a bright film towards its rim, a glint
                        float film = S(0.55f, 0.97f, dd);
                        Color p = Color.Lerp(Color.Lerp(ground, c, 0.5f), Color.Lerp(c, Color.white, 0.15f), film);
                        float gx = dx / r + 0.38f, gy = dy / r - 0.38f;
                        p += Color.white * (0.12f * Mathf.Exp(-(gx * gx + gy * gy) * 40f));
                        p.a = 1f;
                        col[idx] = p;
                    }
            }
            var nrm = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float hx = height[y * N + (x + 1) % N] - height[y * N + (x - 1 + N) % N];
                    float hy = height[((y + 1) % N) * N + x] - height[((y - 1 + N) % N) * N + x];
                    var v = new Vector3(-hx * 0.5f, -hy * 0.5f, 1f).normalized;
                    nrm[y * N + x] = new Color(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f, 1f);
                }
            var diff = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "FoamMoss" };
            diff.SetPixels(col);
            diff.Apply(true);
            var nor = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, name = "FoamMossNormal" };
            nor.SetPixels(nrm);
            nor.Apply(true);
            foamLayer = new TerrainLayer
            {
                diffuseTexture = diff,
                normalMapTexture = nor,
                normalScale = 0.6f,
                tileSize = new Vector2(1.5f, 1.5f),
                smoothness = 0.5f,
                metallic = 0f,
            };
            return foamLayer;
        }

        // ------------------------------------------------------- dig sites

        public bool RandomSitePosition(Vector3 avoid, out Vector3 pos)
        {
            for (int tries = 0; tries < 40; tries++)
            {
                // most of the fossils lie in the dust storm round the base (fog of war): headlamps or vacuum to get them
                float fogR = DustFog.Radius;
                float a = R(0f, Mathf.PI * 2f);
                float d = fogR < 330f && rng.NextDouble() < 0.65 ? R(fogR + 20f, 390f) : R(35f, Mathf.Clamp(fogR - 10f, 60f, 350f));
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                if (Normal(x, z).y < 0.85f) continue;
                pos = Ground(x, z);
                if (Vector3.Distance(pos, avoid) < 50f) continue;
                if (Vector2.Distance(new Vector2(x, z), LakeCenter) < LakeRadius * 0.8f && rng.NextDouble() < 0.7) continue;
                return true;
            }
            pos = Vector3.zero;
            return false;
        }
    }
}
