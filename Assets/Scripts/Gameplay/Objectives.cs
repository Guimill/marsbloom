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
        /// The nearest point of the dust wall round the base: straight out from the lander, towards the commander.
        static Vector3? DustWall()
        {
            if (!World.I || !I || !I.player) return null;
            Vector3 c = World.I.Builder.ShipPos, d = I.player.position - c;
            d.y = 0f;
            if (d.sqrMagnitude < 1f) d = Vector3.forward;
            Vector3 p = c + d.normalized * DustFog.Radius;
            return World.I.Builder.Ground(p.x, p.z);
        }
        static bool SteamPlugged()
        {
            foreach (var m in Machine.All) if (m && m.def != null && m.def.id == "steam" && FuelNetwork.Linked(m)) return true;
            return false;
        }
        static Vector3? PlaceOf(string id) { var p = Places.Find(id); return p?.pos; }

        public static readonly List<Step> Steps = MakeSteps();
        static List<Step> MakeSteps() => new List<Step>
        {
            new Step { title = (L.En ? "Plant the UN flag" : "Plante le drapeau de l'ONU"), hint = (L.En ? "Step out of the lander and plant the flag in the Martian ground, wherever you like: your equipment will follow." : "Sors du vaisseau et plante le drapeau sur le sol martien, où tu veux : ton équipement arrivera."),
                done = g => g.Data.flagPlanted, reward = 5 },
            new Step { title = L.T("Pioche de la glace", "Mine some ice"), hint = L.T("Ta combinaison et le vaisseau vivent d'ergols, et les ergols se font avec de la glace. Prends la pioche (touche 2) et frappe les blocs de glace bleu-gris (la boussole t'en montre un) : la glace fondue remplit la cuve de minage de ta combinaison, la jauge bleue sous le viseur.",
                "Your suit and the lander live on propellant, and propellant is made from ice. Take the pick (key 2) and hit the blue-grey ice blocks (the compass shows you one): the melted ice fills your suit's mining tank, the blue gauge under the crosshair."),
                done = g => g.Data.waterMined >= 15f, progress = g => $"{Mathf.Min(15f, g.Data.waterMined):0} / 15 L", target = () => NearestRock(false), reward = 10 },
            new Step { title = L.T("Fabrique tes premiers ergols", "Make your first propellant"), hint = L.T("Rentre au vaisseau, flanc droit : approche-toi de la trémie (l'entonnoir à grille), ta cuve s'y vide toute seule. Puis appuie sur le gros bouton orange ERGOLS : l'eau passe dans l'électrolyse et la jauge se remplit d'ergols. C'est ton air et le carburant des machines.",
                "Go back to the lander, right flank: walk up to the hopper (the funnel with a grille), your tank empties into it by itself. Then press the big orange PROPELLANT button: the water goes through electrolysis and the gauge fills with propellant. It's your air and the machines' fuel."),
                done = g => g.Data.ergolsMade >= 1.5f, progress = g => L.T($"{Mathf.Min(1.5f, g.Data.ergolsMade):0.0} / 1,5 kg d'ergols", $"{Mathf.Min(1.5f, g.Data.ergolsMade):0.0} / 1.5 kg of propellant"),
                target = () => !WaterStation.I ? Ship() : Game.I.Data.carried > 0.5f ? WaterStation.I.Mouth : WaterStation.I.ErgolsButton, reward = 10 },
            new Step { title = (L.En ? "Receive the steam engine" : "Réceptionne la machine à vapeur"), hint = (L.En ? "The UN is sending a steam engine that runs on propellant. Go and meet it near the lander." : "L'ONU envoie une machine à vapeur qui tourne aux ergols. Va l'accueillir près du vaisseau."),
                done = g => g.Data.steamDelivered && I && I.player && Vector3.Distance(I.player.position, SteamDelivery.LandingSpot) < 12f,
                target = () => SteamDelivery.LandingSpot, reward = 10 },
            new Step { title = (L.En ? "Plug in the steam engine" : "Branche la machine à vapeur"), hint = (L.En ? "A machine only runs when plugged into the propellant network. Take a cable from the propellant inlet, on the right flank of the lander, and pull it to the steam engine." : "Une machine ne tourne que branchée au réseau d'ergols. Prends un câble à la prise d'ergols, sur le flanc droit du vaisseau, et tire-le jusqu'à la machine à vapeur."),
                done = g => SteamPlugged(), target = () => FuelNetwork.Carrying >= 0 ? SteamDelivery.LandingSpot : FuelNetwork.InletWorld, reward = 10 },
            new Step { title = (L.En ? "Fill up PIP" : "Fais le plein de PIP"), hint = (L.En ? "At the water station, on the right flank of the lander: the orange PROPELLANT button turns water into propellant. Then take a cable from the propellant inlet (same flank) and plug it into PIP: he takes up to 5 kg from the reserves (1.5 kg at least), then follows you and orders equipment with his antenna." : "À la station d'eau, sur le flanc droit du vaisseau : le bouton orange ERGOLS change l'eau en ergols. Puis prends un câble à la prise d'ergols (même flanc) et branche-le sur PIP : il prend jusqu'à 5 kg des réserves (1,5 kg minimum), puis te suit et commande du matériel avec son antenne."),
                done = g => g.Data.roverFueled, progress = g => (L.En ? $"{g.Data.hydrogen:0.0} / 1.5 kg of propellant" : $"{g.Data.hydrogen:0.0} / 1,5 kg d'ergols"), target = () => Game.I.Data.hydrogen < Rover.FuelCost && WaterStation.I ? WaterStation.I.Mouth
                    : FuelNetwork.Carrying >= 0 ? (Rover.I ? Rover.I.transform.position : (Vector3?)null) : FuelNetwork.InletWorld, reward = 10 },
            new Step { title = (L.En ? "Make Mars breathe" : "Fais respirer Mars"), hint = (L.En ? "The bubble launcher landed in its crate near the base (the compass shows it). It releases O₂ bubbles (blue) and N₂ bubbles (purple) that burst into the atmosphere." : "Le lanceur de bulles est tombé dans sa caisse près de la base (la boussole la montre). Il lâche des bulles d'O₂ (bleues) et de N₂ (violettes) qui éclatent dans l'atmosphère."),
                done = g => g.Data.o2 >= 1.3f, reward = 5 },
            new Step { title = (L.En ? "Dig the ground" : "Fouille le sol"), hint = (L.En ? "Fossils are buried, invisible. The area scanner plants a flag on each find: dig at the flag with the pick." : "Les fossiles sont enfouis, invisibles. Le scanner de zone plante un drapeau sur chaque trouvaille : creuse au drapeau, à la pioche."),
                done = g => g.Data.treasuresFound >= 1, reward = 10 },
            new Step { title = (L.En ? "Sell to the museum" : "Vends au musée"), hint = (L.En ? "Inside the lander, the terminal [E] opens the museum: a first donation pays double." : "Dans le vaisseau, le terminal [E] ouvre le musée : un premier don rapporte le double."),
                done = g => g.Data.donated.Count >= 1, target = Ship, reward = 10 },
            new Step { title = (L.En ? "Install a machine" : "Installe une machine"), hint = (L.En ? "Order an algae pond or a bacteria tank (lander terminal, EARTH ORDER tab, or PIP's antenna [R]), then choose where its capsule should land." : "Commande un bassin d'algues ou une cuve de bactéries (terminal du vaisseau, onglet COMMANDE TERRE, ou antenne de PIP [R]), puis choisis où sa capsule doit atterrir."),
                done = g => MachinesBuilt(g) >= 1, target = Ship, reward = 10 },
            new Step { title = (L.En ? "Release nitrogen" : "Libère de l'azote"), hint = (L.En ? "The yellow-green nitrate blocks release N₂ when you break them." : "Les blocs de nitrates jaune-vert relâchent du N₂ quand on les brise."),
                done = g => g.Data.nitrateMined > 0f, target = () => NearestRock(true), reward = 10 },
            new Step { title = (L.En ? "Explore: the ice crater" : "Explore : le cratère de glace"), hint = (L.En ? "This crater is why the UN set you down here: a huge lens of ice crops out on its slopes. Go down there: fire at the slope or at its ice boulders, it's the biggest water reserve in the region." : "C'est pour ce cratère que l'ONU t'a posé ici : une immense lentille de glace affleure sur ses pentes. Descends-y : tire sur la pente ou sur ses rochers de glace, c'est la plus grande réserve d'eau de la région."),
                done = g => g.Data.places.Contains("lake"), target = () => PlaceOf("lake"), reward = 20 },
            // ---- after the tutorial: the atmosphere goals only (the rest are secret achievements, in any order)
            new Step { title = (L.En ? "Reach 1 % O₂" : "Atteins 1 % d'O₂"), hint = (L.En ? "Bubbles, algae, bacteria, converters: anything that transforms CO₂." : "Bulles, algues, bactéries, convertisseurs : tout ce qui transforme le CO₂."),
                done = g => Pct(g, g.Data.o2) >= 1f, progress = g => $"{Pct(g, g.Data.o2):0.00} / 1 %", reward = 25 },
            new Step { title = (L.En ? "Reach 5 % N₂" : "Atteins 5 % de N₂"), hint = (L.En ? "Bacteria tanks, nitrate furnace, ammonia cracker, nitrate crusts… At 8 %, the UN will send ammonia ice asteroids." : "Cuves de bactéries, four à nitrates, craqueur d'ammoniac, croûtes de nitrates… À 8 %, l'ONU enverra des astéroïdes de glace d'ammoniac."),
                done = g => Pct(g, g.Data.n2) >= 5f, progress = g => $"{Pct(g, g.Data.n2):0.0} / 5 %", reward = 35 },
            new Step { title = (L.En ? "Reach 5 % O₂" : "Atteins 5 % d'O₂"), hint = (L.En ? "Converters, algae, water electrolysis… At 8 %, the UN will unlock plants." : "Convertisseurs, algues, électrolyse de l'eau… À 8 %, l'ONU débloquera les plantes."),
                done = g => Pct(g, g.Data.o2) >= 5f, progress = g => $"{Pct(g, g.Data.o2):0.0} / 5 %", reward = 120 },
            new Step { title = (L.En ? "Reach 8 % O₂: the plants" : "Atteins 8 % d'O₂ : les plantes"), hint = (L.En ? "At 8 % oxygen, the UN delivers the seed launcher and the GMO trees. " : "À 8 % d'oxygène, l'ONU livre le lanceur de graines et les arbres OGM. "),
                done = g => Pct(g, g.Data.o2) >= GameDB.PlantsO2, progress = g => $"{Pct(g, g.Data.o2):0.0} / {GameDB.PlantsO2:0} %", reward = 150 },
            new Step { title = (L.En ? "Reach 15 % N₂" : "Atteins 15 % de N₂"), hint = (L.En ? "Nitrogen reactors (from 10 % N₂), ammonia crackers, nitrate furnaces… and another asteroid or two." : "Réacteurs à azote (dès 10 % de N₂), craqueurs d'ammoniac, fours à nitrates… et encore un astéroïde ou deux."),
                done = g => Pct(g, g.Data.n2) >= 15f, progress = g => $"{Pct(g, g.Data.n2):0.0} / 15 %", reward = 150 },
            new Step { title = (L.En ? "Reach 12 % O₂" : "Atteins 12 % d'O₂"), hint = (L.En ? "Trees, converters, electrolysis… The sky starts turning blue." : "Arbres, convertisseurs, électrolyse… Le ciel commence à bleuir."),
                done = g => Pct(g, g.Data.o2) >= 12f, progress = g => $"{Pct(g, g.Data.o2):0.0} / 12 %", reward = 180 },
            new Step { title = (L.En ? "Make it rain… almost" : "Fais pleuvoir… presque"), hint = (L.En ? "Aim for 15 % humidity: melt the other pole, install permafrost extractors and humidifiers." : "Vise 15 % d'humidité : fais fondre l'autre pôle, installe des extracteurs de pergélisol et des humidificateurs."),
                done = g => g.Humidity >= 15f, progress = g => $"{g.Humidity:0} / 15 %", reward = 180 },
            new Step { title = (L.En ? "Reach 40 % N₂" : "Atteins 40 % de N₂"), hint = (L.En ? "The home stretch: the air must be mostly nitrogen, like on Earth." : "La dernière ligne droite : l'air doit être surtout de l'azote, comme sur Terre."),
                done = g => Pct(g, g.Data.n2) >= 40f, progress = g => $"{Pct(g, g.Data.n2):0} / 40 %", reward = 250 },
            new Step { title = (L.En ? "Make Mars breathable" : "Rends Mars respirable"), hint = (L.En ? $"O₂ {GameDB.WinO2:0} %, N₂ {GameDB.WinN2:0} % and {GameDB.WinHumidity:0} % humidity. The thicker the air, the milder the cold." : $"O₂ {GameDB.WinO2:0} %, N₂ {GameDB.WinN2:0} % et {GameDB.WinHumidity:0} % d'humidité. Plus l'air s'épaissit, plus le froid s'adoucit."),
                done = g => g.Data.won, progress = g => $"terraformation {g.TerraformIndex * 100f:0} %", reward = 0 },
        };

        /// The language changed: the steps' titles and hints in the new one.
        public static void RelocalizeSteps()
        {
            var fresh = MakeSteps();
            for (int i = 0; i < Steps.Count && i < fresh.Count; i++) { Steps[i].title = fresh[i].title; Steps[i].hint = fresh[i].hint; }
        }

        /// The language changed: the panel rebuilt in the new one.
        public void Relocalize()
        {
            if (panel) UI.Retire(panel.transform.root.gameObject);
            Start();
        }

        /// Where the bubble step now sits (after the propellant and PIP), and the "dig" step right after it.
        public const int BubbleStep = 6;
        /// The tutorial's steps (flag ... ice crater, the demo's too); after them, the atmosphere goals.
        public const int TutorialSteps = 12;

        public static Step Current => Game.I.Data.objective < Steps.Count ? Steps[Game.I.Data.objective] : null;
        /// The compass marker: the body holding the tools first (after a death), otherwise the current step's.
        public static Vector3? CurrentTarget
        {
            get
            {
                var d = Game.I.Data;
                if (d.toolsBody >= 0 && d.toolsBody < d.fallen.Count) return d.fallen[d.toolsBody].pos;
                // a step that needs a tool still in its crate: the compass shows the crate
                string need = d.objective == BubbleStep ? "bubble" : d.objective == BubbleStep + 1 ? "scanner" : null;
                if (need != null && !Discoveries.Found(need))
                    foreach (var c in ToolCache.All) if (c && c.tool == need) return c.transform.position;
                return Current?.target?.Invoke();
            }
        }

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
            // saves from before the bubble art direction: the obelisk, glyph and sanctuary steps are gone
            if (g.Data.objectivesVersion < 4)
            {
                int[] removed = { 13, 14, 18, 19, 21, 35, 37 };       // their indices in the version-3 list
                int old = g.Data.objective, shift = 0;
                foreach (int p in removed) if (old > p) shift++;
                g.Data.objective = old - shift;
                for (int k = removed.Length - 1; k >= 0; k--)
                    if (removed[k] < g.Data.objectiveSols.Count) g.Data.objectiveSols.RemoveAt(removed[k]);
                g.Data.objectivesVersion = 4;
            }
            // saves from before "ice and propellant first": a "make your first propellant" step after the ice one,
            // and the bubbles moved after "fill up PIP". Old order: flag, bubbles, ice, steam x2, PIP, dig...
            if (g.Data.objectivesVersion < 5)
            {
                int old = g.Data.objective;
                int now = old <= 1 ? old : old == 2 ? 1 : old <= 5 ? old : old + 1;
                if (old >= 3) g.Data.ergolsMade = Mathf.Max(g.Data.ergolsMade, 1.5f);      // PIP made it for them
                g.Data.objective = now;
                var sols = g.Data.objectiveSols;
                while (sols.Count > now) sols.RemoveAt(sols.Count - 1);
                while (sols.Count < now) sols.Add(sols.Count > 0 ? sols[sols.Count - 1] : g.Data.sol);
                g.Data.objectivesVersion = 5;
            }
            // saves from before the secret achievements: the steps after the tutorial were one list; the atmosphere
            // goals stay steps, the others became secret achievements (v5 indices below)
            bool catchUp = false;
            if (g.Data.objectivesVersion < 6)
            {
                int old = g.Data.objective;
                int[] goals = { 14, 17, 18, 20, 21, 27, 28, 29, 30, 31, 32 };   // the atmosphere goals in the v5 list
                var oldSols = new List<int>(g.Data.objectiveSols);
                var sols = new List<int>();
                for (int i = 0; i < Mathf.Min(old, TutorialSteps); i++) sols.Add(i < oldSols.Count ? oldSols[i] : g.Data.sol);
                foreach (int k in goals) if (k < old) sols.Add(k < oldSols.Count ? oldSols[k] : g.Data.sol);
                g.Data.objective = sols.Count;
                g.Data.objectiveSols = sols;
                g.Data.objectivesVersion = 6;
                catchUp = true;
            }
            // saves from before "the temperature is a risk, not a goal": the two warming steps are gone
            if (g.Data.objectivesVersion < 7)
            {
                int[] removed = { 14, 18 };                      // their indices in the v6 list
                int old = g.Data.objective, shift = 0;
                foreach (int p in removed) if (old > p) shift++;
                g.Data.objective = old - shift;
                for (int k = removed.Length - 1; k >= 0; k--)
                    if (removed[k] < g.Data.objectiveSols.Count) g.Data.objectiveSols.RemoveAt(removed[k]);
                var achs = g.Data.achievements;
                for (int k = achs.Count - 1; k >= 0; k--)
                    if (achs[k] == "ACH_WARM_30" || achs[k] == "ACH_WARM_10")
                    {
                        achs.RemoveAt(k);
                        if (k < g.Data.achievementSols.Count) g.Data.achievementSols.RemoveAt(k);
                    }
                g.Data.objectivesVersion = 7;
            }
            if (catchUp) Achievements.CatchUp(g);         // what they had already earned, quietly (in the current list)
            // the Steam demo stops after its last step: the end screen, then free exploring
            if (Demo.Over)
            {
                DemoEnd.ShowOnce();
                title.text = L.En ? "DEMO COMPLETE\n<size=19><color=#ffffff>The rest of the mission awaits in the full game</color></size>"
                                  : "DÉMO TERMINÉE\n<size=19><color=#ffffff>La suite de la mission t'attend dans le jeu complet</color></size>";
                body.text = L.T("Tu peux continuer à explorer, miner et fouiller : le jeu complet reprendra ta partie.",
                                "You can keep exploring, mining and digging: the full game will pick up your save.");
                return;
            }
            var step = Current;
            if (step == null) return;
            if (step.done(g))
            {
                g.Data.objectiveSols.Add(g.Data.sol);
                g.Data.objective++;
                if (step.reward > 0) g.Data.subsidies += step.reward;
                Rover.OnStepDone(g.Data.objective - 1);
                var ach = Achievements.ForStep(g.Data.objective - 1);
                Achievements.Mark(ach);
                HudCard.Show(L.T("Succès débloqué", "Achievement unlocked"), ach != null ? ach.name : step.title,
                    step.reward > 0 ? L.T($"Quête : {step.title}  ·  +{step.reward} subventions de l'ONU", $"Quest: {step.title}  ·  +{step.reward} UN grants")
                                    : L.T($"Quête : {step.title}", $"Quest: {step.title}"),
                    UI.Gold, HudCard.StepPic(g.Data.objective - 1));
                g.QuestNotify((L.En ? $"Step complete: {step.title}" : $"Étape terminée : {step.title}") + (step.reward > 0 ? L.T($"  +{step.reward} subventions", $"  +{step.reward} grants") : ""), UI.Gold);
                Sfx.Play(Sfx.Coin, 0.6f, 0f);
                g.RaiseChanged();
                return;
            }
            title.text = (L.En ? $"NEXT STEP  <size=15><color=#ffffff88>{g.Data.objective + 1}/{Steps.Count}</color></size>\n<size=19><color=#ffffff>{step.title}</color></size>" : $"PROCHAINE ÉTAPE  <size=15><color=#ffffff88>{g.Data.objective + 1}/{Steps.Count}</color></size>\n<size=19><color=#ffffff>{step.title}</color></size>")
                         + (step.progress != null ? $"  <size=16>{UI.Col(step.progress(g), UI.Gold)}</size>" : "");
            body.text = UI.NoKeys(step.hint);
        }
    }
}
