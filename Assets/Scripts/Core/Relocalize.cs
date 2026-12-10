using UnityEngine;

namespace MarsBloom
{
    /// A language switch, live: the catalogues (items, treasures, mission steps, suits, wrecks, places) take their
    /// words in the new language in place (the game holds these very objects), then every screen is rebuilt in it
    /// (the HUD, the terminal, the logbook, the pause menu or the title screen the switch came from, the compass,
    /// the minimap, the visor's label, the names written in the world). Screens built on demand (the order centre,
    /// the orbital strike) are thrown away and rebuilt when next opened. Only the lettering sculpted on the wrecks'
    /// hulls keeps the language it was carved in until the next launch.
    public static class Relocalize
    {
        public static void All()
        {
            GameDB.Relocalize();
            Demo.Relocalize();
            Objectives.RelocalizeSteps();
            Achievements.Relocalize();
            Suits.Relocalize();
            Wreck.Relocalize();
            Places.Relocalize();
            WaterStation.Relabel();
            Lexicon.Relocalize();

            Each<HUD>(x => x.Relocalize());
            Each<ShipMenu>(x => x.Relocalize());
            Each<PauseMenu>(x => x.Relocalize());
            Each<Journal>(x => x.Relocalize());
            Each<Objectives>(x => x.Relocalize());
            Each<Compass>(x => x.Relocalize());
            Each<Minimap>(x => x.Relocalize());
            Each<TitleScreen>(x => x.Relocalize());
            Each<HelmetView>(x => x.Relocalize());
            DeployView.Relocalize();
            OrbitalScan.Relocalize();
            if (Game.I) Game.I.RaiseChanged();
        }

        static void Each<T>(System.Action<T> act) where T : Object
        {
            foreach (var x in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                try { act(x); }
                catch (System.Exception e) { Debug.LogException(e); }
            }
        }
    }
}
