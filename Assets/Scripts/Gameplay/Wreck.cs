using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Crashed probes, rovers and ships scattered on the map. One-time loot + lore.
    public class Wreck : MonoBehaviour, IInteractable
    {
        public class Def { public string id, name, lore; }

        public static readonly List<Def> Defs = new List<Def>
        {
            new Def { id = "beagle3", name = "Sonde Beagle 3", lore = "Le parachute ne s'est jamais ouvert. Ses carottes de forage sont intactes." },
            new Def { id = "rover_b", name = "Rover Persévérance-B", lore = "Il a roulé 42 km avant que la poussière ne bloque ses roues." },
            new Def { id = "ares1", name = "Capsule de la mission Arès I", lore = "Première tentative avec équipage. L'ONU préfère ne pas en parler." },
            new Def { id = "deimos", name = "Station relais Deimos-Link", lore = "Son antenne pointe toujours vers la Terre. Elle émet encore." },
            new Def { id = "kiruna", name = "Cargo minier Kiruna-7", lore = "Un vaisseau minier privé, porté disparu depuis 2071." },
            new Def { id = "hermes", name = "Étage de fusée Hermès", lore = "Tombé d'orbite. Quelqu'un a gravé « on reviendra » sur la coque." },
            new Def { id = "mole", name = "Foreuse autonome Mole-3", lore = "Elle creusait vers une immense cavité quand elle s'est arrêtée." },
        };

        public static readonly List<Wreck> All = new List<Wreck>();
        [System.NonSerialized] public Def def;
        GameObject beacon;
        ParticleSystem smoke;

        bool Searched => Game.I.Data.searchedWrecks.Contains(def.id);
        public string Prompt => Searched ? $"{def.name} — déjà fouillée" : $"[E maintenu] Fouiller l'épave : {def.name}";
        public bool HoldToUse => !Searched;
        public float HoldDuration => 3f / (1f + 0.4f * Game.I.Level("excavator"));
        public bool Available => !Searched;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static Wreck Spawn(Def def, Vector3 ground, Transform parent, GameObject model, System.Random rng)
        {
            var go = new GameObject("Wreck_" + def.id);
            go.transform.SetParent(parent);
            go.transform.position = ground;
            var w = go.AddComponent<Wreck>();
            w.def = def;

            Transform body;
            bool sculpted = WreckModels.Sculpted(def.id);
            Vector3 beaconWorld = Vector3.zero;
            if (sculpted) body = WreckModels.Sculpt(def.id, go.transform, out beaconWorld);   // sculpted, built in the background
            else if (model)
            {
                body = ModelFit.Spawn(model, go.transform, 3f + (float)rng.NextDouble() * 3f, false,
                    Quaternion.Euler((float)rng.NextDouble() * 30f - 15f, (float)rng.NextDouble() * 360f, 10f + (float)rng.NextDouble() * 25f));
                body.localPosition = Vector3.down * 0.6f;
            }
            else
            {
                body = new GameObject("Debris").transform;
                body.SetParent(go.transform, false);
                var hull = Art.Lit(new Color(0.7f, 0.7f, 0.72f), 0.5f, 0.6f);
                var dark = Art.Lit(new Color(0.15f, 0.15f, 0.17f), 0.4f, 0.5f);
                Art.Prim(PrimitiveType.Cube, "Body", body, hull, new Vector3(0, 0.6f, 0), new Vector3(2.4f, 1.2f, 1.6f), false, Quaternion.Euler(0, 0, 18f));
                Art.Prim(PrimitiveType.Cylinder, "Leg", body, dark, new Vector3(1.4f, 0.4f, 0.6f), new Vector3(0.12f, 0.8f, 0.12f), false, Quaternion.Euler(60f, 0, 0));
                Art.Prim(PrimitiveType.Sphere, "Dish", body, hull, new Vector3(-0.8f, 1.5f, 0), new Vector3(1.6f, 0.3f, 1.6f), false, Quaternion.Euler(0, 0, -40f));
                Art.Prim(PrimitiveType.Cube, "Panel", body, Art.Lit(new Color(0.1f, 0.15f, 0.35f), 0.9f), new Vector3(0.5f, 0.2f, -1.4f), new Vector3(2.2f, 0.05f, 1.2f), false, Quaternion.Euler(10f, 20f, 5f));
            }
            if (!sculpted) ModelFit.AddBoxCollider(body, 0.85f);   // (sculpted wrecks get per-part colliders from their shapes)

            // Smoke column + blinking beacon make it findable from afar.
            w.smoke = Art.Particles("Smoke", go.transform, Vector3.up * 1.5f, new Color(0.18f, 0.15f, 0.14f, 0.55f), 6f, 2.2f, 2f, 9f, -0.05f);
            // the distress beacon sits on top of the wreck itself (not floating at a fixed height)
            Vector3 beaconAt;
            if (sculpted) beaconAt = go.transform.InverseTransformPoint(beaconWorld);      // the mesh is still being computed
            else
            {
                var top = new Bounds(body.position, Vector3.zero);
                foreach (var r in body.GetComponentsInChildren<Renderer>()) top.Encapsulate(r.bounds);
                beaconAt = go.transform.InverseTransformPoint(new Vector3(top.center.x, top.max.y + 0.12f, top.center.z));
            }
            w.beacon = Art.Prim(PrimitiveType.Sphere, "Beacon", go.transform, Art.Emissive(Color.red, new Color(6f, 0.4f, 0.2f)), beaconAt, Vector3.one * 0.3f);
            var l = new GameObject("BeaconLight").AddComponent<Light>();
            l.transform.SetParent(w.beacon.transform, false);
            l.type = LightType.Point; l.color = new Color(1f, 0.25f, 0.15f); l.range = 10f; l.intensity = 3f;
            Art.NoShadows(w.beacon);
            return w;
        }

        void Start()
        {
            if (Searched) Extinguish();
        }

        void Update()
        {
            if (beacon) beacon.transform.localScale = Vector3.one * (Mathf.Repeat(Time.time, 1.2f) < 0.15f ? 0.45f : 0.25f);
        }

        void Extinguish()
        {
            if (beacon) Destroy(beacon);
            if (smoke) { var em = smoke.emission; em.rateOverTime = 1f; }
        }

        public void Interact()
        {
            if (Searched) return;
            var g = Game.I;
            g.Data.searchedWrecks.Add(def.id);
            float scale = 1f + g.TerraformIndex * 3f;
            int credits = Mathf.RoundToInt(Random.Range(80f, 160f) * scale);
            int subs = Mathf.RoundToInt(Random.Range(30f, 80f) * scale);
            g.Data.credits += credits;
            g.Data.subsidies += subs;
            g.ShowBanner(def.name, $"« {def.lore} »  ·  +{credits} crédits  ·  +{subs} subventions", UI.Gold);

            // Black boxes often contain a rare sample.
            var pool = GameDB.Treasures.FindAll(t => t.rarity >= Rarity.Rare && t.category != TreasureCategory.Meteorite);
            g.AddTreasure(pool[Random.Range(0, pool.Count)]);
            g.Progress(ContractType.SearchWreck, 1f, def.id);
            Sfx.Play(Sfx.Found);
            Extinguish();
            g.RaiseChanged();
            g.Save();
        }
    }
}
