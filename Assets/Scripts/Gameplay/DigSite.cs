using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// A buried treasure. Ordinary sites are invisible: the area scanner (UN) finds them and plants a flag,
    /// then the mining tool digs the find out at the flag (the pick's blows or the laser's heat; the flag goes with
    /// it). Bare hands ([E]) only get told to take the tool out. Ancient signals and meteorite
    /// craters stay visible; sites uncovered by a dust storm are flagged straight away.
    public class DigSite : MonoBehaviour, IInteractable
    {
        public static readonly List<DigSite> All = new List<DigSite>();
        public TreasureCategory category;
        public bool special;            // ancient signal: guaranteed epic/legendary, golden glow on the ground
        public bool claimedByDrone;
        bool done;
        float revealedUntil;
        GameObject beam;
        Renderer beamRenderer;
        MaterialPropertyBlock beamMpb;

        public bool IsDone => done;
        public bool Hidden { get; private set; }       // invisible until the scanner flags it
        public bool Flagged { get; private set; }
        public string Label => special
            ? L.T($"SIGNAL ANCIEN — {GameDB.CategoryName[(int)category]}", $"ANCIENT SIGNAL — {GameDB.CategoryName[(int)category]}")
            : L.T($"Trouvaille enfouie — {GameDB.CategoryName[(int)category]}", $"Buried find — {GameDB.CategoryName[(int)category]}");
        public string Prompt => Label + L.T("   ·   creuse à la pioche ou au laser", "   ·   dig with the pick or the laser")
                                + (Progress > 0f ? $"  <color=#ffffff99>{Progress * 100f:0} %</color>" : "");
        public bool HoldToUse => false;
        public float HoldDuration => 0f;
        /// Seconds of digging it takes (the pick's blows count their swing; the laser, its time on the spot).
        float WorkNeeded => (special ? 4f : 2.2f) / (1f + 0.4f * Game.I.Level("excavator"));

        /// How far the digging has gone (0..1); it stays if one stops halfway.
        public float Progress { get; private set; }
        static DigSite digging;
        static float diggingAt = -99f;
        /// For the HUD's progress bar: the site being dug right now, if any.
        public static float ShownProgress => digging && !digging.done && Time.time - diggingAt < 0.6f ? digging.Progress : 0f;

        /// Dug with the mining tool: `seconds` of work done; the find comes out once it is all done.
        public void Excavate(float seconds)
        {
            if (done) return;
            Progress = Mathf.Min(1f, Progress + seconds / WorkNeeded);
            digging = this;
            diggingAt = Time.time;
            if (Progress >= 1f) Dig();
        }

        static float toldAt = -99f;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// Shows a light beam over the site (sonar).
        public void Reveal(float seconds) => revealedUntil = Mathf.Max(revealedUntil, Time.time + seconds);

        void Update()
        {
            bool show = !done && (special || Time.time < revealedUntil);
            if (show && !beam)
            {
                // a glow lying on the ground, never a beam up into the sky: from afar the compass and the map lead there
                float r = special ? 3.2f : 2.2f;
                beam = Art.Prim(PrimitiveType.Cylinder, "GroundGlow", transform, Art.A.glowMaterial, Vector3.up * 0.06f, new Vector3(r, 0.02f, r));
                Object.Destroy(beam.GetComponent<Collider>());
                Art.NoShadows(beam);
                beamRenderer = beam.GetComponent<Renderer>();
                beamMpb = new MaterialPropertyBlock();
            }
            if (beam)
            {
                beam.SetActive(show);
                if (show)
                {
                    float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
                    Color c = special ? new Color(3f, 2.2f, 0.6f) : GameDB.CategoryColor[(int)category] * 1.6f;
                    float fade = special ? 1f : Mathf.Clamp01((revealedUntil - Time.time) / 3f);
                    beamMpb.SetColor("_Color", c * pulse * fade);
                    beamRenderer.SetPropertyBlock(beamMpb);
                }
            }
        }

        public static DigSite Spawn(Vector3 pos, TreasureCategory cat, Transform parent, bool special = false)
        {
            var go = new GameObject(special ? "AncientSignal" : "DigSite");
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var site = go.AddComponent<DigSite>();
            site.category = cat;
            site.special = special;

            bool meteor = cat == TreasureCategory.Meteorite;
            if (!special && !meteor)
            {
                // invisible: nothing on the ground, no collider until the scanner flags it
                site.Hidden = true;
                var hc = go.AddComponent<CapsuleCollider>();
                hc.center = Vector3.up * 1f;
                hc.radius = 0.45f;
                hc.height = 2.2f;
                hc.enabled = false;
                return site;
            }
            var moundColor = meteor ? new Color(0.18f, 0.12f, 0.1f) : special ? new Color(0.35f, 0.3f, 0.28f) : new Color(0.52f, 0.28f, 0.16f);
            var mound = Art.RockObject("Mound", go.transform, 3, Art.Lit(moundColor, meteor ? 0.4f : 0.1f), false);
            mound.transform.localScale = meteor ? new Vector3(3.4f, 0.5f, 3.4f) : new Vector3(2.6f, 0.7f, 2.2f);
            if (meteor)
            {
                // still-hot impact: glowing core and smoke
                Art.Prim(PrimitiveType.Sphere, "HotCore", go.transform, Art.Emissive(new Color(0.3f, 0.1f, 0.05f), new Color(4f, 1.2f, 0.3f)),
                    Vector3.up * 0.3f, new Vector3(0.9f, 0.6f, 0.9f));
                Art.Particles("Smoke", go.transform, Vector3.up * 0.6f, new Color(0.2f, 0.17f, 0.15f, 0.5f), 4f, 1.2f, 1.2f, 5f, -0.04f);
            }
            if (special)
            {
                // an ancient bubble of Martian air, half out of the ground, still holding its film after billions of years
                var fossil = Art.Prim(PrimitiveType.Sphere, "FossilBubble", go.transform, Art.A.bubbleMaterial, new Vector3(0f, 0.35f, 0f), new Vector3(1.9f, 1.6f, 1.9f));
                Art.NoShadows(fossil);
            }
            var col = go.AddComponent<SphereCollider>();
            col.center = Vector3.up * 0.4f;
            col.radius = 1.3f;

            Color cc = GameDB.CategoryColor[(int)cat];
            var hint = Art.Emissive(cc * 0.6f, cc * 2.5f);
            for (int i = 0; i < 3; i++)
            {
                var shard = Art.Prim(PrimitiveType.Cube, "Hint", go.transform, hint,
                    new Vector3(Random.Range(-0.6f, 0.6f), 0.35f, Random.Range(-0.5f, 0.5f)),
                    new Vector3(0.12f, Random.Range(0.25f, 0.5f), 0.12f), false,
                    Quaternion.Euler(Random.Range(-35f, 35f), Random.Range(0f, 360f), Random.Range(-35f, 35f)));
                Art.NoShadows(shard);
            }
            var ps = Art.Particles("Sparkle", go.transform, Vector3.up * 0.5f, new Color(cc.r, cc.g, cc.b, 0.9f), 6f, 0.08f, 0.6f, 1.6f, -0.05f);
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Sphere;
            sh.radius = 0.8f;
            return site;
        }

        /// The area scanner found it: a flag is planted on the spot (it rises out of the ground).
        public void Flag()
        {
            if (Flagged || done) return;
            Flagged = true;
            var col = GetComponent<Collider>();
            if (col) col.enabled = true;
            StartCoroutine(PlantFlag());
        }

        IEnumerator PlantFlag()
        {
            var f = new GameObject("Flag").transform;
            f.SetParent(transform, false);
            Color cc = GameDB.CategoryColor[(int)category];
            // survey marker: a tripod foot, a white pole with orange bands, a dark head with its antenna, and a
            // pennant with the colour stripe
            for (int i = 0; i < 3; i++)
            {
                var q = Quaternion.Euler(0f, i * 120f, 0f);
                Art.Prim(PrimitiveType.Cylinder, "Leg", f, Toy.Steel, q * new Vector3(0f, 0.16f, 0.14f), new Vector3(0.025f, 0.2f, 0.025f), false, q * Quaternion.Euler(-35f, 0f, 0f));
                Art.Prim(PrimitiveType.Sphere, "Foot", f, Toy.Dark, q * new Vector3(0f, 0.02f, 0.26f), new Vector3(0.07f, 0.03f, 0.07f));
            }
            Art.Prim(PrimitiveType.Cylinder, "Hub", f, Toy.Dark, new Vector3(0f, 0.32f, 0f), new Vector3(0.09f, 0.05f, 0.09f));
            Art.Prim(PrimitiveType.Cylinder, "Pole", f, Toy.White, new Vector3(0f, 1.15f, 0f), new Vector3(0.045f, 0.85f, 0.045f));
            for (int i = 0; i < 3; i++)
                Art.Prim(PrimitiveType.Cylinder, "Band", f, Toy.Orange, new Vector3(0f, 0.55f + i * 0.3f, 0f), new Vector3(0.05f, 0.05f, 0.05f));
            // head: a dark housing, a little antenna
            Art.Prim(PrimitiveType.Cylinder, "Head", f, Toy.Dark, new Vector3(0f, 2.05f, 0f), new Vector3(0.12f, 0.06f, 0.12f));
            Art.Prim(PrimitiveType.Cylinder, "Antenna", f, Toy.Steel, new Vector3(0.05f, 2.32f, 0f), new Vector3(0.008f, 0.12f, 0.008f));
            Art.Prim(PrimitiveType.Sphere, "AntennaTip", f, Toy.Orange, new Vector3(0.05f, 2.45f, 0f), Vector3.one * 0.025f);
            // the pennant: white with a band in the category's colour and a dark hem
            var cloth = new GameObject("Pennant").transform;
            cloth.SetParent(f, false);
            cloth.localPosition = new Vector3(0f, 1.82f, 0f);
            Art.Prim(PrimitiveType.Cube, "Cloth", cloth, Toy.White, new Vector3(0.3f, 0f, 0f), new Vector3(0.56f, 0.34f, 0.015f));
            Art.Prim(PrimitiveType.Cube, "Stripe", cloth, Art.Emissive(cc * 0.6f, cc * 1.6f), new Vector3(0.3f, 0f, 0f), new Vector3(0.56f, 0.09f, 0.02f));
            Art.Prim(PrimitiveType.Cube, "Hem", cloth, Toy.Orange, new Vector3(0.585f, 0f, 0f), new Vector3(0.03f, 0.34f, 0.02f));
            Art.Prim(PrimitiveType.Cylinder, "Mark", f, Art.Emissive(cc * 0.4f, cc * 1.5f), new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.01f, 0.9f));
            Sfx.Play(Sfx.Thud, 0.45f, 0.1f);
            Juice.Dust(transform.position, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 6, 1f);
            for (float t = 0f; t < 0.45f; t += Time.deltaTime)
            {
                f.localPosition = Vector3.down * 2.2f * (1f - t / 0.45f);
                yield return null;
            }
            f.localPosition = Vector3.zero;
            while (cloth && !done)
            {
                cloth.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.3f) * 9f, 0f);
                yield return null;
            }
        }

        /// [E] with bare hands: it is dug with the tool.
        public void Interact()
        {
            if (done || Time.time - toldAt < 6f) return;
            toldAt = Time.time;
            Sfx.Play(Sfx.Click, 0.35f, 0.1f);
            Game.I.Notify(L.T("Ça ne se déterre pas à mains nues : sors la pioche et creuse.",
                              "You can't dig this up bare-handed: take out the pick and dig."), UI.Gold);
        }

        void Dig()
        {
            if (done) return;
            done = true;
            var t = Roll();
            Game.I.AddTreasure(t);
            if (special) Discoveries.FromSignal();                    // a great dig site: a blueprint
            Sfx.Play(Sfx.Found);
            StartCoroutine(Reveal(t));
        }

        /// Same as digging it yourself, but the drone did the work.
        public void CollectByDrone() => Dig();

        TreasureDef Roll()
        {
            int scanner = Game.I.Level("scanner");
            float[] w = { 80f - scanner * 8f, 22f + scanner * 3f, 8f + scanner * 3.5f, 2.5f + scanner * 1.5f };      // plenty of common finds (and their doubles)
            if (special) w = new[] { 0f, 0f, 70f, 30f };
            var pool = GameDB.Treasures.FindAll(x => x.category == category);
            // Prefer undiscovered items a little so the catalogue fills up (not the common ones: doubles are welcome).
            float total = 0f;
            var weights = new float[pool.Count];
            for (int i = 0; i < pool.Count; i++)
            {
                weights[i] = w[(int)pool[i].rarity] * (pool[i].rarity == Rarity.Common || Game.I.IsDiscovered(pool[i].id) ? 1f : 1.6f);
                total += weights[i];
            }
            float r = Random.value * total;
            for (int i = 0; i < pool.Count; i++) { r -= weights[i]; if (r <= 0f) return pool[i]; }
            return pool[0];
        }

        IEnumerator Reveal(TreasureDef t)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            GetComponent<Collider>().enabled = false;
            var c = GameDB.RarityColor[(int)t.rarity];
            var artifact = ArtifactModel.Build(t, transform);
            artifact.localPosition = Vector3.up * 1.2f;
            var lgo = new GameObject("RevealLight");
            lgo.transform.SetParent(transform, false);
            lgo.transform.localPosition = Vector3.up * 1.8f;
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = 8f;
            var burst = Art.Particles("Burst", transform, Vector3.up * 1.2f, c, 0f, 0.12f, 3f, 1.2f, 0.2f);
            var bs = burst.shape; bs.shapeType = ParticleSystemShapeType.Sphere; bs.radius = 0.3f;
            burst.Emit(60);

            for (float k = 0f; k < 3f; k += Time.deltaTime)
            {
                artifact.Rotate(0f, 120f * Time.deltaTime, 0f, Space.World);
                artifact.localPosition = Vector3.up * (1.2f + Mathf.Sin(k * 3f) * 0.1f + k * 0.15f);
                l.intensity = Mathf.Sin(Mathf.Clamp01(k / 3f) * Mathf.PI) * 6f;
                yield return null;
            }
            // the finale, so there is no doubt it is in the bag: a wind-up (it swells and spins faster), then it shoots
            // to the commander's pack and pops in a burst of its rarity's colour, with a chime and a little shake
            var pack = ToolBelt.I ? ToolBelt.I.transform : null;
            Vector3 from = artifact.position, baseScale = artifact.localScale;
            for (float k = 0f; k < 0.35f; k += Time.deltaTime)
            {
                float u = k / 0.35f;
                artifact.Rotate(0f, Mathf.Lerp(120f, 900f, u) * Time.deltaTime, 0f, Space.World);
                artifact.localScale = baseScale * (1f + 0.35f * Mathf.Sin(u * Mathf.PI * 0.5f));
                l.intensity = 6f + u * 6f;
                yield return null;
            }
            Sfx.Play(Sfx.Whoosh, 0.45f, 0.08f);
            for (float k = 0f; k < 0.3f; k += Time.deltaTime)
            {
                float u = k / 0.3f, e = u * u;
                Vector3 to = pack ? pack.position + Vector3.up * 1.1f : from + Vector3.up * 2f;
                artifact.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 0.6f;
                artifact.localScale = baseScale * Mathf.Lerp(1.35f, 0.15f, e);
                artifact.Rotate(0f, 900f * Time.deltaTime, 0f, Space.World);
                yield return null;
            }
            Vector3 popAt = artifact.position;
            artifact.gameObject.SetActive(false);
            l.intensity = 0f;
            burst.transform.position = popAt;
            bs.radius = 0.05f;
            var bm = burst.main; bm.startSpeed = 4.5f;
            burst.Emit(45);
            Juice.Flash(popAt, c, 6f, 0.35f);
            Juice.Sparks(popAt, Vector3.up, 18, 5f);
            Juice.Shake(0.06f, 0.18f);
            Sfx.Play(Sfx.Pop, 0.7f, 0.05f);
            Sfx.Play(Sfx.Coin, 0.55f, 0.04f);
            yield return new WaitForSeconds(1.2f);          // (the burst's particles finish their flight)

            // Bonus sites (storms, meteors, signals) are not replaced; regular ones are.
            if (!special && category != TreasureCategory.Meteorite && !bonus) DigSiteSpawner.I.Replace(this);
            Destroy(gameObject);
        }

        public bool bonus;
    }

    /// Keeps a fixed number of dig sites around the map.
    public class DigSiteSpawner : MonoBehaviour
    {
        public static DigSiteSpawner I;
        [System.NonSerialized] public WorldBuilder world;
        public Transform player;
        public int count = 130;
        const int NearShip = 20;          // always this many within ~100 m of the lander
        Transform parent;

        void Awake() => I = this;

        void Start()
        {
            parent = new GameObject("DigSites").transform;
            for (int i = 0; i < count; i++) SpawnOne(world.ShipPos);
            for (int i = 0; i < NearShip; i++) SpawnNearShip();
        }

        /// A site a short walk from the lander (25-100 m), on fairly flat ground.
        void SpawnNearShip()
        {
            for (int tries = 0; tries < 30; tries++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), d = Random.Range(25f, 100f);
                float x = world.ShipPos.x + Mathf.Cos(a) * d, z = world.ShipPos.z + Mathf.Sin(a) * d;
                if (world.Normal(x, z).y < 0.85f) continue;
                DigSite.Spawn(world.Ground(x, z), GameDB.RandomDigCategory(), parent);
                return;
            }
        }

        void SpawnOne(Vector3 avoid)
        {
            if (world.RandomSitePosition(avoid, out var p))
                DigSite.Spawn(p, GameDB.RandomDigCategory(), parent);
        }

        public void Replace(DigSite used)
        {
            // a find dug near the lander comes back near it: there are always some a short walk away
            if (World.I && (used.transform.position - World.I.Builder.ShipPos).sqrMagnitude < 110f * 110f) { SpawnNearShip(); return; }
            SpawnOne(player ? player.position : used.transform.position);
        }

        public DigSite SpawnAt(Vector3 pos, TreasureCategory cat, bool special)
        {
            var s = DigSite.Spawn(pos, cat, parent, special);
            s.bonus = true;
            return s;
        }

        /// Extra sites close to a point (e.g. uncovered by a dust storm).
        public void SpawnBonus(int n, Vector3 near, float radius)
        {
            for (int i = 0; i < n; i++)
            {
                for (int tries = 0; tries < 15; tries++)
                {
                    Vector2 o = Random.insideUnitCircle * radius;
                    float x = Mathf.Clamp(near.x + o.x, 40f, WorldBuilder.Size - 40f), z = Mathf.Clamp(near.z + o.y, 40f, WorldBuilder.Size - 40f);
                    if (world.Normal(x, z).y < 0.85f || Vector2.Distance(new Vector2(x, z), new Vector2(world.ShipPos.x, world.ShipPos.z)) < 20f) continue;
                    SpawnAt(world.Ground(x, z), GameDB.RandomDigCategory(), false);   // buried: only the scanner flags it
                    break;
                }
            }
        }
    }
}
