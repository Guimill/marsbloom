using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The guided path through the game: one "next step" at a time, shown on the HUD and in the journal.
    /// Each step has a hint, an optional compass target and a small UN reward.
    public class Objectives : MonoBehaviour
    {
        public class Step
        {
            public string title, hint;
            public Func<Game, bool> done;
            public Func<Game, string> progress;          // optional "x / y"
            public Func<Vector3?> target;                // optional compass marker
            public int reward;
        }

        public static Objectives I;
        public Transform player;

        static float Pct(Game g, float pa) => g.Pct(pa);
        static int MachinesBuilt(Game g) { int n = 0; foreach (var m in g.Data.machines) if (m.id != "sprout" && m.id != "steam") n++; return n; }
        static int Count(Game g, string id) { int n = 0; foreach (var m in g.Data.machines) if (m.id == id) n++; return n; }
        static int Glyphs(Game g) => Mathf.Clamp(Mathf.FloorToInt(g.TerraformIndex * 8.5f), 0, 8);     // as the Sanctuary's door counts them
        static int Scans(Game g) { int n = 0; foreach (var p in g.Data.places) if (p.StartsWith("scan:obelisk")) n++; return n; }
        static int Found(Game g, PlaceKind k) { int n = 0; foreach (var p in Places.OfKind(k)) if (p.Discovered) n++; return n; }

        static Vector3? NearestUnfound(PlaceKind k)
        {
            var pl = I && I.player ? I.player.position : Vector3.zero;
            Place best = null; float bd = float.MaxValue;
            foreach (var p in Places.OfKind(k))
            {
                if (p.Discovered && !(k == PlaceKind.Obelisk && !Game.I.Data.places.Contains("scan:" + p.id))) continue;
                float d = p.Distance(pl);
                if (d < bd) { bd = d; best = p; }
            }
            return best?.pos;
        }

        static Vector3? NearestRock(bool nitrate)
        {
            var pl = I && I.player ? I.player.position : Vector3.zero;
            IceRock best = null; float bd = float.MaxValue;
            foreach (var r in IceRock.All)
            {
                if (r.nitrate != nitrate) continue;
                float d = (r.transform.position - pl).sqrMagnitude;
                if (d < bd) { bd = d; best = r; }
            }
            return best ? best.transform.position : (Vector3?)null;
        }

        static Vector3? Ship() => World.I ? World.I.Builder.ShipPos : (Vector3?)null;
        static bool SteamPlugged()
        {
            foreach (var m in Machine.All) if (m && m.def != null && m.def.id == "steam" && FuelNetwork.Linked(m)) return true;
            return false;
        }
        static Vector3? PlaceOf(string id) { var p = Places.Find(id); return p?.pos; }

        public static readonly List<Step> Steps = new List<Step>
        {
            new Step { title = "Plante le drapeau de l'ONU", hint = "Sors du vaisseau, vise le sol martien où tu veux et clic gauche : le drapeau est planté et ton équipement arrive.",
                done = g => g.Data.flagPlanted, reward = 5 },
            new Step { title = "Fais respirer Mars", hint = "Avec le pistolet à bulles (touche 1), maintiens le clic gauche : chaque coup lâche une bulle d'O₂ (bleue) et une de N₂ (violette).",
                done = g => g.Data.o2 >= 1.3f, reward = 5 },
            new Step { title = "Première mission : extraire de l'eau", hint = "Les blocs de glace bleu-gris, comme des morceaux de comète, contiennent de l'eau. Pioche-les (touche 2). PIP en fera des ergols.",
                done = g => g.Data.waterMined >= 15f, progress = g => $"{Mathf.Min(15f, g.Data.waterMined):0} / 15 L", target = () => NearestRock(false), reward = 10 },
            new Step { title = "Réceptionne la machine à vapeur", hint = "L'ONU envoie une machine à vapeur qui tourne aux ergols. Va l'accueillir près du vaisseau.",
                done = g => g.Data.steamDelivered && I && I.player && Vector3.Distance(I.player.position, SteamDelivery.LandingSpot) < 12f,
                target = () => SteamDelivery.LandingSpot, reward = 10 },
            new Step { title = "Branche la machine à vapeur", hint = "Une machine ne tourne que branchée au réseau d'ergols. À l'arrière du vaisseau, [E] sur la prise d'ergols pour prendre un câble, tire-le jusqu'à la machine à vapeur et [E] pour la brancher.",
                done = g => SteamPlugged(), target = () => FuelNetwork.Carrying >= 0 ? SteamDelivery.LandingSpot : FuelNetwork.InletWorld, reward = 10 },
            new Step { title = "Fais le plein de PIP", hint = "Au terminal du vaisseau, onglet ERGOLS : l'électrolyse change l'eau en ergols. Puis donne 1,5 kg à PIP avec [R] : il te suivra et commandera du matériel avec son antenne.",
                done = g => g.Data.roverFueled, progress = g => $"{g.Data.hydrogen:0.0} / 1,5 kg d'ergols", target = () => Rover.I ? Rover.I.transform.position : (Vector3?)null, reward = 10 },
            new Step { title = "Fouille le sol", hint = "Les fossiles sont enfouis, invisibles. Prends le scanner de zone (touche 4), vise le sol et maintiens le clic gauche, relâche : un drapeau marque chaque trouvaille. Maintiens [E] au drapeau.",
                done = g => g.Data.treasuresFound >= 1, reward = 10 },
            new Step { title = "Vends au musée", hint = "Dans le vaisseau, le terminal [E] ouvre le musée : un premier don rapporte le double.",
                done = g => g.Data.donated.Count >= 1, target = Ship, reward = 10 },
            new Step { title = "Installe une machine", hint = "Commande un bassin d'algues ou une cuve de bactéries (terminal du vaisseau, onglet COMMANDE TERRE, ou antenne de PIP [R]), puis choisis où sa capsule doit atterrir.",
                done = g => MachinesBuilt(g) >= 1, target = Ship, reward = 10 },
            new Step { title = "Libère de l'azote", hint = "Les blocs de nitrates jaune-vert relâchent du N₂ quand on les brise.",
                done = g => g.Data.nitrateMined > 0f, target = () => NearestRock(true), reward = 10 },
            new Step { title = "Explore : le cratère du lac", hint = "Un grand cratère s'ouvre non loin de la base. Va voir son fond : un jour, peut-être, de l'eau y dormira.",
                done = g => g.Data.places.Contains("lake"), target = () => PlaceOf("lake"), reward = 20 },
            new Step { title = "Perce la tempête", hint = "Une tempête de poussière entoure la base et cache la plupart des fossiles. Achète les lampes frontales à l'ONU, ou aspire la poussière (aspirateur, touche 3) pour t'y frayer un chemin.",
                done = g => g.Level("headlamp") > 0 || DustFog.Murk > 0.4f, target = Ship, reward = 10 },
            new Step { title = "Fouille une épave", hint = "Une colonne de fumée à l'horizon signale une épave. Approche-toi et maintiens [E] pour la fouiller.",
                done = g => g.Data.searchedWrecks.Count >= 1, reward = 25 },
            new Step { title = "Explore : un obélisque", hint = "Des signaux étranges viennent des hauteurs. Trouve l'un des obélisques noirs (repère « ? » sur la boussole).",
                done = g => Found(g, PlaceKind.Obelisk) >= 1, target = () => NearestUnfound(PlaceKind.Obelisk), reward = 20 },
            new Step { title = "Déchiffre les glyphes", hint = "Approche-toi de l'obélisque et maintiens [E] pour scanner ses glyphes.",
                done = g => Scans(g) >= 1, target = () => NearestUnfound(PlaceKind.Obelisk), reward = 20 },
            new Step { title = "Atteins 1 % d'O₂", hint = "Bulles, algues, bactéries, convertisseurs : tout ce qui transforme le CO₂.",
                done = g => Pct(g, g.Data.o2) >= 1f, progress = g => $"{Pct(g, g.Data.o2):0.00} / 1 %", reward = 25 },
            new Step { title = "Prends de la hauteur", hint = "Le jetpack (ONU) te permet d'atteindre les plateaux et de traverser le Gouffre d'Éos.",
                done = g => g.Level("jetpack") > 0, target = Ship, reward = 25 },
            new Step { title = "Explore : le Gouffre d'Éos", hint = "Une immense faille coupe la plaine. Avec le jetpack, descends voir ce qu'elle cache.",
                done = g => g.Data.places.Contains("canyon"), target = () => PlaceOf("canyon"), reward = 30 },
            new Step { title = "Les ruines", hint = "Le scanner capte une structure au nord, au-delà du cratère du lac. Va voir.",
                done = g => Game.I.Data.places.Contains("sanctuary"), target = () => PlaceOf("sanctuary"), reward = 30 },
            new Step { title = "Examine la porte", hint = "La porte du Sanctuaire est scellée. Examine-la avec [E].",
                done = g => Clues.Has("gate0"), target = () => PlaceOf("sanctuary"), reward = 20 },
            new Step { title = "Atteins 5 % de N₂", hint = "Cuves de bactéries, four à nitrates, craqueur d'ammoniac, croûtes de nitrates… À 8 %, l'ONU enverra des astéroïdes de glace d'ammoniac.",
                done = g => Pct(g, g.Data.n2) >= 5f, progress = g => $"{Pct(g, g.Data.n2):0.0} / 5 %", reward = 35 },
            new Step { title = "Les quatre obélisques", hint = "Il en reste à trouver. Ils sont sur les hauteurs, un dans chaque direction.",
                done = g => Scans(g) >= 4, progress = g => $"{Scans(g)} / 4", target = () => NearestUnfound(PlaceKind.Obelisk), reward = 50 },
            new Step { title = "Réchauffe la planète", hint = "Usines à gaz à effet de serre, miroir orbital… vise -30 °C.",
                done = g => g.TemperatureC >= -30f, progress = g => $"{g.TemperatureC:0} / -30 °C", reward = 50 },
            new Step { title = "Explore : le champ de geysers", hint = "Des panaches de vapeur jaillissent du sol, quelque part dans la plaine. Va les observer de près.",
                done = g => g.Data.places.Contains("geysers"), target = () => PlaceOf("geysers"), reward = 50 },
            new Step { title = "Atteins 5 % d'O₂", hint = "Convertisseurs, algues, électrolyse de l'eau… À 8 %, l'ONU débloquera les plantes.",
                done = g => Pct(g, g.Data.o2) >= 5f, progress = g => $"{Pct(g, g.Data.o2):0.0} / 5 %", reward = 120 },
            new Step { title = "Atteins 8 % d'O₂ : les plantes", hint = "À 8 % d'oxygène, l'ONU livre le lanceur de graines et les arbres OGM. Et l'eau commencera à remplir le grand cratère.",
                done = g => Pct(g, g.Data.o2) >= GameDB.PlantsO2, progress = g => $"{Pct(g, g.Data.o2):0.0} / {GameDB.PlantsO2:0} %", reward = 150 },
            new Step { title = "Fais fondre un pôle", hint = "Les ogives thermonucléaires de l'ONU vaporisent les calottes polaires.",
                done = g => g.Level("nuke_north") > 0, target = Ship, reward = 150 },
            // ---- the last third: always a close goal on the way to the end
            new Step { title = "Prends le volant", hint = "La planète est grande : commande le rover d'exploration (COMMANDE TERRE). Il roule aux ergols : recharge-le avec un câble.",
                done = g => g.Data.rover.has, target = Ship, reward = 120 },
            new Step { title = "Explore : le glacier enfoui", hint = "Sous la poussière, loin de la base, dort un glacier. Prends le rover et va le trouver.",
                done = g => g.Data.places.Contains("glacier"), target = () => PlaceOf("glacier"), reward = 80 },
            new Step { title = "Bombarde Mars d'azote", hint = "Commande à l'ONU un astéroïde de glace d'ammoniac (dès 8 % de N₂), et regarde-le tomber.",
                done = g => g.Level("ammonia_asteroid") > 0 || g.Level("comet") > 0, target = Ship, reward = 120 },
            new Step { title = "Plante une forêt", hint = "Plante cinq arbres. En grandissant, ils changent le CO₂ en O₂ et leur compost libère de l'azote.",
                done = g => Count(g, "tree") >= 5, progress = g => $"{Mathf.Min(5, Count(g, "tree"))} / 5 arbres", reward = 150 },
            new Step { title = "Atteins 15 % de N₂", hint = "Réacteurs à azote (dès 10 % de N₂), craqueurs d'ammoniac, fours à nitrates… et encore un astéroïde ou deux.",
                done = g => Pct(g, g.Data.n2) >= 15f, progress = g => $"{Pct(g, g.Data.n2):0.0} / 15 %", reward = 150 },
            new Step { title = "Réchauffe : -10 °C", hint = "Une atmosphère plus épaisse garde mieux la chaleur. Usines à gaz à effet de serre et miroir orbital font le reste.",
                done = g => g.TemperatureC >= -10f, progress = g => $"{g.TemperatureC:0} / -10 °C", reward = 150 },
            new Step { title = "Atteins 12 % d'O₂", hint = "Arbres, convertisseurs, électrolyse… Le ciel commence à bleuir.",
                done = g => Pct(g, g.Data.o2) >= 12f, progress = g => $"{Pct(g, g.Data.o2):0.0} / 12 %", reward = 180 },
            new Step { title = "Fais pleuvoir… presque", hint = "Vise 15 % d'humidité : fais fondre l'autre pôle, installe des extracteurs de pergélisol et des humidificateurs.",
                done = g => g.Humidity >= 15f, progress = g => $"{g.Humidity:0} / 15 %", reward = 180 },
            new Step { title = "Le Sanctuaire s'éveille", hint = "La porte du Sanctuaire réagit à la terraformation : trois de ses glyphes brillent. Va l'examiner avec [E].",
                done = g => Clues.Has("gate3"), progress = g => $"glyphes {Glyphs(g)} / 3", target = () => PlaceOf("sanctuary"), reward = 200 },
            new Step { title = "Atteins 40 % de N₂", hint = "La dernière ligne droite : l'air doit être surtout de l'azote, comme sur Terre.",
                done = g => Pct(g, g.Data.n2) >= 40f, progress = g => $"{Pct(g, g.Data.n2):0} / 40 %", reward = 250 },
            new Step { title = "La porte s'entrouvre", hint = "Six glyphes allumés sur la porte du Sanctuaire : quelque chose bouge derrière. Va voir avec [E].",
                done = g => Clues.Has("gate6"), progress = g => $"glyphes {Glyphs(g)} / 6", target = () => PlaceOf("sanctuary"), reward = 250 },
            new Step { title = "Rends Mars respirable", hint = $"O₂ {GameDB.WinO2:0} %, N₂ {GameDB.WinN2:0} %, au-dessus de 0 °C et {GameDB.WinHumidity:0} % d'humidité.",
                done = g => g.Data.won, progress = g => $"terraformation {g.TerraformIndex * 100f:0} %", reward = 0 },
        };

        public static Step Current => Game.I.Data.objective < Steps.Count ? Steps[Game.I.Data.objective] : null;
        public static Vector3? CurrentTarget => Current?.target?.Invoke();

        GameObject panel;
        Text title, body;
        float tick;

        void Awake() => I = this;

        void Start()
        {
            var canvas = HUD.CreateCanvas("Objective", 1);
            panel = UI.Panel(canvas.transform, "Objective", UI.PanelBg).MissionFrame().gameObject;
            ((RectTransform)panel.transform).Place(new Vector2(1, 1), new Vector2(-24, -276), new Vector2(520, 132));
            var stripe = UI.Panel(panel.transform, "Stripe", UI.Gold);
            stripe.rectTransform.Place(new Vector2(0, 0.5f), Vector2.zero, new Vector2(5, 132));
            title = UI.Label(panel.transform, "", 21, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            title.rectTransform.Stretch(18, 72, 12, 8);
            body = UI.Label(panel.transform, "", 16, new Color(1f, 1f, 1f, 0.85f), TextAnchor.UpperLeft);
            body.rectTransform.Stretch(18, 6, 12, 62);
        }

        void Update()
        {
            panel.SetActive(false);      // the current step lives in the journal [J] now (HUD kept clean)
            tick -= Time.deltaTime;
            if (tick > 0f || UI.Title) return;
            tick = 0.4f;
            var g = Game.I;
            // saves from before the "plug the steam engine in" step (index 3): their later steps move up one
            if (g.Data.objectivesVersion < 1)
            {
                if (g.Data.objective >= 3)
                {
                    g.Data.objective++;
                    if (g.Data.objectiveSols.Count >= 3) g.Data.objectiveSols.Insert(3, g.Data.objectiveSols[2]);
                }
                g.Data.objectivesVersion = 1;
            }
            // saves from before the "plant the UN flag" first step: everything moves up one, the flag counts as planted
            if (g.Data.objectivesVersion < 2)
            {
                g.Data.objective++;
                g.Data.objectiveSols.Insert(0, g.Data.objectiveSols.Count > 0 ? g.Data.objectiveSols[0] : 1);
                g.Data.flagPlanted = true;
                g.Data.objectivesVersion = 2;
            }
            // saves from before the five exploration steps: the steps past each new one move up
            if (g.Data.objectivesVersion < 3)
            {
                int[] insertedAt = { 10, 11, 15, 20, 24 };         // positions in the old list (each new step goes before it)
                int old = g.Data.objective, shift = 0;
                foreach (int p in insertedAt) if (old >= p) shift++;
                g.Data.objective = old + shift;
                for (int k = 0; k < insertedAt.Length; k++)
                {
                    int at = insertedAt[k] + k;                     // its index in the new list
                    if (g.Data.objectiveSols.Count >= at && at > 0) g.Data.objectiveSols.Insert(at, g.Data.objectiveSols[at - 1]);
                }
                g.Data.objectivesVersion = 3;
            }
            var step = Current;
            if (step == null) return;
            if (step.done(g))
            {
                g.Data.objectiveSols.Add(g.Data.sol);
                g.Data.objective++;
                if (step.reward > 0) g.Data.subsidies += step.reward;
                Rover.OnStepDone(g.Data.objective - 1);
                g.QuestNotify($"Étape terminée : {step.title}" + (step.reward > 0 ? $"  +{step.reward} subventions" : ""), UI.Gold);
                Sfx.Play(Sfx.Coin, 0.6f, 0f);
                g.RaiseChanged();
                return;
            }
            title.text = $"PROCHAINE ÉTAPE  <size=15><color=#ffffff88>{g.Data.objective + 1}/{Steps.Count}</color></size>\n<size=19><color=#ffffff>{step.title}</color></size>"
                         + (step.progress != null ? $"  <size=16>{UI.Col(step.progress(g), UI.Gold)}</size>" : "");
            body.text = step.hint;
        }
    }
}
