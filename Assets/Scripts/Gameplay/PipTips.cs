using UnityEngine;

namespace MarsBloom
{
    /// PIP's brain for "the right line at the right moment". It watches the game and says:
    ///  - situation tips, once each (saved): first night, first storm, first gas cloud, a dusty or unplugged
    ///    machine, the lander's ergols running out, money left unspent… (the low-suit warning can come back);
    ///  - now and then, when nothing happens, a joke or a bit of lore, in order, never twice.
    /// A shared cooldown keeps it from talking over itself.
    public class PipTips : MonoBehaviour
    {
        const float Gap = 40f;                  // seconds of silence between two of PIP's own remarks
        const float QuipEvery = 300f;           // a joke every ~5 minutes of quiet
        float tick, quiet = Gap, quipTimer = 180f, carryTime, sealHint, lowSuitAgain;
        readonly System.Collections.Generic.Dictionary<Machine, float> unplugged = new System.Collections.Generic.Dictionary<Machine, float>();

        public static void Ensure()
        {
            if (!FindFirstObjectByType<PipTips>()) new GameObject("PipTips").AddComponent<PipTips>();
        }

        static SaveData D => Game.I.Data;
        static bool Said(string k) => D.tipsSaid.Contains(k);

        /// Says a tip if it was never said (and PIP is free to talk). Returns true when it spoke.
        bool Tip(string key, string line)
        {
            if (Said(key) || quiet > 0f) return false;
            D.tipsSaid.Add(key);
            return Speak(line);
        }

        bool Speak(string line)
        {
            if (!Rover.I) return false;
            Rover.I.Say(line);
            quiet = Gap;
            quipTimer = QuipEvery * Random.Range(0.8f, 1.3f);
            return true;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            quiet -= dt; quipTimer -= dt; lowSuitAgain -= dt;
            var g = Game.I;
            if (!g || UI.Title || IntroSequence.Playing || UI.Cinematic || !Rover.I) return;
            var belt = ToolBelt.I;
            var motor = belt ? belt.GetComponent<PlayerMotor>() : null;
            if (!motor || motor.Dying) return;
            carryTime = FuelNetwork.Carrying >= 0 ? carryTime + dt : 0f;
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            sealHint = inside && !motor.Sealed ? sealHint + dt : 0f;

            tick -= dt;
            if (tick > 0f) return;
            tick = 1f;
            CountUnplugged(1f);

            // ---- urgent: the suit (comes back, every 3 minutes at most)
            if (D.suitOnline && !inside && motor.Fuel < motor.MaxFuel * 0.3f && motor.Plugged == null && lowSuitAgain <= 0f)
            {
                lowSuitAgain = 180f;
                Speak(Said("suit_low")
                    ? $"Combinaison à {motor.Fuel / motor.MaxFuel * 100f:0} % ! On rentre, commandant ?"
                    : $"Bip ! Ta combinaison est à {motor.Fuel / motor.MaxFuel * 100f:0} %. Recharge-la à la prise sous la rampe du vaisseau, au mur de la cabine, ou à une station d'ergols.");
                if (!Said("suit_low")) D.tipsSaid.Add("suit_low");
                return;
            }
            if (quiet > 0f || !Settings.PipTips) return;      // options: tips off (the suit warning stays)

            // ---- situations, the most useful first
            var ed = EventDirector.I;
            if (ed && ed.Storm > 0.3f && !inside && Tip("storm",
                "Tempête de poussière ! Les cailloux grêlent sur ta visière et ta combinaison s'use à toute vitesse. Abrite-toi dans le vaisseau et ferme le sas.")) return;
            if (!inside && GasCloud.FogAt(motor.transform.position, out _, out bool co) > 0.2f && Tip("gas",
                co ? "Monoxyde de carbone ! Ta combinaison filtre, mais elle boit ses ergols. L'aspirateur (touche 3) avale ces nuages… et l'ONU paie pour ce qu'il récolte !"
                   : "Un nuage de CO₂ ! Ta combinaison peine. Aspire-le (touche 3) : l'ONU t'achète le gaz récolté.")) return;
            if (ed && ed.Daylight < 0.35f && D.suitOnline && Tip("night",
                "Le soleil se couche. La nuit, il fait -100 °C : ta combinaison va boire ses ergols comme moi du jus de batterie. Rentre au vaisseau et ferme le sas !")) return;
            if (sealHint > 12f && Tip("seal",
                "Astuce : ferme le sas avec le levier. Cabine pressurisée = ta combinaison ne consomme plus rien. Moi je m'en fiche, je suis un robot.")) return;
            if (carryTime > 60f && Tip("carry",
                "Tu promènes ce câble depuis une minute. Je ne juge pas. [E] sur une machine pour la brancher, [R] pour le lâcher.")) return;
            foreach (var kv in unplugged)
                if (kv.Key && kv.Value > 25f && Tip("unplugged",
                    $"« {kv.Key.def.name} » ne fait rien : la machine n'est pas branchée ! Prends un câble à la prise sous le vaisseau [E] et branche-la [E].")) return;
            foreach (var m in Machine.All)
                if (m && !m.Living && m.def != null && !m.def.network && m.record.dust > 0.35f && Tip("dusty",
                    $"« {m.def.name} » est couverte de poussière : la machine produit moins. Maintiens [E] dessus pour la nettoyer.")) return;
            if (D.suitOnline && D.hydrogen < 0.5f && Machine.All.Count > 2 && Tip("ergols_low",
                "Les réserves d'ergols du vaisseau sont presque vides ! Rapporte de la glace et fais l'électrolyse au terminal (onglet ERGOLS·EAU).")) return;
            if (D.rover.has && D.rover.fuel < 0.05f && Tip("rover_dry",
                "Le rover est à sec. Prends un câble au vaisseau ou sur une machine branchée et branche-le à sa prise arrière.")) return;
            if (D.credits >= 250 && Tip("credits",
                $"Tu as {D.credits} crédits qui dorment. Le musée vend des améliorations d'outils au terminal du vaisseau. Le conservateur adore qu'on dépense."))
                return;
            if (D.subsidies >= 400 && Tip("subsidies",
                $"{D.subsidies} subventions ! L'ONU adore qu'on dépense son argent. Onglet COMMANDE TERRE, au terminal… ou via mon antenne [R].")) return;
            if (CountOf("tree") >= 1 && Tip("tree",
                "Un arbre ! Sur Mars ! Je l'appelle Gérard. Ne le dis pas aux autres arbres.")) return;
            if (g.Humidity >= 5f && Tip("humid",
                "Il y a de la vapeur dans l'air ! Bientôt des nuages… et un jour, peut-être, de la pluie.")) return;
            if (g.TemperatureC >= -30f && Tip("warm",
                "-30 °C en moyenne ! Pour Mars, c'est presque la plage. Ne sors pas sans ta combinaison quand même.")) return;
            if (D.won && Tip("won", "Mars est respirable. Je suis un robot, je n'ai pas de larmes. Mais si j'en avais…")) return;

            // ---- nothing happening: a joke or a bit of lore
            if (quipTimer <= 0f && !inside && D.suitOnline) Quip();
        }

        void CountUnplugged(float dt)
        {
            foreach (var m in Machine.All)
            {
                if (!m || m.def == null) continue;
                bool off = !m.def.network && FuelNetwork.NeedsCable(m.def) && !m.Powered;
                unplugged.TryGetValue(m, out float t);
                unplugged[m] = off ? t + dt : 0f;
            }
        }

        static int CountOf(string id) { int n = 0; foreach (var m in D.machines) if (m.id == id) n++; return n; }

        static readonly string[] Quips =
        {
            "Mémo de l'ONU n° 412 : « Merci de ne pas lécher les obélisques. » Je dis ça, je dis rien.",
            "Le conservateur du musée demande si tu peux trouver « un truc avec des dents ». Il a été vague.",
            "Le saviez-vous ? Un jour martien dure 24 h 39. Ça fait 39 minutes de plus pour travailler. Ravi pour toi.",
            "Les commandants avant toi ? Ils… sont partis en vacances. Longues, les vacances.",
            "Mémo de l'ONU : « Le programme Mars Bloom a un budget serré. Merci de ne pas casser le rover. » Je suis le rover.",
            "Parfois, j'entends des petits pas sous la glace. Sûrement le vent. Sous la glace. Oui. Le vent.",
            "J'ai calculé qu'il faudrait 3 milliards de bulles pour rendre Mars respirable. Au boulot !",
            "Le conservateur dit que ta dernière trouvaille est « fascinante, et probablement pas radioactive ».",
            "Mémo de l'ONU n° 731 : « Tout artefact extraterrestre trouvé doit être vendu au musée. Pas gardé sous le lit. »",
            "Si tu croises un Martien, dis-lui bonjour de ma part. Je plaisante. Il n'y a pas de Martiens. … Hein ?",
            "Tu sais pourquoi Mars est rouge ? Elle rouille. Comme moi si tu oublies de me nettoyer.",
            "Le musée a reçu une plainte : quelqu'un aurait vu un de leurs pots bouger tout seul. Le conservateur a dit « courant d'air ».",
            "Mémo de l'ONU : « En cas de rencontre avec une forme de vie, remplir le formulaire B-27 en trois exemplaires. »",
            "J'ai trouvé des traces de pas minuscules près du vaisseau. Trois orteils. C'était sûrement moi. Je n'ai pas de pieds.",
            "Chaque bulle compte, commandant. Enfin, surtout les dix milliards suivantes.",
        };

        void Quip()
        {
            if (D.quipIndex >= Quips.Length) { quipTimer = QuipEvery; return; }
            Speak("Bip… " + Quips[D.quipIndex]);
            D.quipIndex++;
        }
    }
}
