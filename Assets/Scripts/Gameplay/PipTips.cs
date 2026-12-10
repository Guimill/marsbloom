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
        float tick, quiet = Gap, quipTimer = 180f, carryTime, sealHint, lowSuitAgain, iceIdle, lastCarried;
        readonly System.Collections.Generic.Dictionary<Machine, float> unplugged = new System.Collections.Generic.Dictionary<Machine, float>();

        public static void Ensure()
        {
            if (!FindAnyObjectByType<PipTips>()) new GameObject("PipTips").AddComponent<PipTips>();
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

        PlayerMotor motorCached;

        void Update()
        {
            float dt = Time.deltaTime;
            quiet -= dt; quipTimer -= dt; lowSuitAgain -= dt;
            var g = Game.I;
            if (!g || UI.Title || IntroSequence.Playing || UI.Cinematic || !Rover.I) return;
            var belt = ToolBelt.I;
            if (!motorCached && belt) motorCached = belt.GetComponent<PlayerMotor>();
            var motor = motorCached;
            if (!motor || motor.Dying) return;
            carryTime = FuelNetwork.Carrying >= 0 ? carryTime + dt : 0f;
            // ice sitting in the mining tank, not emptied: how long it has stayed unchanged
            iceIdle = D.carried > 0.5f && Mathf.Abs(D.carried - lastCarried) < 0.001f ? iceIdle + dt : 0f;
            lastCarried = D.carried;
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
                    ? (L.En ? $"Suit at {motor.Fuel / motor.MaxFuel * 100f:0} %! I'm not saying we're going to die. I'm saying we're going home. Now. I'll go first, to clear the way. And to get there first." : $"Combinaison à {motor.Fuel / motor.MaxFuel * 100f:0} % ! Je ne dis pas qu'on va mourir. Je dis qu'on rentre. Maintenant. Je passe devant, pour ouvrir la voie. Et pour arriver le premier.")
                    : (L.En ? $"Beep! Your suit is at {motor.Fuel / motor.MaxFuel * 100f:0} %. Friendly reminder: vacuum has no sense of humour. I have plenty, but it won't help you breathe. Recharge it at the post on the lander's right flank, at the cabin wall, or at a propellant station." : $"Bip ! Ta combinaison est à {motor.Fuel / motor.MaxFuel * 100f:0} %. Rappel amical : le vide n'a aucun sens de l'humour. Moi, j'en ai beaucoup, mais ça ne t'aidera pas à respirer. Recharge-la à la borne sur le flanc droit du vaisseau, au mur de la cabine, ou à une station d'ergols."));
                if (!Said("suit_low")) D.tipsSaid.Add("suit_low");
                if (D.roverFueled && Rover.I.Reserve > 0.2f && !Rover.I.IsDocked && (Rover.I.transform.position - motor.transform.position).sqrMagnitude < 40f * 40f)
                    Rover.I.Say(L.T($"Et j'ai {Rover.I.Reserve:0.0} kg d'ergols sur moi : viens me parler, je te dépanne.",
                                    $"And I've got {Rover.I.Reserve:0.0} kg of propellant on me: come and talk to me, I'll help you out."));
                return;
            }
            if (quiet > 0f || !Settings.PipTips) return;      // options: tips off (the suit warning stays)

            // ---- situations, the most useful first
            var ed = EventDirector.I;
            if (ed && ed.Storm > 0.3f && !inside && Tip("storm",
                (L.En ? "Dust storm! Pebbles are hailing on your visor and your suit is wearing out fast. Take shelter in the lander and shut the hatch. I'll stay outside. No, kidding, I'm coming, I'm coming! Wait for me! Don't shut it without me!" : "Tempête de poussière ! Les cailloux grêlent sur ta visière et ta combinaison s'use à toute vitesse. Abrite-toi dans le vaisseau et ferme le sas. Moi, je reste dehors. Non, je rigole, j'arrive, j'arrive ! Attends-moi ! Ne ferme pas sans moi !"))) return;
            if (!inside && GasCloud.FogAt(motor.transform.position, out _, out bool co) > 0.2f && Discoveries.Found("vacuum") && Tip("gas",      // (it speaks of the vacuum: once it is found)
                co ? (L.En ? "Carbon monoxide! Odourless, invisible, and very good at its job. I respect that. From a distance. Your suit filters it, but it drinks its propellant. The vacuum swallows these clouds… and the UN pays for what it collects!" : "Monoxyde de carbone ! Inodore, invisible, et très doué pour son métier. Je respecte ça. De loin. Ta combinaison filtre, mais elle boit ses ergols. L'aspirateur avale ces nuages… et l'ONU paie pour ce qu'il récolte !")
                   : (L.En ? "A CO₂ cloud! Your suit is struggling. Suck it up: the UN buys the gas you collect. Yes, you earn a living by vacuuming air. Welcome to Mars, where even air is a career." : "Un nuage de CO₂ ! Ta combinaison peine. Aspire-le : l'ONU t'achète le gaz récolté. Oui, on gagne sa vie en aspirant de l'air. Bienvenue sur Mars, où même l'air est un métier."))) return;
            if (ed && ed.Daylight < 0.35f && D.suitOnline && Tip("night",
                (L.En ? "The sun is setting. At night it's -100 °C: your suit is going to drink propellant like I drink battery juice. Go back to the lander and shut the hatch. I'm not saying this for me. A bit for me. The dark isn't my thing. Nothing to do with fear. Nothing at all." : "Le soleil se couche. La nuit, il fait -100 °C : ta combinaison va boire ses ergols comme moi du jus de batterie. Rentre au vaisseau et ferme le sas. Je ne dis pas ça pour moi. Un peu pour moi. Le noir, ce n'est pas mon truc. Rien à voir avec la peur. Rien du tout."))) return;
            // ---- the ice: where it goes, said early and plainly (the whole game runs on it)
            if (D.carried > 0f && Tip("ice_first",
                L.T("Voilà ! Tu vois la jauge bleue sous ton viseur ? C'est ta cuve de minage qui se remplit. Chaque litre de glace, c'est un futur litre d'ergols. Ne la bois pas.",
                    "There! See the blue gauge under your visor? That's your mining tank filling up. Every litre of ice is a future litre of propellant. Don't drink it."))) return;
            if (D.carried > 0f && Game.I.CarryRoom <= 0.01f && Tip("ice_full",
                L.T("Cuve pleine ! Ça clapote. Va à la trémie, sur le flanc droit du vaisseau : elle se vide toute seule quand tu t'approches. Puis le bouton orange ERGOLS. La glace dans ta cuve, ce n'est pas encore des ergols, c'est des bagages.",
                    "Tank full! It's sloshing. Go to the hopper, on the lander's right flank: it empties itself as you come close. Then the orange PROPELLANT button. Ice in your tank isn't propellant yet, it's luggage."))) return;
            if (iceIdle > 150f && Tip("ice_idle",
                L.T("Tu promènes de la glace depuis un moment. Elle ne se changera pas en ergols toute seule : j'ai vérifié, je l'ai fixée longtemps. La trémie du vaisseau, puis le bouton ERGOLS.",
                    "You've been carrying ice around for a while. It won't turn into propellant on its own: I checked, I stared at it for ages. The lander's hopper, then the PROPELLANT button."))) return;
            if (sealHint > 12f && Tip("seal",
                (L.En ? "Tip: shut the hatch with the lever. Pressurised cabin = your suit uses nothing at all. I don't care, I'm a robot. A robot deeply attached to your survival. For purely contractual reasons." : "Astuce : ferme le sas avec le levier. Cabine pressurisée = ta combinaison ne consomme plus rien. Moi je m'en fiche, je suis un robot. Un robot très attaché à ta survie. Pour des raisons purement contractuelles."))) return;
            if (carryTime > 60f && Tip("carry",
                (L.En ? "You've been walking that cable around for a minute. I'm not judging. I'm taking notes, that's all. Plug it into a machine, or drop it." : "Tu promènes ce câble depuis une minute. Je ne juge pas. Je note, c'est tout. Branche-le sur une machine, ou lâche-le."))) return;
            foreach (var kv in unplugged)
                if (kv.Key && kv.Value > 25f && Tip("unplugged",
                    (L.En ? $"\"{kv.Key.def.name}\" isn't doing anything: it's not plugged in! Take a cable from the propellant inlet, on the lander's right flank, and plug it in. Machines are like me: nothing without propellant." : $"« {kv.Key.def.name} » ne fait rien : elle n'est pas branchée ! Prends un câble à la prise d'ergols, sur le flanc droit du vaisseau, et branche-la. Les machines, c'est comme moi : rien sans ergols."))) return;
            foreach (var m in Machine.All)
                if (m && !m.Living && m.def != null && !m.def.network && m.record.dust > 0.35f && Tip("dusty",
                    (L.En ? $"\"{m.def.name}\" is covered in dust: it produces less. Clean it. I would, but I have no arms. Or cloth. Or desire. But I'll cheer you on very loudly. Go on. Scrub." : $"« {m.def.name} » est couverte de poussière : elle produit moins. Nettoie-la. Je le ferais bien, mais je n'ai pas de bras. Ni de chiffon. Ni l'envie. Mais je t'encouragerai très fort. Allez. Frotte."))) return;
            if (D.suitOnline && D.hydrogen < 0.5f && Machine.All.Count > 2 && Tip("ergols_low",
                (L.En ? "The lander's propellant reserve is almost empty! Pour ice into the hopper, on the right flank, and press the orange PROPELLANT button. Don't panic. Well, a little panic. A reasonable, organised panic, in alphabetical order." : "Les réserves d'ergols du vaisseau sont presque vides ! Verse de la glace dans la trémie, sur le flanc droit, et appuie sur le bouton orange ERGOLS. Pas de panique. Enfin, un peu de panique. Une panique raisonnable, organisée, par ordre alphabétique."))) return;
            if (D.rover.has && D.rover.fuel < 0.05f && Tip("rover_dry",
                (L.En ? "The rover is out of propellant. It's like me when I wake up: handsome, but motionless. Plug a cable into its rear socket." : "Le rover est à sec. Il est comme moi au réveil : beau, mais immobile. Branche-lui un câble à sa prise arrière."))) return;
            if (D.credits >= 250 && Tip("credits",
                (L.En ? $"You have {D.credits} credits sleeping. The museum sells tool upgrades at the lander terminal. The curator loves it when people spend. It brings tears to his eyes." : $"Tu as {D.credits} crédits qui dorment. Le musée vend des améliorations d'outils au terminal du vaisseau. Le conservateur adore qu'on dépense. Il en a les larmes aux yeux.")))
                return;
            if (D.subsidies >= 400 && Tip("subsidies",
                (L.En ? $"{D.subsidies} grants! The UN loves it when you spend its money. EARTH ORDER tab, at the terminal… or through my antenna. Public money is meant for planting machines." : $"{D.subsidies} subventions ! L'ONU adore qu'on dépense son argent. Onglet COMMANDE TERRE, au terminal… ou via mon antenne. L'argent public, c'est fait pour planter des machines."))) return;
            if (CountOf("tree") >= 1 && Tip("tree",
                (L.En ? "A tree! On Mars! I'm calling it Gerald. Don't tell the other trees." : "Un arbre ! Sur Mars ! Je l'appelle Gérard. Ne le dis pas aux autres arbres."))) return;
            if (g.Humidity >= 5f && Tip("humid",
                (L.En ? "There's vapour in the air! Clouds soon… and one day, maybe, rain. I'm rusting just thinking about it." : "Il y a de la vapeur dans l'air ! Bientôt des nuages… et un jour, peut-être, de la pluie. Je rouille rien que d'y penser."))) return;
            if (g.TemperatureC >= -30f && Tip("warm",
                (L.En ? "-30 °C on average! The thicker air holds the heat: your suit burns less propellant in the cold now. For Mars, that's practically the beach. I'll go get a parasol. I have no hands." : "-30 °C en moyenne ! L'air plus épais garde la chaleur : ta combinaison brûle moins d'ergols contre le froid. Pour Mars, c'est presque la plage. Je vais me chercher un parasol. Je n'ai pas de mains."))) return;
            if (D.won && Tip("won", (L.En ? "Mars is breathable. I'm a robot, I have no tears. But if I had any…" : "Mars est respirable. Je suis un robot, je n'ai pas de larmes. Mais si j'en avais…"))) return;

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

        static string[] Quips => new[]
        {
            (L.En ? "The museum curator asks if you could find \"something with teeth\". He was vague. I told him you love vague missions. You do, right?" : "Le conservateur du musée demande si tu peux trouver « un truc avec des dents ». Il a été vague. Je lui ai dit que tu adorais les missions vagues. Tu adores, hein ?"),
            (L.En ? "Did you know? A Martian day lasts 24 h 39. That's 39 more minutes of work every day. Happy for you. I spend mine admiring myself." : "Le saviez-vous ? Un jour martien dure 24 h 39. Ça fait 39 minutes de plus pour travailler chaque jour. Ravi pour toi. Moi, je les passe à m'admirer."),
            (L.En ? "The commanders before you? They… went on holiday. Long holidays. Very long. I'm keeping their things, just in case. They won't be coming back for them." : "Les commandants avant toi ? Ils… sont partis en vacances. Longues, les vacances. Très longues. Je garde leurs affaires, au cas où. Ils ne reviendront pas les chercher."),
            (L.En ? "UN memo: \"The Mars Bloom programme is on a tight budget. Please do not break the rover.\" I am the rover. I find this memo extremely relevant." : "Mémo de l'ONU : « Le programme Mars Bloom a un budget serré. Merci de ne pas casser le rover. » Je suis le rover. Je trouve ce mémo extrêmement pertinent."),
            (L.En ? "UN stands for Ultra-fizzy Nations. The word \"fizzy\" passed unanimously, minus one vote. That vote was a delegate with the hiccups." : "ONU, ça veut dire Organisation des Nations Ultra-pétillantes. Le mot « pétillantes » a été voté à l'unanimité moins une voix. La voix, c'était un délégué qui avait le hoquet."),
            (L.En ? "Sometimes I hear little footsteps under the ice. Probably the wind. Under the ice. Yes. The wind. We're not going to check, are we? I'm saying this for your sake." : "Parfois, j'entends des petits pas sous la glace. Sûrement le vent. Sous la glace. Oui. Le vent. On ne va pas vérifier, d'accord ? Je dis ça pour toi."),
            (L.En ? "I've worked out it would take 3 billion bubbles to make Mars breathable. Let's go! I'm counting. I'm very good at counting. One. Two. Nearly there." : "J'ai calculé qu'il faudrait 3 milliards de bulles pour rendre Mars respirable. Au boulot ! Je compte. Je suis très bon pour compter. Un. Deux. On y est presque."),
            (L.En ? "The curator says your last find is \"fascinating, and probably not radioactive\". The word \"probably\" reassured me a lot. A little. Not at all." : "Le conservateur dit que ta dernière trouvaille est « fascinante, et probablement pas radioactive ». Le mot « probablement » m'a beaucoup rassuré. Un peu. Pas du tout."),
            (L.En ? "On the UN flag, Mars is locked inside a bubble. Officially, it's \"a symbol of protection\". Unofficially, nobody has worked out how to pop it yet." : "Sur le drapeau de l'ONU, Mars est enfermée dans une bulle. Officiellement, c'est « un symbole de protection ». Officieusement, personne n'a encore trouvé comment la faire éclater."),
            (L.En ? "Do you know why Mars is red? It's rusting. Like me if you forget to clean me. No ulterior motive at all. Clean me." : "Tu sais pourquoi Mars est rouge ? Elle rouille. Comme moi si tu oublies de me nettoyer. Je dis ça sans aucune arrière-pensée. Nettoie-moi."),
            (L.En ? "The museum got a complaint: one of their jars apparently moved on its own. The curator said \"a draught\". There is no air. I've decided not to think about it." : "Le musée a reçu une plainte : un de leurs pots aurait bougé tout seul. Le conservateur a dit « courant d'air ». Il n'y a pas d'air. J'ai décidé de ne pas y penser."),
            (L.En ? "UN memo: \"In the event of an encounter with a life form, fill in form B-27 in triplicate.\" The form doesn't exist. I checked. Twice." : "Mémo de l'ONU : « En cas de rencontre avec une forme de vie, remplir le formulaire B-27 en trois exemplaires. » Le formulaire n'existe pas. J'ai vérifié. Deux fois."),
            (L.En ? "I found tiny footprints near the lander. Three toes. Probably me. I have no feet. Let's not make a fuss about it. You neither." : "J'ai trouvé des traces de pas minuscules près du vaisseau. Trois orteils. C'était sûrement moi. Je n'ai pas de pieds. On ne va pas en faire une histoire. Toi non plus."),
            (L.En ? "Every bubble counts, commander. Well, mostly the next ten billion. But this one too. A bit. Statistically almost not at all. Keep going, you're doing great." : "Chaque bulle compte, commandant. Enfin, surtout les dix milliards suivantes. Mais celle-ci aussi. Un peu. Statistiquement presque pas. Continue, tu fais du très bon travail."),
            (L.En ? "Safety reminder: your suit is not guaranteed against falls, explosions, vacuum or bad decisions. Especially bad decisions. Just saying, in general." : "Rappel de sécurité : ta combinaison n'est pas garantie contre les chutes, les explosions, le vide et les mauvaises décisions. Surtout les mauvaises décisions. Je dis ça en général."),
            (L.En ? "I've just recalculated your chances of survival. I'd rather not talk about it. Good work anyway! Really. Keep doing exactly what you're doing. Or slightly differently." : "Je viens de recalculer tes chances de survie. Je préfère ne pas en parler. Bon travail quand même ! Vraiment. Continue exactement comme tu fais. Ou un peu différemment."),
            (L.En ? "UN memo: \"Any loss of a commander must be reported within 48 hours.\" I've set a reminder. Just in case. I made it green, it's more cheerful." : "Mémo de l'ONU : « Toute perte de commandant doit être signalée sous 48 heures. » J'ai mis un rappel. Au cas où. Je l'ai mis en vert, c'est plus joyeux."),
            (L.En ? "I'm the most advanced robot on this planet. Easy, I'm the only one. Still. If there were a contest, I'd win it. I organised it. I won it." : "Je suis le robot le plus avancé de cette planète. C'est facile, je suis le seul. Mais quand même. Si on organisait un concours, je le gagnerais. Je l'ai organisé. Je l'ai gagné."),
            (L.En ? "If you hear a strange noise at night, it's probably me. If it's not me… run. I'll be right behind you. Far behind. Very far. In the lander, door shut." : "Si tu entends un bruit bizarre la nuit, c'est sûrement moi. Si ce n'est pas moi… cours. Je serai juste derrière toi. Loin derrière. Très loin. Dans le vaisseau, porte fermée."),
            (L.En ? "I wrote a song about you. It's called \"The commander who always came back\". So far, the title holds. I've prepared a second verse, just in case. It's sad." : "J'ai composé une chanson sur toi. Elle s'appelle « Le commandant qui revenait toujours ». Pour l'instant, le titre tient. J'ai préparé un deuxième couplet, au cas où. Il est triste."),
            (L.En ? "The museum asks if your next finds could be a little less radioactive. It's asking nicely. The curator has been glowing slightly since Tuesday." : "Le musée demande si tes prochaines trouvailles pourraient être un peu moins radioactives. Il demande gentiment. Le conservateur brille légèrement depuis mardi."),
            (L.En ? "Did you know? Without your suit, you'd last about fifteen seconds. Me, forever. I'm just saying. Well, no, I'm saying it. Keep your suit on." : "Le saviez-vous ? Sans ta combinaison, tu tiendrais une quinzaine de secondes. Moi, indéfiniment. Je dis ça, je ne dis rien. Bon, si, je le dis. Garde ta combinaison."),
            (L.En ? "The UN thanks you for your voluntary participation. The word \"voluntary\" is in quotation marks in the memo. I don't know why. I didn't ask." : "L'ONU te remercie pour ta participation volontaire. Le mot « volontaire » est entre guillemets dans le mémo. Je ne sais pas pourquoi. Je n'ai pas posé la question."),
            (L.En ? "Official notice: terraforming is perfectly safe. Possible side effects include: everything. The list continues in small print. I didn't read it. On purpose." : "Note officielle : la terraformation est sans danger. Les effets secondaires possibles incluent : tout. La liste continue en petits caractères. Je ne l'ai pas lue. Exprès."),
            (L.En ? "I saved you the best seat in the lander. It's the only one, but it's the best. I kept the second best for myself: my module. We're well housed, the two of us." : "Je t'ai gardé la meilleure place dans le vaisseau. C'est la seule, mais c'est la meilleure. Je me suis gardé la deuxième meilleure : mon module. On est bien logés, tous les deux."),
            (L.En ? "If I ever turn evil, it'll be gradual. You'll see it coming. Probably. I'll start with unpleasant remarks. Ah. Hm. Forget what I just said." : "Si un jour je deviens méchant, ce sera progressif. Tu le verras venir. Probablement. Je commencerai par des remarques désagréables. Ah. Hm. Oublie ce que je viens de dire."),
            (L.En ? "My confidence in you is at 94 %. It was 12 % yesterday. I'm a very open-minded robot. Tomorrow, who knows? Do me a favour, don't try anything stupid today." : "Mon niveau de confiance en toi est de 94 %. Il était de 12 % hier. Je suis un robot très ouvert. Demain, qui sait ? Fais-moi plaisir, ne tente rien d'idiot aujourd'hui."),
            (L.En ? "I've named every pebble around the lander. Don't step on Bernard. Or Josiane. That one, you can. He never liked me." : "J'ai donné un nom à chaque caillou autour du vaisseau. Ne marche pas sur Bernard. Ni sur Josiane. Celui-là, tu peux. Lui, il ne m'a jamais aimé."),
            (L.En ? "Alarm system test. This is a test. If it were a real alarm, I'd be screaming a lot more. And I'd leave first. To fetch help, obviously." : "Test du système d'alarme. Ceci est un test. Si c'était une vraie alarme, je crierais beaucoup plus. Et je partirais en premier. Pour aller chercher de l'aide, évidemment."),
            (L.En ? "I'm not scared. I'm enthusiastically cautious. It's different. It just makes the same sound of tracks reversing fast." : "Je ne suis pas peureux. Je suis prudent avec enthousiasme. C'est différent. Ça fait juste le même bruit de chenilles qui reculent vite."),
            (L.En ? "Good news: your blood pressure is perfect. Bad news: I have no way of measuring it. I said it to make you happy. Did it work?" : "Bonne nouvelle : ta tension artérielle est parfaite. Mauvaise nouvelle : je n'ai aucun moyen de la mesurer. J'ai dit ça pour te faire plaisir. Ça a marché ?"),
            (L.En ? "I read the mission manual. Page 1: \"The commander is the most precious resource.\" Page 2: \"See appendix: Replacing the commander.\" I didn't read the appendix." : "J'ai lu le manuel de la mission. Page 1 : « Le commandant est la ressource la plus précieuse. » Page 2 : « Voir annexe Remplacement du commandant. » Je n'ai pas lu l'annexe."),
            (L.En ? "You know what's great? Me. You know what else is great? You, a bit. Especially when you recharge me. We make a great team. Mostly me." : "Tu sais ce qui est génial ? Moi. Tu sais ce qui est génial aussi ? Toi, un peu. Surtout quand tu me recharges. On fait une super équipe. Surtout moi."),
            (L.En ? "The data shows you work better when I talk to you. I wrote the data myself. That doesn't make it any less true." : "Les données montrent que tu travailles mieux quand je te parle. Les données, c'est moi qui les ai écrites. Ça ne les rend pas moins vraies."),
            (L.En ? "I tried to hug the steam engine. It went \"pshhh\". I think that's a yes. Let's say it's a yes." : "J'ai essayé de faire un câlin à la machine à vapeur. Elle a fait « pschhh ». Je pense que c'est un oui. On va dire que c'est un oui."),
            (L.En ? "If you get lost, stay where you are and wait for rescue. There is no rescue. But staying where you are is good advice in general." : "Si tu te perds, reste où tu es et attends les secours. Il n'y a pas de secours. Mais rester où tu es, c'est toujours un bon conseil en général."),
        };

        void Quip()
        {
            if (D.quipIndex >= Quips.Length) { quipTimer = QuipEvery; return; }
            Speak("Bip… " + Quips[D.quipIndex]);
            D.quipIndex++;
        }
    }
}
