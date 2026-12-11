using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The commander's achievements ("succès"). Two kinds:
    ///  - one per mission step (the tutorial, then the atmosphere goals): unlocked when the step is done, its card
    ///    replacing the step's;
    ///  - secret ones, free, in any order, whenever: a place found, a big means used, a forest grown. Nothing of them
    ///    is shown before they are earned ("???" in the logbook), so they stay secrets.
    /// Each has a fixed id (ACH_...), ready for Steam achievements once Steamworks is in.
    public class Achievements : MonoBehaviour
    {
        public class Ach
        {
            public string id, name, desc;
            public int step = -1;                         // the mission step it belongs to (-1: a secret one)
            public Func<Game, bool> done;                 // secret ones: the condition
            public Func<Texture> pic;
            public int reward;                            // secret ones: UN grants (the steps pay their own)
        }

        static Texture Machine(string id) => Thumbs.Machine(GameDB.Item(id));
        static int Count(Game g, string id) { int n = 0; foreach (var m in g.Data.machines) if (m.id == id) n++; return n; }

        public static readonly List<Ach> All = Make();
        static List<Ach> Make() => new List<Ach>
        {
            // ---- the tutorial's steps (Objectives 0-11)
            new Ach { id = "ACH_FLAG", step = 0, name = L.T("Petit pas, grand formulaire", "Small step, big paperwork"), desc = L.T("Planter le drapeau de l'ONU sur Mars.", "Plant the UN flag on Mars.") },
            new Ach { id = "ACH_ICE", step = 1, name = L.T("Brise-glace", "Icebreaker"), desc = L.T("Piocher ses premiers litres de glace.", "Mine your first litres of ice.") },
            new Ach { id = "ACH_ERGOLS", step = 2, name = L.T("Chimiste de garage", "Garage chemist"), desc = L.T("Fabriquer ses premiers ergols à la station d'eau.", "Make your first propellant at the water station.") },
            new Ach { id = "ACH_STEAM", step = 3, name = L.T("Colis livré (presque intact)", "Parcel delivered (mostly intact)"), desc = L.T("Réceptionner la machine à vapeur de l'ONU.", "Receive the UN's steam engine.") },
            new Ach { id = "ACH_CABLE", step = 4, name = L.T("Au bout du fil", "On the line"), desc = L.T("Brancher une machine au réseau d'ergols.", "Plug a machine into the propellant network.") },
            new Ach { id = "ACH_PIP", step = 5, name = L.T("Meilleur ami du robot", "Robot's best friend"), desc = L.T("Faire le plein de PIP.", "Fill up PIP.") },
            new Ach { id = "ACH_BREATH", step = 6, name = L.T("Premier souffle", "First breath"), desc = L.T("Lâcher ses premières bulles dans l'atmosphère.", "Release your first bubbles into the atmosphere.") },
            new Ach { id = "ACH_DIG", step = 7, name = L.T("Archéologue du dimanche", "Weekend archaeologist"), desc = L.T("Déterrer un premier fossile.", "Dig up a first fossil.") },
            new Ach { id = "ACH_MUSEUM", step = 8, name = L.T("Mécène malgré lui", "Accidental patron"), desc = L.T("Faire un premier don au musée.", "Make a first donation to the museum.") },
            new Ach { id = "ACH_MACHINE", step = 9, name = L.T("Chef de chantier", "Site foreman"), desc = L.T("Installer sa première machine.", "Install your first machine.") },
            new Ach { id = "ACH_NITRATE", step = 10, name = L.T("Pétillant", "Fizzy"), desc = L.T("Libérer de l'azote d'un bloc de nitrates.", "Release nitrogen from a nitrate block.") },
            new Ach { id = "ACH_CRATER", step = 11, name = L.T("La raison de tout ça", "The reason for all this"), desc = L.T("Descendre dans le cratère de glace.", "Go down into the ice crater.") },
            // ---- the atmosphere goals (Objectives 12-20; no temperature goal: it is a risk, not a goal)
            new Ach { id = "ACH_O2_1", step = 12, name = L.T("Un pour cent d'espoir", "One percent of hope"), desc = L.T("Atteindre 1 % d'O₂.", "Reach 1 % O₂.") },
            new Ach { id = "ACH_N2_5", step = 13, name = L.T("Atmosphère en kit", "Flat-pack atmosphere"), desc = L.T("Atteindre 5 % de N₂.", "Reach 5 % N₂.") },
            new Ach { id = "ACH_O2_5", step = 14, name = L.T("On respire (un peu)", "Breathing (a bit)"), desc = L.T("Atteindre 5 % d'O₂.", "Reach 5 % O₂.") },
            new Ach { id = "ACH_PLANTS", step = 15, name = L.T("Main verte", "Green thumb"), desc = L.T("Atteindre 8 % d'O₂ : les plantes arrivent.", "Reach 8 % O₂: the plants arrive.") },
            new Ach { id = "ACH_N2_15", step = 16, name = L.T("L'air prend du corps", "The air fills out"), desc = L.T("Atteindre 15 % de N₂.", "Reach 15 % N₂.") },
            new Ach { id = "ACH_O2_12", step = 17, name = L.T("Le ciel bleuit", "The sky turns blue"), desc = L.T("Atteindre 12 % d'O₂.", "Reach 12 % O₂.") },
            new Ach { id = "ACH_RAIN", step = 18, name = L.T("Faiseur de nuages", "Cloud maker"), desc = L.T("Atteindre 15 % d'humidité.", "Reach 15 % humidity.") },
            new Ach { id = "ACH_N2_40", step = 19, name = L.T("Comme à la maison", "Just like home"), desc = L.T("Atteindre 40 % de N₂.", "Reach 40 % N₂.") },
            new Ach { id = "ACH_WIN", step = 20, name = "Mars Bloom", desc = L.T("Rendre Mars respirable.", "Make Mars breathable.") },
            // ---- the secret ones: in any order, whenever
            new Ach { id = "ACH_DUSTWALL", name = L.T("Au-delà du brouillard", "Beyond the fog"), desc = L.T("Entrer dans le mur de poussière qui encercle la base.", "Walk into the dust wall that rings the base."),
                done = g => g.Level("headlamp") > 0 || DustFog.Murk > 0.4f, reward = 10 },
            new Ach { id = "ACH_WRECK", name = L.T("Ils étaient là avant", "They were here before"), desc = L.T("Fouiller une épave.", "Search a wreck."),
                done = g => g.Data.searchedWrecks.Count >= 1, reward = 25 },
            new Ach { id = "ACH_JETPACK", name = L.T("Décollage autorisé", "Cleared for take-off"), desc = L.T("S'équiper du jetpack de l'ONU.", "Get the UN jetpack."),
                done = g => g.Level("jetpack") > 0, reward = 25 },
            new Ach { id = "ACH_CANYON", name = L.T("Vertige martien", "Martian vertigo"), desc = L.T("Descendre dans le Gouffre d'Éos.", "Go down into the Eos Chasm."),
                done = g => g.Data.places.Contains("canyon"), reward = 30 },
            new Ach { id = "ACH_GEYSERS", name = L.T("Ça fume par ici", "Something's steaming"), desc = L.T("Trouver le champ de geysers.", "Find the geyser field."),
                done = g => g.Data.places.Contains("geysers"), reward = 50 },
            new Ach { id = "ACH_POLE", name = L.T("Calotte craquée", "Cracked cap"), desc = L.T("Faire fondre une calotte polaire.", "Melt a polar cap."),
                done = g => g.Level("nuke_north") > 0 || g.Level("nuke_south") > 0, reward = 150 },
            new Ach { id = "ACH_ROVER", name = L.T("Permis de conduire martien", "Martian driving licence"), desc = L.T("Prendre le volant du rover d'exploration.", "Take the wheel of the exploration rover."),
                done = g => g.Data.rover.has, reward = 120, pic = () => Machine("lunar_rover") },
            new Ach { id = "ACH_GLACIER", name = L.T("Trésor sous la poussière", "Treasure under the dust"), desc = L.T("Trouver le glacier enfoui.", "Find the buried glacier."),
                done = g => g.Data.places.Contains("glacier"), reward = 80 },
            new Ach { id = "ACH_ASTEROID", name = L.T("Livraison express de l'espace", "Express delivery from space"), desc = L.T("Faire tomber un astéroïde sur Mars.", "Drop an asteroid on Mars."),
                done = g => g.Level("ammonia_asteroid") > 0 || g.Level("comet") > 0, reward = 120 },
            new Ach { id = "ACH_FOREST", name = L.T("Gérard n'est plus seul", "Gerald isn't alone any more"), desc = L.T("Planter cinq arbres.", "Plant five trees."),
                done = g => Count(g, "tree") >= 5, reward = 150, pic = () => Machine("tree") },
        };

        /// The language changed: names and lines in the new one.
        public static void Relocalize()
        {
            var fresh = Make();
            for (int i = 0; i < All.Count && i < fresh.Count; i++) { All[i].name = fresh[i].name; All[i].desc = fresh[i].desc; }
        }

        public static Ach ForStep(int step) { foreach (var a in All) if (a.step == step) return a; return null; }
        public static bool Has(string id) => Game.I && Game.I.Data.achievements.Contains(id);
        public static int Unlocked { get { int n = 0; if (Game.I) foreach (var a in All) if (Game.I.Data.achievements.Contains(a.id)) n++; return n; } }
        public static int SecretCount { get { int n = 0; foreach (var a in All) if (a.step < 0) n++; return n; } }

        /// Marks it earned (no card, no reward): what a step's own card announces, or an old save catching up.
        public static bool Mark(Ach a)
        {
            var d = Game.I.Data;
            if (a == null || d.achievements.Contains(a.id)) return false;
            d.achievements.Add(a.id);
            d.achievementSols.Add(d.sol);
            return true;
        }

        /// Saves from before the achievements: everything already earned, quietly (no flood of cards on load).
        public static void CatchUp(Game g)
        {
            foreach (var a in All)
            {
                if (a.step >= 0 ? a.step < g.Data.objective : a.done(g)) Mark(a);
            }
        }

        public static void Ensure()
        {
            if (!FindAnyObjectByType<Achievements>()) new GameObject("Achievements").AddComponent<Achievements>();
        }

        float tick;

        void Update()
        {
            var g = Game.I;
            if (!g || UI.Title || IntroSequence.Playing) return;
            if ((tick -= Time.deltaTime) > 0f) return;
            tick = 0.5f;
            foreach (var a in All)
            {
                if (a.step >= 0 || a.done == null || g.Data.achievements.Contains(a.id) || !a.done(g)) continue;
                Mark(a);
                if (a.reward > 0) g.Data.subsidies += a.reward;
                HudCard.Show(L.T("Succès secret", "Secret achievement"), a.name,
                    a.desc + (a.reward > 0 ? L.T($"  ·  +{a.reward} subventions", $"  ·  +{a.reward} grants") : ""),
                    new Color(0.75f, 0.55f, 1f), a.pic?.Invoke() ?? Thumbs.Achievement(a.id));
                g.QuestNotify(L.T($"Succès secret : {a.name}", $"Secret achievement: {a.name}"), new Color(0.75f, 0.55f, 1f));
                Sfx.Play(Sfx.Coin, 0.6f, 0f);
                g.RaiseChanged();
                return;                                   // one at a time
            }
        }
    }
}
