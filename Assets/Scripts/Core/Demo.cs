using System.Collections.Generic;

namespace MarsBloom
{
    /// The Steam demo: the same game built with the MARSBLOOM_DEMO define (menu Mars Bloom > Build). It plays the
    /// first eleven mission steps, up to the ice crater, with the early tools (the laser up to Mk II, the first vacuum
    /// turbine, the bubble launcher up to the 4-barrel gun) and without the big means (comets, warheads, orbital
    /// bombs, rover, plants, reactor, orbital mirror): those stay in the catalogue, marked "in the full game". After
    /// the crater a screen thanks the player and points to the store page; they can keep exploring. The demo writes
    /// the same save as the full game (same company and product names, so the same folder): buying the game, you
    /// carry on exactly where the demo stopped.
    public static class Demo
    {
#if MARSBLOOM_DEMO
        public static readonly bool On = true;
#else
        public static readonly bool On = false;
#endif
        /// The steps the demo plays (0-11: the flag … the ice crater).
        public const int Steps = Objectives.TutorialSteps;
        /// The game's Steam app id (the store page the demo points to), to fill in once Steamworks has given it.
        public const string AppId = "";
        public static string StoreUrl => AppId.Length > 0 ? $"https://store.steampowered.com/app/{AppId}/" : "https://store.steampowered.com/search/?term=Mars%20Bloom";

        static readonly string[] Locked =
        {
            "nuke_north", "nuke_south", "comet", "ammonia_asteroid", OrbitalScan.BombId, "lunar_rover", "rover_boost",
            "seedgun", "tree", "fertiliser", "reactor", "mirror", "ammonia",
        };
        /// The last level of these tools the demo sells (the models after it are shown, for the full game).
        static readonly Dictionary<string, int> Caps = new Dictionary<string, int> { { "laser", 2 }, { "vacuum_up", 1 }, { "bubble_up", 2 } };
        static bool applied;

        public static string FullGame => L.T("Dans le jeu complet", "In the full game");

        /// Locks the big means in the catalogue (once, at launch): they can't be bought, and say where they are.
        public static void Apply()
        {
            if (!On || applied) return;
            applied = true;
            foreach (var d in GameDB.Items)
                if (IsLocked(d))
                {
                    d.requirement = _ => false;
                    d.requirementText = FullGame;
                }
        }

        /// The language changed (the catalogue took its words again): "in the full game" in the new one.
        public static void Relocalize()
        {
            if (!On) return;
            foreach (var d in GameDB.Items) if (IsLocked(d)) d.requirementText = FullGame;
        }

        public static bool IsLocked(ItemDef d) => On && d != null && System.Array.IndexOf(Locked, d.id) >= 0;

        /// The demo sells no further model of this tool.
        public static bool Capped(ItemDef d, Game g) => On && d != null && Caps.TryGetValue(d.id, out int cap) && g.Level(d.id) >= cap;

        /// Is model `level` of this tool past what the demo sells?
        public static bool Beyond(string id, int level) => On && Caps.TryGetValue(id, out int cap) && level > cap;

        /// Have all the demo's steps been done?
        public static bool Over => On && Game.I && Game.I.Data.objective >= Steps;
    }
}
