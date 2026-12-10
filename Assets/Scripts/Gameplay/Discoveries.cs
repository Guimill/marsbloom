using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// What the commander finds on Mars (Docs/PLAN_DECOUVERTES.md):
    ///  - the tools, except the pick: each one lies in a UN crate somewhere on the map, nearer the lander the more it
    ///    is needed (the bubble launcher a short walk away, the seed launcher out at the glacier), each with its story;
    ///  - the machines' blueprints: a few machines can be ordered from the start, the others once their plans are
    ///    recovered from a wreck (the crashed rover gives the rover, the drill probe the drills...) or from a great
    ///    dig site (an ancient signal gives one plan still missing). Nothing says where a plan is.
    public static class Discoveries
    {
        static SaveData D => Game.I.Data;

        // ------------------------------------------------------------------ tools

        public static readonly string[] Tools = { "bubble", "scanner", "vacuum", "seedgun" };      // (the laser crate is gone)

        /// The shop item that belongs to a found tool (its upgrades need the tool first).
        static string ToolOfItem(string itemId)
        {
            switch (itemId)
            {
                case "bubble_up": case "bazooka": return "bubble";
                case "vacuum_up": return "vacuum";
                case "scanner": return "scanner";
                case "laser": return "laser";
                case "seedgun": return "seedgun";
                default: return null;
            }
        }

        public static bool Found(string tool) => Game.I && D.toolsFound.Contains(tool);

        public static string ToolName(string tool)
        {
            switch (tool)
            {
                case "bubble": return L.T("Lanceur de bulles", "Bubble launcher");
                case "vacuum": return L.T("Aspirateur atmosphérique", "Atmospheric vacuum");
                case "scanner": return L.T("Scanner de zone", "Area scanner");
                case "laser": return L.T("Laser de minage Mk I", "Mk I mining laser");
                default: return L.T("Lanceur de graines", "Seed launcher");
            }
        }

        /// The story of the crate it was found in.
        public static string ToolLore(string tool)
        {
            switch (tool)
            {
                case "bubble": return L.T("Largué par l'ONU à ton arrivée. Le parachute a fait son travail à soixante pour cent. Le lanceur, lui, a l'air ravi d'être là.",
                                          "Dropped by the UN when you arrived. The parachute did sixty percent of its job. The launcher looks delighted to be here.");
                case "scanner": return L.T("Le scanner de zone de l'équipe d'avant. Sa dernière mesure clignote encore : « rien ici ». Il mentait.",
                                           "The previous team's area scanner. Its last reading still blinks: \"nothing here\". It was lying.");
                case "vacuum": return L.T("Une caisse de la mission précédente, avalée par la tempête. Étiquette : « Ne pas aspirer le commandant ». Elle a servi.",
                                          "A crate from the previous mission, swallowed by the storm. Label: \"Do not vacuum the commander\". It has been used.");
                case "laser": return L.T("Au bord du cratère, le laser d'une équipe de prospection. Son journal s'arrête sur : « de la glace, partout, enfin ».",
                                         "On the crater's rim, a prospecting team's laser. Its log ends with: \"ice, everywhere, at last\".");
                default: return L.T("Près du glacier, un lanceur de graines de l'ONU. Un post-it gelé : « attendre que l'air soit respirable. Ou pas. »",
                                    "Near the glacier, a UN seed launcher. A frozen sticky note: \"wait until the air is breathable. Or don't.\"");
            }
        }

        /// For the lexicon sheet of a tool's item: where it was found, once it was.
        public static string Origin(string itemId)
        {
            string tool = ToolOfItem(itemId);
            return tool != null && itemId != "bazooka" && Found(tool) ? "\n\n" + UI.Col(L.T("Trouvé sur Mars : ", "Found on Mars: "), UI.Gold) + ToolLore(tool) : "";
        }

        public static void FindTool(string tool)
        {
            if (Found(tool)) return;
            D.toolsFound.Add(tool);
            // the laser and the seed launcher are tool lines with models: finding one is its first model
            if (tool == "laser" && Game.I.Level("laser") < 1) SaveData.Add(D.levels, "laser", 1 - Game.I.Level("laser"));
            if (tool == "seedgun" && Game.I.Level("seedgun") < 1) SaveData.Add(D.levels, "seedgun", 1 - Game.I.Level("seedgun"));
            Sfx.Play(Sfx.Found);
            Game.I.ShowBanner(L.T("OUTIL RÉCUPÉRÉ : ", "TOOL RECOVERED: ") + ToolName(tool).ToUpperInvariant(), ToolLore(tool), UI.Gold);
            if (Rover.I) Rover.I.Say(L.T($"Bip ! {ToolName(tool)} récupéré. Il marche encore. C'est plus qu'on ne peut en dire de son ancien propriétaire.",
                                         $"Beep! {ToolName(tool)} recovered. It still works. Which is more than can be said for its previous owner."));
            string slot = tool == "bubble" ? ToolBelt.BubbleToy : tool == "vacuum" ? ToolBelt.Vacuum : tool == "scanner" ? ToolBelt.ScanTool
                        : tool == "laser" ? ToolBelt.Mining : ToolBelt.SeedGun;
            HudCard.Show(L.T("Découverte · outil", "Discovery · tool"), ToolName(tool), ToolLore(tool), new Color(0.45f, 0.9f, 1f), Thumbs.ForSlot(slot));
            Lexicon.Relocalize();
            Game.I.RaiseChanged();
            Game.I.Save();
        }

        // ------------------------------------------------------------------ blueprints

        /// Machines that can be ordered from the start (the first missions need them).
        static readonly HashSet<string> Starters = new HashSet<string> { "algae", "bacteria", "steam", "fuel_station", "cable_relay", "tree", "sprout" };

        /// The plans each wreck holds.
        static readonly Dictionary<string, string[]> WreckPlans = new Dictionary<string, string[]>
        {
            { "beagle3", new[] { "permafrost" } },                     // its drill cores
            { "rover_b", new[] { "lunar_rover" } },                    // the crashed rover
            { "ares1", new[] { "electrolyser", "humidifier" } },       // a crew capsule's life support
            { "deimos", new[] { "bubble_wind" } },                     // the relay station: its wind-farm study (the mirror is gone)
            { "kiruna", new[] { "reactor", "nitrate_furnace" } },      // the mining freighter
            { "hermes", new[] { "fuel_tank", "ghg_factory", "converter" } },   // the rocket stage: its propellant tanks first
            { "mole", new[] { "nitrate_drill" } },                     // the burrowing probe
        };

        public static bool NeedsBlueprint(ItemDef d) => d != null && d.kind == ItemKind.Placeable && !d.hidden && !Starters.Contains(d.id);
        public static bool HasBlueprint(string id) => Game.I && D.blueprints.Contains(id);

        /// Known to the commander as far as discoveries go: its tool found on Mars, its blueprint recovered. What
        /// is not is left out of the shop, the orbital catalogue and the lexicon altogether (nothing shown greyed out).
        public static bool Known(ItemDef d) => d != null && Allowed(d, out _);

        /// Can this item be bought as far as discoveries go (the tool found, the plan known)?
        public static bool Allowed(ItemDef d, out string why)
        {
            why = null;
            string tool = ToolOfItem(d.modOf ?? d.id);
            if (tool != null && !Found(tool))
            {
                why = L.T("Outil pas encore retrouvé sur Mars", "Tool not found on Mars yet");
                return false;
            }
            if (NeedsBlueprint(d) && !HasBlueprint(d.id))
            {
                why = L.T("Plan inconnu : explore les épaves et les grands sites de fouille", "Unknown blueprint: explore the wrecks and the great dig sites");
                return false;
            }
            return true;
        }

        static void Grant(List<string> ids, string source)
        {
            var got = new List<string>();
            ItemDef first = null;
            foreach (var id in ids)
            {
                if (D.blueprints.Contains(id)) continue;
                var def = GameDB.Item(id);
                if (def == null || Demo.IsLocked(def)) continue;
                D.blueprints.Add(id);
                got.Add(def.name);
                if (first == null) first = def;
            }
            if (got.Count == 0) return;
            string names = string.Join(", ", got);
            HudCard.Show(L.T("Découverte · plan", "Discovery · blueprint"), names,
                L.T($"Récupéré : {source}. Commandable sur Terre désormais.", $"Recovered: {source}. Can now be ordered from Earth."), new Color(0.45f, 0.9f, 1f), Thumbs.Machine(first));
            Game.I.ShowBanner(L.T("PLAN RÉCUPÉRÉ", "BLUEPRINT RECOVERED"),
                L.T($"{names}  ·  {source}  ·  commandable sur Terre désormais", $"{names}  ·  {source}  ·  can now be ordered from Earth"), UI.Blue);
            if (Rover.I) Rover.I.Say(L.T($"Bip ! Des plans ! « {names} ». J'envoie ça à la Terre. Ils vont faire semblant de les avoir toujours eus.",
                                         $"Beep! Blueprints! \"{names}\". I'm sending them to Earth. They'll pretend they always had them."));
            Game.I.RaiseChanged();
        }

        /// A wreck searched: its plans.
        public static void FromWreck(string wreckId, string wreckName)
        {
            if (WreckPlans.TryGetValue(wreckId, out var plans)) Grant(new List<string>(plans), wreckName);
        }

        /// A great dig site (an ancient signal) dug up: one plan still missing, at random.
        public static void FromSignal()
        {
            var missing = new List<string>();
            foreach (var d in GameDB.Items)
                if (NeedsBlueprint(d) && !HasBlueprint(d.id) && !Demo.IsLocked(d)) missing.Add(d.id);
            if (missing.Count == 0) return;
            Grant(new List<string> { missing[Random.Range(0, missing.Count)] }, L.T("signal ancien", "ancient signal"));
        }

        // ------------------------------------------------------------------ saves from before

        /// Games started before the discoveries keep everything they had: all the tools and all the plans.
        public static void Migrate()
        {
            var d = D;
            bool fresh = !d.flagPlanted && d.objective == 0;           // a brand new game: everything is to be found
            if (d.discoverVersion < 1)
            {
                d.discoverVersion = 1;
                if (!fresh)
                {
                    foreach (var t in Tools) if (!d.toolsFound.Contains(t)) d.toolsFound.Add(t);
                    foreach (var item in GameDB.Items)
                        if (NeedsBlueprint(item) && !d.blueprints.Contains(item.id)) d.blueprints.Add(item.id);
                }
            }
            // 2: the propellant tank is no starter any more (its plan is in the Hermes stage): games that already
            // have one, or searched the stage, keep it
            if (d.discoverVersion < 2)
            {
                d.discoverVersion = 2;
                bool owns = d.machines.Exists(m => m.id == "fuel_tank");
                if (!fresh && (owns || d.searchedWrecks.Contains("hermes")) && !d.blueprints.Contains("fuel_tank")) d.blueprints.Add("fuel_tank");
            }
        }
    }

    /// A UN crate lying on Mars with a tool in it: burst open, its parachute torn beside it, its beacon still
    /// blinking. [E] takes the tool.
    public class ToolCache : MonoBehaviour, IInteractable
    {
        public static readonly List<ToolCache> All = new List<ToolCache>();
        public string tool;
        Light lamp;
        Renderer bulb;
        MaterialPropertyBlock mpb;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public string Prompt => L.T($"Caisse de l'ONU — {Discoveries.ToolName(tool)}  ·  [E] récupérer", $"UN crate — {Discoveries.ToolName(tool)}  ·  [E] take it");
        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            Discoveries.FindTool(tool);
            Juice.Dust(transform.position + Vector3.up * 0.4f, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 8, 1f);
            Destroy(gameObject);
        }

        /// Where each tool's crate lies (the same spot every game): the more it is needed, the nearer the lander.
        public static Vector3 Spot(string tool)
        {
            var w = WorldBuilder.Current ?? World.I.Builder;
            Vector3 ship = w.ShipPos;
            if (tool == "laser")
            {
                // on the ice crater's rim, on the lander's side
                Vector2 c = WorldBuilder.LakeCenter;
                Vector2 toShip = (new Vector2(ship.x, ship.z) - c).normalized;
                Vector2 p = c + toShip * (WorldBuilder.LakeRadius + 10f) + new Vector2(-toShip.y, toShip.x) * 14f;
                return w.Ground(p.x, p.y);
            }
            if (tool == "seedgun")
            {
                var g = Places.Find("glacier");
                if (g != null) return Flat(w, g.pos + new Vector3(12f, 0f, -8f), 0);
            }
            float dist = tool == "bubble" ? 45f : tool == "scanner" ? 82f : 150f;      // vacuum: in the dust wall
            float angle = tool == "bubble" ? 200f : tool == "scanner" ? 70f : 320f;
            var p0 = ship + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * dist;
            return Flat(w, p0, 0);
        }

        /// The nearest fairly flat ground round p (a crate does not sit on a cliff).
        static Vector3 Flat(WorldBuilder w, Vector3 p, int seed)
        {
            for (int i = 0; i < 24; i++)
            {
                float a = i * 47f, r = i * 1.5f;
                Vector3 q = p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                if (w.Normal(q.x, q.z).y > 0.93f) return w.Ground(q.x, q.z);
            }
            return w.Ground(p.x, p.z);
        }

        /// The crates of the tools not found yet.
        public static void SpawnAll()
        {
            var root = new GameObject("ToolCaches").transform;
            foreach (var t in Discoveries.Tools)
            {
                if (Discoveries.Found(t)) continue;
                if (Demo.On && t == "seedgun") continue;                   // (not in the demo)
                Spawn(t, Spot(t), root);
            }
        }

        static void Spawn(string tool, Vector3 at, Transform root)
        {
            var go = new GameObject("ToolCache_" + tool);
            go.transform.SetParent(root, false);
            float yaw = Mathf.Abs(tool.GetHashCode() % 360);
            go.transform.SetPositionAndRotation(at - Vector3.up * 0.06f, Machine.OnGround(at, yaw, 0.8f));
            var c = go.AddComponent<ToolCache>();
            c.tool = tool;
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.36f, 0f);
            col.size = new Vector3(1.2f, 0.75f, 0.85f);
            c.Build();
        }

        void Build()
        {
            var t = transform;
            var blue = Art.Lit(new Color(0.35f, 0.75f, 0.95f), 0.5f);
            var cloth = Art.Lit(new Color(0.95f, 0.5f, 0.18f), 0.3f);
            var s = new Sdf(0.02f);
            // the crate, tilted where it landed, its top torn open (the tool was in there)
            var tilt = new Vector3(0f, 0f, 6f);
            s.Box(Toy.White, new Vector3(0f, 0.33f, 0f), new Vector3(1.1f, 0.62f, 0.72f), 0.06f, tilt);
            s.Box(Toy.Steel, new Vector3(-0.5f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.8f), 0.03f, default, 0.02f);   // the skids
            s.Box(Toy.Steel, new Vector3(0.5f, 0.05f, 0f), new Vector3(0.12f, 0.1f, 0.8f), 0.03f, default, 0.02f);
            s.CutBox(new Vector3(0f, 0.56f, 0f), new Vector3(0.94f, 0.5f, 0.56f), 0.04f, tilt, 0.01f, Toy.Dark);       // open, hollow
            // its lid, thrown off and leaning on the ground
            s.Box(Toy.White, new Vector3(0.92f, 0.16f, 0.18f), new Vector3(1.05f, 0.06f, 0.7f), 0.02f, new Vector3(0f, 25f, -64f));
            // the paint: the orange band of the UN cargo, the bubble emblem on the side
            s.PaintBox(Toy.Orange, new Vector3(0f, 0.3f, 0f), new Vector3(1.14f, 0.12f, 0.76f), tilt);
            s.PaintCyl(blue, new Vector3(-0.18f, 0.42f, 0.36f), 0.1f, 0.06f, new Vector3(90f, 0f, 0f));
            // the parachute, torn, flattened on the ground behind it, and its cords back to the crate
            s.Ellipsoid(cloth, new Vector3(-1.35f, 0.03f, 0.55f), new Vector3(0.85f, 0.04f, 0.55f), new Vector3(0f, 30f, 0f));
            s.PaintBox(Toy.White, new Vector3(-1.35f, 0.03f, 0.55f), new Vector3(0.25f, 0.1f, 1.4f), new Vector3(0f, 30f, 0f));
            s.Rod(Toy.Dark, new Vector3(-0.52f, 0.58f, 0.3f), new Vector3(-0.95f, 0.04f, 0.42f), 0.014f, 0.014f);
            s.Rod(Toy.Dark, new Vector3(-0.52f, 0.58f, -0.3f), new Vector3(-1.05f, 0.04f, 0.2f), 0.014f, 0.014f);
            // the beacon housing on the crate's corner (its bulb blinks, below)
            s.Cyl(Toy.Dark, new Vector3(0.38f, 0.68f, -0.22f), 0.06f, 0.08f, 0.015f, tilt, 0.01f);
            s.BuildAsync("Sdf_ToolCache", t, "tool_cache_v1");

            var b = Art.Prim(PrimitiveType.Sphere, "Beacon", t, Art.Emissive(new Color(0.6f, 0.25f, 0.05f), new Color(4f, 1.6f, 0.4f)),
                new Vector3(0.39f, 0.76f, -0.22f), Vector3.one * 0.07f);
            bulb = b.GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
            var lgo = new GameObject("BeaconLight");
            lgo.transform.SetParent(b.transform, false);
            lamp = lgo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.55f, 0.2f);
            lamp.range = 5f;
            lamp.shadows = LightShadows.None;
        }

        void Update()
        {
            // the beacon, still blinking on what is left of its battery
            bool on = Mathf.Repeat(Time.time + tool.Length * 0.37f, 1.6f) < 0.18f;
            if (lamp) lamp.intensity = on ? 2.5f : 0f;
            if (bulb)
            {
                mpb.SetColor("_EmissionColor", on ? new Color(4f, 1.6f, 0.4f) : new Color(0.2f, 0.08f, 0.02f));
                bulb.SetPropertyBlock(mpb);
            }
        }
    }
}
