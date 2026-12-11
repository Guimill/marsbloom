using System.Collections;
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
        /// How much of the ice crater's ice shows at each splatmap texel (0..1).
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

        public void Build() { var e = BuildRoutine(null); while (e.MoveNext()) { } }

        /// The same, one step a frame, telling `step` how far it got (0..1) and what it does (the loading screen).
        public IEnumerator BuildRoutine(System.Action<float, string> step)
        {
            Current = this;
            Root = new GameObject("World").transform;
            plantPrewarm = Toy.PrewarmBubblePlants();       // the fifteen bubble plants, sculpted meanwhile in the background
            step?.Invoke(0f, L.T("Relevé du terrain", "Surveying the terrain"));
            yield return null;
            // the heights are pure maths: computed on worker threads, the loading screen moving meanwhile
            PlanCraters();
            var heights = System.Threading.Tasks.Task.Run(() => ComputeHeights(true));
            while (!heights.IsCompleted) yield return null;
            FinishTerrain(heights.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? heights.Result : ComputeHeights(false));
            ShipPos = Ground(Center.x, Center.z);
            SpawnPos = ShipPos + new Vector3(0f, 0.2f, -14f);
            step?.Invoke(0.4f, L.T("Atterrissage du vaisseau", "Landing the lander"));
            yield return null;
            Ship.Build(ShipPos, Root);
            step?.Invoke(0.55f, L.T("Pose des rochers", "Placing the rocks"));
            yield return null;
            var rocks = BuildRocks();
            while (rocks.MoveNext()) yield return null;
            step?.Invoke(0.7f, L.T("Végétation et décor", "Vegetation and scenery"));
            yield return null;
            BuildVegetation();
            var decor = BuildDecor();
            while (decor.MoveNext()) yield return null;
            if (RockSkirt != null) PaintTerrain(Terrain.terrainData, paintedGreen);     // the gravel round the rocks' feet
            step?.Invoke(0.85f, L.T("Épaves et cristaux", "Wrecks and crystals"));
            yield return null;
            BuildWrecksAndCrystals();
            step?.Invoke(0.95f, L.T("Lieux remarquables", "Landmarks"));
            yield return null;
            Places.Build(this, rng);
            step?.Invoke(1f, null);
        }

        ModelLibrary Lib => ModelLibrary.Current;

        /// Scanned boulders and petrified trunks from the model library (no camp round the lander). Each boulder sits
        /// in the ground rather than on it: sunk deeper on one side, a few chips of the same stone half buried round
        /// its foot, and the gravel of the slopes' texture creeping out from under it into the dust.
        IEnumerator BuildDecor()
        {
            var lib = Lib;
            if (!lib) yield break;
            var parent = new GameObject("Decor").transform;
            parent.SetParent(Root);
            var feet = new System.Random(4242);        // (its own dice: the map's layout stays the same as before)
            var bed = new System.Random(5151);         // (and the bedded stones and outcrops theirs)
            float FR(float a, float b) => a + (float)feet.NextDouble() * (b - a);
            float slice = Time.realtimeSinceStartup;

            for (int i = 0; lib.rocks.Count > 0 && i < 95; i++)
            {
                float a = R(0f, Mathf.PI * 2f), d = R(35f, 420f);
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                float size = Mathf.Lerp(1.2f, 9f, Mathf.Pow((float)rng.NextDouble(), 2.2f));
                var model = lib.rocks[rng.Next(lib.rocks.Count)];
                var rock = ModelFit.Spawn(model, parent, size, false, Quaternion.Euler(R(-6f, 6f), 0f, R(-6f, 6f)), 0.012f, true, true);
                if (!SeatOnSlope(rock, x, z, size, R(0f, 360f), FR(0.15f, 0.26f))) { Object.Destroy(rock.gameObject); continue; }
                ModelFit.AddBoxCollider(rock, 0.7f);                 // every rock is solid now (exact mesh collision)
                StampSkirt(x, z, size * 0.75f, 0.8f);
                // chips of the same stone round its foot, half buried
                int chips = size < 2.2f ? 0 : Mathf.Min(6, 1 + Mathf.RoundToInt(size * 0.55f));
                for (int k = 0; k < chips; k++)
                {
                    float pa = FR(0f, Mathf.PI * 2f), pd = size * FR(0.45f, 0.85f);
                    float px = x + Mathf.Cos(pa) * pd, pz = z + Mathf.Sin(pa) * pd;
                    float ps = size * FR(0.05f, 0.13f);
                    var chip = ModelFit.Spawn(model, parent, ps, false, Quaternion.Euler(FR(0f, 360f), FR(0f, 360f), FR(0f, 360f)), 0.012f, true, true);
                    if (!SeatOnSlope(chip, px, pz, ps, FR(0f, 360f), 0.35f, 0.9f, 0.3f)) { Object.Destroy(chip.gameObject); continue; }
                    if (ps < 0.45f) foreach (var r in chip.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                }
                if (size >= 1.8f) BedStones(model, parent, x, z, size, bed);
                if (Time.realtimeSinceStartup - slice > 0.03f) { yield return null; slice = Time.realtimeSinceStartup; }
            }

            // outcrops: the bedrock breaking through the dust here and there, a short line of tilted slabs
            for (int i = 0; lib.rocks.Count > 0 && i < 48; i++)
            {
                float a = (float)bed.NextDouble() * Mathf.PI * 2f, d = 45f + (float)bed.NextDouble() * 380f;
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                if (x < 25f || z < 25f || x > Size - 25f || z > Size - 25f || Normal(x, z).y < 0.82f) continue;
                Outcrop(lib.rocks, parent, x, z, bed);
                if (Time.realtimeSinceStartup - slice > 0.03f) { yield return null; slice = Time.realtimeSinceStartup; }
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
        }

        /// The chunky scanned boulders and the flat slabs, by name (the pale moon rocks are left out of the bedrock).
        static bool Slab(GameObject r) => r && (r.name.StartsWith("namaqualand_boulder_02") || r.name.StartsWith("namaqualand_boulder_03") || r.name.StartsWith("namaqualand_boulder_04"));      // (05 has a pale bleached top: loaves of bread)
        static bool Bedrock(GameObject r) => r && r.name.StartsWith("namaqualand");

        /// A boulder that belongs to the ground: slabs of the same stone bedded round its foot, laid along the
        /// terrain, flattened, leaning against it, sunk a quarter of their thickness, and the gravel texture under
        /// them, so it looks like the top of something buried rather than a stone dropped on the dust.
        void BedStones(GameObject model, Transform parent, float x, float z, float size, System.Random dice)
        {
            float D(float lo, float hi) => lo + (float)dice.NextDouble() * (hi - lo);
            int n = Mathf.Clamp(Mathf.RoundToInt(1.5f + size * 0.7f), 3, 8);
            float phase = D(0f, 360f);
            for (int k = 0; k < n; k++)
            {
                float ang = (phase + k * 360f / n + D(-20f, 20f)) * Mathf.Deg2Rad, dist = size * D(0.38f, 0.6f);
                float px = x + Mathf.Cos(ang) * dist, pz = z + Mathf.Sin(ang) * dist;
                var normal = Normal(px, pz);
                if (normal.y < 0.6f) continue;
                var toward = new Vector3(x - px, 0f, z - pz).normalized;
                var up = (normal + toward * D(0.08f, 0.25f)).normalized;                 // leaning on the boulder (not so far its open underside shows)
                float ss = size * D(0.32f, 0.55f);
                var st = ModelFit.Spawn(model, parent, ss, false, Quaternion.Euler(0f, D(0f, 360f), 0f), 0.015f, ss > 0.8f, true);
                st.rotation = Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0f, D(0f, 360f), 0f);
                st.localScale = new Vector3(1f, D(0.45f, 0.7f), 1f);
                st.position = Ground(px, pz) - up * ss * D(0.06f, 0.12f);
                if (ss > 1.1f) ModelFit.AddBoxCollider(st, 0.7f);
                StampSkirt(px, pz, ss * 0.7f, 0.45f);
            }
        }

        /// A bedrock outcrop: five to eight slabs in a short line along a strike direction, all dipping a little the same way
        /// (a layer of rock breaking the surface), touching, the middle ones bigger, each sunk to half its thickness,
        /// with a little gravel round them. Two of the flat scanned slabs per outcrop.
        void Outcrop(List<GameObject> rocks, Transform parent, float x, float z, System.Random dice)
        {
            float D(float lo, float hi) => lo + (float)dice.NextDouble() * (hi - lo);
            var pool = rocks.FindAll(Slab);
            if (pool.Count == 0) pool = rocks.FindAll(Bedrock);
            if (pool.Count == 0) return;
            var a = pool[dice.Next(pool.Count)]; var b = pool[dice.Next(pool.Count)];
            float strike = D(0f, 360f), dip = D(2f, 8f), scale = D(1.1f, 2f);     // (a steeper dip shows the scans' open undersides)
            var along = Quaternion.Euler(0f, strike, 0f) * Vector3.forward;
            int n = 5 + dice.Next(4);
            for (int k = 0; k < n; k++)
            {
                float t = n == 1 ? 0f : k / (n - 1f) - 0.5f;                            // -0.5 .. 0.5 along the line
                if (dice.NextDouble() < 0.15) continue;                                     // a gap in the layer now and then
                var across = new Vector3(-along.z, 0f, along.x) * D(-0.6f, 0.6f) * scale;     // not a ruled line
                float run = (t + D(-0.12f, 0.12f)) * n * 0.6f * scale;
                float px = x + along.x * run + across.x, pz = z + along.z * run + across.z;
                var normal = Normal(px, pz);
                if (normal.y < 0.7f) continue;
                float ss = scale * Mathf.Lerp(1.4f, 0.75f, Mathf.Abs(t) * 2f) * D(0.85f, 1.15f);
                // dipping: the slab's up turned about the strike line, the same way for the whole outcrop
                var up = Quaternion.AngleAxis(dip + D(-6f, 6f), along) * normal;
                var st = ModelFit.Spawn(dice.NextDouble() < 0.5 ? a : b, parent, ss, false, Quaternion.Euler(0f, D(-40f, 40f), 0f), 0.015f, ss > 0.8f, true);
                st.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(along, up), up);
                st.localScale = new Vector3(1f, D(0.6f, 0.85f), 1f);
                st.position = Ground(px, pz) - up * ss * D(0.1f, 0.15f);         // (half their thickness under the dust)
                if (ss > 1.1f) ModelFit.AddBoxCollider(st, 0.7f);
                StampSkirt(px, pz, ss * 0.7f, 0.45f);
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

        void BuildTerrain() { PlanCraters(); FinishTerrain(ComputeHeights(false)); }

        /// The craters: their places and sizes come from the seed (main thread, always in the same order).
        void PlanCraters()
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

        }

        const int HeightRes = 513;

        /// The heightmap, normalised 0..1 (pure maths on the craters and the noise): its rows computed in parallel on
        /// worker threads at load (`parallel`), or one after another.
        float[,] ComputeHeights(bool parallel)
        {
            const int res = HeightRes;
            var h = new float[res, res];
            float flatH = -1f;
            Vector2 center = new Vector2(Center.x, Center.z);

            System.Action<int> row = iz =>
            {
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
            };
            if (parallel) System.Threading.Tasks.Parallel.For(0, res, row);
            else for (int iz = 0; iz < res; iz++) row(iz);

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
            return h;
        }

        /// The Terrain from its heights: texture layers, splatmap masks, the object (Unity: main thread).
        void FinishTerrain(float[,] h)
        {
            var td = new TerrainData { heightmapResolution = HeightRes };
            td.size = new Vector3(Size, Height, Size);
            td.SetHeights(0, 0, h);

            // texture layers: 0 dust, 1 rock, 2 green (painted later), 3 cliff (steep slopes), 4 the crater's ice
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
                // bare ice all down the inner slopes, in patches on the dusty floor, fading out before the rim
                float slopes = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0.84f, 0.98f, qd));
                float floorPatch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.6f, Fbm(nx * 25f, ny * 25f, 3)));
                IceMask[y, x] = slopes * Mathf.Lerp(floorPatch, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.58f, qd)));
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
        /// Where the bubble foam covers the ground (0..1 per alphamap cell, [z, x]), as last painted: GroundFizz lets
        /// little bubbles rise out of it.
        public float[,] FoamMap { get; private set; }
        public float PaintedGreen => paintedGreen;

        /// The foam's weight at a world point (0 where there is none, or before any is painted).
        public float FoamAt(Vector3 p)
        {
            if (FoamMap == null || !Terrain) return 0f;
            Vector3 o = Terrain.transform.position;
            int x = Mathf.Clamp(Mathf.RoundToInt((p.x - o.x) / Size * (AlphaRes - 1)), 0, AlphaRes - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt((p.z - o.z) / Size * (AlphaRes - 1)), 0, AlphaRes - 1);
            return FoamMap[z, x];
        }

        public void PaintTerrain(TerrainData td, float green)
        {
            paintedGreen = green;
            var map = new float[AlphaRes, AlphaRes, 5];
            var foam = new float[AlphaRes, AlphaRes];
            for (int y = 0; y < AlphaRes; y++)
            for (int x = 0; x < AlphaRes; x++)
            {
                float steep = Steepness[y, x];
                float rock = Mathf.InverseLerp(18f, 34f, steep);
                rock = Mathf.Max(rock, Mathf.InverseLerp(0.62f, 0.75f, GreenNoise[y, x]) * 0.6f);
                if (RockSkirt != null) rock = Mathf.Max(rock, RockSkirt[y, x]);
                float g = Mathf.Clamp01((green * 1.6f - GreenNoise[y, x]) * 3f) * (1f - rock);
                float dust = Mathf.Max(0f, 1f - rock - g);
                // slopes: two rock textures mixed over large patches (no visible tiling), the layered cliff
                // texture taking over on the steepest faces
                float cliffK = Mathf.Clamp01(Mathf.InverseLerp(30f, 48f, steep) * 0.7f + Mathf.InverseLerp(0.42f, 0.62f, MacroNoise[y, x]) * 0.75f);
                map[y, x, 0] = dust;
                map[y, x, 1] = rock * (1f - cliffK);
                map[y, x, 2] = g;
                map[y, x, 3] = rock * cliffK;
                // the ice crater: its slopes are bare ice
                float ice = IceMask != null ? IceMask[y, x] : 0f;
                for (int l = 0; l < 4; l++) map[y, x, l] *= 1f - ice;
                map[y, x, 4] = ice;
                foam[y, x] = map[y, x, 2];
            }
            td.SetAlphamaps(0, 0, map);
            FoamMap = foam;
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

        /// The procedural faceted brown rocks (Art.Rock) are off the map (2026-12-06, at the user's request: they read
        /// as flat low-poly slabs). The scanned boulders (PlaceScanned) stay. Set true to bring them back.
        const bool FacetedRocks = false;

        IEnumerator BuildRocks()
        {
            if (!FacetedRocks) yield break;
            float slice = Time.realtimeSinceStartup;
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
                if (s > 0.9f) StampSkirt(x, z, s * 0.8f, 0.5f);
                if (Time.realtimeSinceStartup - slice > 0.03f) { yield return null; slice = Time.realtimeSinceStartup; }
            }
        }

        /// The gravel round the rocks' feet (0..1 per splatmap texel), worked into the slopes' rock texture by
        /// PaintTerrain, so the rocks sit in the ground instead of on it.
        float[,] RockSkirt;
        float paintedGreen;

        /// Gravel round a rock: a ragged patch of the rocky texture creeping out from under it into the dust.
        void StampSkirt(float x, float z, float radius, float strength)
        {
            if (RockSkirt == null) RockSkirt = new float[AlphaRes, AlphaRes];
            float texel = Size / (AlphaRes - 1f), reach = radius * 1.8f;
            int x0 = Mathf.Max(0, (int)((x - reach) / texel)), x1 = Mathf.Min(AlphaRes - 1, (int)((x + reach) / texel) + 1);
            int z0 = Mathf.Max(0, (int)((z - reach) / texel)), z1 = Mathf.Min(AlphaRes - 1, (int)((z + reach) / texel) + 1);
            for (int iy = z0; iy <= z1; iy++)
                for (int ix = x0; ix <= x1; ix++)
                {
                    float wx = ix * texel, wz = iy * texel;
                    float d = Mathf.Sqrt((wx - x) * (wx - x) + (wz - z) * (wz - z)) / Mathf.Max(0.1f, radius);
                    float ragged = (Mathf.PerlinNoise(wx * 0.35f + 11f, wz * 0.35f - 7f) - 0.5f) * 0.9f;
                    float w = strength * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.8f, d + ragged)));
                    if (w > RockSkirt[iy, ix]) RockSkirt[iy, ix] = w;
                }
        }

        // ---------------------------------------------------------- the ice crater

        /// The big crater by the base hides the largest ice lens of Arcadia Planitia (seen by the orbital radar): it is
        /// why the UN put the lander down here. The ice shows on its inner slopes (and in patches on its dusty floor):
        /// that bare ice is minable, shot with the laser or hit with the pick, and never runs out (IceRock.CraterIce).
        /// How much ice shows at a point (0..1), from the splatmap's ice mask.
        public float IceAt(Vector3 p)
        {
            if (IceMask == null) return 0f;
            int x = Mathf.Clamp(Mathf.RoundToInt(p.x / Size * (AlphaRes - 1)), 0, AlphaRes - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(p.z / Size * (AlphaRes - 1)), 0, AlphaRes - 1);
            return IceMask[y, x];
        }

        /// True inside the ice crater, within `inner` of its radius.
        public static bool InIceCrater(Vector2 p, float inner = 0.9f) => Vector2.Distance(p, LakeCenter) < LakeRadius * inner;

        static TerrainLayer iceLayer;

        /// The crater's ice seen from above: blue-white water ice, dust caught in it in drifts and old layers, a net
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
            var diff = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "CraterIce" };
            diff.SetPixels(col);
            diff.Apply(true);
            var nor = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, name = "CraterIceNormal" };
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
            Color ground = new Color(0.46f, 0.29f, 0.23f);                 // damp regolith between the bubbles
            // (URP's terrain reads the diffuse alpha as smoothness: at 1 the foam was a mirror and the sun drew a long
            // glint like a beam across it. Damp ground a little sheen, the bubbles a little more.)
            ground.a = 0.22f;
            for (int i = 0; i < col.Length; i++) col[i] = ground;
            // soft pastel films, not white: in full sun anything brighter reads as snow
            Color[] pastel = { new Color(0.7f, 0.6f, 0.76f), new Color(0.78f, 0.58f, 0.64f), new Color(0.8f, 0.64f, 0.54f),
                               new Color(0.62f, 0.66f, 0.78f), new Color(0.76f, 0.7f, 0.64f) };
            float S(float e0, float e1, float v) { float t = Mathf.Clamp01((v - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
            var rnd = new System.Random(4242);
            // the foam gathers in clusters (where the soap seeps up), a few strays between them; small bubbles,
            // tinted only a little, so from standing height it reads as damp foamy ground, not as dots
            var spots = new List<(float x, float y, float r)>();
            for (int k = 0; k < 18; k++)
            {
                float kx = (float)rnd.NextDouble() * N, ky = (float)rnd.NextDouble() * N, kr = 6f + (float)rnd.NextDouble() * 12f;
                int n = 8 + rnd.Next(14);
                for (int j = 0; j < n; j++)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, d = (float)System.Math.Pow(rnd.NextDouble(), 0.7) * kr;
                    spots.Add((kx + Mathf.Cos(a) * d, ky + Mathf.Sin(a) * d, 1.2f + (float)System.Math.Pow(rnd.NextDouble(), 2.2) * 3.6f * (1f - d / (kr * 1.3f))));
                }
            }
            for (int k = 0; k < 30; k++) spots.Add(((float)rnd.NextDouble() * N, (float)rnd.NextDouble() * N, 0.9f + (float)rnd.NextDouble() * 1.3f));
            foreach (var spot in spots)
            {
                float cx = spot.x, cy = spot.y;
                float r = spot.r;
                Color c = Color.Lerp(pastel[rnd.Next(pastel.Length)], ground, 0.55f);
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
                        p.a = Mathf.Lerp(0.3f, 0.55f, film);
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
                float d = fogR < 330f && rng.NextDouble() < 0.45 ? R(fogR + 20f, 390f) : R(35f, Mathf.Clamp(fogR - 10f, 60f, 350f));
                float x = Center.x + Mathf.Cos(a) * d, z = Center.z + Mathf.Sin(a) * d;
                if (Normal(x, z).y < 0.85f) continue;
                pos = Ground(x, z);
                if (Vector3.Distance(pos, avoid) < 30f) continue;
                if (Vector2.Distance(new Vector2(x, z), LakeCenter) < LakeRadius * 0.8f && rng.NextDouble() < 0.7) continue;
                return true;
            }
            pos = Vector3.zero;
            return false;
        }
    }
}
