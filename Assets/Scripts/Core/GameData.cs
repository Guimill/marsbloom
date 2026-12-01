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
        public static readonly string[] RarityName = { "Commun", "Rare", "Épique", "Légendaire" };
        public static readonly Color[] RarityColor =
        {
            new Color(0.75f, 0.75f, 0.75f), new Color(0.35f, 0.65f, 1f),
            new Color(0.75f, 0.4f, 1f), new Color(1f, 0.75f, 0.2f)
        };
        public static readonly string[] CategoryName = { "Fossiles martiens", "Traces de vie", "Anciennes civilisations", "Météorites" };
        public static readonly Color[] CategoryColor =
        {
            new Color(0.92f, 0.85f, 0.7f), new Color(0.45f, 1f, 0.6f), new Color(0.4f, 0.85f, 1f), new Color(1f, 0.5f, 0.3f)
        };

        static TreasureDef T(string id, TreasureCategory c, Rarity r, string name, string desc) =>
            new TreasureDef { id = id, category = c, rarity = r, name = name, desc = desc };

        public static readonly List<TreasureDef> Treasures = new List<TreasureDef>
        {
            T("trilobite", TreasureCategory.Fossil, Rarity.Common, "Trilobite rouillé", "Petit arthropode à carapace riche en fer. Il y en avait des milliards."),
            T("spiral", TreasureCategory.Fossil, Rarity.Common, "Coquille spiralée d'Hellas", "Trouvée au fond d'un ancien océan, aujourd'hui un désert."),
            T("tooth", TreasureCategory.Fossil, Rarity.Rare, "Dent de Valles", "Une dent de 30 cm. Mieux vaut ne pas imaginer la mâchoire."),
            T("ammonite", TreasureCategory.Fossil, Rarity.Rare, "Ammonite cristallisée", "Le calcaire a été remplacé par de l'opale. Elle brille au soleil."),
            T("skull", TreasureCategory.Fossil, Rarity.Epic, "Crâne de nageur d'Arès", "Trois orbites. Les paléontologues sont en désaccord sur la troisième."),
            T("olympian", TreasureCategory.Fossil, Rarity.Legendary, "Vertèbre d'Olympien géant", "Une seule vertèbre fait la taille d'une voiture."),
            T("symbiote", TreasureCategory.Fossil, Rarity.Epic, "Larve-serpent parasite", "Elle se logeait dans la nuque d'un hôte… et prenait les commandes. Ses yeux brillent encore."),
            T("stalker", TreasureCategory.Fossil, Rarity.Legendary, "Crâne de Rôdeur noir", "Un crâne allongé, une seconde mâchoire cachée dans la gueule. Le musée le garde sous double vitre."),

            T("stromatolite", TreasureCategory.Life, Rarity.Common, "Stromatolithe ferreux", "Des couches de microbes empilées pendant des millions d'années."),
            T("biofilm", TreasureCategory.Life, Rarity.Common, "Biofilm fossile", "Une fine pellicule verte. La preuve que la vie a commencé ici."),
            T("salt_microbe", TreasureCategory.Life, Rarity.Rare, "Microbe en cristal de sel", "Piégé dans une bulle de saumure. Peut-être encore vivant ?"),
            T("ice_seed", TreasureCategory.Life, Rarity.Rare, "Graine prisonnière de la glace", "Une graine martienne. Le musée veut la faire germer."),
            T("spore", TreasureCategory.Life, Rarity.Epic, "Spore dormante", "Elle a réagi à l'oxygène de tes bulles. Elle a bougé."),
            T("colony", TreasureCategory.Life, Rarity.Legendary, "Colonie endormie", "Un organisme vivant, en hibernation depuis 3 milliards d'années."),

            T("chondrite", TreasureCategory.Meteorite, Rarity.Common, "Fragment de chondrite", "Une poussière de la naissance du système solaire, encore tiède."),
            T("tektite", TreasureCategory.Meteorite, Rarity.Common, "Tectite vitreuse", "Du sable fondu par l'impact, figé en goutte de verre noir."),
            T("siderite", TreasureCategory.Meteorite, Rarity.Rare, "Sidérite de Widmanstätten", "Fer-nickel aux motifs cristallins impossibles à reproduire sur Terre."),
            T("pallasite", TreasureCategory.Meteorite, Rarity.Epic, "Pallasite aux olivines", "Des cristaux verts sertis dans le métal. Un vitrail venu de l'espace."),
            T("core", TreasureCategory.Meteorite, Rarity.Legendary, "Cœur d'astéroïde", "Un fragment du noyau d'une planète détruite. Il est magnétique."),
        };

        public static readonly List<ItemDef> Items = new List<ItemDef>
        {
            // ---------------- MUSÉE (crédits) : outils
            new ItemDef { id = "bubble_up", name = "Lanceur de bulles+", kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 100, priceGrowth = 3f, maxLevel = 6, color = new Color(0.6f, 0.9f, 1f),
                desc = "La baguette v1 du départ devient pistolet à deux coups, puis mitrailleuse rotative (4, puis 6, puis 8 canons) : cadence plus rapide, bulles plus grosses, plus d'O₂ et de N₂. Le bazooka en profite aussi." },
            Mod("bubble_up", "mod_bubble_rate", "Lanceur · cadence", new Color(0.6f, 0.9f, 1f),
                "+12 % de cadence par cran : les bulles sortent plus vite (le barillet tourne plus vite), et Mars respire d'autant plus.", null),
            Mod("bubble_up", "mod_bubble_power", "Lanceur · puissance", new Color(0.6f, 0.9f, 1f),
                "+15 % d'O₂ et de N₂ dans chaque bulle par cran (le bazooka en profite aussi).", null),
            new ItemDef { id = "bazooka", name = "Bazooka à bulles", kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 150, maxLevel = 1, color = new Color(1f, 0.62f, 0.3f),
                desc = "Le grand frère du lanceur, à l'épaule. Maintiens la détente : la bulle gonfle dans le pavillon comme une bulle soufflée avec la bouche ; relâche pour lancer une bulle géante chargée d'O₂ et de N₂. Gonflée trop longtemps, elle t'éclate au nez !" },
            new ItemDef { id = "algae", name = "Bassin d'algues", kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 120, effect = MachineEffect.ConvertCO2toO2, rate = 0.008f, color = new Color(0.3f, 0.9f, 0.4f),
                desc = "Des cyanobactéries en bassin. Convertit le CO₂ en O₂." },
            new ItemDef { id = "bacteria", name = "Cuves de bactéries dénitrifiantes", kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 150, effect = MachineEffect.AddN2, rate = 0.012f, color = new Color(0.75f, 0.45f, 1f),
                desc = "Libèrent l'azote des nitrates du sol martien." },
            new ItemDef { id = "nitrate_furnace", name = "Four à nitrates", kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 300, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.025f, fuel = 0.002f, color = new Color(1f, 0.5f, 0.3f),
                desc = "Chauffe le régolithe à 600 °C : ses nitrates se décomposent et libèrent de l'azote. Brûle un peu d'ergols.",
                requirementText = "3 trésors découverts", requirement = g => g.DiscoveredCount >= 3 },
            new ItemDef { id = "laser", name = "Laser de minage", kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 350, priceGrowth = 2.6f, maxLevel = 5, color = new Color(1f, 0.3f, 0.3f),
                desc = "Remplace le pic à glace : fait fondre la glace à distance, bien plus vite. Cinq modèles, chacun plus gros, plus puissant et de plus longue portée : Mk I découpeur (rouge), Mk II foreuse, Mk III fondeuse, Mk IV lance thermique, Mk V lance à plasma (bleu-blanc). Les deux lances font aussi fondre la glace autour du point visé : idéal au cratère de glace.",
                requirementText = "N₂ ≥ 3 %", requirement = g => g.Pct(g.Data.n2) >= 3f },
            Mod("laser", "mod_laser_power", "Laser · puissance", new Color(1f, 0.3f, 0.3f),
                "+12 % de glace fondue par seconde par cran.", g => g.Level("laser") > 0),
            Mod("laser", "mod_laser_reach", "Laser · portée", new Color(1f, 0.3f, 0.3f),
                "+10 % de portée par cran.", g => g.Level("laser") > 0),
            new ItemDef { id = "vacuum_up", name = "Turbine d'aspirateur", kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 200, priceGrowth = 2.8f, maxLevel = 3, color = new Color(0.7f, 0.8f, 0.7f),
                desc = "Aspirateur atmosphérique plus puissant et à plus longue portée contre les nuages de CO / CO₂." },
            Mod("vacuum_up", "mod_vacuum_power", "Aspirateur · puissance", new Color(0.7f, 0.8f, 0.7f),
                "+15 % d'aspiration par cran.", null),
            Mod("vacuum_up", "mod_vacuum_reach", "Aspirateur · portée", new Color(0.7f, 0.8f, 0.7f),
                "+12 % de portée par cran.", null),
            new ItemDef { id = "permafrost", name = "Extracteur de pergélisol", kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 300, effect = MachineEffect.AddWater, rate = 0.4f, color = new Color(0.6f, 0.85f, 1f),
                desc = "Fore la glace du sous-sol et remplit ton réservoir d'eau automatiquement (L/s).",
                requirementText = "O₂ ≥ 0,3 %", requirement = g => g.Pct(g.Data.o2) >= 0.3f },
            new ItemDef { id = "electrolyser", name = "Électrolyseur de glace", kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 500, effect = MachineEffect.AddO2, rate = 0.02f, color = new Color(0.4f, 0.7f, 1f),
                desc = "Fond la glace du sous-sol et en extrait l'oxygène.",
                requirementText = "5 trésors découverts", requirement = g => g.DiscoveredCount >= 5 },
            new ItemDef { id = "nitrate_drill", name = "Foreuse à nitrates", kind = ItemKind.Placeable, currency = Currency.Credits,
                basePrice = 600, effect = MachineEffect.AddN2, rate = 0.04f, color = new Color(1f, 0.6f, 0.25f),
                desc = "Fore les couches de nitrates et dégaze l'azote.",
                requirementText = "8 trésors découverts", requirement = g => g.DiscoveredCount >= 8 },

            // ---------------- ONU (subventions) : vaisseau
            new ItemDef { id = "suit", name = "Moteurs de combinaison", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 40, priceGrowth = 1.8f, maxLevel = 3, color = new Color(0.9f, 0.9f, 0.9f),
                desc = "+20 % de vitesse de déplacement par niveau." },
            new ItemDef { id = "jetpack", name = "Jetpack", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 80, priceGrowth = 1.9f, maxLevel = 3, color = new Color(1f, 0.55f, 0.3f),
                desc = "Pour voler. Il brûle les ergols de ta combinaison (0,2 kg/s) : attention à ton oxygène ! Chaque niveau donne plus de poussée." },
            new ItemDef { id = "jet_tank", name = "Réservoir de combinaison", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 60, priceGrowth = 1.8f, maxLevel = 4, color = new Color(1f, 0.75f, 0.45f),
                desc = "Plus d'ergols embarqués dans la combinaison : +0,5 kg par niveau (environ 4 min de plus dehors, ou 2,5 s de jetpack)." },
            new ItemDef { id = "headlamp", name = "Lampes frontales", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 60, maxLevel = 1, color = new Color(1f, 0.95f, 0.75f),
                desc = "Phares de casque à haute intensité : tu peux avancer dans la tempête de poussière qui entoure la base (et y voir quelques mètres). Bien des fossiles s'y cachent." },
            new ItemDef { id = "scanner", name = "Scanner de zone+", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 60, priceGrowth = 2f, maxLevel = 3, color = new Color(0.4f, 1f, 0.8f),
                desc = "Amélioration du scanner de zone (touche 4) : zone plus large, trésors plus rares." },
            new ItemDef { id = OrbitalScan.BombId, name = "Bombe orbitale", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 90, priceGrowth = 1f, maxLevel = 999, color = new Color(1f, 0.45f, 0.15f),
                desc = "Larguée depuis le satellite relais sur un drapeau planté au terminal (FRAPPE ORBITALE). Elle rend ce que le sol contient là : la glace part en vapeur d'eau, les nitrates libèrent l'azote, et un artefact enfoui peut être déterré. Scanne d'abord pour trouver les zones les plus riches.",
                requirement = g => !g.Data.endingSeen },
            new ItemDef { id = "mining_tank", name = "Cuve de minage", kind = ItemKind.ToolUpgrade, currency = Currency.Credits,
                basePrice = 60, priceGrowth = 1.8f, maxLevel = 5, color = new Color(0.55f, 0.85f, 1f),
                desc = "La cuve de ta combinaison garde la glace que tu mines jusqu'à la trémie de la station d'eau, sur le flanc gauche du vaisseau (ou un réservoir d'ergols du réseau) : le vaisseau la stocke sans limite. 40 L au départ, puis 80, 140, 220, 320 et 450 L." },
            new ItemDef { id = "excavator", name = "Pelle sonique", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 45, priceGrowth = 1.9f, maxLevel = 3, color = new Color(1f, 0.85f, 0.4f),
                desc = "Les fouilles sont 40 % plus rapides par niveau." },

            new ItemDef { id = "drone", name = "Drone de prospection", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 150, priceGrowth = 2.2f, maxLevel = 3, color = new Color(0.8f, 0.9f, 1f),
                desc = "Un drone autonome repère et fouille les sites proches de toi. +1 drone par niveau.",
                requirementText = "6 trésors découverts", requirement = g => g.DiscoveredCount >= 6 },
            new ItemDef { id = "seedgun", name = "Lanceur de graines OGM", kind = ItemKind.ToolUpgrade, currency = Currency.Subsidies,
                basePrice = 90, priceGrowth = 2f, maxLevel = 3, color = new Color(0.5f, 1f, 0.4f),
                desc = "Tire des capsules de graines OGM conçues par l'ONU pour Mars : résistantes au froid, aux UV et au sol salé, elles germent dans le régolithe et convertissent le CO₂. Niveaux : +capsules, +cadence.",
                requirementText = "O₂ ≥ 8 %", requirement = g => g.Pct(g.Data.o2) >= PlantsO2 },

            new ItemDef { id = "fertiliser", name = "Engrais azoté", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 500, priceGrowth = 1.9f, maxLevel = 2, color = new Color(0.55f, 0.9f, 0.4f),
                desc = "Nourrit les racines des arbres et des pousses : ils grandissent 50 % plus vite par niveau.",
                requirementText = "O₂ ≥ 10 %", requirement = g => g.Pct(g.Data.o2) >= 10f },
            new ItemDef { id = "catalyst", name = "Catalyseurs de l'ONU", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 1200, priceGrowth = 1.8f, maxLevel = 3, color = new Color(0.95f, 0.85f, 0.5f),
                desc = "Des catalyseurs au platine livrés pour toutes tes machines : +20 % de production par niveau (les plantes n'en ont pas besoin).",
                requirementText = "N₂ ≥ 15 %", requirement = g => g.Pct(g.Data.n2) >= 15f },
            new ItemDef { id = "rover_boost", name = "Moteur du rover renforcé", kind = ItemKind.ShipUpgrade, currency = Currency.Subsidies,
                basePrice = 300, priceGrowth = 1.8f, maxLevel = 2, color = new Color(0.85f, 0.87f, 0.9f),
                desc = "Moteurs-roues et réservoir plus gros pour le rover d'exploration : +25 % de vitesse et +1,5 kg d'ergols par niveau.",
                requirementText = "Rover livré", requirement = g => g.Data.rover.has },

            // ---------------- ONU : terraformation lourde
            new ItemDef { id = "ghg_factory", name = "Usine de gaz à effet de serre", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 400, priceGrowth = 1.3f, effect = MachineEffect.AddHeat, rate = 0.015f, fuel = 0.004f, color = new Color(1f, 0.45f, 0.75f),
                desc = "Synthétise des gaz fluorés super-réchauffants. Réchauffe lentement la planète.",
                requirementText = "N₂ ≥ 4 %", requirement = g => g.Pct(g.Data.n2) >= 4f },
            new ItemDef { id = "mirror", name = "Relais du miroir orbital", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 1500, priceGrowth = 1.5f, maxLevel = 3, effect = MachineEffect.AddHeat, rate = 0.03f, color = new Color(1f, 0.85f, 0.4f),
                desc = "Un miroir de 50 km en orbite concentre la lumière du Soleil sur cette station.",
                requirementText = "1 usine à gaz installée", requirement = g => g.Level("ghg_factory") > 0 },
            new ItemDef { id = "humidifier", name = "Humidificateur atmosphérique", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 400, priceGrowth = 1.3f, effect = MachineEffect.AddH2O, rate = 0.08f, color = new Color(0.5f, 0.8f, 1f),
                desc = "Vaporise l'eau de ton réservoir dans l'atmosphère (5 L par Pa). Augmente l'humidité et l'effet de serre.",
                requirementText = "O₂ ≥ 1 %", requirement = g => g.Pct(g.Data.o2) >= 1f },
            new ItemDef { id = "bubble_wind", name = "Éolienne à bulles", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 450, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.05f, color = new Color(0.62f, 0.85f, 1f),
                desc = "Un lanceur de bulles v1 géant planté face au vent : le vent gonfle dans son anneau des bulles gigantesques d'O₂ et de N₂, qui dérivent puis éclatent. Ni câble, ni ergols.",
                requirementText = "O₂ ≥ 2 %", requirement = g => g.Pct(g.Data.o2) >= 2f },
            new ItemDef { id = "steam", name = "Machine à vapeur de l'ONU", kind = ItemKind.Placeable, currency = Currency.Subsidies, hidden = true,
                effect = MachineEffect.AddHeat, rate = 0.004f, fuel = 0.003f, color = new Color(1f, 0.55f, 0.2f),
                desc = "Livrée par l'ONU après la première mission. Brûle des ergols pour chauffer l'air ; sa chaudière à l'eau savonneuse souffle des bulles de vapeur." },
            new ItemDef { id = "sprout", name = "Pousse", kind = ItemKind.Placeable, currency = Currency.Subsidies, hidden = true,
                effect = MachineEffect.ConvertCO2toO2, rate = 0.0005f, color = new Color(0.5f, 1f, 0.4f), desc = "Plantée au canon à graines : une plante à bulles OGM, l'une des quinze espèces." },
            new ItemDef { id = "converter", name = "Convertisseur CO₂/O₂", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 350, priceGrowth = 1.3f, effect = MachineEffect.ConvertCO2toO2, rate = 0.035f, fuel = 0.005f, color = new Color(0.3f, 0.85f, 1f),
                desc = "Usine de craquage du CO₂. Rejette de l'O₂ pur.",
                requirementText = "O₂ ≥ 0,5 %", requirement = g => g.Pct(g.Data.o2) >= 0.5f },
            new ItemDef { id = "tree", name = "Arbre génétiquement modifié", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 150, priceGrowth = 1.15f, effect = MachineEffect.ConvertCO2toO2, rate = 0.012f, color = new Color(0.35f, 0.8f, 0.35f),
                desc = "Sa sève est un mélange d'eau et d'acides gras : au lieu de feuilles, il porte des bulles d'O₂. Pousse avec le temps (plus vite s'il fait chaud). Convertit le CO₂ en O₂.",
                requirementText = "O₂ ≥ 8 %", requirement = g => g.Pct(g.Data.o2) >= PlantsO2 },
            new ItemDef { id = "reactor", name = "Réacteur à azote", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 700, priceGrowth = 1.35f, effect = MachineEffect.AddN2, rate = 0.3f, fuel = 0.006f, color = new Color(0.9f, 1f, 0.3f),
                desc = "Réacteur de fusion qui synthétise de l'azote en masse.",
                requirementText = "N₂ ≥ 10 %", requirement = g => g.Pct(g.Data.n2) >= 10f },
            new ItemDef { id = "ammonia", name = "Craqueur d'ammoniac", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 650, priceGrowth = 1.3f, effect = MachineEffect.AddN2, rate = 0.08f, color = new Color(0.75f, 0.9f, 1f),
                desc = "Craque l'ammoniac livré par l'ONU en azote… et en hydrogène ! Remplit un peu ton réservoir de H₂ (0,2 kg/min).",
                requirementText = "N₂ ≥ 3,5 %", requirement = g => g.Pct(g.Data.n2) >= 3.5f },

            // ---------------- ONU : le rover d'exploration (autant qu'on veut ; livré par capsule, piloté par le joueur)
            new ItemDef { id = "lunar_rover", name = "Rover d'exploration", kind = ItemKind.Placeable, currency = Currency.Subsidies,
                basePrice = 260, priceGrowth = 1f, maxLevel = 999, color = new Color(0.85f, 0.87f, 0.9f),
                desc = "Quatre roues, deux sièges, un réservoir d'ergols de 3 kg et un jetpack sous le châssis pour bondir par-dessus les obstacles : pour aller loin, vite. Se recharge par câble.",
                requirementText = "N₂ ≥ 6 %", requirement = g => g.Pct(g.Data.n2) >= 6f },

            // ---------------- ONU : réseau d'ergols (câbles depuis la prise sur le flanc gauche du vaisseau)
            new ItemDef { id = "cable_relay", name = "Relais de câble", kind = ItemKind.Placeable, currency = Currency.Subsidies, network = true,
                basePrice = 20, priceGrowth = 1.06f, color = new Color(1f, 0.6f, 0.25f),
                desc = "Mât à enrouleur : un câble y arrive, d'autres en repartent jusqu'à 32 m plus loin. Pour porter les ergols là où il n'y a pas de machine." },
            new ItemDef { id = "fuel_tank", name = "Réservoir d'ergols", kind = ItemKind.Placeable, currency = Currency.Subsidies, network = true,
                basePrice = 80, priceGrowth = 1.25f, color = new Color(1f, 0.78f, 0.45f),
                desc = "Sphère cryogénique raccordée au réseau : vide ici ta cuve de minage sans rentrer au vaisseau (pose-la près du cratère de glace). Relaie aussi les câbles." },
            new ItemDef { id = "fuel_station", name = "Station de recharge", kind = ItemKind.Placeable, currency = Currency.Subsidies, network = true,
                basePrice = 60, priceGrowth = 1.2f, color = new Color(0.45f, 0.95f, 0.85f),
                desc = "Borne raccordée au réseau : monte sur sa plateforme et ta combinaison fait le plein d'ergols, loin du vaisseau. Relaie aussi les câbles." },

            new ItemDef { id = "ammonia_asteroid", name = "Astéroïde de glace d'ammoniac", kind = ItemKind.Comet, currency = Currency.Subsidies,
                basePrice = 600, priceGrowth = 1.25f, color = new Color(0.8f, 0.9f, 1f),
                desc = "L'ONU dévie un petit bloc de glace d'ammoniac de la ceinture de Kuiper sur Mars : +100 Pa d'azote à l'impact. Moins puissant qu'une comète, mais on peut en commander autant qu'on veut.",
                requirementText = "N₂ ≥ 8 %", requirement = g => g.Pct(g.Data.n2) >= 8f },
            new ItemDef { id = "comet", name = "Comète ammoniaquée", kind = ItemKind.Comet, currency = Currency.Subsidies,
                basePrice = 2000, priceGrowth = 1.5f, maxLevel = 3, color = new Color(0.55f, 0.9f, 1f),
                desc = "L'ONU dévie une comète riche en ammoniac sur Mars. L'impact libère une énorme quantité d'azote (+300 Pa), de la vapeur et un peu de chaleur.",
                requirementText = "N₂ ≥ 25 %", requirement = g => g.Pct(g.Data.n2) >= 25f },
            new ItemDef { id = "nuke_north", name = "Ogive thermonucléaire — Pôle Nord", kind = ItemKind.Nuke, currency = Currency.Subsidies,
                basePrice = 1800, maxLevel = 1, color = new Color(1f, 0.35f, 0.2f),
                desc = "Vaporise la calotte polaire : vapeur d'eau, CO₂ et effet de serre. +18 °C.",
                requirementText = "O₂ ≥ 5 % et N₂ ≥ 20 %", requirement = g => g.Pct(g.Data.o2) >= 5f && g.Pct(g.Data.n2) >= 20f },
            new ItemDef { id = "nuke_south", name = "Ogive thermonucléaire — Pôle Sud", kind = ItemKind.Nuke, currency = Currency.Subsidies,
                basePrice = 2500, maxLevel = 1, color = new Color(1f, 0.35f, 0.2f),
                desc = "La calotte australe. Le dernier pas vers un Mars tempéré.",
                requirementText = "Pôle Nord vaporisé", requirement = g => g.Level("nuke_north") > 0 },
        };

        public static TreasureDef Treasure(string id) => Treasures.Find(t => t.id == id);

        /// A tuning of a tool: three ranks for each model of the tool, cheap next to the next model (a tenth of its
        /// price per rank, then two, then three tenths), back to zero when the next model is bought.
        static ItemDef Mod(string tool, string id, string name, Color color, string desc, Func<Game, bool> req) => new ItemDef
        {
            id = id, name = name, kind = ItemKind.ToolUpgrade, currency = Currency.Credits, maxLevel = 3, color = color, modOf = tool,
            desc = desc + " Trois crans par modèle de l'outil, remis à zéro au modèle suivant.",
            requirementText = req != null ? "L'outil d'abord" : "", requirement = req ?? (_ => true),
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
        public List<string> places = new List<string>();      // discovered places (+ "scan:<obelisk>")
        public List<string> clues = new List<string>();       // anomalies found
        public List<Vector3> beacons = new List<Vector3>();
        public int objective;
        public float waterMined;
        public bool roverGreeted, steamDelivered, roverFueled;
        public List<int> objectiveSols = new List<int>();   // sol on which each objective step was completed
        public float nitrateMined;
        public bool plantsAnnounced;
        public int nextUid = 1;
        public List<CableLink> cables = new List<CableLink>();
        public bool cablesIntro;         // the "machines must be plugged in" notice was shown
        // 1: the "plug the steam engine in" step was added; 2: the "plant the UN flag" first step was added.
        // A new game starts at the current version (saves always store the field, so they keep their own).
        public int launcherVersion;            // 1: the launcher starts as the v1 wand (older saves: their paid levels move up one)
        public int objectivesVersion = 4;      // 4: the alien storyline (obelisks, sanctuary) was removed
        public bool flagPlanted;
        public int orbitProbes = 3;                          // (old saves: the orbital scanner's probes, no longer used)
        public List<int> orbitHits = new List<int>();        // (old saves: the deposits fired on, no longer used)
        public List<Vector3> orbitFlagDirs = new List<Vector3>();   // orbital strike: the flags planted (directions on Mars)
        public List<Vector3> orbitStrikes = new List<Vector3>();    // orbital strike: where the bombs fell (the ground there is spent)
        public string orbitScanMask = "";                           // (old saves: the heat map, no longer used)
        public int orbitBombs;                               // orbital bombs in store (bought from the UN)
        public Vector3 flagPos;
        public float flagYaw;
        public bool suitOnline;          // the suit's life support runs on ergols (from the first ergols ever made)
        public string suitModel = "suit_std";
        public List<string> suitsOwned = new List<string>();
        public int commander = 1;        // how many commanders have held the base (a new one after each death)
        public List<FallenAstronaut> fallen = new List<FallenAstronaut>();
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
