using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The journal's LEXIQUE: every hand tool, machine, network part and delivery capsule, with its 3D picture,
    /// a presentation and its figures (worked out live from the game data, so they stay true).
    public static class Lexicon
    {
        public class Entry
        {
            public string id, name, group;
            public Color color;
            public Func<Texture2D> pic;
            public string lore;
            public Func<List<(string label, string value)>> stats;
            public Func<bool> owned;       // owned / installed (shown brighter, with a badge)
        }

        public static readonly string[] Groups = { "OUTILS DE MAIN", "COMBINAISONS", "MACHINES · MUSÉE", "MACHINES · ONU", "RÉSEAU D'ERGOLS", "CAPSULES DE LIVRAISON" };
        public static readonly Color[] GroupColors = { UI.White, new Color(0.45f, 0.95f, 0.85f), UI.Orange, UI.Blue, new Color(1f, 0.78f, 0.45f), UI.Gold };

        static List<Entry> all;
        public static List<Entry> All => all ??= Build();

        /// Only what the commander has already come across: tools and suits owned, machines ordered at least once,
        /// capsules that have already delivered something. Nothing is given away in advance.
        public static List<Entry> Known => All.FindAll(IsKnown);

        static bool IsKnown(Entry e)
        {
            var g = Game.I;
            if (!g) return false;
            if (e.id.StartsWith("machine:"))
            {
                string id = e.id.Substring(8);
                return g.Level(id) > 0 || Installed(id) > 0 || (id == "steam" && g.Data.steamDelivered);
            }
            if (e.id.StartsWith("capsule:"))
            {
                int v = int.Parse(e.id.Substring(8));
                foreach (var d in GameDB.Items)
                    if (d.kind == ItemKind.Placeable && !d.hidden && g.Level(d.id) > 0 && CapsuleDrop.SizeFor(d) == v) return true;
                return false;
            }
            return e.owned != null && e.owned();
        }

        // ------------------------------------------------------------------ presentations

        static readonly Dictionary<string, string> Lore = new Dictionary<string, string>
        {
            ["algae"] = "Un photobioréacteur : une cuve de cyanobactéries sous un dôme de verre, éclairée par une couronne de lampes de croissance. Les algues respirent le CO₂ de l'air martien et rejettent de l'oxygène, recueilli au sommet du dôme. La pompe orange fait circuler la culture. Petit, bon marché : la machine idéale pour démarrer.",
            ["bacteria"] = "Trois cuves de bactéries dénitrifiantes nourries des nitrates du sol. En les digérant, elles libèrent de l'azote gazeux (N₂), indispensable pour épaissir l'atmosphère : sans azote, jamais de pression respirable.",
            ["permafrost"] = "Une tarière chauffée qui fore le pergélisol et fond la glace du sous-sol. L'eau remplit directement le réservoir de la base : beaucoup moins de blocs de glace à piocher.",
            ["electrolyser"] = "Il fond la glace du sous-sol puis la casse par électrolyse : l'oxygène part dans l'atmosphère. Le musée ne le finance qu'après avoir reçu cinq trésors.",
            ["nitrate_drill"] = "Un derrick sur trépied qui perce les couches de nitrates fossiles et en dégaze l'azote. Bien plus productif que les cuves de bactéries.",
            ["steam"] = "Livrée par l'ONU après la première mission. Elle brûle des ergols pour réchauffer l'air, et sa chaudière fait bouillir une eau savonneuse : sa cheminée ne fume pas, elle souffle des bulles pleines de vapeur d'eau. Elle ne tourne que branchée au réseau d'ergols : prends un câble à la prise du vaisseau et branche-la.",
            ["ghg_factory"] = "Elle synthétise des gaz fluorés des milliers de fois plus réchauffants que le CO₂ : chaque usine réchauffe lentement toute la planète. Elle brûle des ergols : branche-la au réseau.",
            ["mirror"] = "Le relais au sol d'un miroir de 50 km déployé en orbite. Sa parabole suit le miroir et capte le faisceau de lumière solaire concentrée qui descend du ciel : il réchauffe l'air de la base, de loin la plus forte source de chaleur avant les ogives. Il faut d'abord une usine à gaz ; trois relais au plus.",
            ["humidifier"] = "Il vaporise l'eau du réservoir en brume (5 L par Pa). La vapeur d'eau augmente l'humidité de l'air et renforce l'effet de serre.",
            ["converter"] = "Une usine de craquage du CO₂ : elle sépare le carbone et rejette de l'oxygène pur, à grande échelle. Elle brûle des ergols (à 40 % quand les réserves sont vides).",
            ["tree"] = "Un arbre OGM conçu par l'ONU pour Mars, greffé sur un porte-greffe martien aux racines profondes. Sa sève est un mélange d'eau et d'acides gras, un savon : au lieu de feuilles, chaque rameau finit par un calice où se forme un film, et l'arbre y souffle son oxygène. Il porte des bulles, et de temps en temps l'une d'elles s'envole. Il grandit avec le temps (plus vite quand il fait chaud) et convertit le CO₂ en O₂. La sève tombée à son pied nourrit les bactéries du sol, qui en libèrent de l'azote.",
            ["bubble_wind"] = "Un lanceur de bulles v1 devenu géant et planté dans le sol : la poignée orange dans son socle, le mât blanc télescopique (c'est ainsi qu'il tient dans une capsule), l'anneau de bronze en haut. Le savon monte du réservoir le long du mât et suinte par les pores de l'anneau creux pour mouiller le film. Le moteur d'orientation tourne l'anneau face au vent, et le vent y gonfle une bulle gigantesque qui se détache et dérive en emportant l'O₂ et le N₂ produits, jusqu'à éclater. Plus il y a de vent, plus vite elles partent. Ni câble, ni ergols.",
            ["nitrate_furnace"] = "Un four rotatif qui cuit le régolithe à 600 °C. Les nitrates du sol (ceux que Curiosity avait trouvés) s'y décomposent et l'azote s'échappe par la cheminée. Il brûle un peu d'ergols : branche-le au réseau.",
            ["reactor"] = "Un réacteur à fusion compact qui synthétise de l'azote en masse : la machine la plus puissante pour l'azote. Gros consommateur d'ergols.",
            ["ammonia"] = "Il craque l'ammoniac livré par l'ONU en azote… et en hydrogène. Branché au réseau, il renvoie cet hydrogène dans les réserves d'ergols de la base.",
            ["lunar_rover"] = "Quatre roues à bande de roulement en treillis, deux sièges, une antenne parabolique et un réservoir d'ergols de 3 kg à l'arrière. Quand il est à sec, branche-lui un câble pris au vaisseau ou sur une machine branchée.",
            ["cable_relay"] = "Un mât à enrouleur planté dans le régolithe. Il reçoit un câble souple et le relance jusqu'à 32 m plus loin : en chaîne, les relais portent les ergols du vaisseau jusqu'à n'importe quelle machine. Utile là où aucune machine ne peut servir de relais.",
            ["fuel_tank"] = "Une sphère cryogénique sur quatre pieds. Raccordée au réseau, elle reçoit ce que contient ta cuve de minage (le vaisseau stocke tout sans limite) : pose-la près du cratère de glace pour ne pas rentrer à chaque plein. Elle relaie aussi les câbles.",
            ["fuel_station"] = "Une borne de ravitaillement sur sa plateforme : monte dessus et ta combinaison refait le plein d'ergols (de quoi respirer et voler), deux fois plus vite qu'au vaisseau. Loin de la base, c'est elle qui te permet d'explorer plus longtemps. Elle relaie aussi les câbles.",
        };

        static Entry Tool(string id, string name, string key, string slot, string upgrade, Func<bool> owned, string lore)
        {
            return new Entry
            {
                id = "tool:" + id, name = name, group = Groups[0], color = UI.White, owned = owned, lore = lore,
                pic = () => Thumbs.Tool(key == "wand" ? ToolBelt.WandKeyForLevel() : key),
                stats = () =>
                {
                    var g = Game.I;
                    var l = new List<(string, string)>();
                    int i = ToolBelt.I && slot != null ? ToolBelt.I.Slots.IndexOf(slot) : -1;
                    l.Add(("TOUCHE", i >= 0 ? $"[{i + 1}]" : "—"));
                    l.Add(("STATUT", owned() ? "dans ta ceinture" : "à acheter au terminal (ÉQUIPEMENT)"));
                    var up = upgrade != null ? GameDB.Item(upgrade) : null;
                    if (up != null)
                    {
                        l.Add(("AMÉLIORATION", $"{up.name}  {g.Level(up.id)}/{up.maxLevel}"));
                        if (!g.Maxed(up)) l.Add(("PROCHAIN", $"{g.Price(up)} {(up.currency == Currency.Credits ? "crédits" : "subventions")}"));
                        if (!string.IsNullOrEmpty(up.requirementText)) l.Add(("CONDITION", up.requirementText));
                    }
                    return l;
                }
            };
        }

        static List<Entry> Build()
        {
            var l = new List<Entry>
            {
                Tool("wand", "Lanceur de bulles", "wand", ToolBelt.BubbleToy, "bubble_up", () => true,
                    "La technologie de terraformation de l'ONU. Au départ, la baguette v1 : une tige blanche, une poignée orange et un anneau de bronze tendu d'un film de savon. Un flot de bulles sort de l'anneau, une d'oxygène (bleue) pour trois d'azote (violettes). La première amélioration du musée en fait un pistolet à deux coups (une bulle d'oxygène, bleue, et une d'azote, violette), les suivantes une mitrailleuse rotative à quatre canons, puis six, puis huit : maintiens la détente, les canons tournent et crachent un flot de bulles, une d'oxygène pour trois d'azote, le mélange de l'air que l'on respire. En éclatant, chaque bulle libère son gaz dans l'atmosphère."),
                Tool("bazooka", "Bazooka à bulles", "tool_bubblebazooka", ToolBelt.BubbleBazooka, "bubble_up", () => Game.I.Level("bazooka") > 0,
                    "Le grand frère du lanceur de bulles, à l'épaule, qui se souffle comme une bulle avec la bouche : maintiens la détente et la bulle gonfle dans le pavillon, d'autant plus grosse que tu tiens longtemps (jusqu'à 5 m) et d'autant plus chargée d'O₂ et de N₂ ; relâche pour la lancer. Plus elle est grosse, plus elle vole lentement et longtemps. Gonflée trop longtemps, elle t'éclate au nez ! La géante éclate sur ce qu'elle touche en une gerbe de petites bulles et libère d'un coup tout l'air soufflé : autant que le lanceur pendant ce temps-là. Les améliorations du lanceur la font gonfler plus vite."),
                Tool("icepick", "Pic à glace", "tool_icepick", ToolBelt.Mining, null, () => Game.I.Level("laser") == 0,
                    "Pioche les blocs de glace bleu-gris pour remplir le réservoir d'eau, et brise les croûtes de nitrates qui relâchent leur azote. Il est remplacé par le laser de minage une fois celui-ci acheté."),
                Tool("laser", "Laser de minage", "tool_laser1", ToolBelt.Mining, "laser", () => Game.I.Level("laser") > 0,
                    "Remplace le pic : il fait fondre la glace à distance, bien plus vite. Cinq modèles se suivent, du découpeur Mk I à la lance à plasma Mk V : chacun plus puissant, avec un rayon plus chaud et qui porte plus loin."),
                Tool("vacuum", "Aspirateur atmosphérique", "tool_vacuum", ToolBelt.Vacuum, "vacuum_up", () => ToolBelt.I && ToolBelt.I.Slots.Contains(ToolBelt.Vacuum),
                    "Il aspire les nuages toxiques de CO et de CO₂ qui dérivent au-dessus de la base. Ses trois turbines (une hélice de plus en plus grande, jusqu'à la nacelle de réacteur de la turbine III) le rendent plus puissant et portent plus loin."),
                Tool("scanner", "Scanner de zone", "tool_scanner", ToolBelt.ScanTool, "scanner", () => ToolBelt.HasScanner,
                    "Les fossiles sont enfouis et invisibles. Chaque trouvaille de sa zone reçoit un drapeau. Ses niveaux élargissent la zone et révèlent des trésors plus rares."),
                Tool("seedgun", "Lanceur de graines OGM", "tool_seedgun", ToolBelt.SeedGun, "seedgun", () => Game.I.Level("seedgun") > 0,
                    "Il tire des capsules de graines conçues par l'ONU pour Mars. Elles germent dans le régolithe et deviennent des pousses qui convertissent le CO₂. L'ONU ne le livre qu'à 8 % d'O₂."),
            };

            foreach (var s in Suits.All)
            {
                var spec = s;
                l.Add(new Entry
                {
                    id = "suit:" + s.id, name = s.name, group = Groups[1], color = s.accent,
                    pic = () => Thumbs.Suit(spec),
                    lore = s.desc + " Plus les conditions dépassent ce qu'elle supporte, plus elle brûle d'ergols ; vide, il reste 30 secondes d'oxygène de secours.",
                    owned = () => Suits.Owned(spec.id),
                    stats = () => new List<(string, string)>
                    {
                        ("ERGOLS", $"{spec.tank:0.0} kg (+0,5 kg par réservoir de combinaison)"),
                        ("FROID", $"jusqu'à {spec.cold:0} °C"),
                        ("CHALEUR", $"jusqu'à +{spec.heat:0} °C"),
                        ("POUSSIÈRE", $"{spec.dust * 100f:0} % de protection"),
                        ("GAZ", $"{spec.gas * 100f:0} % de protection"),
                        ("PRIX", spec.price > 0 ? $"{spec.price} {(spec.currency == Currency.Credits ? "crédits (musée)" : "subventions (ONU)")}" : "fournie"),
                        ("STATUT", Suits.Worn == spec ? "portée" : Suits.Owned(spec.id) ? "au vestiaire du vaisseau" : (string.IsNullOrEmpty(spec.requirementText) ? "à acheter" : "requis : " + spec.requirementText)),
                    },
                });
            }

            foreach (var d in GameDB.Items)
            {
                if (d.kind != ItemKind.Placeable || d.id == "sprout") continue;
                int gi = d.network ? 4 : d.currency == Currency.Credits ? 2 : 3;
                var def = d;
                l.Add(new Entry
                {
                    id = "machine:" + d.id, name = d.name, group = Groups[gi], color = d.color,
                    pic = () => Thumbs.Machine(def),
                    lore = Lore.TryGetValue(d.id, out var s) ? s : d.desc,
                    owned = () => Installed(def.id) > 0,
                    stats = () => MachineStats(def),
                });
            }

            for (int v = 0; v < Toy.Capsules.Length; v++)
            {
                int k = v;
                var c = Toy.Capsules[v];
                l.Add(new Entry
                {
                    id = "capsule:" + v, name = "Capsule " + c.name, group = Groups[5], color = UI.Gold,
                    pic = () => Thumbs.Capsule(k),
                    owned = () => true,
                    lore = k == 0 ? "La plus petite capsule de l'ONU, trapue, à quatre pétales et trois pieds. Elle livre les machines compactes."
                        : k == 1 ? "La capsule moyenne : six pétales, quatre pieds, deux bandes orange et des lignes de panneaux gravées."
                        : "La grande capsule, élancée : huit pétales, six pieds, double anneau, balises cyan et hublots capteurs. Elle livre les plus grosses machines.",
                    stats = () =>
                    {
                        var names = new List<string>();
                        foreach (var d in GameDB.Items)
                            if (d.kind == ItemKind.Placeable && !d.hidden && CapsuleDrop.SizeFor(d) == k) names.Add(d.name);
                        return new List<(string, string)>
                        {
                            ("HAUTEUR", $"{c.H:0.#} m"), ("DIAMÈTRE", $"{c.R * 2f:0.#} m"), ("PÉTALES", c.petals.ToString()), ("PIEDS", c.legs.ToString()),
                            ("LIVRE", names.Count > 0 ? string.Join(", ", names) : "—"),
                        };
                    }
                });
            }
            return l;
        }

        static int Installed(string id)
        {
            int n = 0;
            foreach (var m in Game.I.Data.machines) if (m.id == id) n++;
            return n;
        }

        static List<(string, string)> MachineStats(ItemDef d)
        {
            var g = Game.I;
            var l = new List<(string, string)> { ("EFFET", DeployView.EffectText(d)) };
            if (d.id == LunarRover.Id) l.Add(("RÉSERVOIR", $"{LunarRover.MaxFuel:0} kg d'ergols · se recharge par câble"));
            else if (d.fuel > 0f) l.Add(("ERGOLS", $"{d.fuel * 60f:0.##} kg/min (40 % si les réserves sont vides)"));
            else if (d.id == "ammonia") l.Add(("ERGOLS", "+0,2 kg/min de H₂ renvoyé par le câble"));
            else if (d.network) l.Add(("RÉSEAU", $"relaie les câbles sur {FuelNetwork.Range:0} m · {FuelNetwork.ConnectedCount(d.id)} raccordé(s)"));
            else l.Add(("ERGOLS", "aucun"));
            if (!d.hidden)
            {
                l.Add(("PRIX", g.Maxed(d) ? "maximum atteint" : $"{g.Price(d)} {(d.currency == Currency.Credits ? "crédits (musée)" : "subventions (ONU)")}"));
                l.Add(("CONDITION", string.IsNullOrEmpty(d.requirementText) ? "aucune" : d.requirementText + (d.requirement(g) ? "  (remplie)" : "")));
                l.Add(("CAPSULE", Toy.Capsules[CapsuleDrop.SizeFor(d)].name));
            }
            else l.Add(("LIVRAISON", "offerte par l'ONU"));
            l.Add(("INSTALLÉES", Installed(d.id).ToString()));
            return l;
        }
    }
}
