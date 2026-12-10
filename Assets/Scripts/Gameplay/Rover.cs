using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// PIP, the little mission rover. Rolls down the ramp when the game starts and parks at the base, explains the
    /// first mission (extract water -> ergols -> the UN steam engine). Once the player gives it ergols it follows the
    /// astronaut, and its antenna can order equipment from anywhere ([R]). [E] talks to it.
    public class Rover : MonoBehaviour, IInteractable, ISecondaryInteractable, ICableKeys
    {
        public static Rover I;
        public Transform player;

        Transform body, head, antennaTip;
        Transform[] eyes;
        float blinkAt = 3f;
        readonly List<(Transform t, float radius)> wheels = new List<(Transform, float)>();
        Vector3 lastPos;
        float lastYaw;
        TrackBelt beltL, beltR;
        enum Mode { Waiting, Driving, Parked, Following, Riding, Docked }
        Mode mode = Mode.Waiting;
        float bob, antennaPulse;
        AudioSource motor, dirt;

        // speech
        readonly Queue<string> lines = new Queue<string>();
        GameObject bubble;
        Text bubbleText;
        string current;
        float shown, holdUntil;

        public const float FuelCost = 1.5f;     // kg in the lander's reserves for his first fill-up (he takes up to ReserveMax)
        public const float ReserveMax = 5f;     // kg of propellant his tank holds: his own running, and the commander's emergencies
        /// What he burns rolling along (kg/s): far less than the suit (0.0042 kg/s at rest) - he has no one to keep
        /// alive inside him. A third of it parked out there (standby), nothing in his bay or riding in the rover.
        public const float BurnRate = 0.0003f;
        /// The propellant PIP carries (kg): filled by cable from the lander's reserves, nothing to start with.
        public float Reserve => Mathf.Max(0f, Game.I.Data.pipErgols);
        /// Filled up once, and now dry: he stops following and waits for a cable.
        public bool Dry => Game.I.Data.roverFueled && Reserve <= 0.001f;
        bool CanRefill => Game.I.Data.roverFueled && Reserve < ReserveMax - 0.05f;
        public bool IsDocked => mode == Mode.Docked;
        public bool Homing => homing;
        bool homing;
        int lastJoke = -1;
        const float KeepAway = 3f;              // never closer than this to the astronaut (no more shoving)
        static readonly Vector3 RampBottom = new Vector3(0f, 0f, -(Ship.Radius + 0.15f + 6.2f));
        static readonly Vector3 ParkSpot = new Vector3(-2.6f, 0f, -(Ship.Radius + 0.15f + 7.4f));

        static bool MissionOneDone => Game.I.Data.steamDelivered || Game.I.Data.waterMined >= 15f;

        public string Prompt
        {
            get
            {
                var d = Game.I.Data;
                if (filling) return L.T("PIP — le plein se fait…", "PIP — filling up…");
                if (d.roverFueled && FuelNetwork.Carrying >= 0 && CanRefill)
                    return L.T($"Brancher le câble sur PIP : le plein, jusqu'à {ReserveMax:0} kg  <size=16>(réserve {Reserve:0.0} kg · vaisseau {d.hydrogen:0.0} kg)</size>",
                               $"Plug the cable into PIP: fill him up to {ReserveMax:0} kg  <size=16>(reserve {Reserve:0.0} kg · lander {d.hydrogen:0.0} kg)</size>");
                if (Dry)
                    return L.T("[E] Parler à PIP  ·  À SEC : branche-lui un câble de la prise d'ergols",
                               "[E] Talk to PIP  ·  DRY: plug a cable from the propellant inlet into him");
                if (d.roverFueled)
                {
                    string state = mode == Mode.Docked ? L.T("en recharge dans son module", "recharging in his module")
                                 : homing ? L.T("rentre au vaisseau", "heading back to the lander")
                                 : d.pipStay ? L.T("t'attend ici", "waiting here") : L.T("te suit", "following you");
                    return L.T($"[E] Parler à PIP  ·  {state}  ·  réserve d'ergols {Reserve:0.0} / {ReserveMax:0} kg",
                               $"[E] Talk to PIP  ·  {state}  ·  propellant reserve {Reserve:0.0} / {ReserveMax:0} kg");
                }
                if (mode == Mode.Docked) return (L.En ? "PIP — recharging in its module" : "PIP — en recharge dans son module");
                if (MissionOneDone && FuelNetwork.Carrying >= 0)
                    return L.T($"Brancher le câble sur PIP : le plein, {FuelCost:0.0} kg d'ergols  <size=16>({d.hydrogen:0.0} kg en réserve)</size>",
                               $"Plug the cable into PIP: a {FuelCost:0.0} kg fill-up  <size=16>({d.hydrogen:0.0} kg in reserve)</size>");
                if (MissionOneDone)
                    return L.T($"[E] Parler à PIP  ·  le plein : branche-lui un câble de la prise d'ergols  <size=16>({d.hydrogen:0.0} kg)</size>",
                               $"[E] Talk to PIP  ·  fill-up: plug a cable from the propellant inlet into him  <size=16>({d.hydrogen:0.0} kg)</size>");
                return (L.En ? "[E] Talk to PIP" : "[E] Parler à PIP");
            }
        }

        /// The cable in hand, before his first fill-up: [E] plugs it into him.
        public void CableKeys(List<(string key, string label)> k)
        {
            if ((!Game.I.Data.roverFueled && MissionOneDone || CanRefill) && FuelNetwork.Carrying >= 0 && !filling)
                k.Add(("E", L.T("brancher sur PIP", "plug into PIP")));
        }

        public bool HoldToUse => false;
        public float HoldDuration => 0f;

        public void Interact()
        {
            var d = Game.I.Data;
            var step = Objectives.Current;
            if ((!d.roverFueled && MissionOneDone || CanRefill) && FuelNetwork.Carrying >= 0) { PlugCable(); return; }
            if (filling) return;
            if (Dry)
            {
                Say(L.T("Bip… à sec. Plus une goutte d'ergols. Prends un câble à la prise d'ergols, sur le flanc droit du vaisseau, et branche-le sur moi. Je ne bouge pas. Je ne peux pas.",
                        "Beep… dry. Not a drop of propellant left. Take a cable from the propellant inlet, on the lander's right flank, and plug it into me. I'm not moving. I can't."));
                return;
            }
            if (!d.roverFueled && !MissionOneDone)
                Say((L.En ? "Beep! My propellant batteries are flat. I'm staying here, motionless, magnificent. Bring back 15 L of water, from the blue-grey ice, and I'll be the best robot on the planet again. The only one, fine. But the best." : "Bip ! Mes batteries d'ergols sont à plat. Je reste ici, immobile, magnifique. Rapporte 15 L d'eau, de la glace bleu-gris, et je redeviens le meilleur robot de la planète. Le seul, d'accord. Mais le meilleur."));
            else if (!d.roverFueled)
                Say(L.T($"Bip-bip ! Branche-moi un câble de la prise d'ergols, sur le flanc droit du vaisseau, avec {FuelCost:0.0} kg en réserve, et je te suis partout. PARTOUT. Même là où c'est dangereux. Surtout derrière toi. Et mon antenne commandera du matériel à l'ONU et au musée.",
                        $"Beep-beep! Plug a cable from the propellant inlet, on the lander's right flank, into me with {FuelCost:0.0} kg in reserve, and I'll follow you everywhere. EVERYWHERE. Even where it's dangerous. Especially behind you. And my antenna will order equipment from the UN and the museum."));
            else PipTalk.Open(this);
        }

        // ------------------------------------------------------------ the dialogue's answers (PipTalk)

        /// "What's next?": the current step and its hint.
        public void NextStep()
        {
            var step = Objectives.Current;
                Say(step != null ? (L.En ? $"Beep! Next step: {step.title}. {step.hint}" : $"Bip ! Prochaine étape : {step.title}. {step.hint}") : (L.En ? "Beep-beep! Mars is breathable. I cried. I have no tear ducts, but I cried. Don't tell anyone. Or tell everyone, actually." : "Bip-bip ! Mars est respirable. J'ai pleuré. Je n'ai pas de glandes lacrymales, mais j'ai pleuré. Ne le dis à personne. Ou dis-le à tout le monde, en fait."));
        }

        /// "Order equipment": the antenna opens the UN catalogue.
        public void OrderGear() => Secondary();

        /// "Stay here": he parks on the spot and waits (after a sol far from the lander, he goes home by himself).
        public void StayHere()
        {
            var d = Game.I.Data;
            d.pipStay = true;
            d.pipStayX = transform.position.x;
            d.pipStayZ = transform.position.z;
            d.pipStaySol = d.sol;
            homing = false;
            mode = Mode.Parked;
            Sfx.Play(Sfx.Beep, 0.4f, 0.1f);
            Say(L.T("Compris, je reste ici. Je ne bouge plus. Je deviens un monument. Si dans un sol tu n'es pas revenu, je rentre au vaisseau tout seul. Sans rancune. Avec un peu de rancune.",
                    "Understood, I'm staying here. Not moving. I'm a monument now. If you're not back within a sol, I'll go home to the lander by myself. No hard feelings. Some hard feelings."));
        }

        /// "Follow me": back on the trail.
        public void FollowMe()
        {
            var d = Game.I.Data;
            if (Dry) { Say(L.T("J'aimerais bien. Mais je suis à sec : un câble d'ergols d'abord.", "I'd love to. But I'm dry: a propellant cable first.")); return; }
            d.pipStay = false;
            homing = false;
            mode = Mode.Following;
            Sfx.Play(Sfx.Chatter, 0.3f, 0.2f);
            Say(L.T("Enfin ! Je commençais à prendre racine. Je te suis, commandant !", "Finally! I was starting to grow roots. Right behind you, commander!"));
        }

        /// "Help me out with propellant": pours his reserve into the suit (what it lacks, as much as he has).
        public void LendFuel()
        {
            var d = Game.I.Data;
            var m = ToolBelt.I ? ToolBelt.I.GetComponent<PlayerMotor>() : null;
            if (!m) return;
            float need = m.MaxFuel - m.Fuel;
            if (Reserve < 0.05f)
            {
                Say(L.T("Je suis à sec, commandant. Mon réservoir ne se remplit qu'au câble, depuis les réserves du vaisseau. Je ne suis pas une source, je suis un robot.",
                        "I'm dry, commander. My tank only fills by cable, from the lander's reserves. I'm not a spring, I'm a robot."));
                return;
            }
            if (need < 0.05f) { Say(L.T("Ta combinaison est pleine. Je garde mes ergols pour un vrai drame. J'adore les vrais drames.", "Your suit is full. I'm keeping my propellant for a real drama. I love a real drama.")); return; }
            float give = Mathf.Min(need, Reserve);
            m.GiveFuel(give);
            d.pipErgols = Reserve - give;
            Game.I.RaiseChanged();
            Sfx.Play(Sfx.CablePlug, 0.6f, 0.1f);
            Sfx.Play(Sfx.Hiss, 0.4f, 0.1f);
            antennaPulse = 1.5f;
            Say(Reserve > 0.001f
                ? L.T($"Tiens, {give:0.0} kg d'ergols, direct dans ta combinaison. Il m'en reste {Reserve:0.0}. Ne dis pas à l'ONU que je fais le plein des gens.",
                      $"Here, {give:0.0} kg of propellant, straight into your suit. I've {Reserve:0.0} left. Don't tell the UN I refuel people.")
                : L.T($"Tiens, {give:0.0} kg : tout ce que j'avais. Me voilà à sec. Je rentre au vaisseau sur mes batteries… enfin, je rampe. Rebranche-moi un câble là-bas.",
                      $"Here, {give:0.0} kg: everything I had. Now I'm dry. I'll head back to the lander on my batteries… well, crawl. Plug a cable into me there."));
        }

        /// "Tell me a joke".
        public void TellJoke()
        {
            var j = Jokes;
            int i = Random.Range(0, j.Length);
            if (i == lastJoke) i = (i + 1) % j.Length;
            lastJoke = i;
            Sfx.Play(Sfx.Chatter, 0.3f, 0.2f);
            Say(j[i]);
        }

        static string[] Jokes => new[]
        {
            L.T("Pourquoi les robots n'ont jamais peur ? Ils ont des nerfs d'acier. Moi, j'ai des nerfs d'aluminium. C'est plus léger, mais je panique plus.",
                "Why are robots never scared? Nerves of steel. Mine are aluminium. Lighter, but I panic more."),
            L.T("Un Martien entre dans un bar. Il n'y a pas de bar. Il n'y a pas de Martien. C'est pour ça que l'ONU nous a envoyés.",
                "A Martian walks into a bar. There is no bar. There is no Martian. That's why the UN sent us."),
            L.T("J'ai calculé nos chances de survie. Puis j'ai arrêté de calculer. Je me sens beaucoup mieux.",
                "I calculated our odds of survival. Then I stopped calculating. I feel much better."),
            L.T("Tu sais ce qui est rouge et qui fait bip ? Moi, après une tempête de poussière.",
                "What's red and goes beep? Me, after a dust storm."),
            L.T("Mon psy dit que je dois arrêter de tout ramener à l'oxygène. Je lui ai répondu que c'était vital.",
                "My therapist says I should stop bringing everything back to oxygen. I told him it's vital."),
            L.T("Combien de commandants faut-il pour changer une ampoule sur Mars ? Un seul. Mais il faut d'abord terraformer la douille.",
                "How many commanders does it take to change a light bulb on Mars? One. But first you have to terraform the socket."),
            L.T("Pourquoi l'atmosphère de Mars est-elle si mince ? Elle fait un régime. Depuis quatre milliards d'années. Résultats mitigés.",
                "Why is Mars's atmosphere so thin? It's on a diet. For four billion years. Mixed results."),
            L.T("J'ai voulu te raconter une blague sur le CO₂. Mais elle manquait d'air.",
                "I wanted to tell you a joke about CO₂. But it fell flat. No air."),
            L.T("La différence entre toi et moi ? Moi, on peut me redémarrer. Toi, il te faut du café.",
                "The difference between you and me? I can be rebooted. You need coffee."),
            L.T("Le règlement de l'ONU m'interdit les blagues sur les astronautes. Alors en voici une sur un commandant… Ah non, c'est toi. J'annule.",
                "UN regulations forbid me to joke about astronauts. So here's one about a commander… Oh wait, that's you. Cancelled."),
            L.T("Parfois je rêve de moutons électriques. Sur Mars, ils sont rouges et ils n'ont pas d'oxygène. Je me réveille en sueur. Enfin, en condensation.",
                "Sometimes I dream of electric sheep. On Mars they're red and have no oxygen. I wake up in a sweat. Well, in condensation."),
            L.T("Pourquoi je te suis partout ? Le contrat, l'affection, et je ne connais pas le chemin du retour. Dans cet ordre.",
                "Why do I follow you everywhere? The contract, affection, and I don't know the way home. In that order."),
            L.T("Deux bulles se croisent. Elles éclatent de rire. … Je l'ai écrite moi-même. Ça se voit ?",
                "Two bubbles meet. They burst out laughing. … I wrote that one myself. Can you tell?"),
            L.T("J'ai demandé une blague de secours à la Terre. La réponse arrive dans vingt minutes. Ce sera sûrement celle-ci.",
                "I asked Earth for a backup joke. The answer arrives in twenty minutes. It'll probably be this one."),
        };

        public void Secondary()
        {
            var d = Game.I.Data;
            if (FuelNetwork.Carrying >= 0) { FuelNetwork.DropCable(); return; }      // [R] with the cable in hand: let it go
            if (d.roverFueled)
            {
                antennaPulse = 1.2f;
                Sfx.Play(Sfx.Chatter, 0.3f, 0.2f);
                ShipMenu.I.Open(ShipMenu.Tab.UN, ShipMenu.Source.Pip);
                return;
            }
            if (!MissionOneDone) { Say((L.En ? "Beep… First we finish the first mission: water. Don't worry about me. I'm a motionless robot with an empty tank, I've got nothing else to do." : "Bip… On finit d'abord la première mission : l'eau. Ne t'inquiète pas pour moi. Je suis un robot immobile au réservoir vide, je n'ai que ça à faire.")); return; }
            // the fill-up is done with a cable, not from a distance
            Say(L.T("Bip ! Je ne bois qu'au tuyau. Prends un câble à la prise d'ergols, sur le flanc droit du vaisseau, et branche-le sur moi. C'est une question d'hygiène. Et de dignité.",
                    "Beep! I only drink from the hose. Take a cable from the propellant inlet, on the lander's right flank, and plug it into me. It's a question of hygiene. And dignity."));
        }

        bool filling;
        static readonly Vector3 Socket = new Vector3(0f, 0.36f, -0.42f);       // PIP's filler, at his back

        /// The cable in hand plugged into PIP: if the reserves hold enough, the fill-up runs through it.
        void PlugCable()
        {
            var d = Game.I.Data;
            if (filling) return;
            if (d.roverFueled && d.hydrogen < 0.05f)
            {
                Say(L.T("Les réserves du vaisseau sont vides : rien à me donner. De la glace, la trémie, le bouton orange ERGOLS, et on en reparle.",
                        "The lander's reserves are empty: nothing to give me. Ice, the hopper, the orange PROPELLANT button, and we'll talk again."));
                return;
            }
            if (!d.roverFueled && d.hydrogen < FuelCost)
            {
                Say(L.T($"Il me faut {FuelCost:0.0} kg d'ergols, les réserves en ont {d.hydrogen:0.0}. C'est mathématiquement insuffisant, et émotionnellement blessant. Bouton orange ERGOLS, à la station d'eau sur le flanc droit du vaisseau : 15 L d'eau suffisent !",
                        $"I need {FuelCost:0.0} kg of propellant, the reserves hold {d.hydrogen:0.0}. That's mathematically insufficient, and emotionally hurtful. Orange PROPELLANT button, at the water station on the lander's right flank: 15 L of water is enough!"));
                return;
            }
            int from = FuelNetwork.HandOver();
            StartCoroutine(FillUp(from));
        }

        /// The fill-up: the cable runs from its source to PIP's back for a few seconds (glug, glug), then he is off.
        IEnumerator FillUp(int from)
        {
            filling = true;
            var d = Game.I.Data;
            Sfx.Play(Sfx.CablePlug, 0.85f, 0.05f);
            var plug = Art.Prim(PrimitiveType.Cylinder, "FillerPlug", transform, Toy.Dark, Socket + Vector3.back * 0.03f,
                new Vector3(0.08f, 0.035f, 0.08f), false, Quaternion.Euler(90f, 0f, 0f));
            var line = new GameObject("PipCable").AddComponent<LineRenderer>();
            line.sharedMaterial = Toy.CableMaterial;
            line.widthMultiplier = 0.085f;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            line.useWorldSpace = true;
            Say(L.T("Branché ! Glou… glou… Ne me regarde pas boire, c'est gênant.", "Plugged in! Glug… glug… Don't watch me drink, it's awkward."));
            // he takes what his tank lacks, as much as the lander has
            bool first = !d.roverFueled;
            float before = Reserve;
            float give = Mathf.Min(ReserveMax - before, d.hydrogen);
            float Dur = 1.6f + 0.5f * give;
            float glug = 0f;
            for (float t = 0f; t < Dur; t += Time.deltaTime)
            {
                DrawCable(line, FuelNetwork.SourcePoint(from), transform.TransformPoint(Socket));
                antennaPulse = Mathf.Max(antennaPulse, 0.6f);
                glug -= Time.deltaTime;
                if (glug <= 0f) { glug = 0.45f; Sfx.Play(Sfx.Pop, 0.3f, 0.3f); }
                yield return null;
            }
            give = Mathf.Max(0f, Mathf.Min(give, d.hydrogen));
            d.hydrogen = Mathf.Max(0f, d.hydrogen - give);
            d.pipErgols = before + give;
            d.roverFueled = true;
            Game.I.RaiseChanged();
            Game.I.Save();
            Sfx.Play(Sfx.CablePlug, 0.6f, 0.1f);
            Destroy(line.gameObject);
            Destroy(plug);
            filling = false;
            antennaPulse = 2f;
            if (!first)
            {
                // a refill: back on the road
                Sfx.Play(Sfx.ChargeDone, 0.5f, 0f);
                Say(L.T($"Glou-glou-bip ! +{give:0.0} kg. Réservoir : {Reserve:0.0} / {ReserveMax:0} kg. Je repars !",
                        $"Glug-glug-beep! +{give:0.0} kg. Tank: {Reserve:0.0} / {ReserveMax:0} kg. I'm off again!"));
                homing = false;
                d.pipStay = false;
                mode = Mode.Following;
                yield break;
            }
            Sfx.Play(Sfx.Fanfare, 0.45f, 0f);
            Juice.Shake(0.05f, 0.2f);
            Say((L.En ? "Glug-glug-beep! Tanks full! I feel INVINCIBLE. Don't check. I'm following you, commander! Not too fast. And not towards the scary places." : "Glou-glou-bip ! Réservoirs pleins ! Je me sens INVINCIBLE. Ne vérifie pas. Je te suis, commandant ! Pas trop vite. Et pas vers les endroits qui font peur."));
            Say((L.En ? "And my antenna is online: facing me, you can order equipment wherever you are. The UN always delivers. Sometimes even to the right place." : "Et mon antenne est en ligne : face à moi, tu peux commander du matériel où que tu sois. L'ONU livre toujours. Parfois même au bon endroit."));
            Say(L.T($"Autre chose : tu m'as donné {Reserve:0.0} kg, mon réservoir en prend {ReserveMax:0}. J'en brûle un peu en roulant, beaucoup moins que ta combinaison : je n'ai personne à faire respirer, moi. Si ta combinaison tousse, parle-moi : je te dépanne avec. Et quand je suis à sec, rebranche-moi un câble.",
                    $"One more thing: you gave me {Reserve:0.0} kg, my tank takes {ReserveMax:0}. I burn a little rolling along, far less than your suit: I've no one to keep breathing. If your suit starts coughing, talk to me: I'll help you out with it. And when I'm dry, plug a cable into me again."));
            mode = Mode.Following;
        }

        /// A cable lying on the ground from `a` to `b`, rising to each end in its last metre.
        static void DrawCable(LineRenderer line, Vector3 a, Vector3 b)
        {
            var wb = World.I ? World.I.Builder : null;
            float len = new Vector2(b.x - a.x, b.z - a.z).magnitude;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.8f), 3, 60);
            line.positionCount = n + 1;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                Vector3 p = Vector3.Lerp(a, b, u);
                if (wb != null)
                {
                    float g = wb.Ground(p.x, p.z).y + 0.05f;
                    float rise = Mathf.Clamp01(1f - (1f - u) * len / 1.2f), start = Mathf.Clamp01(1f - u * len / 0.8f);
                    p.y = Mathf.Max(g, Mathf.Lerp(g, b.y, rise * rise), Mathf.Lerp(g, a.y, start));
                }
                line.SetPosition(i, p);
            }
        }

        // ------------------------------------------------------------ setup

        public static Rover Spawn(Transform player)
        {
            var go = new GameObject("PIP");
            var r = go.AddComponent<Rover>();
            I = r;
            r.player = player;
            r.body = new GameObject("Body").transform;
            r.body.SetParent(go.transform, false);
            r.BuildModel();
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.45f, 0f);
            col.size = new Vector3(0.86f, 0.9f, 0.8f);
            r.BuildBubble();

            // start inside the cabin, behind the closed ramp
            var ship = Ship.Root;
            go.transform.position = ship.TransformPoint(new Vector3(0f, Ship.FloorY, -(Ship.Radius - 1.3f)));
            go.transform.rotation = ship.rotation * Quaternion.Euler(0f, 180f, 0f);
            // hidden until the landing cinematic is over (the lander is still in the sky meanwhile): Begin() shows him
            go.SetActive(false);
            return r;
        }

        /// PIP is always hand-built now (the Stable Fast 3D model was dropped).
        public static bool UseGeneratedModel => false;

        public bool ShowingGenerated { get; private set; }

        void BuildModel()
        {
            foreach (Transform c in body) Destroy(c.gameObject);
            body.DetachChildren();
            wheels.Clear();
            eyes = null;
            Transform model = UseGeneratedModel ? ModelLibrary.Spawn("npc_rover", body) : null;
            ShowingGenerated = model;
            if (model)
            {
                model.localRotation = Quaternion.Euler(0f, 180f, 0f);     // SF3D models face -Z once imported
                head = body;
                var tip = Art.Prim(PrimitiveType.Sphere, "AntennaTip", body, Art.Emissive(new Color(1f, 0.55f, 0.2f), new Color(3f, 1.4f, 0.4f)),
                    new Vector3(0.14f, 1.02f, -0.12f), Vector3.one * 0.05f);
                antennaTip = tip.transform;
            }
            else
            {
                head = BuildProcedural(body, out eyes);
                antennaTip = FindDeep(body, "AntennaTip");
            }
            // wheels: "Wheel" of the hand-built PIP, "WheelL"/"WheelR" nodes of the rigged GLB
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                if (t.name == "Wheel" || t.name == "WheelL" || t.name == "WheelR")
                {
                    var rend = t.GetComponentInChildren<Renderer>();
                    float rad = rend ? Mathf.Max(0.03f, rend.bounds.extents.y) : 0.12f;
                    wheels.Add((t, rad));
                }
            // the track belts, and the marks they leave behind
            var tl = FindDeep(body, "TrackL"); var tr = FindDeep(body, "TrackR");
            beltL = tl ? tl.GetComponent<TrackBelt>() : null;
            beltR = tr ? tr.GetComponent<TrackBelt>() : null;
            var tracks = GetComponent<WheelTracks>();
            if (!tracks) tracks = gameObject.AddComponent<WheelTracks>();
            if (tl && tr) { tracks.wheels = new[] { tl, tr }; tracks.width = 0.13f; }
            else tracks.wheels = wheels.ConvertAll(x => x.t).ToArray();
            tracks.skip = () => mode == Mode.Riding;          // carried in his cradle: his tracks do not touch the ground
        }

        static Transform FindDeep(Transform t, string name)
        {
            foreach (var c in t.GetComponentsInChildren<Transform>(true)) if (c.name == name) return c;
            return null;
        }

        /// Called when the landing cinematic ends (new game), or straight away when loading a game.
        public void Begin(bool newGame)
        {
            gameObject.SetActive(true);
            var d = Game.I.Data;
            if (newGame || !d.roverGreeted) StartCoroutine(Disembark(!d.roverGreeted));
            else
            {
                var w = World.I.Builder;
                var spot = Ship.Root.TransformPoint(ParkSpot);
                transform.position = w.Ground(spot.x, spot.z);
                transform.rotation = Ship.Root.rotation * Quaternion.Euler(0f, 160f, 0f);
                mode = d.roverFueled ? Mode.Following : Mode.Parked;
                if (d.roverFueled && d.pipErgols < 0f) d.pipErgols = ReserveMax;   // (saves from before his reserve)
                if (d.roverFueled && d.pipStay)
                {
                    transform.position = w.Ground(d.pipStayX, d.pipStayZ);
                    mode = Mode.Parked;
                }
            }
            // saves made before the steam engine existed: deliver it now
            if (!newGame && d.objective > 2 && !d.steamDelivered) StartCoroutine(SteamMission());
        }

        IEnumerator Disembark(bool greet)
        {
            if (greet) Game.I.Data.roverGreeted = true;   // the welcome plays once, even if the game is left mid-drive
            mode = Mode.Driving;
            var ship = Ship.Root;
            var w = World.I.Builder;
            var park = ship.TransformPoint(ParkSpot);
            park = w.Ground(park.x, park.z);
            Vector3[] path =
            {
                ship.TransformPoint(new Vector3(0f, Ship.FloorY, -(Ship.Radius - 1.3f))),
                ship.TransformPoint(new Vector3(0f, Ship.FloorY, -(Ship.Radius + 0.2f))),
                ship.TransformPoint(Ship.RampTipLocal + Vector3.up * 0.05f),
                park,
            };
            yield return new WaitForSeconds(0.8f);
            Sfx.Play(Sfx.Chatter, 0.35f, 0.2f);
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1], b = path[i];
                float len = Vector3.Distance(a, b);
                bool last = i == path.Length - 1;
                for (float t = 0f; t < len; t += Time.deltaTime * 1.8f)
                {
                    Vector3 p = Vector3.Lerp(a, b, t / len);
                    if (last) p.y = w.Ground(p.x, p.z).y;
                    transform.position = p;
                    Vector3 dir = b - a; dir.y = 0f;
                    float pitch = last ? 0f : Mathf.Atan2(a.y - b.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
                    if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(pitch, 0f, 0f);
                    yield return null;
                }
            }
            transform.position = park;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            mode = Game.I.Data.roverFueled ? Mode.Following : Mode.Parked;
            if (!greet) yield break;
            Say((L.En ? "Beep-beep! Hello, commander! I'm PIP, your assistance rover, your best friend and, statistically, your only friend on this planet. Congratulations, you chose very well." : "Bip-bip ! Bonjour, commandant ! Je suis PIP, ton rover d'assistance, ton meilleur ami et, statistiquement, ton seul ami sur cette planète. Félicitations, tu as très bien choisi."));
            Say((L.En ? "Do you know why we landed here? The big crater right next to us: its slopes are made of ice, the largest lens in Arcadia. The UN picked the spot. I would have picked a beach." : "Tu sais pourquoi on s'est posés ici ? Le grand cratère juste à côté : ses pentes sont faites de glace, la plus grosse lentille d'Arcadia. L'ONU a choisi l'endroit. Moi, j'aurais choisi une plage."));
            Say((L.En ? "Ice is our water, our propellant, our oxygen. In short, it's life. No pressure." : "La glace, c'est notre eau, nos ergols, notre oxygène. Bref, c'est la vie. Aucune pression."));
            Say((L.En ? "Bad news: my propellant tanks are empty. I'm staying parked here, at the foot of the ramp. Bravely." : "Mauvaise nouvelle : mes réservoirs d'ergols sont vides. Je reste garé ici, au pied de la rampe. Courageusement."));
            Say((L.En ? "Good news: the UN will send us a steam engine as soon as we have something to run it on. It'll have less personality than me. Everyone has less personality than me." : "Bonne nouvelle : l'ONU nous envoie une machine à vapeur dès qu'on aura de quoi la faire tourner. Elle aura moins de personnalité que moi. Tout le monde a moins de personnalité que moi."));
            if (!Game.I.Data.flagPlanted)
                Say((L.En ? "But first, tradition: plant the UN flag outside, wherever you like! Choose well, there will be photos. There will be no photos." : "Mais d'abord, la tradition : plante le drapeau de l'ONU dehors, où tu veux ! Choisis bien, il y aura des photos. Il n'y aura pas de photos."));
            else
                Say((L.En ? "First mission: extract water! Mine the blue-grey ice blocks. I'll turn it into propellant. I do the hard part, you get the glory." : "Première mission : extraire de l'eau ! Pioche les blocs de glace bleu-gris. Je la transformerai en ergols. Je fais la partie difficile, je te laisse la gloire."));
        }

        // ------------------------------------------------------------ story

        /// Hooked on every completed objective step.
        static string[] Cheers => new[]
        {
            (L.En ? "Well played! I saw everything, I'll testify in your favour. Next step: {0}." : "Bien joué ! J'ai tout vu, je témoignerai en ta faveur. Étape suivante : {0}."),
            (L.En ? "Bravo! I expected nothing less. Actually, I did expect less. Much less. Next step: {0}." : "Bravo ! Je n'en attendais pas moins. En fait si, j'en attendais moins. Beaucoup moins. Étape suivante : {0}."),
            (L.En ? "Success recorded. I'm adding it to your file, next to the rest. The rest is thicker. Next step: {0}." : "Succès enregistré. Je l'ajoute à ton dossier, à côté du reste. Le reste est plus épais. Étape suivante : {0}."),
            (L.En ? "Incredible! Well, credible. Let's say honourable. Right, it's done. Next step: {0}." : "Incroyable ! Enfin, crédible. Disons honorable. Bon, c'est fait. Étape suivante : {0}."),
            (L.En ? "You're making progress! I'll tell the UN. They'll say \"who?\". I'll show them a photo. Next step: {0}." : "Tu progresses ! Je le dirai à l'ONU. Ils diront « qui ? ». Je leur montrerai une photo. Étape suivante : {0}."),
            (L.En ? "Mission accomplished! I made a little victory noise. Beep. And a second one, just for me. Beep. Next step: {0}." : "Mission accomplie ! J'ai fait un petit bruit de victoire. Bip. Et un deuxième, juste pour moi. Bip. Étape suivante : {0}."),
            (L.En ? "Excellent work! I'm claiming thirty percent of the credit, for moral support. Next step: {0}." : "Excellent travail ! Je m'attribue trente pour cent du mérite, pour le soutien moral. Étape suivante : {0}."),
            (L.En ? "That's done! And nobody exploded. I'm logging it as a total victory. Next step: {0}." : "Ça, c'est fait ! Et personne n'a explosé. Je note ça comme une victoire totale. Étape suivante : {0}."),
        };

        public static void OnStepDone(int index)
        {
            if (!I) return;
            var d = Game.I.Data;
            if (index == 0)
            {
                // the flag stands: now the real work starts
                I.Say((L.En ? "Beep! Mars is officially a UN mission. The flag is standing: that's already better than the last three." : "Bip ! Mars est officiellement une mission de l'ONU. Le drapeau tient debout : c'est déjà mieux que les trois précédents."));
                I.Say(L.T("Retiens bien une chose, commandant : ici, tout commence par la glace. La glace devient de l'eau, l'eau devient des ergols, et les ergols, c'est tout : ton air, les machines, et moi. Pas de glace, pas de rien.",
                          "Remember one thing, commander: here, everything starts with ice. Ice becomes water, water becomes propellant, and propellant is everything: your air, the machines, and me. No ice, no nothing."));
                // straight to the point: the suit is running on what it has, and the ice is where the rest comes from
                I.Say(L.T("Ta combinaison n'a que quelques minutes d'ergols, et mes réservoirs sont vides. Seule la pioche est restée dans ta combinaison : prends-la (touche 2) et va piocher ces blocs de glace bleu-gris. La boussole t'en montre un.",
                          "Your suit only has a few minutes of propellant, and my tanks are empty. Only the pick stayed in your suit: take it (key 2) and go and mine those blue-grey ice blocks. The compass shows you one."));
                return;
            }
            if (index == 1)
            {
                // the ice is in the tank: where it goes now, and the button that makes it count
                I.Say(L.T("Ta cuve est pleine de glace fondue ! Mais ce n'est pas encore des ergols, c'est des bagages. Rentre au vaisseau, flanc droit : approche-toi de la trémie, l'entonnoir à grille, elle vide ta cuve toute seule.",
                          "Your tank is full of melted ice! But it isn't propellant yet, it's luggage. Back to the lander, right flank: walk up to the hopper, the funnel with a grille, it empties your tank by itself."));
                I.Say(L.T("Puis appuie sur le gros bouton orange ERGOLS et regarde la jauge : l'eau devient des ergols. Je ne touche à rien. C'est ton moment. Et si ça explose, c'est aussi ton moment.",
                          "Then press the big orange PROPELLANT button and watch the gauge: the water becomes propellant. I'm not touching anything. This is your moment. And if it explodes, that's your moment too."));
                return;
            }
            if (index == Objectives.BubbleStep - 1 && !Discoveries.Found("bubble"))
                I.Say(L.T("Maintenant, on peut penser à Mars. L'ONU a largué ton équipement en parachute autour de la base : le lanceur de bulles est tombé tout près. La boussole te montre sa caisse.",
                          "Now we can think about Mars. The UN parachuted your equipment around the base: the bubble launcher landed close by. The compass shows you its crate."));
            if (index == Objectives.BubbleStep && !Discoveries.Found("scanner"))
                I.Say(L.T("Pour fouiller le sol, il faut le scanner de zone. Sa caisse est tombée un peu plus loin que les autres : la boussole te la montre.",
                          "To dig the ground you need the area scanner. Its crate landed a bit further than the others: the compass shows you."));
            if (index == 2 && !d.steamDelivered)
            {
                I.StartCoroutine(I.SteamMission());
                return;
            }
            if (Demo.On && index + 1 >= Demo.Steps)
            {
                // the demo's last step: no "next step" to announce
                I.Say(L.T("Le cratère de glace ! Bip ! Toute cette eau… Commandant, je crois qu'on tient quelque chose. Le reste de la mission arrive avec le jeu complet. Moi, je reste là. Je garde la glace.",
                          "The ice crater! Beep! All that water… Commander, I think we're onto something. The rest of the mission comes with the full game. I'll stay here. I'll guard the ice."));
                return;
            }
            if (index == Objectives.TutorialSteps - 1)
            {
                I.Say(L.T("Le cratère de glace ! Bip ! Commandant, la formation est finie : à partir de maintenant, Mars est à toi. L'ONU ne demande plus que des chiffres : de l'oxygène, de l'azote, de l'humidité. Le froid, lui, recule tout seul quand l'air s'épaissit.",
                          "The ice crater! Beep! Commander, training is over: from now on, Mars is yours. The UN only asks for numbers now: oxygen, nitrogen, humidity. The cold backs off by itself as the air thickens."));
                I.Say(L.T("Pour le reste… explore. Il paraît que cette planète cache des choses. L'ONU distribue des succès secrets à ceux qui les trouvent. Je ne sais pas lesquels. Vraiment. Bon, un peu.",
                          "As for the rest… explore. They say this planet hides things. The UN hands out secret achievements to whoever finds them. I don't know which. Really. Well, a bit."));
                return;
            }
            var next = Objectives.Current;
            if (next != null) I.Say(string.Format(Cheers[Random.Range(0, Cheers.Length)], next.title));
        }

        IEnumerator SteamMission()
        {
            Say(L.T("Tes premiers ergols ! Glace, trémie, bouton : tu as tout compris. Hydrogène dans les réserves, oxygène dans l'air, et personne n'a explosé. Retiens ce trajet : c'est lui qui nous garde en vie, toi, moi et les machines.",
                    "Your first propellant! Ice, hopper, button: you've got it. Hydrogen into the reserves, oxygen into the air, and nobody exploded. Remember that route: it's what keeps us alive, you, me and the machines."));
            yield return new WaitForSeconds(4f);
            Game.I.Data.hydrogen = Mathf.Max(Game.I.Data.hydrogen, 2.5f);      // (the UN tops the reserve up for the delivery)
            Game.I.RaiseChanged();
            Say((L.En ? "I've told the UN. The steam engine is on its way… look at the sky! And a little to the side, just in case." : "J'ai prévenu l'ONU. La machine à vapeur arrive… regarde le ciel ! Et un peu sur le côté, au cas où."));
            yield return new WaitForSeconds(3f);
            SteamDelivery.Launch();
        }

        public void SteamLanded()
        {
            Say((L.En ? "Delivery successful! It burns propellant to release water vapour into the air. Nobody got crushed. This time. Good thing I parked far away. I always park far away. That's my secret." : "Livraison réussie ! Elle brûle les ergols pour relâcher de la vapeur d'eau dans l'air. Personne n'a été écrasé. Cette fois. J'ai bien fait de me garer loin. Je me gare toujours loin. C'est mon secret."));
            if (!Game.I.Data.roverFueled)
                Say(L.T($"Et si tu me branches un câble de la prise d'ergols, avec {FuelCost:0.0} kg en réserve, je pourrai enfin te suivre… et commander du matériel avec mon antenne ! Je promets de peu parler. Enfin, de moins parler. Enfin, de parler autant, mais plus loin derrière.",
                        $"And if you plug a cable from the propellant inlet into me, with {FuelCost:0.0} kg in reserve, I'll finally be able to follow you… and order equipment with my antenna! I promise to barely talk. Well, to talk less. Well, to talk as much, but further behind."));
        }

        // ---------------------------------------------------------- movement

        void Update()
        {
            float dt = Time.deltaTime;
            UpdateBubble(dt);
            AnimateAntenna(dt);
            if (!player || UI.Title) return;
            if (Ride()) return;
            if (Dock()) return;
            Burn(dt);
            if (mode == Mode.Parked)
            {
                if (homing) { DriveHome(dt); return; }
                CheckGoHome();
                Idle(dt);
                return;
            }
            if (mode != Mode.Following) return;
            var w = World.I.Builder;
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            Vector3 pos = transform.position;
            Vector3 toPlayer = Flat(player.position - pos);
            Vector3 goal;
            float stopAt;
            {
                if (toPlayer.magnitude > 70f)
                {
                    // too far behind (jetpack...): catch up out of sight
                    Vector3 p = player.position - player.forward * 8f;
                    transform.position = PushOut(w.Ground(p.x, p.z));
                    return;
                }
                // trail behind and to the right, and simply wait while already close enough
                goal = player.position - Flat(player.forward).normalized * 3.6f + Flat(player.right).normalized * 2f;
                stopAt = toPlayer.magnitude < 5.5f ? 99f : 0.8f;
            }
            Vector3 to = Flat(goal - pos);
            float dist = to.magnitude;
            bool moving = dist > stopAt;
            if (moving)
            {
                float speed = Mathf.Clamp(dist * 1.2f, 1f, 6.5f);
                Vector3 step = to.normalized * Mathf.Min(dist, speed * dt);
                // steer round machines, rocks and props instead of driving through them; never into the astronaut
                step = Steer(pos, step);
                if (Flat(player.position - (pos + step)).magnitude < KeepAway) step = Vector3.zero;
                pos += step;
                if (step.sqrMagnitude > 0f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), dt * 6f);
                else moving = false;
            }
            if (!moving)
            {
                Vector3 look = Flat(player.position - pos);
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), dt * 3f);
            }
            // keep out of the lander's hull
            Vector3 fromShip = Flat(pos - Ship.Root.position);
            if (fromShip.magnitude < Ship.Radius + 1.6f) pos = Ship.Root.position + fromShip.normalized * (Ship.Radius + 1.6f);
            pos.x = Mathf.Clamp(pos.x, 30f, WorldBuilder.Size - 30f); pos.z = Mathf.Clamp(pos.z, 30f, WorldBuilder.Size - 30f);
            pos.y = w.Ground(pos.x, pos.z).y;
            if (moving) { pos = PushOut(pos); pos.y = w.Ground(pos.x, pos.z).y; }
            transform.position = pos;
            Wobble(dt, moving);
        }

        // ------------------------------------------------------- collisions

        static readonly float[] SteerAngles = { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 125f, -125f };
        static readonly RaycastHit[] castHits = new RaycastHit[16];
        static readonly Collider[] overlapHits = new Collider[16];

        bool Solid(Collider c) =>
            c && !c.isTrigger && !(c is TerrainCollider) && !c.transform.IsChildOf(transform) && !(player && c.transform.IsChildOf(player));

        /// True when PIP's body (a capsule above the wheels) would hit something solid moving `dist` along `dir`.
        bool Blocked(Vector3 pos, Vector3 dir, float dist)
        {
            Vector3 a = pos + Vector3.up * 0.42f, b = pos + Vector3.up * 0.8f;
            int n = Physics.CapsuleCastNonAlloc(a, b, 0.42f, dir, castHits, dist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Solid(castHits[i].collider) && castHits[i].distance > 0f) return true;   // already touching: PushOut handles it
            return false;
        }

        /// Keeps the step when the way is clear, otherwise turns it towards the closest free direction.
        Vector3 Steer(Vector3 pos, Vector3 step)
        {
            float len = step.magnitude;
            if (len < 1e-5f) return step;
            Vector3 dir = step / len;
            for (int i = 0; i < SteerAngles.Length; i++)
            {
                Vector3 d = Quaternion.Euler(0f, SteerAngles[i], 0f) * dir;
                if (!Blocked(pos, d, len + 0.45f)) return d * len * (i == 0 ? 1f : 0.8f);
            }
            return Vector3.zero;
        }

        /// Moves PIP out of anything solid it ended up inside (catch-up jump, a machine built on top of it...).
        Vector3 PushOut(Vector3 pos)
        {
            var box = GetComponent<BoxCollider>();
            if (!box) return pos;
            var rot = transform.rotation;
            for (int iter = 0; iter < 3; iter++)
            {
                int n = Physics.OverlapBoxNonAlloc(pos + rot * box.center, box.size * 0.5f, overlapHits, rot, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool moved = false;
                for (int i = 0; i < n; i++)
                {
                    var c = overlapHits[i];
                    if (!Solid(c)) continue;
                    if (!Physics.ComputePenetration(box, pos, rot, c, c.transform.position, c.transform.rotation, out var d, out var depth)) continue;
                    d.y = 0f;
                    if (d.sqrMagnitude < 1e-6f) continue;
                    pos += d.normalized * (depth + 0.02f);
                    moved = true;
                }
                if (!moved) break;
            }
            return pos;
        }

        /// He burns his own tank out there (no more free top-ups: only a cable from the lander's reserves fills it).
        /// Dry, he stops following: far out he crawls back to the foot of the ramp on his batteries, and waits there.
        void Burn(float dt)
        {
            var d = Game.I.Data;
            if (!d.roverFueled || filling || route != null || IntroSequence.Playing || UI.Cinematic) return;
            if (Reserve > 0.001f)
            {
                float rate = mode == Mode.Following || homing ? BurnRate : mode == Mode.Parked ? BurnRate / 3f : 0f;
                d.pipErgols = Mathf.Max(0f, Reserve - rate * dt);
                if (Reserve > 0.001f) return;
                d.pipErgols = 0f;
                Sfx.Play(Sfx.Zap, 0.3f, 0.1f);
                Say(L.T("Bip… bip… Réservoir à sec, commandant. Je rentre au vaisseau sur mes batteries, tout doucement. Branche-moi un câble de la prise d'ergols là-bas, et je repars.",
                        "Beep… beep… Tank dry, commander. I'm heading back to the lander on my batteries, very slowly. Plug a cable from the propellant inlet into me there, and I'm off again."));
                Game.I.RaiseChanged();
            }
            // dry: no more following; back home if he is not there already
            if (mode == Mode.Following)
            {
                mode = Mode.Parked;
                d.pipStay = false;
                homing = Flat(transform.position - HomeSpot()).magnitude > 6f;
            }
        }

        /// Told to stay far from the lander, and a whole sol has gone by: he goes home by himself (out of sight he
        /// is simply there; in sight he drives back).
        void CheckGoHome()
        {
            var d = Game.I.Data;
            if (!d.roverFueled || !d.pipStay || !Ship.Root || d.sol < d.pipStaySol + 1) return;
            Vector3 home = HomeSpot();
            if (Flat(transform.position - home).magnitude < 40f) return;
            Game.I.Notify(L.T("PIP a attendu un sol entier : il rentre tout seul au vaisseau. Il t'attendra au pied de la rampe.",
                              "PIP waited a whole sol: he's going home to the lander by himself. He'll wait for you at the foot of the ramp."), new Color(0.55f, 0.85f, 1f));
            if (Flat(player.position - transform.position).magnitude > 70f) ArriveHome(home);
            else homing = true;
        }

        Vector3 HomeSpot()
        {
            var p = Ship.Root.TransformPoint(ParkSpot);
            return World.I.Builder.Ground(p.x, p.z);
        }

        void DriveHome(float dt)
        {
            Vector3 home = HomeSpot(), pos = transform.position;
            Vector3 to = Flat(home - pos);
            if (to.magnitude < 1.5f || Flat(player.position - pos).magnitude > 70f) { ArriveHome(home); return; }
            Vector3 step = Steer(pos, to.normalized * Mathf.Min(to.magnitude, (Dry ? 1.4f : 3.5f) * dt));     // dry: crawling on his batteries
            pos += step;
            if (step.sqrMagnitude > 0f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), dt * 5f);
            Vector3 fromShip = Flat(pos - Ship.Root.position);
            if (fromShip.magnitude < Ship.Radius + 1.6f) pos = Ship.Root.position + fromShip.normalized * (Ship.Radius + 1.6f);
            pos.y = World.I.Builder.Ground(pos.x, pos.z).y;
            transform.position = PushOut(pos);
            Wobble(dt, step.sqrMagnitude > 0f);
        }

        void ArriveHome(Vector3 home)
        {
            var d = Game.I.Data;
            transform.position = PushOut(home);
            transform.rotation = Ship.Root.rotation * Quaternion.Euler(0f, 160f, 0f);
            d.pipStayX = home.x;
            d.pipStayZ = home.z;
            d.pipStaySol = d.sol;
            homing = false;
            mode = Mode.Parked;
        }

        /// Parked at the base: only turns on the spot to watch the astronaut when they are around.
        void Idle(float dt)
        {
            Vector3 look = Flat(player.position - transform.position);
            if (look.magnitude < 18f && look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look.normalized), dt * 1.5f);
            Wobble(dt, false);
        }

        void Wobble(float dt, bool moving)
        {
            bob += dt * (moving ? 14f : 3f);
            body.localPosition = Vector3.up * Mathf.Abs(Mathf.Sin(bob)) * (moving ? 0.02f : 0.008f);
            if (head != body && player)
            {
                // the head turns towards the astronaut, within a comfortable range
                Vector3 hl = player.position + Vector3.up * 1.6f - head.position;
                Vector3 local = transform.InverseTransformDirection(hl.normalized);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70f, 70f);
                float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(local.y, -1f, 1f)) * Mathf.Rad2Deg, -30f, 25f);
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(pitch, yaw, 0f), dt * 5f);
            }
            // blink
            if (eyes != null)
            {
                blinkAt -= dt;
                float k = blinkAt < 0.14f ? Mathf.Abs(blinkAt - 0.07f) / 0.07f : 1f;
                if (blinkAt < 0f) blinkAt = Random.Range(2.5f, 6f);
                foreach (var e in eyes) if (e) e.localScale = new Vector3(1f, Mathf.Max(0.08f, k), 1f);
            }
        }

        void AnimateAntenna(float dt)
        {
            if (!antennaTip || Game.I == null) return;
            antennaPulse = Mathf.Max(0f, antennaPulse - dt);
            bool on = Game.I.Data.roverFueled;
            float s = 0.05f * (1f + (on ? 0.25f * Mathf.Sin(Time.time * 4f) : 0f) + antennaPulse * 0.8f * Mathf.Abs(Mathf.Sin(Time.time * 18f)));
            antennaTip.localScale = Vector3.one * s;
            antennaTip.gameObject.SetActive(on || antennaPulse > 0f || Mathf.Repeat(Time.time, 2.5f) < 0.15f);
        }

        /// Both wheels on the ground: PIP stands on the terrain under each wheel and leans with the slope across
        /// its axle (it balances on its two wheels, so it stays upright front to back).
        void FitToGround()
        {
            var w = World.I ? World.I.Builder : null;
            if (w == null) return;
            Vector3 f = transform.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) return;
            var q = Quaternion.LookRotation(f.normalized);
            Vector3 r = q * Vector3.right, fw = q * Vector3.forward, p = transform.position;
            const float half = 0.33f, len = 0.22f;
            // the tracks lie on the ground: across (left / right) and along (front / back)
            float hl = w.Ground(p.x - r.x * half, p.z - r.z * half).y, hr = w.Ground(p.x + r.x * half, p.z + r.z * half).y;
            float hf = w.Ground(p.x + fw.x * len, p.z + fw.z * len).y, hb = w.Ground(p.x - fw.x * len, p.z - fw.z * len).y;
            p.y = (hl + hr + hf + hb) * 0.25f;
            float roll = Mathf.Atan2(hr - hl, half * 2f) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(hb - hf, len * 2f) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(p, q * Quaternion.Euler(pitch, 0f, roll));
        }

        static bool boardedOnce, dockedOnce;
        Coroutine route;

        /// Aboard the lander: PIP follows the commander up the ramp to his charging bay in the cabin and waits there,
        /// plugged in, until they go out; then he rolls back down and follows again.
        bool Dock()
        {
            if (route != null) return true;                       // on his way in or out
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            if (mode == Mode.Following && inside && ShipInterior.PipBay) { route = StartCoroutine(GoToBay()); return true; }
            if (mode != Mode.Docked) return false;
            if (!inside) { route = StartCoroutine(LeaveBay()); return true; }
            antennaPulse = Mathf.Max(antennaPulse, 0.2f + 0.2f * Mathf.Sin(Time.time * 1.5f));   // slow charging blink
            Sfx.Charging(0.35f, 0.6f);
            return true;
        }

        /// The way between the ground at the foot of the ramp and the bay, through the hatch.
        Vector3[] BayPath()
        {
            var ship = Ship.Root;
            Vector3 entry = ShipInterior.PipBay.TransformPoint(new Vector3(0f, 0f, -0.9f));
            return new[]
            {
                ship.TransformPoint(Ship.RampTipLocal + Vector3.up * 0.05f),
                ship.TransformPoint(new Vector3(0f, Ship.FloorY, -(Ship.Radius + 0.2f))),
                ship.TransformPoint(new Vector3(0f, Ship.FloorY, -(Ship.Radius - 1.3f))),
                entry,
                ShipInterior.PipRestPos,
            };
        }

        IEnumerator GoToBay()
        {
            mode = Mode.Driving;
            var w = World.I.Builder;
            var bay = BayPath();
            // far out on the plain: he catches up out of sight first
            if (Flat(bay[0] - transform.position).magnitude > 30f)
            {
                var p = Ship.Root.TransformPoint(ParkSpot);
                transform.position = w.Ground(p.x, p.z);
            }
            var path = new Vector3[bay.Length + 1];
            path[0] = transform.position;
            for (int i = 0; i < bay.Length; i++) path[i + 1] = bay[i];
            yield return Travel(path, 0);
            transform.rotation = ShipInterior.PipRestRot;
            mode = Mode.Docked;
            ShipInterior.PipCharging(true);
            Sfx.Play(Sfx.Clink, 0.4f, 0.1f);
            if (!dockedOnce) { dockedOnce = true; Say((L.En ? "I'm plugging into my module to recharge. Don't touch anything. Especially not me. I'll wait for you here! Don't leave without saying goodbye. I'd know." : "Je me branche dans mon module pour recharger. Ne touche à rien. Surtout pas à moi. Je t'attends ici ! Ne pars pas sans dire au revoir. Je le saurais.")); }
            route = null;
        }

        IEnumerator LeaveBay()
        {
            mode = Mode.Driving;
            ShipInterior.PipCharging(false);
            var w = World.I.Builder;
            var bay = BayPath();
            var path = new Vector3[bay.Length + 1];
            for (int i = 0; i < bay.Length; i++) path[i] = bay[bay.Length - 1 - i];
            var park = Ship.Root.TransformPoint(ParkSpot);
            path[bay.Length] = w.Ground(park.x, park.z);
            yield return Travel(path, path.Length - 2);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            mode = Mode.Following;
            route = null;
        }

        /// Rolls along the points; the leg starting at index `groundLeg` hugs the terrain.
        IEnumerator Travel(Vector3[] path, int groundLeg)
        {
            var w = World.I.Builder;
            for (int i = 1; i < path.Length; i++)
            {
                Vector3 a = path[i - 1], b = path[i];
                bool ground = i - 1 == groundLeg;             // leg i runs from point i-1 to point i
                float len = Vector3.Distance(a, b);
                for (float t = 0f; t < len; t += Time.deltaTime * 2.2f)
                {
                    Vector3 p = Vector3.Lerp(a, b, t / len);
                    if (ground) p.y = w.Ground(p.x, p.z).y;
                    transform.position = p;
                    Vector3 dir = b - a; dir.y = 0f;
                    float pitch = ground ? 0f : Mathf.Atan2(a.y - b.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
                    if (dir.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(pitch, 0f, 0f), Time.deltaTime * 8f);
                    yield return null;
                }
            }
            transform.position = path[path.Length - 1];
        }

        /// In the lunar rover: PIP rides in his cradle on the right while the astronaut drives, and gets off with them.
        bool Ride()
        {
            bool driving = LunarRover.Driving;
            if (mode == Mode.Following && driving && Flat(LunarRover.I.transform.position - transform.position).magnitude < 60f)
            {
                mode = Mode.Riding;
                var c = GetComponent<Collider>();
                if (c) c.enabled = false;
                Sfx.Play(Sfx.Beep, 0.4f, 0.1f);
                if (!boardedOnce) { boardedOnce = true; Say((L.En ? "I'm getting in! The UN even fitted a seat with my name on it. Well, my serial number. Same thing. Hold on, I'm driving mentally." : "Je monte ! L'ONU m'a même installé un siège à mon nom. Enfin, à mon numéro de série. C'est pareil. Accroche-toi, je conduis mentalement.")); }
            }
            if (mode != Mode.Riding) return false;
            if (driving) return true;
            // the astronaut got off: PIP rolls down on the other side
            mode = Mode.Following;
            var col = GetComponent<Collider>();
            if (col) col.enabled = true;
            if (LunarRover.I)
            {
                var r = LunarRover.I.transform;
                Vector3 side = r.position + r.right * 2.2f - r.forward * 0.5f;
                transform.position = PushOut(World.I.Builder.Ground(side.x, side.z));
                transform.rotation = Quaternion.LookRotation(Flat(r.forward).normalized);
            }
            return false;
        }

        /// Rolls the wheels by the distance actually travelled (works for driving, following and the ramp).
        void LateUpdate()
        {
            if (mode == Mode.Riding)
            {
                // sitting on the deck of his cradle, carried along
                var seat = LunarRover.I ? LunarRover.I.transform.Find("PipSeat") : null;
                if (seat) transform.SetPositionAndRotation(seat.position, seat.rotation);
                if (motor) motor.volume = Mathf.MoveTowards(motor.volume, 0f, Time.deltaTime * 2f);   // carried: his motor rests
                if (dirt) dirt.volume = Mathf.MoveTowards(dirt.volume, 0f, Time.deltaTime * 2f);
                lastPos = transform.position;
                lastYaw = transform.eulerAngles.y;
                return;
            }
            if (mode == Mode.Following || mode == Mode.Parked) FitToGround();
            Vector3 p = transform.position;
            float d = Vector3.Dot(p - lastPos, transform.forward);
            // his motor: a servo whine that rises with his speed
            // rolling, he hums like when he charges (no gravel noise: it grated)
            if (!motor) motor = Quiet(Sfx.Loop3D(Sfx.ChargeLoop, transform, 0f, 30f));
            if (motor)
            {
                float sp = Mathf.Abs(d) < 2f ? Mathf.Abs(d) / Mathf.Max(Time.deltaTime, 1e-4f) : 0f;
                float want = Mathf.Clamp01(sp / 4f);
                motor.volume = Mathf.MoveTowards(motor.volume, want * 0.13f, Time.deltaTime * 2f);
                motor.pitch = Mathf.MoveTowards(motor.pitch, 0.85f + 0.5f * want, Time.deltaTime * 2f);
                bool onGround = mode == Mode.Following || mode == Mode.Parked;
                if (dirt)
                {
                    dirt.volume = Mathf.MoveTowards(dirt.volume, onGround ? want * 0.2f : 0f, Time.deltaTime * 2.5f);
                    dirt.pitch = Mathf.MoveTowards(dirt.pitch, 0.6f + 0.6f * want, Time.deltaTime * 2f);   // the links clack faster as he speeds up
                }
            }
            float yaw = transform.eulerAngles.y, dYaw = Mathf.DeltaAngle(lastYaw, yaw) * Mathf.Deg2Rad;
            lastPos = p;
            lastYaw = yaw;
            if (Mathf.Abs(d) > 2f) return;                               // ignore teleports
            // turning on the spot: one track runs forwards, the other backwards
            float dl = d + dYaw * 0.33f, dr = d - dYaw * 0.33f;
            if (Mathf.Abs(dl) < 1e-5f && Mathf.Abs(dr) < 1e-5f) return;
            foreach (var (t, rad) in wheels)
            {
                if (!t) continue;
                bool left = Vector3.Dot(t.position - p, transform.right) < 0f;
                t.Rotate(transform.right, (left ? dl : dr) / rad * Mathf.Rad2Deg, Space.World);
            }
            if (beltL) beltL.Advance(dl);
            if (beltR) beltR.Advance(dr);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// His sounds are heard close by only: full within 2 m, gone by 30 m (no longer the loudest thing on Mars).
        static AudioSource Quiet(AudioSource a)
        {
            if (!a) return a;
            a.spatialBlend = 1f;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 2f;
            a.maxDistance = 30f;
            return a;
        }

        // ------------------------------------------------------------ speech

        /// Queues a line; a line already on screen or waiting is not queued twice (no more parrot loops).
        public void Say(string s)
        {
            s = UI.NoKeys(s);
            if (s == current || lines.Contains(s) || lines.Count >= 6) return;
            lines.Enqueue(s);
        }

        // PIP's comm window on the visor: a modern chat window, written like an old mainframe terminal (TSO/ISPF):
        // monospaced capitals in phosphor green, reverse-video header, the previous lines greyed, a block cursor,
        // the COMMAND ===> line at the bottom.
        Text headerText, historyText;
        readonly List<string> history = new List<string>();
        static readonly Color Phosphor = new Color(0.45f, 1f, 0.55f);
        static readonly Color CommCyan = new Color(0.35f, 0.88f, 0.95f);
        static Font mono;
        static Font Mono => mono ? mono : (mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 18) ?? UI.Font);

        Text MonoLabel(Transform parent, int size, Color c)
        {
            var t = UI.Label(parent, "", size, c, TextAnchor.UpperLeft);
            t.font = Mono;
            t.supportRichText = true;
            return t;
        }

        void BuildBubble()
        {
            var canvas = HUD.CreateCanvas("PIP", 3);
            var bg = UI.Panel(canvas.transform, "Comm", new Color(0.01f, 0.035f, 0.03f, 0.8f));
            bg.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 196f), new Vector2(780f, 182f));
            var o = bg.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(CommCyan.r, CommCyan.g, CommCyan.b, 0.55f);
            o.effectDistance = new Vector2(1.5f, -1.5f);

            var bar = UI.Panel(bg.transform, "Header", new Color(CommCyan.r, CommCyan.g, CommCyan.b, 0.9f));
            bar.sprite = null;
            bar.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(780f, 24f));
            headerText = MonoLabel(bar.transform, 16, new Color(0.01f, 0.05f, 0.05f));
            headerText.alignment = TextAnchor.MiddleLeft;
            headerText.rectTransform.Stretch(10f, 0f, 10f, 0f);

            historyText = MonoLabel(bg.transform, 16, new Color(Phosphor.r, Phosphor.g, Phosphor.b, 0.42f));
            historyText.rectTransform.Stretch(14f, 96f, 14f, 30f);
            bubbleText = MonoLabel(bg.transform, 19, Phosphor);
            bubbleText.rectTransform.Stretch(14f, 30f, 14f, 84f);
            var cmd = MonoLabel(bg.transform, 15, new Color(Phosphor.r, Phosphor.g, Phosphor.b, 0.55f));
            cmd.text = "COMMAND ===> <color=#ffffff>_</color>                                  SCROLL ===> CSR";
            cmd.rectTransform.Place(new Vector2(0f, 0f), new Vector2(14f, 8f), new Vector2(752f, 20f));
            var gr = cmd.GetComponent<RectTransform>(); gr.pivot = new Vector2(0f, 0f);
            bubble = bg.gameObject;
            bubble.SetActive(false);
        }

        void UpdateBubble(float dt)
        {
            bool canShow = !UI.Title && !UI.Cinematic && !UI.MenuOpen && !UI.Paused;
            if (current == null)
            {
                if (lines.Count == 0 || !canShow) { if (bubble.activeSelf) bubble.SetActive(false); return; }
                current = lines.Dequeue();
                shown = 0f;
                holdUntil = -1f;
                Sfx.Play(Sfx.SquelchIn, 0.35f, 0.05f);          // the radio keys in: "kshh-k"
                Sfx.Play(Sfx.Beep, 0.25f, 0.2f);
            }
            bubble.SetActive(canShow);
            if (!canShow) return;
            var d = Game.I.Data;
            float hours = d.dayTime * 24.6f;
            headerText.text = (L.En ? $" PIP-01 ─ RADIO LINK ─ CHANNEL 07          SOL {d.sol:000}   {(int)hours:00}:{(int)(hours % 1f * 60f):00} " : $" PIP-01 ─ LIAISON RADIO ─ CANAL 07          SOL {d.sol:000}   {(int)hours:00}:{(int)(hours % 1f * 60f):00} ");
            var hb = new System.Text.StringBuilder();
            foreach (var h in history) hb.Append("PIP> ").Append(h).AppendLine();
            historyText.text = hb.ToString();

            string text = current.ToUpperInvariant();
            int before = Mathf.FloorToInt(shown);
            shown = Mathf.Min(text.Length, shown + dt * 45f);
            int after = Mathf.FloorToInt(shown);
            if (after / 3 != before / 3 && after < text.Length && text[after] != ' ') Sfx.PlayChirp(0.16f);     // his voice: little chirps
            bool blink = Mathf.Repeat(Time.time, 0.8f) < 0.45f;
            bubbleText.text = "PIP> " + text.Substring(0, after) + (blink || after < text.Length ? "█" : "<color=#00000000>█</color>");
            if (after >= text.Length && holdUntil < 0f)
            {
                holdUntil = Time.time + 2.2f + text.Length * 0.03f;
                Sfx.Play(Sfx.SquelchOut, 0.3f, 0.05f);         // and out: "k-shh"
            }
            if (holdUntil > 0f && Time.time > holdUntil)
            {
                history.Add(text.Length > 70 ? text.Substring(0, 67) + "..." : text);
                while (history.Count > 2) history.RemoveAt(0);
                current = null;
            }
        }

        // -------------------------------------------------------------- model

        /// PIP, built in code: halfway between the old blocky toy and the generated 3D model. Soft rounded white
        /// shells, a dark visor with two big camera eyes, big bronze wheels with orange hubs that really spin,
        /// an orange chest button, a small cyan screen and a bronze antenna. Faces +Z.
        public static Transform BuildProcedural(Transform t, out Transform[] eyes)
        {
            var white = Art.Panel(new Color(0.94f, 0.94f, 0.92f), 0.6f, 0.15f);
            var whiteShade = Art.Panel(new Color(0.8f, 0.8f, 0.79f), 0.5f, 0.2f);
            var orange = Art.Lit(new Color(1f, 0.5f, 0.16f), 0.55f);
            var bronze = Art.Lit(new Color(0.78f, 0.52f, 0.28f), 0.75f, 0.9f);
            var rubber = Art.Lit(new Color(0.16f, 0.13f, 0.12f), 0.25f);
            var visor = Art.Lit(new Color(0.05f, 0.05f, 0.06f), 0.92f, 0.2f);
            var lens = Art.Lit(new Color(0.02f, 0.02f, 0.025f), 0.97f, 0.4f);
            var shine = Art.Emissive(Color.white, new Color(2f, 2f, 2f));
            var screen = Art.Emissive(new Color(0.3f, 0.9f, 1f), new Color(0.6f, 2.4f, 2.8f));

            var dark = Art.Lit(new Color(0.12f, 0.12f, 0.14f), 0.4f, 0.2f);
            // Sculpted (signed distance): parts melt into each other, vents and the screen recess are carved.
            // tracks, one on each side: toothed drive sprockets front and back, two road wheels, side plates,
            // and a belt of rubber links with grousers that really runs round them (TrackBelt)
            for (int s = -1; s <= 1; s += 2)
            {
                var unit = new GameObject(s < 0 ? "TrackL" : "TrackR").transform;
                unit.SetParent(t, false);
                unit.localPosition = new Vector3(s * 0.33f, 0f, 0f);
                var ax = new Vector3(0f, 0f, 90f);
                foreach (float z in new[] { -TrackBelt.Half, TrackBelt.Half })
                {
                    var w = new GameObject("Wheel").transform;          // "Wheel": spun by the distance travelled
                    w.SetParent(unit, false);
                    w.localPosition = new Vector3(0f, TrackBelt.Axle, z);
                    Toy.Cyl(w, bronze, Vector3.zero, 0.098f, 0.09f, ax);
                    for (int k = 0; k < 10; k++)
                    {
                        var q = Quaternion.Euler(k * 36f, 0f, 0f);
                        Toy.Box(w, dark, q * new Vector3(0f, 0.1f, 0f), new Vector3(0.05f, 0.026f, 0.03f), 0.006f, q.eulerAngles);
                    }
                    Toy.Cyl(w, orange, new Vector3(s * 0.05f, 0f, 0f), 0.04f, 0.02f, ax);
                    Toy.Ball(w, bronze, new Vector3(s * 0.062f, 0f, 0f), 0.03f);
                }
                foreach (float z in new[] { -0.06f, 0.06f })
                {
                    var w = new GameObject("Wheel").transform;
                    w.SetParent(unit, false);
                    w.localPosition = new Vector3(0f, 0.075f, z);
                    Toy.Cyl(w, dark, Vector3.zero, 0.055f, 0.08f, ax);
                    Toy.Cyl(w, bronze, new Vector3(s * 0.042f, 0f, 0f), 0.025f, 0.01f, ax);
                }
                // side plates: the inner one holds the track to the body, the outer one carries an orange stripe
                Toy.Box(unit, white, new Vector3(-s * 0.072f, 0.14f, 0f), new Vector3(0.022f, 0.17f, 0.4f), 0.02f);
                Toy.Box(unit, whiteShade, new Vector3(s * 0.07f, 0.135f, 0f), new Vector3(0.016f, 0.1f, 0.3f), 0.015f);
                Toy.Box(unit, orange, new Vector3(s * 0.08f, 0.135f, 0f), new Vector3(0.006f, 0.025f, 0.28f), 0.004f);
                Toy.BoltRow(unit, new Vector3(s * 0.08f, 0.17f, -0.12f), new Vector3(s * 0.08f, 0.17f, 0.12f), 4, 0.014f);
                Toy.Box(unit, whiteShade, new Vector3(-s * 0.1f, 0.215f, 0f), new Vector3(0.06f, 0.07f, 0.1f), 0.02f);   // to the axle box
                unit.gameObject.AddComponent<TrackBelt>().Build(rubber, dark);
            }

            // body: chassis with its belt, axle boxes and guard arms grown out of it, mudguards, chest button, recessed screen, neck
            var b = new Sdf(0.004f);
            b.Box(white, new Vector3(0f, 0.37f, 0f), new Vector3(0.44f, 0.3f, 0.4f), 0.1f);
            b.Box(whiteShade, new Vector3(0f, 0.27f, 0f), new Vector3(0.452f, 0.045f, 0.412f), 0.02f, default, 0.006f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(whiteShade, new Vector3(s * 0.17f, 0.215f, 0f), new Vector3(0.12f, 0.09f, 0.12f), 0.035f, default, 0.03f);
                b.Box(bronze, new Vector3(s * 0.255f, 0.41f, 0f), new Vector3(0.1f, 0.035f, 0.08f), 0.015f, default, 0.025f);
                b.Box(orange, new Vector3(s * 0.33f, 0.41f, 0f), new Vector3(0.1f, 0.05f, 0.44f), 0.025f, default, 0.012f);
            }
            b.Ellipsoid(orange, new Vector3(0.07f, 0.38f, 0.2f), new Vector3(0.045f, 0.045f, 0.022f), default, 0.012f);
            b.CutBox(new Vector3(-0.09f, 0.4f, 0.2f), new Vector3(0.13f, 0.09f, 0.03f), 0.012f, default, 0.004f, whiteShade);
            b.PaintBox(screen, new Vector3(-0.09f, 0.4f, 0.19f), new Vector3(0.11f, 0.07f, 0.02f));
            for (int k = 0; k < 3; k++) b.CutBox(new Vector3(0f, 0.33f + k * 0.045f, -0.2f), new Vector3(0.22f, 0.016f, 0.03f), 0.006f, default, 0.003f, dark);
            b.Cyl(bronze, new Vector3(0f, 0.56f, -0.02f), 0.045f, 0.12f, 0.015f, default, 0.03f);
            b.Build("Sdf_Body", t, "pip_body");

            // head (turns): skull, recessed visor, ear pods with screens, antenna grown out of the skull, cooling slots
            var head = new GameObject("Head").transform;
            head.SetParent(t, false);
            head.localPosition = new Vector3(0f, 0.72f, 0f);
            var hs = new Sdf(0.0035f);
            hs.Box(white, Vector3.zero, new Vector3(0.5f, 0.27f, 0.3f), 0.11f);
            hs.CutBox(new Vector3(0f, -0.005f, 0.15f), new Vector3(0.42f, 0.17f, 0.06f), 0.065f, default, 0.008f, whiteShade);
            hs.Box(visor, new Vector3(0f, -0.005f, 0.125f), new Vector3(0.4f, 0.15f, 0.04f), 0.06f, default, 0.004f);
            for (int s = -1; s <= 1; s += 2)
            {
                hs.Cyl(whiteShade, new Vector3(s * 0.245f, 0f, 0f), 0.05f, 0.035f, 0.012f, new Vector3(0f, 0f, 90f), 0.02f);
                hs.PaintCyl(screen, new Vector3(s * 0.265f, 0f, 0f), 0.035f, 0.02f, new Vector3(0f, 0f, 90f));
            }
            hs.Cyl(bronze, new Vector3(0.15f, 0.135f, -0.07f), 0.02f, 0.03f, 0.006f, default, 0.015f);
            hs.Rod(bronze, new Vector3(0.15f, 0.14f, -0.07f), new Vector3(0.15f, 0.27f, -0.07f), 0.011f, 0.008f, 0.005f);
            for (int k = 0; k < 3; k++) hs.CutBox(new Vector3(0f, -0.045f + k * 0.045f, -0.15f), new Vector3(0.2f, 0.016f, 0.03f), 0.006f, default, 0.003f, dark);
            hs.Build("Sdf_Head", head, "pip_head");

            // eyes (blink): orange rim with the dark lens set into it, glint
            eyes = new Transform[2];
            for (int s = -1; s <= 1; s += 2)
            {
                var e = new GameObject("Eye").transform;
                e.SetParent(head, false);
                e.localPosition = new Vector3(s * 0.085f, -0.005f, 0.16f);
                var es = new Sdf(0.0018f);
                es.Torus(orange, Vector3.zero, 0.043f, 0.012f, new Vector3(90f, 0f, 0f));
                es.Ellipsoid(lens, new Vector3(0f, 0f, -0.002f), new Vector3(0.037f, 0.037f, 0.016f), default, 0.004f);
                es.Build("Sdf_Eye", e, "pip_eye");
                Art.MeshObject("Glint", e, Sphere, shine, new Vector3(-0.012f, 0.014f, 0.016f), Vector3.one * 0.014f);
                eyes[s < 0 ? 0 : 1] = e;
            }
            Art.Prim(PrimitiveType.Sphere, "AntennaTip", head, Art.Emissive(new Color(1f, 0.55f, 0.2f), new Color(3f, 1.4f, 0.4f)), new Vector3(0.15f, 0.29f, -0.07f), Vector3.one * 0.04f);
            foreach (var r in t.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return head;
        }

        static Mesh sphere, cylinder;
        static Mesh Sphere => sphere ? sphere : (sphere = PrimMesh(PrimitiveType.Sphere));
        static Mesh Cylinder => cylinder ? cylinder : (cylinder = PrimMesh(PrimitiveType.Cylinder));

        static Mesh PrimMesh(PrimitiveType p)
        {
            var go = GameObject.CreatePrimitive(p);
            var m = go.GetComponent<MeshFilter>().sharedMesh;
            Destroy(go);
            return m;
        }

        static readonly Dictionary<Vector4, Mesh> rounded = new Dictionary<Vector4, Mesh>();

        /// Box of the given size with rounded edges and corners (radius r), smooth normals.
        static Mesh RoundedBox(Vector3 size, float r, int seg = 10)
        {
            var key = new Vector4(size.x, size.y, size.z, r);
            if (rounded.TryGetValue(key, out var cached)) return cached;
            Vector3 h = size * 0.5f;
            r = Mathf.Min(r, h.x, h.y, h.z);
            Vector3 inner = h - Vector3.one * r;
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var f in n)
            {
                Vector3 u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(f, u);
                int start = verts.Count;
                for (int i = 0; i <= seg; i++)
                    for (int j = 0; j <= seg; j++)
                    {
                        // points spread more densely near the edges, where the rounding happens
                        float a = Ease(i / (float)seg) * 2f - 1f, b = Ease(j / (float)seg) * 2f - 1f;
                        Vector3 p = Vector3.Scale(f + u * a + v * b, h);
                        Vector3 c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        Vector3 d = p - c;
                        Vector3 nn = d.sqrMagnitude > 1e-10f ? d.normalized : f;
                        verts.Add(c + nn * r);
                        norms.Add(nn);
                    }
                for (int i = 0; i < seg; i++)
                    for (int j = 0; j < seg; j++)
                    {
                        int a0 = start + i * (seg + 1) + j, a1 = a0 + 1, b0 = a0 + seg + 1, b1 = b0 + 1;
                        tris.AddRange(new[] { a0, b0, a1, a1, b0, b1 });
                    }
            }
            var mesh = new Mesh { name = "RoundedBox" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetTriangles(tris, 0);
            // make sure every face points outwards whatever the winding above
            var tr = mesh.triangles;
            for (int i = 0; i < tr.Length; i += 3)
            {
                Vector3 p0 = verts[tr[i]], p1 = verts[tr[i + 1]], p2 = verts[tr[i + 2]];
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), norms[tr[i]] + norms[tr[i + 1]] + norms[tr[i + 2]]) < 0f)
                    (tr[i + 1], tr[i + 2]) = (tr[i + 2], tr[i + 1]);
            }
            mesh.triangles = tr;
            mesh.RecalculateBounds();
            rounded[key] = mesh;
            return mesh;
        }

        static float Ease(float x) => 0.5f - 0.5f * Mathf.Cos(x * Mathf.PI);
    }

    /// The UN steam engine comes down from orbit on retro-rockets, like the lander, and lands next to the base.
    public class SteamDelivery : MonoBehaviour
    {
        public static Vector3 LandingSpot => World.I.Builder.Ground(World.I.Builder.ShipPos.x + 7.5f, World.I.Builder.ShipPos.z - 12.5f);

        public static void Launch()
        {
            var go = new GameObject("SteamDelivery");
            go.AddComponent<SteamDelivery>().StartCoroutine(go.GetComponent<SteamDelivery>().Run());
        }

        IEnumerator Run()
        {
            var def = GameDB.Item("steam");
            Vector3 final = LandingSpot;
            var visual = Machine.BuildModel(def, transform, out _, out _);
            foreach (var c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
            transform.position = final + Vector3.up * 320f;
            Game.I.ShowBanner((L.En ? "UN DELIVERY" : "LIVRAISON DE L'ONU"), (L.En ? "The steam engine is coming down from orbit. Look at the sky!" : "La machine à vapeur descend de l'orbite. Regarde le ciel !"), UI.Orange);

            // retro-rocket flames under the crate
            var flames = new GameObject("Retros").transform;
            flames.SetParent(transform, false);
            var flameRs = new List<Renderer>();
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, 45f + i * 90f, 0f);
                var f = Art.MeshObject("Flame", flames, Art.Cone, Art.A.glowMaterial, q * Vector3.forward * 1.1f - Vector3.up * 0.2f,
                    new Vector3(0.5f, 2.2f, 0.5f), Quaternion.Euler(180f, 0f, 0f));
                flameRs.Add(f.GetComponent<Renderer>());
            }
            var exhaust = Art.Particles("Exhaust", flames, Vector3.down * 0.5f, new Color(1f, 0.75f, 0.5f, 0.6f), 50f, 0.8f, 5f, 0.8f, 0f);
            exhaust.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Art.NoShadows(flames.gameObject);
            var mpb = new MaterialPropertyBlock();
            var dust = Art.Particles("TouchdownDust", null, Vector3.zero, new Color(0.75f, 0.5f, 0.35f, 0.7f), 0f, 2.5f, 7f, 3f, 0.02f);
            dust.transform.position = final + Vector3.up * 0.3f;
            var dsh = dust.shape; dsh.shapeType = ParticleSystemShapeType.Circle; dsh.radius = 2.5f;
            dust.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            Sfx.Play(Sfx.Whoosh, 0.7f, 0f);

            const float descent = 9f;
            for (float t = 0f; t < descent; t += Time.deltaTime)
            {
                float k = t / descent;
                float h = 320f * Mathf.Pow(1f - k, 2.3f);
                transform.position = final + Vector3.up * h;
                transform.rotation = Quaternion.Euler(Mathf.Sin(t * 1.5f) * 3f * (1f - k), t * 6f * (1f - k), Mathf.Cos(t * 1.2f) * 3f * (1f - k));
                float flick = 0.85f + 0.15f * Mathf.PerlinNoise(t * 20f, 0f);
                mpb.SetColor("_Color", new Color(6f, 3f, 1.2f) * flick);
                foreach (var r in flameRs) r.SetPropertyBlock(mpb);
                var em = dust.emission; em.rateOverTime = Mathf.Lerp(0f, 160f, Mathf.InverseLerp(40f, 2f, h));
                yield return null;
            }
            transform.SetPositionAndRotation(final, Quaternion.identity);
            Destroy(flames.gameObject);
            dust.Emit(220);
            { var em = dust.emission; em.rateOverTime = 0f; }
            Destroy(dust.gameObject, 6f);
            Sfx.Play(Sfx.Thud, 1f, 0f);
            Juice.Shake(0.25f, 0.5f);

            // becomes a real machine
            var d = Game.I.Data;
            var rec = new PlacedMachine { id = "steam", pos = final, yaw = 200f };
            d.machines.Add(rec);
            d.steamDelivered = true;
            Machine.Spawn(rec, World.I.MachinesRoot);
            Destroy(visual);
            Game.I.ShowBanner((L.En ? "STEAM ENGINE DELIVERED" : "MACHINE À VAPEUR LIVRÉE"), (L.En ? "It burns propellant (H₂) to release water vapour into the air." : "Elle brûle des ergols (H₂) pour relâcher de la vapeur d'eau dans l'air."), UI.Orange);
            Sfx.Play(Sfx.Fanfare, 0.6f, 0f);
            Game.I.Save();
            if (Rover.I) Rover.I.SteamLanded();
            Destroy(gameObject, 1f);
        }
    }
}
