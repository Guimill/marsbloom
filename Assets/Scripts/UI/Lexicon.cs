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

        public static string[] Groups => new[] { (L.En ? "HAND TOOLS" : "OUTILS DE MAIN"), (L.En ? "SUITS" : "COMBINAISONS"), (L.En ? "MACHINES · MUSEUM" : "MACHINES · MUSÉE"), (L.En ? "MACHINES · UN" : "MACHINES · ONU"), (L.En ? "PROPELLANT NETWORK" : "RÉSEAU D'ERGOLS"), (L.En ? "DELIVERY CAPSULES" : "CAPSULES DE LIVRAISON") };
        public static readonly Color[] GroupColors = { UI.White, new Color(0.45f, 0.95f, 0.85f), UI.Orange, UI.Blue, new Color(1f, 0.78f, 0.45f), UI.Gold };

        static List<Entry> all;
        public static List<Entry> All => all ??= Build();

        /// The language changed: the sheets are written again in the new one.
        public static void Relocalize() => all = null;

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

        static Dictionary<string, string> Lore => new Dictionary<string, string>
        {
            ["algae"] = (L.En ? "A photobioreactor: a tank of cyanobacteria under a glass dome, lit by a crown of grow lamps. The algae breathe the CO₂ of the Martian air and give off oxygen, collected at the top of the dome. The orange pump keeps the culture moving. Small and cheap: the ideal machine to get started." : "Un photobioréacteur : une cuve de cyanobactéries sous un dôme de verre, éclairée par une couronne de lampes de croissance. Les algues respirent le CO₂ de l'air martien et rejettent de l'oxygène, recueilli au sommet du dôme. La pompe orange fait circuler la culture. Petit, bon marché : la machine idéale pour démarrer."),
            ["bacteria"] = (L.En ? "Three tanks of denitrifying bacteria fed on the soil's nitrates. Digesting them, they release nitrogen gas (N₂), essential to thicken the atmosphere: without nitrogen, never a breathable pressure." : "Trois cuves de bactéries dénitrifiantes nourries des nitrates du sol. En les digérant, elles libèrent de l'azote gazeux (N₂), indispensable pour épaissir l'atmosphère : sans azote, jamais de pression respirable."),
            ["permafrost"] = (L.En ? "A heated auger that drills the permafrost and melts the ice underground. The water goes straight into the base's reserve: far fewer ice blocks to mine." : "Une tarière chauffée qui fore le pergélisol et fond la glace du sous-sol. L'eau remplit directement le réservoir de la base : beaucoup moins de blocs de glace à piocher."),
            ["electrolyser"] = (L.En ? "It melts the ice underground, then splits it by electrolysis: the oxygen goes into the atmosphere. The museum only funds it after receiving five treasures." : "Il fond la glace du sous-sol puis la casse par électrolyse : l'oxygène part dans l'atmosphère. Le musée ne le finance qu'après avoir reçu cinq trésors."),
            ["nitrate_drill"] = (L.En ? "A derrick on a tripod that drills into fossil nitrate layers and outgasses their nitrogen. Far more productive than the bacteria tanks." : "Un derrick sur trépied qui perce les couches de nitrates fossiles et en dégaze l'azote. Bien plus productif que les cuves de bactéries."),
            ["steam"] = (L.En ? "Delivered by the UN after the first mission. It burns propellant in its boiler, which boils soapy water: its chimney doesn't smoke, it blows bubbles full of water vapour. It only runs plugged into the propellant network: take a cable from the lander's inlet and plug it in." : "Livrée par l'ONU après la première mission. Elle brûle des ergols dans sa chaudière, qui fait bouillir une eau savonneuse : sa cheminée ne fume pas, elle souffle des bulles pleines de vapeur d'eau. Elle ne tourne que branchée au réseau d'ergols : prends un câble à la prise du vaisseau et branche-la."),
            ["ghg_factory"] = (L.En ? "Its furnaces crack the nitrates and oxides of the regolith: nitrogen comes out of its chimneys, with a little oxygen. It burns propellant: plug it into the network." : "Ses fours craquent les nitrates et les oxydes du régolithe : de l'azote sort de ses cheminées, avec un peu d'oxygène. Elle brûle des ergols : branche-la au réseau."),
            ["mirror"] = (L.En ? "The ground relay of a 50 km mirror deployed in orbit. Its dish follows the mirror and catches the beam of concentrated sunlight coming down from the sky: it warms the base's air, by far the strongest heat source before the warheads. A gas factory comes first; three relays at most." : "Le relais au sol d'un miroir de 50 km déployé en orbite. Sa parabole suit le miroir et capte le faisceau de lumière solaire concentrée qui descend du ciel : il réchauffe l'air de la base, de loin la plus forte source de chaleur avant les ogives. Il faut d'abord une usine à gaz ; trois relais au plus."),
            ["humidifier"] = (L.En ? "It vaporises the reserve's water into mist (5 L per Pa). Water vapour raises the air's humidity and strengthens the greenhouse effect." : "Il vaporise l'eau du réservoir en brume (5 L par Pa). La vapeur d'eau augmente l'humidité de l'air et renforce l'effet de serre."),
            ["converter"] = (L.En ? "A CO₂ cracking plant: it splits off the carbon and releases pure oxygen, on a large scale. It burns propellant (40 % output when the reserves are empty)." : "Une usine de craquage du CO₂ : elle sépare le carbone et rejette de l'oxygène pur, à grande échelle. Elle brûle des ergols (à 40 % quand les réserves sont vides)."),
            ["tree"] = (L.En ? "A GMO tree designed by the UN for Mars, grafted onto a deep-rooted Martian rootstock. Its sap is a mix of water and fatty acids, a soap: instead of leaves, each twig ends in a calyx where a film forms, and the tree blows its oxygen into it. It bears bubbles, and now and then one of them floats away. It grows over time (faster when it's warm) and turns CO₂ into O₂. The sap dripping at its foot feeds the soil bacteria, which release nitrogen from it." : "Un arbre OGM conçu par l'ONU pour Mars, greffé sur un porte-greffe martien aux racines profondes. Sa sève est un mélange d'eau et d'acides gras, un savon : au lieu de feuilles, chaque rameau finit par un calice où se forme un film, et l'arbre y souffle son oxygène. Il porte des bulles, et de temps en temps l'une d'elles s'envole. Il grandit avec le temps (plus vite quand il fait chaud) et convertit le CO₂ en O₂. La sève tombée à son pied nourrit les bactéries du sol, qui en libèrent de l'azote."),
            ["bubble_wind"] = (L.En ? "A v1 bubble launcher grown giant and planted in the ground: the orange handle in its base, the telescopic white mast (that's how it fits in a capsule), the bronze ring at the top. Soap rises from the tank along the mast and seeps through the pores of the hollow ring to wet the film. The yaw motor turns the ring into the wind, and the wind blows a gigantic bubble in it that breaks free and drifts away carrying the O₂ and N₂ produced, until it bursts. The more wind, the faster they go. No cable, no propellant." : "Un lanceur de bulles v1 devenu géant et planté dans le sol : la poignée orange dans son socle, le mât blanc télescopique (c'est ainsi qu'il tient dans une capsule), l'anneau de bronze en haut. Le savon monte du réservoir le long du mât et suinte par les pores de l'anneau creux pour mouiller le film. Le moteur d'orientation tourne l'anneau face au vent, et le vent y gonfle une bulle gigantesque qui se détache et dérive en emportant l'O₂ et le N₂ produits, jusqu'à éclater. Plus il y a de vent, plus vite elles partent. Ni câble, ni ergols."),
            ["nitrate_furnace"] = (L.En ? "A rotary kiln that bakes regolith at 600 °C. The soil's nitrates (the ones Curiosity found) break down in it and the nitrogen escapes through the chimney. It burns a little propellant: plug it into the network." : "Un four rotatif qui cuit le régolithe à 600 °C. Les nitrates du sol (ceux que Curiosity avait trouvés) s'y décomposent et l'azote s'échappe par la cheminée. Il brûle un peu d'ergols : branche-le au réseau."),
            ["reactor"] = (L.En ? "A compact fusion reactor that synthesises nitrogen in bulk: the most powerful machine for nitrogen. A heavy propellant user." : "Un réacteur à fusion compact qui synthétise de l'azote en masse : la machine la plus puissante pour l'azote. Gros consommateur d'ergols."),
            ["ammonia"] = (L.En ? "It cracks the ammonia delivered by the UN into nitrogen… and hydrogen. Plugged into the network, it sends that hydrogen back into the base's propellant reserve." : "Il craque l'ammoniac livré par l'ONU en azote… et en hydrogène. Branché au réseau, il renvoie cet hydrogène dans les réserves d'ergols de la base."),
            ["lunar_rover"] = (L.En ? "Four wheels with mesh treads, two seats, a dish antenna and a 3 kg propellant tank at the back. When it runs dry, plug in a cable taken from the lander or from a plugged-in machine." : "Quatre roues à bande de roulement en treillis, deux sièges, une antenne parabolique et un réservoir d'ergols de 3 kg à l'arrière. Quand il est à sec, branche-lui un câble pris au vaisseau ou sur une machine branchée."),
            ["cable_relay"] = (L.En ? "A reel mast planted in the regolith. It takes in a flexible cable and sends it on for up to 32 m: in a chain, relays carry propellant from the lander to any machine. Useful where no machine can act as a relay." : "Un mât à enrouleur planté dans le régolithe. Il reçoit un câble souple et le relance jusqu'à 32 m plus loin : en chaîne, les relais portent les ergols du vaisseau jusqu'à n'importe quelle machine. Utile là où aucune machine ne peut servir de relais."),
            ["fuel_tank"] = (L.En ? "A cryogenic sphere on four legs. Hooked to the network, it stores 40 kg more propellant for the base: the lander's own tanks hold only 15. It also takes in whatever your mining tank holds: set it near the ice crater so you don't have to go back after every load. And it relays cables. Its blueprint came from the Hermes stage's wreck, whose tanks were still frosted." : "Une sphère cryogénique sur quatre pieds. Raccordée au réseau, elle stocke 40 kg d'ergols de plus pour la base : les réservoirs du vaisseau n'en gardent que 15. Elle reçoit aussi ce que contient ta cuve de minage : pose-la près du cratère de glace pour ne pas rentrer à chaque plein. Et elle relaie les câbles. Son plan vient de l'épave de l'étage Hermès, dont les réservoirs étaient encore givrés."),
            ["fuel_station"] = (L.En ? "A refuelling post on its platform: step on it and your suit refills with propellant (enough to breathe and fly), twice as fast as at the lander. Far from the base, it is what lets you explore longer. It also relays cables." : "Une borne de ravitaillement sur sa plateforme : monte dessus et ta combinaison refait le plein d'ergols (de quoi respirer et voler), deux fois plus vite qu'au vaisseau. Loin de la base, c'est elle qui te permet d'explorer plus longtemps. Elle relaie aussi les câbles."),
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
                    l.Add(((L.En ? "KEY" : "TOUCHE"), i >= 0 ? $"[{i + 1}]" : "—"));
                    l.Add(((L.En ? "STATUS" : "STATUT"), owned() ? (L.En ? "on your belt" : "dans ta ceinture") : (L.En ? "to buy at the terminal (EQUIPMENT)" : "à acheter au terminal (ÉQUIPEMENT)")));
                    var up = upgrade != null ? GameDB.Item(upgrade) : null;
                    if (up != null)
                    {
                        l.Add(((L.En ? "UPGRADE" : "AMÉLIORATION"), $"{up.name}  {g.Level(up.id)}/{up.maxLevel}"));
                        if (!g.Maxed(up)) l.Add(((L.En ? "NEXT" : "PROCHAIN"), $"{g.Price(up)} {(up.currency == Currency.Credits ? L.T("crédits", "credits") : L.T("subventions", "grants"))}"));
                        if (!string.IsNullOrEmpty(up.requirementText)) l.Add(((L.En ? "REQUIREMENT" : "CONDITION"), up.requirementText));
                    }
                    return l;
                }
            };
        }

        static List<Entry> Build()
        {
            var l = new List<Entry>
            {
                Tool("wand", (L.En ? "Bubble launcher" : "Lanceur de bulles"), "wand", ToolBelt.BubbleToy, "bubble_up", () => Discoveries.Found("bubble"),
                    (L.En ? "The UN's terraforming technology. To start, the v1 wand: a white rod, an orange handle and a bronze ring stretched with a soap film. A stream of bubbles comes out of the ring, one of oxygen (blue) for every three of nitrogen (purple). The museum's first upgrade turns it into a double-barrelled pistol (one oxygen bubble, blue, and one nitrogen bubble, purple), the next ones into a rotary gun with four barrels, then six, then eight: hold the trigger, the barrels spin and spit a stream of bubbles, one of oxygen for three of nitrogen, the mix of the air we breathe. As each bubble bursts, it releases its gas into the atmosphere." : "La technologie de terraformation de l'ONU. Au départ, la baguette v1 : une tige blanche, une poignée orange et un anneau de bronze tendu d'un film de savon. Un flot de bulles sort de l'anneau, une d'oxygène (bleue) pour trois d'azote (violettes). La première amélioration du musée en fait un pistolet à deux coups (une bulle d'oxygène, bleue, et une d'azote, violette), les suivantes une mitrailleuse rotative à quatre canons, puis six, puis huit : maintiens la détente, les canons tournent et crachent un flot de bulles, une d'oxygène pour trois d'azote, le mélange de l'air que l'on respire. En éclatant, chaque bulle libère son gaz dans l'atmosphère.")),
                Tool("bazooka", (L.En ? "Bubble bazooka" : "Bazooka à bulles"), "tool_bubblebazooka", ToolBelt.BubbleBazooka, "bubble_up", () => Game.I.Level("bazooka") > 0,
                    (L.En ? "The bubble launcher's big brother, shoulder-mounted, blown up like a bubble by mouth: hold the trigger and the bubble swells in the horn, bigger the longer you hold (up to 5 m) and the more loaded with O₂ and N₂; let go to launch it. The bigger it is, the slower and longer it flies. Blow it too long and it bursts in your face! The giant bursts on whatever it touches in a spray of little bubbles and releases all the air blown into it at once: as much as the launcher in the same time. The launcher's upgrades make it swell faster." : "Le grand frère du lanceur de bulles, à l'épaule, qui se souffle comme une bulle avec la bouche : maintiens la détente et la bulle gonfle dans le pavillon, d'autant plus grosse que tu tiens longtemps (jusqu'à 5 m) et d'autant plus chargée d'O₂ et de N₂ ; relâche pour la lancer. Plus elle est grosse, plus elle vole lentement et longtemps. Gonflée trop longtemps, elle t'éclate au nez ! La géante éclate sur ce qu'elle touche en une gerbe de petites bulles et libère d'un coup tout l'air soufflé : autant que le lanceur pendant ce temps-là. Les améliorations du lanceur la font gonfler plus vite.")),
                Tool("icepick", (L.En ? "Ice pick" : "Pic à glace"), "tool_icepick", ToolBelt.Mining, null, () => ToolBelt.LaserLevel == 0,
                    (L.En ? "Mines the blue-grey ice blocks to fill the water reserve, and breaks the nitrate crusts that release their nitrogen. It is replaced by the mining laser once that is bought." : "Pioche les blocs de glace bleu-gris pour remplir le réservoir d'eau, et brise les croûtes de nitrates qui relâchent leur azote. Il est remplacé par le laser de minage une fois celui-ci acheté.")),
                Tool("laser", (L.En ? "Mining laser" : "Laser de minage"), "tool_laser1", ToolBelt.Mining, "laser", () => ToolBelt.LaserLevel > 0,
                    (L.En ? "Replaces the pick: it melts ice from a distance, much faster. Five models follow one another, from the Mk I cutter to the Mk V plasma lance: each more powerful, with a hotter beam that reaches further." : "Remplace le pic : il fait fondre la glace à distance, bien plus vite. Cinq modèles se suivent, du découpeur Mk I à la lance à plasma Mk V : chacun plus puissant, avec un rayon plus chaud et qui porte plus loin.")),
                Tool("vacuum", (L.En ? "Atmospheric vacuum" : "Aspirateur atmosphérique"), "tool_vacuum", ToolBelt.Vacuum, "vacuum_up", () => ToolBelt.I && ToolBelt.I.Slots.Contains(ToolBelt.Vacuum),
                    (L.En ? "It sucks up the toxic CO and CO₂ clouds drifting over the base. Its three turbines (an ever bigger fan, up to the jet nacelle of turbine III) make it stronger and longer-reaching." : "Il aspire les nuages toxiques de CO et de CO₂ qui dérivent au-dessus de la base. Ses trois turbines (une hélice de plus en plus grande, jusqu'à la nacelle de réacteur de la turbine III) le rendent plus puissant et portent plus loin.")),
                Tool("scanner", (L.En ? "Area scanner" : "Scanner de zone"), "tool_scanner", ToolBelt.ScanTool, "scanner", () => ToolBelt.HasScanner,
                    (L.En ? "Fossils are buried and invisible. Each find in its area gets a flag. Its levels widen the area and reveal rarer treasures." : "Les fossiles sont enfouis et invisibles. Chaque trouvaille de sa zone reçoit un drapeau. Ses niveaux élargissent la zone et révèlent des trésors plus rares.")),
                Tool("seedgun", (L.En ? "GMO seed launcher" : "Lanceur de graines OGM"), "tool_seedgun", ToolBelt.SeedGun, "seedgun", () => Game.I.Level("seedgun") > 0,
                    (L.En ? "It fires seed capsules designed by the UN for Mars. They sprout in the regolith and become sprouts that convert CO₂. The UN only delivers it at 8 % O₂." : "Il tire des capsules de graines conçues par l'ONU pour Mars. Elles germent dans le régolithe et deviennent des pousses qui convertissent le CO₂. L'ONU ne le livre qu'à 8 % d'O₂.")),
            };

            foreach (var s in Suits.All)
            {
                var spec = s;
                l.Add(new Entry
                {
                    id = "suit:" + s.id, name = s.name, group = Groups[1], color = s.accent,
                    pic = () => Thumbs.Suit(spec),
                    lore = s.desc + (L.En ? " The more conditions exceed what it can take, the more propellant it burns; once empty, 30 seconds of emergency oxygen remain." : " Plus les conditions dépassent ce qu'elle supporte, plus elle brûle d'ergols ; vide, il reste 30 secondes d'oxygène de secours."),
                    owned = () => Suits.Owned(spec.id),
                    stats = () => new List<(string, string)>
                    {
                        ((L.En ? "PROPELLANT" : "ERGOLS"), (L.En ? $"{spec.tank:0.0} kg (+0.5 kg per suit tank)" : $"{spec.tank:0.0} kg (+0,5 kg par réservoir de combinaison)")),
                        ((L.En ? "COLD" : "FROID"), (L.En ? $"down to {spec.cold:0} °C" : $"jusqu'à {spec.cold:0} °C")),
                        ((L.En ? "HEAT" : "CHALEUR"), (L.En ? $"up to +{spec.heat:0} °C" : $"jusqu'à +{spec.heat:0} °C")),
                        ((L.En ? "DUST" : "POUSSIÈRE"), (L.En ? $"{spec.dust * 100f:0} % protection" : $"{spec.dust * 100f:0} % de protection")),
                        ((L.En ? "GAS" : "GAZ"), (L.En ? $"{spec.gas * 100f:0} % protection" : $"{spec.gas * 100f:0} % de protection")),
                        ((L.En ? "PRICE" : "PRIX"), spec.price > 0 ? $"{spec.price} {(spec.currency == Currency.Credits ? L.T("crédits (musée)", "credits (museum)") : L.T("subventions (ONU)", "grants (UN)"))}" : L.T("fournie", "provided")),
                        ((L.En ? "STATUS" : "STATUT"), Suits.Worn == spec ? (L.En ? "worn" : "portée") : Suits.Owned(spec.id) ? (L.En ? "in the lander's locker room" : "au vestiaire du vaisseau") : (string.IsNullOrEmpty(spec.requirementText) ? (L.En ? "to buy" : "à acheter") : "requis : " + spec.requirementText)),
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
                    lore = (Lore.TryGetValue(d.id, out var s) ? s : d.desc) + Discoveries.Origin(d.id),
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
                    id = "capsule:" + v, name = (L.En ? "Capsule " : "Capsule ") + c.name, group = Groups[5], color = UI.Gold,
                    pic = () => Thumbs.Capsule(k),
                    owned = () => true,
                    lore = k == 0 ? (L.En ? "The UN's smallest capsule, squat, with four petals and three legs. It delivers the compact machines." : "La plus petite capsule de l'ONU, trapue, à quatre pétales et trois pieds. Elle livre les machines compactes.")
                        : k == 1 ? (L.En ? "The medium capsule: six petals, four legs, two orange bands and engraved panel lines." : "La capsule moyenne : six pétales, quatre pieds, deux bandes orange et des lignes de panneaux gravées.")
                        : (L.En ? "The large, slender capsule: eight petals, six legs, a double ring, cyan beacons and sensor portholes. It delivers the biggest machines." : "La grande capsule, élancée : huit pétales, six pieds, double anneau, balises cyan et hublots capteurs. Elle livre les plus grosses machines."),
                    stats = () =>
                    {
                        var names = new List<string>();
                        foreach (var d in GameDB.Items)
                            if (d.kind == ItemKind.Placeable && !d.hidden && Discoveries.Known(d) && CapsuleDrop.SizeFor(d) == k) names.Add(d.name);
                        return new List<(string, string)>
                        {
                            ((L.En ? "HEIGHT" : "HAUTEUR"), $"{c.H:0.#} m"), ((L.En ? "DIAMETER" : "DIAMÈTRE"), $"{c.R * 2f:0.#} m"), ((L.En ? "PETALS" : "PÉTALES"), c.petals.ToString()), ((L.En ? "LEGS" : "PIEDS"), c.legs.ToString()),
                            ((L.En ? "DELIVERS" : "LIVRE"), names.Count > 0 ? string.Join(", ", names) : "—"),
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
            var l = new List<(string, string)> { ((L.En ? "EFFECT" : "EFFET"), DeployView.EffectText(d)) };
            if (d.id == LunarRover.Id) l.Add(((L.En ? "TANK" : "RÉSERVOIR"), (L.En ? $"{LunarRover.MaxFuel:0} kg of propellant · recharges by cable" : $"{LunarRover.MaxFuel:0} kg d'ergols · se recharge par câble")));
            else if (d.fuel > 0f) l.Add(((L.En ? "PROPELLANT" : "ERGOLS"), (L.En ? $"{d.fuel * EventDirector.SolLength:0.0} kg/sol (40 % if the reserves are empty)" : $"{d.fuel * EventDirector.SolLength:0.0} kg/sol (40 % si les réserves sont vides)")));
            else if (d.id == "ammonia") l.Add(((L.En ? "PROPELLANT" : "ERGOLS"), (L.En ? "+0.2 kg/min of H₂ sent back through the cable" : "+0,2 kg/min de H₂ renvoyé par le câble")));
            else if (d.network) l.Add(((L.En ? "NETWORK" : "RÉSEAU"), (L.En ? $"relays cables over {FuelNetwork.Range:0} m · {FuelNetwork.ConnectedCount(d.id)} connected" : $"relaie les câbles sur {FuelNetwork.Range:0} m · {FuelNetwork.ConnectedCount(d.id)} raccordé(s)")));
            else l.Add(((L.En ? "PROPELLANT" : "ERGOLS"), L.T("aucun", "none")));
            if (!d.hidden)
            {
                l.Add(((L.En ? "PRICE" : "PRIX"), g.Maxed(d) ? (L.En ? "maximum reached" : "maximum atteint") : $"{g.Price(d)} {(d.currency == Currency.Credits ? L.T("crédits (musée)", "credits (museum)") : L.T("subventions (ONU)", "grants (UN)"))}"));
                l.Add(((L.En ? "REQUIREMENT" : "CONDITION"), string.IsNullOrEmpty(d.requirementText) ? L.T("aucune", "none") : d.requirementText + (d.requirement(g) ? L.T("  (remplie)", "  (met)") : "")));
                l.Add(((L.En ? "CAPSULE" : "CAPSULE"), Toy.Capsules[CapsuleDrop.SizeFor(d)].name));
            }
            else l.Add(((L.En ? "DELIVERY" : "LIVRAISON"), (L.En ? "provided by the UN" : "offerte par l'ONU")));
            l.Add(((L.En ? "INSTALLED" : "INSTALLÉES"), Installed(d.id).ToString()));
            return l;
        }
    }
}
