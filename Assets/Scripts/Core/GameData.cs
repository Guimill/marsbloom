using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    public enum Currency { Credits, Subsidies }
    public enum TreasureCategory { Fossil, Life, Civilization, Meteorite }
    public enum Rarity { Common, Rare, Epic, Legendary }
    public enum ItemKind { Placeable, ToolUpgrade, ShipUpgrade, Nuke, Comet }
    public enum MachineEffect { None, AddO2, AddN2, ConvertCO2toO2, AddHeat, AddWater, AddH2O }
    public enum ContractType { ProduceO2, ProduceN2, FindCategory, InstallMachines, CleanMachines, PlantSeeds, SearchWreck, SellTreasures, RaiseTemp, MineIce, ClearCloud }

    public class TreasureDef
    {
        public string id, name, desc;
        public TreasureCategory category;
        public Rarity rarity;
        public int Value => GameDB.RarityValue[(int)rarity];
    }

    public class ItemDef
    {
        public string id, name, desc;
        public Currency currency;
        public ItemKind kind;
        public int basePrice;
        public float priceGrowth = 1.25f;
        public int maxLevel = 999;
        public MachineEffect effect;
        public float rate;               // Pa per second (machines), °C per second for AddHeat
        public bool hidden;              // not sold in shops (e.g. sprouts from the seed cannon)
        /// A tuning of a tool (its id): bought rank by rank for the tool's current model, back to zero at the next one.
        public string modOf;
        /// An output upgrade of a machine type (its id): every machine of that type produces more, rank by rank.
        public string upgradeOf;
        public Func<Game, int> priceFn;  // a price of its own (the tunings: a share of the tool's next model)
        public float fuel;               // hydrogen kg/s burnt at full power (runs at 40 % without fuel)
        public Color color = Color.white;
        public string requirementText = "";
        public Func<Game, bool> requirement = _ => true;
        public bool network;             // part of the ergols network (relays the cables: relay, tank, station)
    }

    public static class GameDB
    {
        public static readonly int[] RarityValue = { 15, 45, 120, 300 };
        public static string[] RarityName => new[] { (L.En ? "Common" : "Commun"), (L.En ? "Rare" : "Rare"), (L.En ? "Epic" : "Épique"), (L.En ? "Legendary" : "Légendaire") };
        public static readonly Color[] RarityColor =
        {
            new Color(0.75f, 0.75f, 0.75f), new Color(0.35f, 0.65f, 1f),
            new Color(0.75f, 0.4f, 1f), new Color(1f, 0.75f, 0.2f)
        };
        public static string[] CategoryName => new[] { (L.En ? "Martian fossils" : "Fossiles martiens"), (L.En ? "Traces of life" : "Traces de vie"), (L.En ? "Ancient civilisations" : "Anciennes civilisations"), (L.En ? "Meteorites" : "Météorites") };
        public static readonly Color[] CategoryColor =
        {
            new Color(0.92f, 0.85f, 0.7f), new Color(0.45f, 1f, 0.6f), new Color(0.4f, 0.85f, 1f), new Color(1f, 0.5f, 0.3f)
        };

        static TreasureDef T(string id, TreasureCategory c, Rarity r, string name, string desc) =>
            new TreasureDef { id = id, category = c, rarity = r, name = name, desc = desc };

        public static readonly List<TreasureDef> Treasures = MakeTreasures();
        static List<TreasureDef> MakeTreasures() => new List<TreasureDef>
        {
            T("trilobite", TreasureCategory.Fossil, Rarity.Common, (L.En ? "Rusty trilobite" : "Trilobite rouillé"), (L.En ? "A small arthropod with an iron-rich shell. There were billions of them." : "Petit arthropode à carapace riche en fer. Il y en avait des milliards.")),
            T("spiral", TreasureCategory.Fossil, Rarity.Common, (L.En ? "Hellas spiral shell" : "Coquille spiralée d'Hellas"), (L.En ? "Found at the bottom of an ancient ocean, now a desert." : "Trouvée au fond d'un ancien océan, aujourd'hui un désert.")),
            T("tooth", TreasureCategory.Fossil, Rarity.Rare, (L.En ? "Valles tooth" : "Dent de Valles"), (L.En ? "A 30 cm tooth. Best not to picture the jaw." : "Une dent de 30 cm. Mieux vaut ne pas imaginer la mâchoire.")),
            T("ammonite", TreasureCategory.Fossil, Rarity.Rare, (L.En ? "Crystallised ammonite" : "Ammonite cristallisée"), (L.En ? "The limestone has been replaced by opal. It shines in the sun." : "Le calcaire a été remplacé par de l'opale. Elle brille au soleil.")),
            T("skull", TreasureCategory.Fossil, Rarity.Epic, (L.En ? "Ares swimmer skull" : "Crâne de nageur d'Arès"), (L.En ? "Three eye sockets. Palaeontologists disagree about the third." : "Trois orbites. Les paléontologues sont en désaccord sur la troisième.")),
            T("olympian", TreasureCategory.Fossil, Rarity.Legendary, (L.En ? "Giant Olympian vertebra" : "Vertèbre d'Olympien géant"), (L.En ? "A single vertebra the size of a car." : "Une seule vertèbre fait la taille d'une voiture.")),
            T("symbiote", TreasureCategory.Fossil, Rarity.Epic, (L.En ? "Parasitic snake-larva" : "Larve-serpent parasite"), (L.En ? "It lodged in the nape of a host… and took the controls. Its eyes still glow." : "Elle se logeait dans la nuque d'un hôte… et prenait les commandes. Ses yeux brillent encore.")),
            T("stalker", TreasureCategory.Fossil, Rarity.Legendary, (L.En ? "Black Prowler skull" : "Crâne de Rôdeur noir"), (L.En ? "A long skull with a second jaw hidden inside the mouth. The museum keeps it behind double glass." : "Un crâne allongé, une seconde mâchoire cachée dans la gueule. Le musée le garde sous double vitre.")),

            T("stromatolite", TreasureCategory.Life, Rarity.Common, (L.En ? "Ferrous stromatolite" : "Stromatolithe ferreux"), (L.En ? "Layers of microbes stacked up over millions of years." : "Des couches de microbes empilées pendant des millions d'années.")),
            T("biofilm", TreasureCategory.Life, Rarity.Common, (L.En ? "Fossil biofilm" : "Biofilm fossile"), (L.En ? "A thin green film. Proof that life started here." : "Une fine pellicule verte. La preuve que la vie a commencé ici.")),
            T("salt_microbe", TreasureCategory.Life, Rarity.Rare, (L.En ? "Salt-crystal microbe" : "Microbe en cristal de sel"), (L.En ? "Trapped in a bubble of brine. Maybe still alive?" : "Piégé dans une bulle de saumure. Peut-être encore vivant ?")),
            T("ice_seed", TreasureCategory.Life, Rarity.Rare, (L.En ? "Ice-bound seed" : "Graine prisonnière de la glace"), (L.En ? "A Martian seed. The museum wants to make it sprout." : "Une graine martienne. Le musée veut la faire germer.")),
            T("spore", TreasureCategory.Life, Rarity.Epic, (L.En ? "Dormant spore" : "Spore dormante"), (L.En ? "It reacted to the oxygen in your bubbles. It moved." : "Elle a réagi à l'oxygène de tes bulles. Elle a bougé.")),
            T("colony", TreasureCategory.Life, Rarity.Legendary, (L.En ? "Sleeping colony" : "Colonie endormie"), (L.En ? "A living organism, hibernating for 3 billion years." : "Un organisme vivant, en hibernation depuis 3 milliards d'années.")),

            T("chondrite", TreasureCategory.Meteorite, Rarity.Common, (L.En ? "Chondrite fragment" : "Fragment de chondrite"), (L.En ? "Dust from the birth of the solar system, still warm." : "Une poussière de la naissance du système solaire, encore tiède.")),
            T("tektite", TreasureCategory.Meteorite, Rarity.Common, (L.En ? "Glassy tektite" : "Tectite vitreuse"), (L.En ? "Sand melted by the impact, frozen into a drop of black glass." : "Du sable fondu par l'impact, figé en goutte de verre noir.")),
            T("siderite", TreasureCategory.Meteorite, Rarity.Rare, (L.En ? "Widmanstätten siderite" : "Sidérite de Widmanstätten"), (L.En ? "Iron-nickel with crystal patterns impossible to reproduce on Earth." : "Fer-nickel aux motifs cristallins impossibles à reproduire sur Terre.")),
            T("pallasite", TreasureCategory.Meteorite, Rarity.Epic, (L.En ? "Olivine pallasite" : "Pallasite aux olivines"), (L.En ? "Green crystals set in metal. A stained-glass window from space." : "Des cristaux verts sertis dans le métal. Un vitrail venu de l'espace.")),
            T("core", TreasureCategory.Meteorite, Rarity.Legendary, (L.En ? "Asteroid heart" : "Cœur d'astéroïde"), (L.En ? "A fragment of the core of a destroyed planet. It is magnetic." : "Un fragment du noyau d'une planète détruite. Il est magnétique.")),
        };

        public static readonly List<ItemDef> Items = WithUpgrades(MakeItems());

        /// Output upgrades for every machine that can be ordered (not the cable parts, the rover or the plants):
        /// +25 % per rank for all the machines of that type, three ranks, paid in UN grants.
        static List<ItemDef> WithUpgrades(List<ItemDef> items)
        {
            var machines = items.FindAll(d => d.kind == ItemKind.Placeable && !d.network && d.id != "lunar_rover" && d.id != "tree" && d.id != "sprout");
            foreach (var m in machines)
            {
                string id = m.id;
                items.Add(new ItemDef
                {
                    id = "upg_" + id, upgradeOf = id, kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies, maxLevel = 3, color = m.color,
                    basePrice = Mathf.Max(20, Mathf.RoundToInt(m.basePrice * 0.6f)), priceGrowth = 1.8f,
                    name = L.T($"{m.name} · rendement", $"{m.name} · output"),
                    desc = L.T($"+25 % de production par cran pour toutes tes machines « {m.name} » (celles déjà posées comme les prochaines).",
                               $"+25 % output per rank for all your \"{m.name}\" machines (the ones already placed and the next ones)."),
                    requirementText = L.T("Installe d'abord la machine", "Install the machine first"),
                    requirement = g => g.Data.machines.Exists(x => x.id == id),
                });
            }
            return items;
        }

        /// The output factor the upgrades give a machine type (1 with none).
        public static float UpgradeK(string machineId) => Game.I ? 1f + 0.25f * Game.I.Level("upg_" + machineId) : 1f;
        static List<ItemDef> MakeItems() => new List<ItemDef>
        {
            // ---------------- MUSÉE (crédits) : outils
            new ItemDef { id = "bubble_up", name = (L.En ? "Bubble launcher+" : "Lanceur de bulles+"), kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 100, priceGrowth = 3f, maxLevel = 6, color = new Color(0.6f, 0.9f, 1f),
                desc = (L.En ? "The starting v1 wand becomes a double-barrelled pistol, then a rotary gun (4, then 6, then 8 barrels): faster fire, bigger bubbles, more O₂ and N₂. The bazooka benefits too." : "La baguette v1 du départ devient pistolet à deux coups, puis mitrailleuse rotative (4, puis 6, puis 8 canons) : cadence plus rapide, bulles plus grosses, plus d'O₂ et de N₂. Le bazooka en profite aussi.") },
            Mod("bubble_up", "mod_bubble_rate", (L.En ? "Launcher · fire rate" : "Lanceur · cadence"), new Color(0.6f, 0.9f, 1f),
                (L.En ? "+12 % fire rate per step: the bubbles come out faster (the barrel cluster spins faster), and Mars breathes all the more." : "+12 % de cadence par cran : les bulles sortent plus vite (le barillet tourne plus vite), et Mars respire d'autant plus."), null),
            Mod("bubble_up", "mod_bubble_power", (L.En ? "Launcher · power" : "Lanceur · puissance"), new Color(0.6f, 0.9f, 1f),
                (L.En ? "+15 % O₂ and N₂ in each bubble per step (the bazooka benefits too)." : "+15 % d'O₂ et de N₂ dans chaque bulle par cran (le bazooka en profite aussi)."), null),
            new ItemDef { id = "bazooka", name = (L.En ? "Bubble bazooka" : "Bazooka à bulles"), kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 150, maxLevel = 1, color = new Color(1f, 0.62f, 0.3f),
                desc = (L.En ? "The launcher's big brother, shoulder-mounted. Hold the trigger: the bubble swells in the horn like one blown by mouth; let go to launch a giant bubble loaded with O₂ and N₂. Blow it too long and it bursts in your face!" : "Le grand frère du lanceur, à l'épaule. Maintiens la détente : la bulle gonfle dans le pavillon comme une bulle soufflée avec la bouche ; relâche pour lancer une bulle géante chargée d'O₂ et de N₂. Gonflée trop longtemps, elle t'éclate au nez !") },
            new ItemDef { id = "algae", name = (L.En ? "Algae pond" : "Bassin d'algues"), kind = ItemKind.Placeable, fuel = 0.0008f, currency = Currency.Credits,
                basePrice = 120, effect = MachineEffect.ConvertCO2toO2, rate = 0.008f, color = new Color(0.3f, 0.9f, 0.4f),
                desc = (L.En ? "Cyanobacteria in a pond. Turns CO₂ into O₂." : "Des cyanobactéries en bassin. Convertit le CO₂ en O₂.") },
            new ItemDef { id = "bacteria", name = (L.En ? "Denitrifying bacteria tanks" : "Cuves de bactéries dénitrifiantes"), kind = ItemKind.Placeable, fuel = 0.0008f, currency = Currency.Credits,
                basePrice = 150, effect = MachineEffect.AddN2, rate = 0.012f, color = new Color(0.75f, 0.45f, 1f),
                desc = (L.En ? "Free the nitrogen locked in the Martian soil's nitrates." : "Libèrent l'azote des nitrates du sol martien.") },
            new ItemDef { id = "nitrate_furnace", name = (L.En ? "Nitrate furnace" : "Four à nitrates"), kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 300, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.025f, fuel = 0.002f, color = new Color(1f, 0.5f, 0.3f),
                desc = (L.En ? "Heats regolith to 600 °C: its nitrates break down and release nitrogen. Burns a little propellant." : "Chauffe le régolithe à 600 °C : ses nitrates se décomposent et libèrent de l'azote. Brûle un peu d'ergols."),
                requirementText = (L.En ? "3 treasures discovered" : "3 trésors découverts"), requirement = g => g.DiscoveredCount >= 3 },
            new ItemDef { id = "laser", name = (L.En ? "Mining laser" : "Laser de minage"), kind = ItemKind.ToolUpgrade, currency = Currency.Credits, hidden = !ToolBelt.LaserEnabled,
                basePrice = 350, priceGrowth = 2.6f, maxLevel = 5, color = new Color(1f, 0.3f, 0.3f),
                desc = (L.En ? "Replaces the ice pick: melts ice from a distance, much faster. Five models, each bigger, stronger and longer-ranged: Mk I cutter (red), Mk II drill, Mk III melter, Mk IV thermal lance, Mk V plasma lance (blue-white). Both lances also melt the ice around the spot they hit: ideal at the ice crater." : "Remplace le pic à glace : fait fondre la glace à distance, bien plus vite. Cinq modèles, chacun plus gros, plus puissant et de plus longue portée : Mk I découpeur (rouge), Mk II foreuse, Mk III fondeuse, Mk IV lance thermique, Mk V lance à plasma (bleu-blanc). Les deux lances font aussi fondre la glace autour du point visé : idéal au cratère de glace."),
                requirementText = "N₂ ≥ 3 %", requirement = g => g.Pct(g.Data.n2) >= 3f },
            Mod("laser", "mod_laser_power", (L.En ? "Laser · power" : "Laser · puissance"), new Color(1f, 0.3f, 0.3f),
                (L.En ? "+12 % ice melted per second per step." : "+12 % de glace fondue par seconde par cran."), g => ToolBelt.LaserLevel > 0, !ToolBelt.LaserEnabled),
            Mod("laser", "mod_laser_reach", (L.En ? "Laser · reach" : "Laser · portée"), new Color(1f, 0.3f, 0.3f),
                (L.En ? "+10 % reach per step." : "+10 % de portée par cran."), g => ToolBelt.LaserLevel > 0, !ToolBelt.LaserEnabled),
            new ItemDef { id = "vacuum_up", name = (L.En ? "Vacuum turbine" : "Turbine d'aspirateur"), kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 200, priceGrowth = 2.8f, maxLevel = 3, color = new Color(0.7f, 0.8f, 0.7f),
                desc = (L.En ? "A stronger, longer-reaching atmospheric vacuum against CO / CO₂ clouds." : "Aspirateur atmosphérique plus puissant et à plus longue portée contre les nuages de CO / CO₂.") },
            Mod("vacuum_up", "mod_vacuum_power", (L.En ? "Vacuum · power" : "Aspirateur · puissance"), new Color(0.7f, 0.8f, 0.7f),
                (L.En ? "+15 % suction per step." : "+15 % d'aspiration par cran."), null),
            Mod("vacuum_up", "mod_vacuum_reach", (L.En ? "Vacuum · reach" : "Aspirateur · portée"), new Color(0.7f, 0.8f, 0.7f),
                (L.En ? "+12 % reach per step." : "+12 % de portée par cran."), null),
            new ItemDef { id = "permafrost", name = (L.En ? "Permafrost extractor" : "Extracteur de pergélisol"), kind = ItemKind.Placeable, fuel = 0.0015f, currency = Currency.Credits,
                basePrice = 300, effect = MachineEffect.AddWater, rate = 0.4f, color = new Color(0.6f, 0.85f, 1f),
                desc = (L.En ? "Drills the ice underground and fills your water reserve automatically (L/s)." : "Fore la glace du sous-sol et remplit ton réservoir d'eau automatiquement (L/s)."),
                requirementText = "O₂ ≥ 0,3 %", requirement = g => g.Pct(g.Data.o2) >= 0.3f },
            new ItemDef { id = "electrolyser", name = (L.En ? "Ice electrolyser" : "Électrolyseur de glace"), kind = ItemKind.Placeable, fuel = 0.0012f, currency = Currency.Credits,
                basePrice = 500, effect = MachineEffect.AddO2, rate = 0.02f, color = new Color(0.4f, 0.7f, 1f),
                desc = (L.En ? "Melts the ice underground and extracts its oxygen." : "Fond la glace du sous-sol et en extrait l'oxygène."),
                requirementText = (L.En ? "5 treasures discovered" : "5 trésors découverts"), requirement = g => g.DiscoveredCount >= 5 },
            new ItemDef { id = "nitrate_drill", name = (L.En ? "Nitrate drill" : "Foreuse à nitrates"), kind = ItemKind.Placeable, fuel = 0.0015f, currency = Currency.Credits,
                basePrice = 600, effect = MachineEffect.AddN2, rate = 0.04f, color = new Color(1f, 0.6f, 0.25f),
                desc = (L.En ? "Drills the nitrate layers and outgasses their nitrogen." : "Fore les couches de nitrates et dégaze l'azote."),
                requirementText = (L.En ? "8 treasures discovered" : "8 trésors découverts"), requirement = g => g.DiscoveredCount >= 8 },

            // ---------------- ONU (subventions) : vaisseau
            new ItemDef { id = "suit", name = (L.En ? "Suit thrusters" : "Moteurs de combinaison"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 40, priceGrowth = 1.8f, maxLevel = 3, color = new Color(0.9f, 0.9f, 0.9f),
                desc = (L.En ? "+20 % movement speed per level." : "+20 % de vitesse de déplacement par niveau.") },
            new ItemDef { id = "jetpack", name = (L.En ? "Jetpack" : "Jetpack"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 80, priceGrowth = 1.9f, maxLevel = 3, color = new Color(1f, 0.55f, 0.3f),
                desc = (L.En ? "For flying. It burns your suit's propellant (0.2 kg/s): mind your oxygen! Each level gives more thrust." : "Pour voler. Il brûle les ergols de ta combinaison (0,2 kg/s) : attention à ton oxygène ! Chaque niveau donne plus de poussée.") },
            new ItemDef { id = "jet_tank", name = (L.En ? "Suit tank" : "Réservoir de combinaison"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 60, priceGrowth = 1.8f, maxLevel = 4, color = new Color(1f, 0.75f, 0.45f),
                desc = (L.En ? "More propellant carried in the suit: +0.5 kg per level (about 4 more minutes outside, or 2.5 s of jetpack)." : "Plus d'ergols embarqués dans la combinaison : +0,5 kg par niveau (environ 4 min de plus dehors, ou 2,5 s de jetpack).") },
            new ItemDef { id = "headlamp", name = (L.En ? "Headlamps" : "Lampes frontales"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 60, maxLevel = 1, color = new Color(1f, 0.95f, 0.75f),
                desc = (L.En ? "High-intensity helmet lights: you can walk into the dust storm that rings the base (and see a few metres in it). Many fossils hide there." : "Phares de casque à haute intensité : tu peux avancer dans la tempête de poussière qui entoure la base (et y voir quelques mètres). Bien des fossiles s'y cachent.") },
            new ItemDef { id = "scanner", name = (L.En ? "Area scanner+" : "Scanner de zone+"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 60, priceGrowth = 2f, maxLevel = 3, color = new Color(0.4f, 1f, 0.8f),
                desc = (L.En ? "Area scanner upgrade (key 4): a wider area, rarer treasures." : "Amélioration du scanner de zone (touche 4) : zone plus large, trésors plus rares.") },
            new ItemDef { id = OrbitalScan.BombId, name = (L.En ? "Orbital bomb" : "Bombe orbitale"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 90, priceGrowth = 1f, maxLevel = 999, color = new Color(1f, 0.45f, 0.15f),
                desc = (L.En ? "Dropped from the relay satellite onto a flag planted at the terminal (ORBITAL STRIKE). It gives back what the ground holds there: ice turns to water vapour, nitrates release nitrogen, and a buried artefact can be dug up. Scan first to find the richest spots." : "Larguée depuis le satellite relais sur un drapeau planté au terminal (FRAPPE ORBITALE). Elle rend ce que le sol contient là : la glace part en vapeur d'eau, les nitrates libèrent l'azote, et un artefact enfoui peut être déterré. Scanne d'abord pour trouver les zones les plus riches."),
                requirement = g => !g.Data.endingSeen },
            new ItemDef { id = "mining_tank", name = (L.En ? "Mining tank" : "Cuve de minage"), kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 60, priceGrowth = 1.8f, maxLevel = 5, color = new Color(0.55f, 0.85f, 1f),
                desc = (L.En ? "Your suit's tank holds the ice you mine until the hopper of the water station, on the right flank of the lander (or a propellant tank on the network): the lander stores it without limit. 40 L to start, then 80, 140, 220, 320 and 450 L." : "La cuve de ta combinaison garde la glace que tu mines jusqu'à la trémie de la station d'eau, sur le flanc droit du vaisseau (ou un réservoir d'ergols du réseau) : le vaisseau la stocke sans limite. 40 L au départ, puis 80, 140, 220, 320 et 450 L.") },
            new ItemDef { id = "excavator", name = (L.En ? "Sonic shovel" : "Pelle sonique"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 45, priceGrowth = 1.9f, maxLevel = 3, color = new Color(1f, 0.85f, 0.4f),
                desc = (L.En ? "Digs are 40 % faster per level." : "Les fouilles sont 40 % plus rapides par niveau.") },

            new ItemDef { id = "drone", name = (L.En ? "Prospecting drone" : "Drone de prospection"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 150, priceGrowth = 2.2f, maxLevel = 3, color = new Color(0.8f, 0.9f, 1f),
                desc = (L.En ? "An autonomous drone spots and digs up sites near you. +1 drone per level." : "Un drone autonome repère et fouille les sites proches de toi. +1 drone par niveau."),
                requirementText = (L.En ? "6 treasures discovered" : "6 trésors découverts"), requirement = g => g.DiscoveredCount >= 6 },
            new ItemDef { id = "seedgun", name = (L.En ? "GMO seed launcher" : "Lanceur de graines OGM"), kind = ItemKind.ToolUpgrade, currency = Currency.Subsidies,
                basePrice = 90, priceGrowth = 2f, maxLevel = 3, color = new Color(0.5f, 1f, 0.4f),
                desc = (L.En ? "Fires GMO seed capsules designed by the UN for Mars: resistant to cold, UV and salty soil, they sprout in the regolith and convert CO₂. Levels: +capsules, +fire rate." : "Tire des capsules de graines OGM conçues par l'ONU pour Mars : résistantes au froid, aux UV et au sol salé, elles germent dans le régolithe et convertissent le CO₂. Niveaux : +capsules, +cadence."),
                requirementText = "O₂ ≥ 8 %", requirement = g => g.Pct(g.Data.o2) >= PlantsO2 },

            new ItemDef { id = "fertiliser", name = (L.En ? "Nitrogen fertiliser" : "Engrais azoté"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 500, priceGrowth = 1.9f, maxLevel = 2, color = new Color(0.55f, 0.9f, 0.4f),
                desc = (L.En ? "Feeds the roots of trees and sprouts: they grow 50 % faster per level." : "Nourrit les racines des arbres et des pousses : ils grandissent 50 % plus vite par niveau."),
                requirementText = "O₂ ≥ 10 %", requirement = g => g.Pct(g.Data.o2) >= 10f },
            new ItemDef { id = "catalyst", name = (L.En ? "UN catalysts" : "Catalyseurs de l'ONU"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 1200, priceGrowth = 1.8f, maxLevel = 3, color = new Color(0.95f, 0.85f, 0.5f),
                desc = (L.En ? "Platinum catalysts delivered for all your machines: +20 % output per level (the plants don't need them)." : "Des catalyseurs au platine livrés pour toutes tes machines : +20 % de production par niveau (les plantes n'en ont pas besoin)."),
                requirementText = "N₂ ≥ 15 %", requirement = g => g.Pct(g.Data.n2) >= 15f },
            new ItemDef { id = "rover_boost", name = (L.En ? "Reinforced rover engine" : "Moteur du rover renforcé"), kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 300, priceGrowth = 1.8f, maxLevel = 2, color = new Color(0.85f, 0.87f, 0.9f),
                desc = (L.En ? "Bigger wheel motors and tank for the exploration rover: +25 % speed and +1.5 kg of propellant per level." : "Moteurs-roues et réservoir plus gros pour le rover d'exploration : +25 % de vitesse et +1,5 kg d'ergols par niveau."),
                requirementText = (L.En ? "Rover delivered" : "Rover livré"), requirement = g => g.Data.rover.has },

            // ---------------- ONU : terraformation lourde
            new ItemDef { id = "ghg_factory", name = (L.En ? "Atmospheric gas works" : "Usine à gaz atmosphérique"), kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 400, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.04f, fuel = 0.004f, color = new Color(1f, 0.45f, 0.75f),
                desc = (L.En ? "Cracks the regolith's nitrates and oxides in its furnaces: releases N₂ and O₂ into the air. Burns propellant." : "Craque les nitrates et les oxydes du régolithe dans ses fours : relâche du N₂ et de l'O₂ dans l'air. Brûle des ergols."),
                requirementText = "N₂ ≥ 4 %", requirement = g => g.Pct(g.Data.n2) >= 4f },
            new ItemDef { id = "mirror", name = (L.En ? "Orbital mirror relay" : "Relais du miroir orbital"), kind = ItemKind.Placeable, fuel = 0.002f, currency = Currency.Subsidies, hidden = true,   // only warmed: no longer sold (the ones already built stay)
                basePrice = 1500, priceGrowth = 1.5f, maxLevel = 3, effect = MachineEffect.AddHeat, rate = 0.03f, color = new Color(1f, 0.85f, 0.4f),
                desc = (L.En ? "A 50 km mirror in orbit focuses sunlight on this station." : "Un miroir de 50 km en orbite concentre la lumière du Soleil sur cette station."),
                requirementText = (L.En ? "1 gas factory installed" : "1 usine à gaz installée"), requirement = g => g.Level("ghg_factory") > 0 },
            new ItemDef { id = "humidifier", name = (L.En ? "Atmospheric humidifier" : "Humidificateur atmosphérique"), kind = ItemKind.Placeable, fuel = 0.0015f, currency = Currency.Subsidies,
                basePrice = 400, priceGrowth = 1.3f, effect = MachineEffect.AddH2O, rate = 0.08f, color = new Color(0.5f, 0.8f, 1f),
                desc = (L.En ? "Vaporises the water in your reserve into the atmosphere (5 L per Pa). Raises humidity and the greenhouse effect." : "Vaporise l'eau de ton réservoir dans l'atmosphère (5 L par Pa). Augmente l'humidité et l'effet de serre."),
                requirementText = "O₂ ≥ 1 %", requirement = g => g.Pct(g.Data.o2) >= 1f },
            new ItemDef { id = "bubble_wind", name = (L.En ? "Bubble wind turbine" : "Éolienne à bulles"), kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 450, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.05f, color = new Color(0.62f, 0.85f, 1f),
                desc = (L.En ? "A giant v1 bubble launcher planted facing the wind: the wind blows gigantic O₂ and N₂ bubbles in its ring, which drift and burst. No cable, no propellant." : "Un lanceur de bulles v1 géant planté face au vent : le vent gonfle dans son anneau des bulles gigantesques d'O₂ et de N₂, qui dérivent puis éclatent. Ni câble, ni ergols."),
                requirementText = "O₂ ≥ 2 %", requirement = g => g.Pct(g.Data.o2) >= 2f },
            new ItemDef { id = "steam", name = (L.En ? "UN steam engine" : "Machine à vapeur de l'ONU"), kind = ItemKind.Placeable, currency = Currency.Subsidies, hidden = true,
                effect = MachineEffect.None, rate = 0.02f, fuel = 0.003f, color = new Color(1f, 0.55f, 0.2f),     // rate: Pa/s of water vapour (Machine)
                desc = (L.En ? "Delivered by the UN after the first mission. Burns propellant in its boiler; its soapy water blows bubbles of steam into the air (humidity)." : "Livrée par l'ONU après la première mission. Brûle des ergols dans sa chaudière ; son eau savonneuse souffle des bulles de vapeur dans l'air (humidité).") },
            new ItemDef { id = "sprout", name = (L.En ? "Sprout" : "Pousse"), kind = ItemKind.Placeable, currency = Currency.Subsidies, hidden = true,
                effect = MachineEffect.ConvertCO2toO2, rate = 0.0005f, color = new Color(0.5f, 1f, 0.4f), desc = (L.En ? "Planted with the seed gun: a GMO bubble plant, one of fifteen species." : "Plantée au canon à graines : une plante à bulles OGM, l'une des quinze espèces.") },
            new ItemDef { id = "converter", name = (L.En ? "CO₂/O₂ converter" : "Convertisseur CO₂/O₂"), kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 350, priceGrowth = 1.3f, effect = MachineEffect.ConvertCO2toO2, rate = 0.035f, fuel = 0.005f, color = new Color(0.3f, 0.85f, 1f),
                desc = (L.En ? "A CO₂ cracking plant. Releases pure O₂." : "Usine de craquage du CO₂. Rejette de l'O₂ pur."),
                requirementText = "O₂ ≥ 0,5 %", requirement = g => g.Pct(g.Data.o2) >= 0.5f },
            new ItemDef { id = "tree", name = (L.En ? "Genetically modified tree" : "Arbre génétiquement modifié"), kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 150, priceGrowth = 1.15f, effect = MachineEffect.ConvertCO2toO2, rate = 0.012f, color = new Color(0.35f, 0.8f, 0.35f),
                desc = (L.En ? "Its sap is a mix of water and fatty acids: instead of leaves, it bears bubbles of O₂. Grows over time (faster when it's warm). Turns CO₂ into O₂." : "Sa sève est un mélange d'eau et d'acides gras : au lieu de feuilles, il porte des bulles d'O₂. Pousse avec le temps (plus vite s'il fait chaud). Convertit le CO₂ en O₂."),
                requirementText = "O₂ ≥ 8 %", requirement = g => g.Pct(g.Data.o2) >= PlantsO2 },
            new ItemDef { id = "reactor", name = (L.En ? "Nitrogen reactor" : "Réacteur à azote"), kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 700, priceGrowth = 1.35f, effect = MachineEffect.AddN2, rate = 0.3f, fuel = 0.006f, color = new Color(0.9f, 1f, 0.3f),
                desc = (L.En ? "A fusion reactor that synthesises nitrogen in bulk." : "Réacteur de fusion qui synthétise de l'azote en masse."),
                requirementText = "N₂ ≥ 10 %", requirement = g => g.Pct(g.Data.n2) >= 10f },
            new ItemDef { id = "ammonia", name = (L.En ? "Ammonia cracker" : "Craqueur d'ammoniac"), kind = ItemKind.Placeable, fuel = 0.001f, currency = Currency.Subsidies,
                basePrice = 650, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.08f, color = new Color(0.75f, 0.9f, 1f),
                desc = (L.En ? "Cracks the ammonia delivered by the UN into nitrogen… and hydrogen! Tops up your H₂ reserve a little (0.2 kg/min)." : "Craque l'ammoniac livré par l'ONU en azote… et en hydrogène ! Remplit un peu ton réservoir de H₂ (0,2 kg/min)."),
                requirementText = "N₂ ≥ 3,5 %", requirement = g => g.Pct(g.Data.n2) >= 3.5f },

            // ---------------- ONU : le rover d'exploration (autant qu'on veut ; livré par capsule, piloté par le joueur)
            new ItemDef { id = "lunar_rover", name = (L.En ? "Exploration rover" : "Rover d'exploration"), kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 260, priceGrowth = 1f, maxLevel = 999, color = new Color(0.85f, 0.87f, 0.9f),
                desc = (L.En ? "Four wheels, two seats, a 3 kg propellant tank and a jetpack under the chassis to hop over obstacles: to go far, fast. Recharges by cable." : "Quatre roues, deux sièges, un réservoir d'ergols de 3 kg et un jetpack sous le châssis pour bondir par-dessus les obstacles : pour aller loin, vite. Se recharge par câble."),
                requirementText = "N₂ ≥ 6 %", requirement = g => g.Pct(g.Data.n2) >= 6f },

            // ---------------- ONU : réseau d'ergols (câbles depuis la prise sur le flanc droit du vaisseau)
            new ItemDef { id = "cable_relay", name = (L.En ? "Cable relay" : "Relais de câble"), kind = ItemKind.Placeable, currency = Currency.Subsidies, network = true,
                basePrice = 20, priceGrowth = 1.06f, color = new Color(1f, 0.6f, 0.25f),
                desc = (L.En ? "A reel mast: one cable comes in, others leave it for up to 32 m. To carry propellant where there is no machine." : "Mât à enrouleur : un câble y arrive, d'autres en repartent jusqu'à 32 m plus loin. Pour porter les ergols là où il n'y a pas de machine.") },
            new ItemDef { id = "fuel_tank", name = (L.En ? "Propellant tank" : "Réservoir d'ergols"), kind = ItemKind.Placeable, currency = Currency.Subsidies, network = true,
                basePrice = 80, priceGrowth = 1.25f, color = new Color(1f, 0.78f, 0.45f),
                desc = (L.En ? "A cryogenic sphere: +40 kg of propellant storage for the base (the lander alone holds 15 kg). Empty your mining tank here without going back to the lander. Also relays cables." : "Sphère cryogénique : +40 kg de stockage d'ergols pour la base (le vaisseau seul en garde 15 kg). Vide ici ta cuve de minage sans rentrer au vaisseau. Relaie aussi les câbles.") },
            new ItemDef { id = "fuel_station", name = (L.En ? "Charging station" : "Station de recharge"), kind = ItemKind.Placeable, currency = Currency.Subsidies, network = true,
                basePrice = 60, priceGrowth = 1.2f, color = new Color(0.45f, 0.95f, 0.85f),
                desc = (L.En ? "A post hooked to the network: step on its platform and your suit refuels with propellant, far from the lander. Also relays cables." : "Borne raccordée au réseau : monte sur sa plateforme et ta combinaison fait le plein d'ergols, loin du vaisseau. Relaie aussi les câbles.") },

            new ItemDef { id = "ammonia_asteroid", name = (L.En ? "Ammonia ice asteroid" : "Astéroïde de glace d'ammoniac"), kind = ItemKind.Comet, currency = Currency.Subsidies,
                basePrice = 600, priceGrowth = 1.25f, color = new Color(0.8f, 0.9f, 1f),
                desc = (L.En ? "The UN steers a small block of ammonia ice from the Kuiper belt onto Mars: +100 Pa of nitrogen on impact. Weaker than a comet, but you can order as many as you like." : "L'ONU dévie un petit bloc de glace d'ammoniac de la ceinture de Kuiper sur Mars : +100 Pa d'azote à l'impact. Moins puissant qu'une comète, mais on peut en commander autant qu'on veut."),
                requirementText = "N₂ ≥ 8 %", requirement = g => g.Pct(g.Data.n2) >= 8f },
            new ItemDef { id = "comet", name = (L.En ? "Ammonia comet" : "Comète ammoniaquée"), kind = ItemKind.Comet, currency = Currency.Subsidies,
                basePrice = 2000, priceGrowth = 1.5f, maxLevel = 3, color = new Color(0.55f, 0.9f, 1f),
                desc = (L.En ? "The UN steers an ammonia-rich comet onto Mars. The impact releases a huge amount of nitrogen (+300 Pa), steam and a little heat." : "L'ONU dévie une comète riche en ammoniac sur Mars. L'impact libère une énorme quantité d'azote (+300 Pa), de la vapeur et un peu de chaleur."),
                requirementText = "N₂ ≥ 25 %", requirement = g => g.Pct(g.Data.n2) >= 25f },
            new ItemDef { id = "nuke_north", name = (L.En ? "Thermonuclear warhead — North Pole" : "Ogive thermonucléaire — Pôle Nord"), kind = ItemKind.Nuke, currency = Currency.Subsidies,
                basePrice = 1800, maxLevel = 1, color = new Color(1f, 0.35f, 0.2f),
                desc = (L.En ? "Vaporises the polar cap: the blast cracks its ice and buried nitrates into water vapour, O₂ (+90 Pa) and N₂ (+180 Pa)." : "Vaporise la calotte polaire : l'explosion craque sa glace et ses nitrates enfouis en vapeur d'eau, O₂ (+90 Pa) et N₂ (+180 Pa)."),
                requirementText = (L.En ? "O₂ ≥ 5 % and N₂ ≥ 20 %" : "O₂ ≥ 5 % et N₂ ≥ 20 %"), requirement = g => g.Pct(g.Data.o2) >= 5f && g.Pct(g.Data.n2) >= 20f },
            new ItemDef { id = "nuke_south", name = (L.En ? "Thermonuclear warhead — South Pole" : "Ogive thermonucléaire — Pôle Sud"), kind = ItemKind.Nuke, currency = Currency.Subsidies,
                basePrice = 2500, maxLevel = 1, color = new Color(1f, 0.35f, 0.2f),
                desc = (L.En ? "The southern cap: more vapour, O₂ (+90 Pa) and N₂ (+180 Pa)." : "La calotte australe : encore de la vapeur, de l'O₂ (+90 Pa) et du N₂ (+180 Pa)."),
                requirementText = (L.En ? "North Pole vaporised" : "Pôle Nord vaporisé"), requirement = g => g.Level("nuke_north") > 0 },
        };

        public static TreasureDef Treasure(string id) => Treasures.Find(t => t.id == id);

        /// A tuning of a tool: three ranks for each model of the tool, cheap next to the next model (a tenth of its
        /// price per rank, then two, then three tenths), back to zero when the next model is bought.
        static ItemDef Mod(string tool, string id, string name, Color color, string desc, Func<Game, bool> req, bool hidden = false) => new ItemDef
        {
            id = id, name = name, kind = ItemKind.ToolUpgrade, currency = Currency.Credits, maxLevel = 3, color = color, modOf = tool, hidden = hidden,
            desc = desc + (L.En ? " Three steps per tool model, reset with each new model." : " Trois crans par modèle de l'outil, remis à zéro au modèle suivant."),
            requirementText = req != null ? (L.En ? "The tool first" : "L'outil d'abord") : "", requirement = req ?? (_ => true),
            priceFn = g =>
            {
                var t = Item(tool);
                int next = t != null ? Mathf.RoundToInt(t.basePrice * Mathf.Pow(t.priceGrowth, g.Level(tool))) : 100;
                return Mathf.Max(15, Mathf.RoundToInt(next * 0.1f * (g.Level(id) + 1)));
            },
        };
        /// True when the category still has treasures (the Martian civilisation's relics are gone: it stays empty).
        public static bool HasCategory(int cat) => Treasures.Exists(t => (int)t.category == cat);
        /// What a buried find is: a fossil or a trace of life (meteorites fall from the sky).
        public static TreasureCategory RandomDigCategory() => UnityEngine.Random.value < 0.5f ? TreasureCategory.Fossil : TreasureCategory.Life;
        public static ItemDef Item(string id) => Items.Find(i => i.id == id);

        /// The language changed: the same items and treasures (the game holds them), their words in the new one.
        public static void Relocalize()
        {
            var items = WithUpgrades(MakeItems());
            foreach (var d in Items)
            {
                var f = items.Find(x => x.id == d.id);
                if (f == null) continue;
                d.name = f.name; d.desc = f.desc; d.requirementText = f.requirementText;
            }
            var finds = MakeTreasures();
            foreach (var t in Treasures)
            {
                var f = finds.Find(x => x.id == t.id);
                if (f != null) { t.name = f.name; t.desc = f.desc; }
            }
        }

        // Milestones (percent thresholds) and their UN bonuses.
        // Mars starts at 0,13 % O₂ and 2,7 % N₂: the first steps are a real effort away (not +2 Pa), and the early
        // rewards stay small so the UN upgrades are bought one by one, not all in the first twenty minutes.
        /// The UN's bonuses as the air improves: O₂ at 0,25 / 0,5 / 0,75 % then every +1 % up to Earth's 21 %;
        /// N₂ every +1 % from 3 % up to Earth's 78 %. Each bonus is bigger than the last.
        public static readonly float[] O2Milestones = Steps(new[] { 0.25f, 0.5f, 0.75f }, 1, 21);
        public static readonly float[] N2Milestones = Steps(new float[0], 3, 78);
        static float[] Steps(float[] first, int from, int to)
        {
            var l = new List<float>(first);
            for (int k = from; k <= to; k++) l.Add(k);
            return l.ToArray();
        }
        public static int O2Reward(int i)
        {
            float m = O2Milestones[i];
            return m < 1f ? Mathf.RoundToInt(10f + 20f * m) : m >= 21f ? 800 : Mathf.RoundToInt(20f + 12f * m + 0.6f * m * m);
        }
        public static int N2Reward(int i) => N2Milestones[i] >= 78f ? 600 : Mathf.RoundToInt(8f + 3f * N2Milestones[i]);

        // Win condition
        public const float WinO2 = 20f, WinN2 = 65f, WinTemp = 0f, WinHumidity = 30f;
        /// O₂ level (%) at which the UN releases its plants (seed cannon, GM trees) and the crater starts to fill.
        public const float PlantsO2 = 8f;
    }

    [Serializable] public class Entry { public string id; public int n; }

    [Serializable]
    public class PlacedMachine
    {
        public string id;
        public Vector3 pos;
        public float yaw;
        public float age;
        public float dust;      // 0..1, lowers output; storms add a lot
        public int uid;         // unique, for the cables (0 = not given yet)
    }

    /// An exploration rover: where it is parked and its ergols.
    [Serializable]
    public class RoverState
    {
        public bool has;
        public Vector3 pos;
        public float yaw;
        public float fuel;
    }

    /// A commander who died out there: the body stays where it fell.
    [Serializable]
    public class FallenAstronaut
    {
        public string name, suit, cause;
        public int sol;
        public Vector3 pos;
        public float yaw;
        public List<Vector3> partPos = new List<Vector3>();       // the pose it came to rest in (one per body part)
        public List<Quaternion> partRot = new List<Quaternion>();
    }

    /// An ergols cable laid by the player: from the lander's inlet (0) or a plugged machine, to a machine.
    [Serializable]
    public class CableLink
    {
        public int from, to;
    }

    [Serializable]
    public class Contract
    {
        public ContractType type;
        public string target;
        public float goal, progress;
        public int reward;
        public Currency currency;
        public string title;
        public bool Done => progress >= goal;
    }

    [Serializable]
    public class SaveData
    {
        // Partial pressures in Pa (real Mars ≈ 610 Pa total).
        public float co2 = 579f, o2 = 0.8f, n2 = 16.5f, ar = 11.6f, h2o = 0.2f;
        public float nukeHeat;
        public int credits, subsidies;
        public List<Entry> inventory = new List<Entry>();
        public List<string> discovered = new List<string>();
        public List<string> donated = new List<string>();
        public List<Entry> levels = new List<Entry>();   // upgrade level, or number bought for placeables
        public List<Entry> stock = new List<Entry>();    // placeables waiting to be placed
        public List<PlacedMachine> machines = new List<PlacedMachine>();
        public int o2Milestone, n2Milestone;
        public bool milestonesEvery1;    // (old saves: their milestone counters moved to the every-1 % tables)
        public float reportTimer = 60f, producedO2, producedN2;
        public bool hasPlayerPos;
        public Vector3 playerPos;
        public float playerYaw;
        public float playTime;
        public bool won;
        public int treasuresFound;
        public float producedHeat;
        public float dayTime = 0.3f;   // 0..1 over one sol, 0.25 = sunrise
        public int sol = 1;
        public List<Contract> contracts = new List<Contract>();
        public int contractsDone;
        public List<string> searchedWrecks = new List<string>();
        public float water;          // litres in the ship tank
        public float hydrogen;       // kg of H2 fuel
        public float producedH2O;
        public bool introDone;
        public int cloudsCleared;
        public bool seedInfoShown;
        public bool endingSeen;
        public bool demoEndSeen;         // the Steam demo's end screen was shown (the full game ignores it)
        public List<string> places = new List<string>();      // discovered places (+ "scan:<obelisk>")
        public List<string> clues = new List<string>();       // anomalies found
        public List<Vector3> beacons = new List<Vector3>();
        public int objective;
        public float waterMined;
        public float ergolsMade;                                    // kg of propellant the commander made at the water station (the "first propellant" step)
        public List<string> achievements = new List<string>();     // achievement ids earned (Achievements.cs)
        public List<int> achievementSols = new List<int>();        // the sol each was earned on
        public bool roverGreeted, steamDelivered, roverFueled;
        // PIP told to stay somewhere (where, since which sol), and the propellant he carries for emergencies
        public bool pipStay;
        public float pipStayX, pipStayZ;
        public int pipStaySol;
        public float pipErgols = -1f;    // -1: a save from before his reserve (filled up: 5 kg given); new games fill him by cable from 0
        public List<int> objectiveSols = new List<int>();   // sol on which each objective step was completed
        public float nitrateMined;
        public bool plantsAnnounced;
        public int nextUid = 1;
        public List<CableLink> cables = new List<CableLink>();
        public bool cablesIntro;         // the "machines must be plugged in" notice was shown
        // 1: the "plug the steam engine in" step was added; 2: the "plant the UN flag" first step was added.
        // A new game starts at the current version (saves always store the field, so they keep their own).
        public int launcherVersion;            // 1: the launcher starts as the v1 wand (older saves: their paid levels move up one)
        public int objectivesVersion = 7;      // 4: the alien storyline was removed; 5: ice and propellant first; 6: secret achievements; 7: no temperature goals
        public bool flagPlanted;
        public int orbitProbes = 3;                          // (old saves: the orbital scanner's probes, no longer used)
        public List<int> orbitHits = new List<int>();        // (old saves: the deposits fired on, no longer used)
        public List<Vector3> orbitFlagDirs = new List<Vector3>();   // orbital strike: the flags planted (directions on Mars)
        public List<Vector3> orbitStrikes = new List<Vector3>();    // orbital strike: where the bombs fell (the ground there is spent)
        public string orbitScanMask = "";                           // (old saves: the heat map, no longer used)
        public int orbitBombs;                               // orbital bombs in store (bought from the UN)
        public Vector3 flagPos;
        public float flagYaw;
        public int scanFinds;            // finds the area scanner has flagged (its calibration grows with them)
        public bool scannerBooted;       // the old scanner's first start-up was gone through
        public float startErgols;        // the lander's starting reserve given at landing (kg; the plant restarts above it)
        public bool suitOnline;          // the lander's ergols plant runs (from the first ergols ever made)
        public bool suitLive;            // the suit's life support burns ergols (from the landing on)
        public string suitModel = "suit_std";
        public List<string> suitsOwned = new List<string>();
        public int commander = 1;        // how many commanders have held the base (a new one after each death)
        public List<FallenAstronaut> fallen = new List<FallenAstronaut>();
        public int toolsBody = -1;
        // discoveries: the tools found on Mars, the machine blueprints recovered (Discoveries.cs)
        public List<string> toolsFound = new List<string>();
        public List<string> blueprints = new List<string>();
        public int discoverVersion;          // index in `fallen` of the body the tools were left on (-1: in hand)
        public float carried;            // litres of mined ice in the suit's mining tank, not yet emptied into the ship
        public RoverState rover = new RoverState();                     // the first rover delivered
        public List<RoverState> moreRovers = new List<RoverState>();    // the ones ordered after it
        public List<string> unlocksSeen = new List<string>();   // shop items already announced as "new"
        public bool unlocksInit;
        public List<string> tipsSaid = new List<string>();      // PIP's one-time tips already given
        public int quipIndex;                                   // PIP's next joke
        public float suitErgols = -1f;   // kg in the suit's own tank (-1 = full, for a new or old save)

        public static int Get(List<Entry> l, string id) { var e = l.Find(x => x.id == id); return e != null ? e.n : 0; }

        public static void Add(List<Entry> l, string id, int d)
        {
            var e = l.Find(x => x.id == id);
            if (e == null) { e = new Entry { id = id }; l.Add(e); }
            e.n = Mathf.Max(0, e.n + d);
        }
    }
}
