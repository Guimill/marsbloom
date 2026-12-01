using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// A block of water ice - or a nitrate crust (nitrate = true) that releases N2 when broken.
    /// Mined with the ice pick (close) or the mining laser (ranged).
    public class IceRock : MonoBehaviour
    {
        public bool nitrate;
        public string Label => nitrate ? $"Nitrates — {litres:0} kg restants (libèrent du N₂)" : $"Glace — {litres:0} L restants";
        public static readonly List<IceRock> All = new List<IceRock>();
        public float litres, maxLitres;
        Transform visual;
        Vector3 baseScale;
        float sizeK = 1f, punch, shake;
        public float Size { get; private set; }
        /// A block cut in the ice quarry (it comes back in the quarry when mined out).
        public bool Quarry { get; private set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// A block of the ice quarry: cut square by the UN's robot precursors, on a bench of the crater.
        public static IceRock SpawnBlock(Vector3 ground, Transform parent, float size, float yaw)
        {
            var go = new GameObject("IceBlock");
            go.transform.SetParent(parent);
            go.transform.position = ground;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            var iceRock = go.AddComponent<IceRock>();
            iceRock.maxLitres = iceRock.litres = Mathf.Round(40f * size * size);      // dense, clean ice: more than a boulder
            iceRock.Size = size;
            iceRock.Quarry = true;
            var vis = new GameObject("Visual").transform;
            vis.SetParent(go.transform, false);
            iceRock.visual = vis;
            int variant = Random.Range(0, BlockDims.Length);
            var holder = new GameObject("Block").transform;
            holder.SetParent(vis, false);
            holder.localScale = Vector3.one * size * 0.62f;
            BlockSculpture(variant).BuildAsync("Sdf_IceBlock", holder, "ice_block_" + variant);
            var col = go.AddComponent<BoxCollider>();
            Vector3 dims = BlockDims[variant] * size * 0.62f;
            col.size = dims;
            col.center = Vector3.up * dims.y * 0.5f;
            iceRock.baseScale = vis.localScale;
            Art.Particles("Frost", go.transform, Vector3.up * dims.y, new Color(0.85f, 0.95f, 1f, 0.3f), 1.5f, 0.5f * size, 0.2f, 3f, -0.01f);
            return iceRock;
        }

        static readonly Vector3[] BlockDims = { new Vector3(1.6f, 1f, 1.1f), new Vector3(1.25f, 1.2f, 1.05f), new Vector3(2f, 0.8f, 1f) };
        static Material blockIce, blockCut, blockDust, blockDark;

        /// A quarried ice block (1 unit ~ the block's height): clean blue-white water ice cut square, edges softened
        /// by sublimation. Story details: two saw kerfs across the top (the robot cutter's blade), a row of half drill
        /// holes along one top edge where it was split off the bench (feather-and-wedge, like any stone quarry),
        /// darker bands of dust laid down in the ice over ancient winters; one corner knocked off when it fell.
        static Sdf BlockSculpture(int variant)
        {
            if (!blockIce)
            {
                blockIce = Art.Lit(new Color(0.8f, 0.88f, 0.95f), 0.82f);
                blockCut = Art.Lit(new Color(0.66f, 0.82f, 0.96f), 0.9f);
                blockDust = Art.Lit(new Color(0.62f, 0.52f, 0.46f), 0.45f);
                blockDark = Art.Lit(new Color(0.36f, 0.46f, 0.56f), 0.7f);
            }
            Vector3 d = BlockDims[variant];
            var s = new Sdf(0.022f);
            s.Box(blockIce, Vector3.up * d.y * 0.5f, d, 0.07f);
            // the dust bands of old winters, across every face (a thin one, a wider one)
            s.PaintBox(blockDust, Vector3.up * d.y * 0.36f, new Vector3(d.x + 0.2f, 0.05f, d.z + 0.2f));
            s.PaintBox(blockDust, Vector3.up * d.y * 0.7f, new Vector3(d.x + 0.2f, 0.022f, d.z + 0.2f));
            // two saw kerfs across the top
            for (int k = -1; k <= 1; k += 2)
                s.CutBox(new Vector3(k * d.x * 0.22f, d.y, 0f), new Vector3(0.045f, 0.09f, d.z + 0.1f), 0.01f, default, 0f, blockDark);
            // half drill holes along the top front edge, where it was split from the bench
            int holes = Mathf.Max(3, Mathf.RoundToInt(d.x / 0.28f));
            for (int i = 0; i < holes; i++)
            {
                float x = Mathf.Lerp(-d.x * 0.5f + 0.16f, d.x * 0.5f - 0.16f, holes > 1 ? i / (holes - 1f) : 0.5f);
                s.CutCyl(new Vector3(x, d.y - 0.2f, -d.z * 0.5f), 0.045f, 0.42f, 0.01f, default, 0f, blockCut);
            }
            // a corner knocked off
            s.CutBall(new Vector3(d.x * 0.5f, d.y, d.z * 0.5f), 0.26f, 0.03f, blockCut);
            return s;
        }

        public static IceRock Spawn(Vector3 ground, Transform parent, float size, bool nitrate = false)
        {
            var go = new GameObject(nitrate ? "NitrateRock" : "IceRock");
            go.transform.SetParent(parent);
            go.transform.position = ground;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var iceRock = go.AddComponent<IceRock>();
            iceRock.maxLitres = iceRock.litres = Mathf.Round(25f * size * size);
            iceRock.Size = size;
            iceRock.nitrate = nitrate;

            var vis = new GameObject("Visual").transform;
            vis.SetParent(go.transform, false);
            iceRock.visual = vis;
            if (!BuildScanned(vis, size, nitrate))
            {
                BuildBoulder(vis, size, nitrate);
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.75f * size;
                col.center = Vector3.up * 0.35f * size;
            }
            iceRock.baseScale = vis.localScale;
            Art.Particles(nitrate ? "Fumes" : "Frost", go.transform, Vector3.up * 0.4f * size,
                nitrate ? new Color(0.95f, 1f, 0.8f, 0.3f) : new Color(0.85f, 0.95f, 1f, 0.35f), nitrate ? 3f : 2f, 0.5f * size, 0.2f, 3f, -0.01f);
            return iceRock;
        }

        /// The same scanned boulders as the rest of the map (Poly Haven), with their colours baked over: a comet
        /// chunk (dark dusty rock sheathed in blue-white ice) or a pale yellow-green nitrate crust. The textures are
        /// made by Tools/bake_rock_tints.py into Resources/RockTints/<rock>_ice|_nitrate. Exact mesh collision.
        static bool BuildScanned(Transform vis, float size, bool nitrate)
        {
            var lib = ModelLibrary.Current;
            if (!lib) return false;
            var choices = new List<GameObject>();
            foreach (var r in lib.rocks) if (r && Tint(r, nitrate)) choices.Add(r);
            if (choices.Count == 0) return false;
            var prefab = choices[Random.Range(0, choices.Count)];
            var m = ModelFit.Spawn(prefab, vis, size * 1.55f, false, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), 0f, true, true);
            m.localPosition = Vector3.down * 0.12f * size;
            var tex = Tint(prefab, nitrate);
            foreach (var r in m.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Tinted(mats[i], tex, nitrate);
                r.sharedMaterials = mats;
            }
            ModelFit.AddTightColliders(m);
            return true;
        }

        static readonly Dictionary<string, Texture2D> tints = new Dictionary<string, Texture2D>();
        static readonly Dictionary<(Material, Texture2D), Material> tinted = new Dictionary<(Material, Texture2D), Material>();

        /// Baked texture for this rock model, or null (the clusters and unknown rocks have none).
        static Texture2D Tint(GameObject prefab, bool nitrate)
        {
            string id = prefab.name.EndsWith("_1k") ? prefab.name.Substring(0, prefab.name.Length - 3) : prefab.name;
            string key = id + (nitrate ? "_nitrate" : "_ice");
            if (!tints.TryGetValue(key, out var t)) tints[key] = t = Resources.Load<Texture2D>("RockTints/" + key);
            return t;
        }

        static Material Tinted(Material src, Texture2D tex, bool nitrate)
        {
            if (!src) return src;
            if (tinted.TryGetValue((src, tex), out var m)) return m;
            m = new Material(src) { name = src.name + (nitrate ? " (nitrates)" : " (glace)") };
            foreach (var p in new[] { "baseColorTexture", "_BaseMap", "_MainTex" }) if (m.HasProperty(p)) m.SetTexture(p, tex);
            foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" }) if (m.HasProperty(p)) m.SetColor(p, Color.white);
            float rough = nitrate ? 0.85f : 0.55f;            // ice catches the light more than dry salt
            if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", rough);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 1f - rough);
            tinted[(src, tex)] = m;
            return m;
        }

        /// Fallback when no scanned rock is available: a lumpy boulder assembled from rock meshes.
        static void BuildBoulder(Transform vis, float size, bool nitrate)
        {
            var ice = nitrate ? Art.Lit(new Color(0.84f, 0.86f, 0.52f), 0.35f) : Art.Lit(new Color(0.78f, 0.86f, 0.93f), 0.6f);
            var dirty = nitrate ? Art.Lit(new Color(0.62f, 0.66f, 0.38f), 0.25f) : Art.Lit(new Color(0.56f, 0.61f, 0.67f), 0.35f);
            var grit = nitrate ? Art.Lit(new Color(0.3f, 0.22f, 0.12f), 0.2f) : Art.Lit(new Color(0.15f, 0.14f, 0.15f), 0.2f);
            var gloss = nitrate ? Art.Emissive(new Color(0.75f, 0.95f, 0.35f), new Color(0.15f, 0.3f, 0.02f)) : Art.Lit(new Color(0.86f, 0.95f, 1f), 0.93f);
            var body = Art.RockObject("Ice", vis, Random.Range(0, 12), ice, false);
            body.transform.localScale = new Vector3(1.35f, 0.9f, 1.15f) * size;
            body.transform.localPosition = Vector3.up * 0.24f * size;
            body.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
            // second lobe: comet nuclei are often lumpy and bi-lobed
            var lobe = Art.RockObject("Lobe", vis, Random.Range(0, 12), dirty, false);
            float la = Random.Range(0f, Mathf.PI * 2f);
            lobe.transform.localScale = new Vector3(0.95f, 0.7f, 0.8f) * size;
            lobe.transform.localPosition = new Vector3(Mathf.Cos(la) * 0.4f, 0.18f, Mathf.Sin(la) * 0.35f) * size;
            lobe.transform.localRotation = Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f));
            // embedded dark pebbles
            int pebbles = Random.Range(6, 10);
            for (int i = 0; i < pebbles; i++)
            {
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.8f + 0.1f; d.Normalize();
                var pb = Art.RockObject("Grit", vis, Random.Range(0, 12), grit, false);
                pb.transform.localScale = Vector3.one * Random.Range(0.07f, 0.2f) * size;
                pb.transform.localPosition = Vector3.up * 0.24f * size + Vector3.Scale(d, new Vector3(0.62f, 0.42f, 0.53f)) * size;
                pb.transform.localRotation = Random.rotation;
            }
            // dark dust streaks and glossy ice patches on the top
            for (int i = 0; i < 5; i++)
            {
                var patch = Art.RockObject(i < 3 ? "Dust" : "Gloss", vis, Random.Range(0, 12), i < 3 ? grit : gloss, false);
                patch.transform.localScale = new Vector3(Random.Range(0.35f, 0.6f), 0.05f, Random.Range(0.15f, 0.3f)) * size;
                patch.transform.localPosition = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.55f, 0.62f), Random.Range(-0.3f, 0.3f)) * size;
                patch.transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-12f, 12f));
            }
        }

        /// Removes up to `amount` litres; returns what was actually mined.
        public float Mine(float amount)
        {
            float got = Mathf.Min(amount, litres);
            litres -= got;
            sizeK = Mathf.Lerp(0.35f, 1f, litres / maxLitres);
            if (litres <= 0.01f)
            {
                // the last chunk bursts apart
                Vector3 c = transform.position + Vector3.up * 0.4f * Size;
                Juice.IceChips(c, Vector3.up, 40, 6f);
                Juice.Debris(c, Vector3.up, nitrate ? new Color(0.9f, 0.88f, 0.7f) : new Color(0.42f, 0.22f, 0.14f), 25, 5f);
                if (nitrate) Juice.Dust(c, Vector3.up, new Color(0.9f, 1f, 0.8f, 0.5f), 18, 2.5f, 3f);   // the trapped nitrogen escapes
                Juice.Dust(c, Vector3.up, new Color(0.75f, 0.5f, 0.38f, 0.6f), 12, 1.5f, 2f);
                Juice.Shake(0.12f, 0.35f);
                Sfx.Play(Sfx.Crack, 0.9f, 0.1f);
                Sfx.Play(Sfx.Thud, 0.5f, 0.1f);
                IceSpawner.I.Respawn(this, nitrate);
                Destroy(gameObject);
            }
            return got;
        }

        /// Visual reaction to a hit: a squash-and-wobble on top of the shrink that mining causes.
        public void Impact(float strength)
        {
            punch = Mathf.Max(punch, strength);
            shake = Mathf.Max(shake, strength);
        }

        void Update()
        {
            if (!visual) return;
            punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 4f);
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 5f);
            float wob = Mathf.Sin(Time.time * 55f) * punch;
            visual.localScale = Vector3.Scale(baseScale * sizeK, new Vector3(1f + wob * 0.08f, 1f - wob * 0.1f, 1f + wob * 0.08f));
            visual.localPosition = shake > 0f ? Random.insideUnitSphere * 0.04f * shake * Size : Vector3.zero;
        }
    }

    /// Keeps ~40 ice rocks on the map, more of them in crater shadows.
    public class IceSpawner : MonoBehaviour
    {
        public static IceSpawner I;
        [System.NonSerialized] public WorldBuilder world;
        public Transform player;
        Transform parent;

        void Awake() => I = this;

        void Start()
        {
            parent = new GameObject("IceRocks").transform;
            for (int i = 0; i < 14; i++) SpawnCluster(world.ShipPos, 60f, 340f);
            // a few right next to the camp so the player discovers mining early - at least one within reach of
            // the start (the commander may not go farther than 50 m from the lander before the first ergols)
            for (int i = 0; i < 2; i++) SpawnCluster(world.ShipPos, 22f, 40f, 1);
            EnsureIceNearShip();
            // the ice quarry: blocks on its benches and in its pit (the game's great store of water)
            for (int i = 0; i < 34; i++) SpawnQuarryBlock();
            // nitrate crusts: break them to release nitrogen
            for (int i = 0; i < 8; i++) SpawnCluster(world.ShipPos, 70f, 360f, -1, true);
            SpawnCluster(world.ShipPos, 30f, 50f, 1, true);
            // ice hides in the shade of the canyon, and the glacier is full of it
            var g = Places.Abs(Places.GlacierOff);
            for (int i = 0; i < 6; i++) SpawnCluster(world.Ground(g.x, g.y), 0f, 60f, 2);
            for (int i = 0; i < Places.CanyonOff.Length - 1; i++)
                for (int k = 0; k < 3; k++)
                {
                    var p = Vector2.Lerp(Places.Abs(Places.CanyonOff[i]), Places.Abs(Places.CanyonOff[i + 1]), (k + 0.5f) / 3f);
                    SpawnCluster(world.Ground(p.x, p.y), 0f, 8f, 2, false, 0.6f);
                }
        }

        /// The start's tutorial needs ice within 50 m of the lander: if none landed there, one is placed anyway.
        void EnsureIceNearShip()
        {
            foreach (var r in parent.GetComponentsInChildren<IceRock>())
                if (!r.nitrate && Vector2.Distance(new Vector2(r.transform.position.x, r.transform.position.z), new Vector2(world.ShipPos.x, world.ShipPos.z)) < 42f) return;
            if (SpawnCluster(world.ShipPos, 20f, 36f, 1, false, 0.6f)) return;
            // last resort: on whatever ground there is
            float a = Random.Range(0f, Mathf.PI * 2f);
            float x = world.ShipPos.x + Mathf.Cos(a) * 28f, z = world.ShipPos.z + Mathf.Sin(a) * 28f;
            var rock = IceRock.Spawn(world.Ground(x, z) - Vector3.up * 0.2f, parent, 1.8f, false);
            world.SeatOnSlope(rock.transform, x, z, 1.8f, 0f, 0.1f, 0.8f, 0f);
        }

        bool SpawnCluster(Vector3 near, float minD, float maxD, int count = -1, bool nitrate = false, float minNormal = 0.8f)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(minD, maxD);
                float x = Mathf.Clamp(near.x + Mathf.Cos(a) * d, 40f, WorldBuilder.Size - 40f);
                float z = Mathf.Clamp(near.z + Mathf.Sin(a) * d, 40f, WorldBuilder.Size - 40f);
                if (world.Normal(x, z).y < minNormal) continue;
                int n = count > 0 ? count : Random.Range(1, 4);
                for (int k = 0; k < n; k++)
                {
                    float ox = x + Random.Range(-5f, 5f), oz = z + Random.Range(-5f, 5f);
                    float sz = Random.Range(1.3f, 2.6f);
                    var r = IceRock.Spawn(world.Ground(ox, oz) - Vector3.up * 0.2f, parent, sz, nitrate);
                    world.SeatOnSlope(r.transform, ox, oz, sz, 0f, 0.1f, 0.8f, 0f);
                }
                return true;
            }
            return false;
        }

        /// One block on a random bench of the quarry (off the haul road), lying flat on it.
        bool SpawnQuarryBlock()
        {
            for (int tries = 0; tries < 30; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = Mathf.Sqrt(Random.value) * WorldBuilder.LakeRadius * 0.78f;
                float x = WorldBuilder.LakeCenter.x + Mathf.Cos(a) * d, z = WorldBuilder.LakeCenter.y + Mathf.Sin(a) * d;
                if (!WorldBuilder.InQuarry(new Vector2(x, z), 0.78f)) continue;
                if (world.Normal(x, z).y < 0.94f) continue;                                    // on a bench, not a riser
                bool crowded = false;
                foreach (var r in IceRock.All)
                    if (r && r.Quarry && (new Vector2(r.transform.position.x - x, r.transform.position.z - z)).sqrMagnitude < 16f) { crowded = true; break; }
                if (crowded) continue;
                float size = Random.Range(1.4f, 2.6f);
                IceRock.SpawnBlock(world.Ground(x, z) - Vector3.up * 0.06f, parent, size, Random.Range(0f, 360f));
                return true;
            }
            return false;
        }

        public void Respawn(IceRock used, bool nitrate)
        {
            if (used.Quarry) { SpawnQuarryBlock(); return; }                // the quarry stays stocked
            // still at the start (no ergols made yet): new ice comes back close to the lander
            if (!nitrate && Game.I && !Game.I.Data.suitOnline) { SpawnCluster(world.ShipPos, 22f, 40f, 1); EnsureIceNearShip(); return; }
            SpawnCluster(player ? player.position : used.transform.position, 70f, 230f, 1, nitrate);
        }
    }
}
