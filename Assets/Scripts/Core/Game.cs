using System;
using System.IO;
using UnityEngine;

namespace MarsBloom
{
    /// Central game state: atmosphere model, economy, catalogue, save/load.
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }
        public SaveData Data { get; private set; }

        public event Action<string, Color> Notified;
        /// Quest news (contracts, mission steps): shown in the contracts panel, top right, never in the middle.
        public event Action<string, Color> QuestNotified;
        public event Action<string, string, Color> Banner;    // title, subtitle, color
        public event Action Changed;                          // economy / inventory changed

        public const float ReportInterval = 60f;
        /// The UN's one-line remarks on each report: polite, bureaucratic, faintly worrying.
        static string[] UnNotes => new[]
        {
            (L.En ? "The UN is satisfied. For now." : "L'ONU est satisfaite. Pour l'instant."),
            (L.En ? "The UN thanks you for still being alive. Duly noted." : "L'ONU vous remercie d'être toujours en vie. C'est noté."),
            (L.En ? "Your file has been updated. It is thick." : "Votre dossier a été mis à jour. Il est épais."),
            (L.En ? "Thank you for your contribution. It was rated \"acceptable\"." : "Merci de votre contribution. Elle a été jugée « acceptable »."),
            (L.En ? "Reminder: every grant spent is a grant well spent. Exceptions apply." : "Rappel : chaque subvention dépensée est une subvention bien dépensée. Sauf exceptions."),
            (L.En ? "The committee sends you its most regulation-compliant encouragement." : "Le comité vous adresse ses encouragements les plus réglementaires."),
            (L.En ? "Your performance is in the average of commanders still active." : "Votre performance se situe dans la moyenne des commandants encore actifs."),
            (L.En ? "No incident reported. The committee is almost disappointed." : "Aucun incident signalé. Le comité est presque déçu."),
        };
        static string SavePath => Path.Combine(Application.persistentDataPath, "marsbloom_save.json");

        float autosave = 30f;

        void Awake()
        {
            I = this;
            Data = Ephemeral ? new SaveData() : Load() ?? new SaveData();
            // a save from before the v1 bubble wand: the launcher levels it paid for keep their model (pistol, guns)
            if (Data.launcherVersion < 1)
            {
                if (Level("bubble_up") > 0) SaveData.Add(Data.levels, "bubble_up", 1);
                Data.launcherVersion = 1;
            }
            // wreck contracts were removed (they gave the wrecks away): an old save drops the one it still holds
            Data.contracts.RemoveAll(c => c.type == ContractType.SearchWreck || c.currency == Currency.Credits);   // UN orders only
            // a save from before the UN flag mission: it already has its tools (the step list is shifted in Objectives)
            if (Data.objectivesVersion < 2) Data.flagPlanted = true;
            // the bubble art direction has no Martian civilisation: its relics leave the collections, its clues the notebook
            Data.inventory.RemoveAll(e => GameDB.Treasure(e.id) == null);
            Data.discovered.RemoveAll(id => GameDB.Treasure(id) == null);
            Data.donated.RemoveAll(id => GameDB.Treasure(id) == null);
            Data.clues.Clear();
        }

        void OnDestroy() { if (I == this) I = null; }

        // ------------------------------------------------------- atmosphere

        public float TotalPa => Data.co2 + Data.o2 + Data.n2 + Data.ar;
        public float Pct(float pa) => pa / Mathf.Max(0.0001f, TotalPa) * 100f;
        public float PressureKPa => (TotalPa + Data.h2o) / 1000f;

        /// Mean surface temperature (°C). Not a terraforming goal (2026-12-10, at the user's request): only a risk
        /// (the cold burns the suit's ergols), and it eases by itself as the air changes - from -63 °C on the bare
        /// planet to about +6 °C once the O₂ and N₂ goals are met. The heat machines and the nukes still add to it
        /// (less cold for the commander), the vapour a little.
        /// (The vapour term is kept small: warmer air holds more vapour, and a strong vapour greenhouse would
        /// run away and leave the humidity target out of reach.)
        public float TemperatureC => -63f + 69f * AirProgress + Data.nukeHeat + 0.05f * Data.h2o;

        /// 0..1: how far the air itself has come, O₂ and N₂ towards their breathable shares (what warms the planet).
        public float AirProgress =>
            0.5f * Mathf.InverseLerp(0.13f, GameDB.WinO2, Pct(Data.o2)) + 0.5f * Mathf.InverseLerp(2.7f, GameDB.WinN2, Pct(Data.n2));

        /// Above this mean temperature, a thick atmosphere radiates the extra heat back to space: the planet
        /// settles here instead of overheating (which would also make the humidity target impossible).
        public const float CoolingAbove = 6f;

        /// Gas production slows down then stops near these limits, so a forgotten machine never pushes the
        /// air past a breathable, winnable mix: N₂ past 75-80 %, O₂ past 25-30 %. Pure O₂ (electrolysis) also
        /// stops past 3-3.5 kPa: it thickens the air without diluting anything. N₂ never stops for pressure,
        /// or the 65 % target could end up out of reach.
        static float Throttle(float pct, float soft) => Mathf.Clamp01((soft + 5f - pct) / 5f);
        float PressureThrottle => Mathf.Clamp01((3500f - TotalPa) / 500f);

        /// The air temperature at the surface right now: the planet's mean, plus the day/night swing of a thin
        /// atmosphere (about +20 °C early in the afternoon, -100 °C before dawn at the start; a thicker, wetter
        /// atmosphere damps the swing as the planet is terraformed).
        public float SurfaceTempC
        {
            get
            {
                float k = Mathf.Cos((Data.dayTime - 0.56f) * Mathf.PI * 2f);
                float amp = 60f * Mathf.Lerp(1f, 0.35f, TerraformIndex);
                return TemperatureC + 23f + amp * k;
            }
        }

        /// Relative humidity (%): vapour pressure vs. a saturation curve that rises with temperature.
        public float Humidity => Mathf.Clamp(Data.h2o / (6f * Mathf.Exp(0.065f * (TemperatureC + 63f))) * 100f, 0f, 100f);

        /// 0..1 overall terraformation progress, counted from the original Mars (0,13 % O₂, 2,7 % N₂, 3 % humidity):
        /// a new game reads 0 %, not the 3 % the bare Martian air would otherwise give. The temperature is not part
        /// of it (a risk, not a goal; the day/night swing never touches it).
        public float TerraformIndex =>
            0.4f * Mathf.InverseLerp(0.13f, GameDB.WinO2, Pct(Data.o2)) +
            0.4f * Mathf.InverseLerp(2.7f, GameDB.WinN2, Pct(Data.n2)) +
            0.2f * Mathf.InverseLerp(3.4f, GameDB.WinHumidity, Humidity);

        public void Apply(MachineEffect effect, float amount)
        {
            if (amount <= 0f) return;
            switch (effect)
            {
                case MachineEffect.AddO2:
                    amount *= Throttle(Pct(Data.o2), 25f) * PressureThrottle;
                    Data.o2 += amount; Data.producedO2 += amount;
                    Progress(ContractType.ProduceO2, amount); break;
                case MachineEffect.AddN2:
                    amount *= Throttle(Pct(Data.n2), 75f);
                    Data.n2 += amount; Data.producedN2 += amount;
                    Progress(ContractType.ProduceN2, amount); break;
                case MachineEffect.ConvertCO2toO2:
                    float a = Mathf.Min(amount * Mathf.Clamp01((30f - Pct(Data.o2)) / 5f), Mathf.Max(0f, Data.co2 - 1f));
                    Data.co2 -= a; Data.o2 += a; Data.producedO2 += a;
                    Progress(ContractType.ProduceO2, a); break;
                case MachineEffect.AddHeat:
                    Data.nukeHeat += amount; Data.producedHeat += amount;
                    Progress(ContractType.RaiseTemp, amount); break;
                case MachineEffect.AddWater:
                    Data.water += amount; break;
                case MachineEffect.AddH2O:
                    float pa = Mathf.Min(amount, Data.water / 5f);
                    Data.water -= pa * 5f; AddVapour(pa); break;
            }
        }

        /// Nominal output of all installed machines with this effect (Pa/s or °C/s).
        public float Rate(MachineEffect e)
        {
            float r = 0f;
            foreach (var m in Data.machines)
            {
                var d = GameDB.Item(m.id);
                if (d != null && d.effect == e) r += d.rate;
                if (d != null && d.id == BubbleTurbine.Id && e == MachineEffect.AddO2) r += d.rate * BubbleTurbine.O2PerN2;   // its bubbles carry both
                if (d != null && d.id == "ghg_factory" && e == MachineEffect.AddO2) r += d.rate * Machine.GasWorksO2;
            }
            return r;
        }

        // ------------------------------------------------------------ water

        /// Burns hydrogen fuel; returns false when the tank is empty.
        public bool BurnFuel(float kg)
        {
            if (kg <= 0f) return true;
            if (Data.hydrogen < kg) return false;
            Data.hydrogen -= kg;
            return true;
        }

        // ---- the mining tank: what the commander mines rides in the suit's tank (limited; bigger with the shop's
        // "Cuve de minage") and is emptied into the ship's stores, which have no limit, at the lander or at any ergols
        // tank of the network

        public static float CarryCapacityFor(int lvl) => lvl <= 0 ? 40f : lvl == 1 ? 80f : lvl == 2 ? 140f : lvl == 3 ? 220f : lvl == 4 ? 320f : 450f;
        public float CarryCapacity => CarryCapacityFor(Level("mining_tank"));
        public float CarryRoom => Mathf.Max(0f, CarryCapacity - Data.carried);
        float unloaded, fullWarn;

        /// Mined ice into the suit's tank (counts as mined at once: objectives and contracts).
        public void AddCarried(float litres)
        {
            if (litres <= 0f) return;
            Data.carried += litres;
            Data.waterMined += litres;
            Progress(ContractType.MineIce, litres);
            if (CarryRoom <= 0.01f && fullWarn <= 0f)
            {
                fullWarn = 20f;
                Notify((L.En ? $"Mining tank full ({CarryCapacity:0} L): empty it into the hopper, on the lander's right flank, or into a propellant tank. Bigger tank at the shop." : $"Cuve de minage pleine ({CarryCapacity:0} L) : vide-la à la trémie, sur le flanc droit du vaisseau, ou à un réservoir d'ergols. Plus grande cuve à la boutique."), UI.Orange);
            }
        }

        /// Empties the mining tank into the ship's stores at once (PIP takes it at the start).
        public void UnloadCarried()
        {
            if (Data.carried <= 0f) return;
            Data.water += Data.carried;
            Data.carried = 0f;
            Changed?.Invoke();
        }

        /// At the water station's hopper (on the lander's left flank) or next to an ergols tank, the mining tank
        /// empties itself.
        void UpdateUnload(float dt)
        {
            fullWarn -= dt;
            if (Data.carried <= 0f || !ToolBelt.I || !World.I) return;
            Vector3 p = ToolBelt.I.transform.position;
            var ws = WaterStation.I;
            bool at = ws && (ws.Mouth - p).sqrMagnitude < WaterStation.UnloadReach * WaterStation.UnloadReach;
            if (!at)
                foreach (var m in Machine.All)
                    if (m && m.def != null && m.def.id == "fuel_tank" && (m.transform.position - p).sqrMagnitude < 6f * 6f) { at = true; break; }
            if (!at) return;
            if (unloaded <= 0f) Sfx.Play(Sfx.Buy, 0.5f, 0.1f);
            float l = Mathf.Min(Data.carried, 80f * dt);
            Data.carried -= l;
            Data.water += l;
            if (ws && at) ws.Swallow(l);
            unloaded += l;
            if (Data.carried <= 0.001f)
            {
                Data.carried = 0f;
                Notify((L.En ? $"Mining tank emptied into the hopper: +{unloaded:0} L of water in the reserves. The station's buttons turn it into propellant or vapour." : $"Cuve de minage vidée dans la trémie : +{unloaded:0} L d'eau dans les réserves. Les boutons de la station la changent en ergols ou en vapeur."), new Color(0.55f, 0.85f, 1f));
                unloaded = 0f;
                Changed?.Invoke();
            }
        }

        public void AddWater(float litres)
        {
            Data.water += litres;
            Data.waterMined += litres;
            Progress(ContractType.MineIce, litres);
        }

        /// Broken nitrate crust: the nitrogen goes straight into the air.
        public void ReleaseNitrates(float kg)
        {
            if (kg <= 0f) return;
            if (Data.nitrateMined <= 0f)
                ShowBanner((L.En ? "NITROGEN RELEASED!" : "AZOTE LIBÉRÉ !"), (L.En ? "Nitrate blocks release N₂ into the atmosphere when you break them." : "Les blocs de nitrates relâchent du N₂ dans l'atmosphère quand tu les brises."), new Color(0.8f, 1f, 0.6f));
            Data.nitrateMined += kg;
            Apply(MachineEffect.AddN2, kg * NitrateN2PerKg);
        }

        /// Pa of N₂ per kg of nitrate crust broken (was 0.2 until 2026-12-06: the nitrogen climbed too fast).
        public const float NitrateN2PerKg = 0.07f;

        /// How many kg of ergols the base can hold: the ship's own tanks (15 kg), plus 40 kg for every propellant tank
        /// installed (its blueprint is in the Hermes rocket stage's wreck).
        public const float ShipErgols = 15f, TankErgols = 40f;
        /// The lander's own ergols plant (solar panels + Sabatier reactor), running day and night once restarted
        /// by the first ergols ever made: kg per sol.
        public const float ShipErgolsPerSol = 2f;
        /// What the lander makes while one sleeps `slept` of a sol: at least half of the first suit's tank (a night
        /// in the bunk always gets one back out on the ice).
        public static float NightErgols(float slept) => Mathf.Max(ShipErgolsPerSol * slept, 0.5f * Suits.Get(Suits.Standard).tank);
        public int ErgolTanks { get { int n = 0; foreach (var m in Data.machines) if (m.id == "fuel_tank") n++; return n; } }
        public float ErgolCapacity => ShipErgols + TankErgols * ErgolTanks;
        public bool ErgolsFull => Data.hydrogen >= ErgolCapacity - 0.01f;

        /// Adds ergols to the reserve, up to the capacity (an old save above it keeps what it has). Returns the kg added.
        public float AddErgols(float kg)
        {
            float room = Mathf.Max(0f, ErgolCapacity - Data.hydrogen);
            kg = Mathf.Clamp(kg, 0f, room);
            Data.hydrogen += kg;
            return kg;
        }

        /// Electrolysis: water -> O2 (released into the air) + H2 fuel.
        /// Water into propellant (hydrogen to the reserves, oxygen to the air). quiet: a slice of a batch the water
        /// station runs over a few seconds (no sound, no change event every frame).
        public void Electrolyse(float litres, bool quiet = false)
        {
            litres = Mathf.Min(litres, Data.water, Mathf.Max(0f, ErgolCapacity - Data.hydrogen) / 0.11f);
            if (litres <= (quiet ? 0f : 0.01f))
            {
                return;
            }
            Data.water -= litres;
            Apply(MachineEffect.AddO2, litres * 0.15f);
            AddErgols(litres * 0.11f);
            if (quiet) return;
            Sfx.Play(Sfx.Buy);
            Changed?.Invoke();
        }

        /// Share of the water vapour released by the machines that stays in the air: in the deep Martian cold
        /// almost all of it freezes straight out as frost on the ground (10 % stays at -63 °C, all of it at 0 °C).
        public float VapourKept => Mathf.Lerp(0.1f, 1f, Mathf.InverseLerp(-63f, 0f, TemperatureC));

        /// Water vapour released into the air (steam, humidifiers, boiling water): what the cold lets through.
        public float AddVapour(float pa)
        {
            pa *= VapourKept;
            Data.h2o += pa;
            Data.producedH2O += pa;
            return pa;
        }

        /// Boils water into the atmosphere (humidity + greenhouse).
        public void Vaporise(float litres, bool quiet = false)
        {
            litres = Mathf.Min(litres, Data.water);
            if (litres <= 0f) return;
            Data.water -= litres;
            AddVapour(litres / 5f);
            if (quiet) return;
            Sfx.Play(Sfx.Whoosh);
            Changed?.Invoke();
        }

        public void AddAtmosphere(float co2, float h2o, float heat)
        {
            Data.co2 += co2;
            Data.h2o += h2o;
            Data.nukeHeat += heat;
        }

        void Update()
        {
            Data.playTime += Time.deltaTime;
            UpdateUnload(Time.deltaTime);
            unlockTick -= Time.deltaTime;
            if (unlockTick <= 0f) { unlockTick = 1f; CheckUnlocks(); }

            // UN periodic report: subsidies proportional to what you produced.
            Data.reportTimer -= Time.deltaTime;
            if (Data.reportTimer <= 0f)
            {
                Data.reportTimer = ReportInterval;
                int grant = Mathf.RoundToInt(Data.producedO2 * 2f + Data.producedN2 * 0.8f + Data.producedHeat * 10f + Data.producedH2O * 0.5f);
                Data.producedO2 = Data.producedN2 = Data.producedHeat = Data.producedH2O = 0f;
                if (grant > 0)
                {
                    Data.subsidies += grant;
                    Notify((L.En ? $"Report to the UN: +{grant} grants. {UnNotes[UnityEngine.Random.Range(0, UnNotes.Length)]}" : $"Rapport à l'ONU : +{grant} subventions. {UnNotes[UnityEngine.Random.Range(0, UnNotes.Length)]}"), UI.Blue);
                    Sfx.Play(Sfx.Coin);
                    Changed?.Invoke();
                }
            }

            CheckMilestones();
            if (!Data.plantsAnnounced && Pct(Data.o2) >= GameDB.PlantsO2)
            {
                Data.plantsAnnounced = true;
                ShowBanner((L.En ? "THE UN DELIVERS PLANTS" : "L'ONU LIVRE LES PLANTES"), (L.En ? $"{GameDB.PlantsO2:0} % oxygen: GMO seed launcher and trees available." : $"{GameDB.PlantsO2:0} % d'oxygène : lanceur de graines OGM et arbres disponibles."), UI.Green);
                Sfx.Play(Sfx.Fanfare);
            }

            // A warm, thick atmosphere sheds its extra heat (relaxes back to CoolingAbove in a couple of minutes).
            float over = TemperatureC - CoolingAbove;
            if (over > 0f) Data.nukeHeat -= over * 0.01f * Time.deltaTime;

            // Water vapour above saturation freezes out as frost: warm the planet before humidifying it.
            float sat = 6f * Mathf.Exp(0.065f * (TemperatureC + 63f));
            if (Data.h2o > sat) Data.h2o -= (Data.h2o - sat) * 0.08f * Time.deltaTime;
            // near saturation the cold air sheds vapour too (a slow frost-out), so it doesn't sit at 100 %
            else if (Data.h2o > sat * 0.25f && TemperatureC < -10f) Data.h2o -= (Data.h2o - sat * 0.25f) * 0.01f * Time.deltaTime;

            contractCooldown -= Time.deltaTime;
            if (Data.contracts.Count < 3 && contractCooldown <= 0f)
            {
                contractCooldown = 6f;
                var c = Contracts.Generate(this);
                if (c != null)
                {
                    Data.contracts.Add(c);
                    QuestNotify((L.En ? "New contract: " : "Nouveau contrat : ") + c.title, c.currency == Currency.Credits ? UI.Orange : UI.Blue);
                    Changed?.Invoke();
                }
            }

            if (!Data.won && Pct(Data.o2) >= GameDB.WinO2 && Pct(Data.n2) >= GameDB.WinN2 && Humidity >= GameDB.WinHumidity)
            {
                Data.won = true;
                ShowBanner((L.En ? "MARS IS BREATHABLE!" : "MARS EST RESPIRABLE !"), (L.En ? "You terraformed the red planet. It's blue now." : "Tu as terraformé la planète rouge. Elle est bleue maintenant."), UI.Gold);
                Sfx.Play(Sfx.Fanfare);
                Save();
            }
            if (Data.won && !Data.endingSeen) EndingSequence.TryBegin();

            autosave -= Time.deltaTime;
            if (autosave <= 0f) { autosave = 30f; Save(); }
        }

        float contractCooldown = 3f;

        /// Advances every matching active contract.
        public void Progress(ContractType type, float amount, string target = null)
        {
            for (int i = Data.contracts.Count - 1; i >= 0; i--)
            {
                var c = Data.contracts[i];
                if (c.type != type || c.Done) continue;
                if (!string.IsNullOrEmpty(c.target) && c.target != target) continue;
                c.progress = Mathf.Min(c.goal, c.progress + amount);
                if (!c.Done) continue;
                if (c.currency == Currency.Credits) Data.credits += c.reward; else Data.subsidies += c.reward;
                Data.contractsDone++;
                Data.contracts.RemoveAt(i);
                contractCooldown = 8f;
                QuestNotify((L.En ? $"Contract fulfilled: {c.title}  +{c.reward} {(c.currency == Currency.Credits ? "credits" : "grants")}" : $"Contrat réussi : {c.title}  +{c.reward} {(c.currency == Currency.Credits ? "crédits" : "subventions")}"),
                    c.currency == Currency.Credits ? UI.Orange : UI.Blue);
                Sfx.Play(Sfx.Fanfare, 0.7f);
                Changed?.Invoke();
            }
        }

        float unlockTick = 2f;

        /// "Something new to buy": every shop item whose requirement just came true is announced once
        /// (a quest notice + a line from PIP). On the first check of an old save, what is already open is
        /// marked as seen silently.
        void CheckUnlocks()
        {
            if (UI.Title || IntroSequence.Playing) return;
            bool silent = !Data.unlocksInit;
            Data.unlocksInit = true;
            ItemDef fresh = null; int n = 0;
            foreach (var d in GameDB.Items)
            {
                if (d.requirement == null || Data.unlocksSeen.Contains(d.id)) continue;
                if (!d.requirement(this)) continue;
                Data.unlocksSeen.Add(d.id);
                if (silent) continue;
                fresh ??= d; n++;
                string where = d.kind == ItemKind.Placeable || d.kind == ItemKind.Comet || d.kind == ItemKind.Nuke ? (L.En ? "EARTH ORDER" : "COMMANDE TERRE") : (L.En ? "EQUIPMENT" : "ÉQUIPEMENT");
                QuestNotify((L.En ? $"New to order: {d.name}  ({where})" : $"Nouveau à commander : {d.name}  ({where})"), UI.Gold);
            }
            if (fresh == null) return;
            Sfx.Play(Sfx.Coin, 0.4f, 0.3f);
            if (Rover.I) Rover.I.Say(n > 1 ? (L.En ? $"The UN unlocks {n} new items, including: {fresh.name}. Go and see at the terminal!" : $"L'ONU débloque {n} nouveautés, dont : {fresh.name}. Va voir au terminal !")
                                           : (L.En ? $"New in the catalogue: {fresh.name}. Could come in handy!" : $"Nouveau au catalogue : {fresh.name}. Ça pourrait servir !"));
        }

        void CheckMilestones()
        {
            if (!Data.milestonesEvery1)
            {
                // an older save: the bonuses already earned are not paid again, the next ones come every +1 %
                Data.milestonesEvery1 = true;
                Data.o2Milestone = 0;
                while (Data.o2Milestone < GameDB.O2Milestones.Length && Pct(Data.o2) >= GameDB.O2Milestones[Data.o2Milestone]) Data.o2Milestone++;
                Data.n2Milestone = 0;
                while (Data.n2Milestone < GameDB.N2Milestones.Length && Pct(Data.n2) >= GameDB.N2Milestones[Data.n2Milestone]) Data.n2Milestone++;
            }
            while (Data.o2Milestone < GameDB.O2Milestones.Length && Pct(Data.o2) >= GameDB.O2Milestones[Data.o2Milestone])
            {
                int r = GameDB.O2Reward(Data.o2Milestone);
                Data.subsidies += r;
                ShowBanner($"O₂ {GameDB.O2Milestones[Data.o2Milestone]:0.##} %", (L.En ? $"Milestone reached! The UN awards you {r} grants." : $"Palier atteint ! L'ONU t'accorde {r} subventions."), UI.Blue);
                Data.o2Milestone++;
                Sfx.Play(Sfx.Fanfare, 0.6f);
                Changed?.Invoke();
            }
            while (Data.n2Milestone < GameDB.N2Milestones.Length && Pct(Data.n2) >= GameDB.N2Milestones[Data.n2Milestone])
            {
                int r = GameDB.N2Reward(Data.n2Milestone);
                Data.subsidies += r;
                ShowBanner($"N₂ {GameDB.N2Milestones[Data.n2Milestone]:0.##} %", (L.En ? $"Milestone reached! The UN awards you {r} grants." : $"Palier atteint ! L'ONU t'accorde {r} subventions."), UI.Blue);
                Data.n2Milestone++;
                Sfx.Play(Sfx.Fanfare, 0.6f);
                Changed?.Invoke();
            }
        }

        // ---------------------------------------------------------- economy

        public int Level(string id) => SaveData.Get(Data.levels, id);
        public int Stock(string id) => SaveData.Get(Data.stock, id);
        public int Owned(string treasureId) => SaveData.Get(Data.inventory, treasureId);
        public int DiscoveredCount => Data.discovered.Count;
        public bool IsDiscovered(string id) => Data.discovered.Contains(id);

        public int Price(ItemDef d) => d.priceFn != null ? d.priceFn(this) : Mathf.RoundToInt(d.basePrice * Mathf.Pow(d.priceGrowth, Level(d.id)));

        /// A tool's tuning factor: 1 + `perRank` for each rank bought of that tuning.
        public static float ModK(string id, float perRank) => I ? 1f + perRank * I.Level(id) : 1f;
        public int Balance(Currency c) => c == Currency.Credits ? Data.credits : Data.subsidies;
        public bool Maxed(ItemDef d) => Level(d.id) >= d.maxLevel;

        public bool CanBuy(ItemDef d, out string reason)
        {
            reason = null;
            if (Maxed(d)) { reason = (L.En ? "Max level" : "Niveau max"); return false; }
            if (Demo.IsLocked(d) || Demo.Capped(d, this)) { reason = Demo.FullGame; return false; }
            if (!Discoveries.Allowed(d, out string undiscovered)) { reason = undiscovered; return false; }
            if (!d.requirement(this)) { reason = L.T("Requis : ", "Required: ") + d.requirementText; return false; }
            if (Balance(d.currency) < Price(d)) { reason = (L.En ? "Insufficient funds" : "Fonds insuffisants"); return false; }
            return true;
        }

        public bool Buy(ItemDef d)
        {
            if (!CanBuy(d, out _)) return false;
            int p = Price(d);
            if (d.currency == Currency.Credits) Data.credits -= p; else Data.subsidies -= p;
            SaveData.Add(Data.levels, d.id, 1);
            Sfx.Play(Sfx.Buy);
            // a new model of a tool: its tunings start again from zero
            foreach (var m in GameDB.Items)
                if (m.modOf == d.id && Level(m.id) > 0) SaveData.Add(Data.levels, m.id, -Level(m.id));

            switch (d.kind)
            {
                case ItemKind.Placeable:
                    break;          // ordered from the orbital view (DeployView): the capsule is launched there
                case ItemKind.Nuke:
                    NukeSequence.Launch(d.id == "nuke_north");
                    break;
                case ItemKind.Comet:
                    CometSequence.Launch(d.id == "ammonia_asteroid");
                    break;
                default:
                    if (d.id == OrbitalScan.BombId) { Data.orbitBombs++; Notify((L.En ? $"Orbital bomb in stock: {Data.orbitBombs}" : $"Bombe orbitale en stock : {Data.orbitBombs}"), UI.Blue); }
                    else if (d.id == "bazooka")
                        ShowBanner((L.En ? "BUBBLE BAZOOKA" : "BAZOOKA À BULLES"), (L.En ? "It's on your tool belt." : "Il est dans ta ceinture d'outils."), UI.Orange);
                    else Notify(L.En ? $"{d.name} — level {Level(d.id)}" : $"{d.name} — niveau {Level(d.id)}", d.currency == Currency.Credits ? UI.Orange : UI.Blue);
                    break;
            }
            Changed?.Invoke();
            Save();
            return true;
        }

        public void AddTreasure(TreasureDef t)
        {
            SaveData.Add(Data.inventory, t.id, 1);
            Data.treasuresFound++;
            bool isNew = !Data.discovered.Contains(t.id);
            if (isNew)
            {
                // the first of its kind: the banner and the HUD card (the achievement)
                Data.discovered.Add(t.id);
                ShowBanner((L.En ? "NEW! " : "NOUVEAU ! ") + t.name,
                    (L.En ? $"{GameDB.CategoryName[(int)t.category]} · {GameDB.RarityName[(int)t.rarity]} · {t.Value} credits at the museum" : $"{GameDB.CategoryName[(int)t.category]} · {GameDB.RarityName[(int)t.rarity]} · {t.Value} crédits au musée"),
                    GameDB.RarityColor[(int)t.rarity]);
                HudCard.Show(L.T("Nouvelle trouvaille", "New find"), t.name,
                    L.T($"{GameDB.CategoryName[(int)t.category]} · {GameDB.RarityName[(int)t.rarity]} · {t.Value} crédits au musée",
                        $"{GameDB.CategoryName[(int)t.category]} · {GameDB.RarityName[(int)t.rarity]} · {t.Value} credits at the museum"),
                    GameDB.RarityColor[(int)t.rarity], Thumbs.Treasure(t));
            }
            else      // one more of a kind already known: a line only (the dig site's pop says it is in the bag)
                Notify(L.T($"+1 {t.name} (×{Owned(t.id)})", $"+1 {t.name} (×{Owned(t.id)})"), GameDB.RarityColor[(int)t.rarity]);
            Progress(ContractType.FindCategory, 1f, ((int)t.category).ToString());
            Changed?.Invoke();
        }

        /// Sells one treasure. First donation of each kind pays double.
        public int Sell(string id)
        {
            var t = GameDB.Treasure(id);
            if (t == null || Owned(id) <= 0) return 0;
            SaveData.Add(Data.inventory, id, -1);
            int value = t.Value;
            if (!Data.donated.Contains(id)) { Data.donated.Add(id); value *= 2; }
            Data.credits += value;
            Sfx.Play(Sfx.Coin);
            Progress(ContractType.SellTreasures, 1f);
            Changed?.Invoke();
            return value;
        }

        public bool FirstDonation(string id) => !Data.donated.Contains(id);

        public void RegisterMachine(PlacedMachine m)
        {
            Data.machines.Add(m);
            var def = GameDB.Item(m.id);
            if (def == null || !def.network)          // relays, tanks and stations are not terraforming machines
                Progress(m.id == "sprout" ? ContractType.PlantSeeds : ContractType.InstallMachines, 1f);
            Changed?.Invoke();
        }

        public void Notify(string msg, Color c) => Notified?.Invoke(msg, c);
        public void QuestNotify(string msg, Color c) => QuestNotified?.Invoke(msg, c);
        public void ShowBanner(string title, string sub, Color c) => Banner?.Invoke(title, sub, c);
        public void RaiseChanged() => Changed?.Invoke();

        // ------------------------------------------------------------- save

        /// Throw-away game state (screenshot tour): never touches the save file.
        public static bool Ephemeral;

        public void Save()
        {
            if (Ephemeral) return;
            // written to a temp file first, then swapped in: a crash mid-write never corrupts the save,
            // and the previous save is kept as .bak
            try
            {
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(Data));
                if (File.Exists(SavePath)) File.Replace(tmp, SavePath, SavePath + ".bak");
                else File.Move(tmp, SavePath);
                Saved?.Invoke();
            }
            catch (Exception e) { Debug.LogWarning("Save failed: " + e.Message); }
        }

        /// Raised after every successful save (the HUD shows the save icon).
        public static event Action Saved;

        static SaveData Load()
        {
            // the save, or if it is unreadable, the previous one
            foreach (var path in new[] { SavePath, SavePath + ".bak" })
            {
                try { if (File.Exists(path)) { var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path)); if (d != null) return d; } }
                catch (Exception e) { Debug.LogWarning($"Load failed ({Path.GetFileName(path)}): " + e.Message); }
            }
            return null;
        }

        public static bool SaveExists => !Ephemeral && File.Exists(SavePath);

        public static void DeleteSave()
        {
            if (Ephemeral) return;
            foreach (var path in new[] { SavePath, SavePath + ".bak", SavePath + ".tmp" })     // a new game: no backup to fall back on
                try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        void OnApplicationQuit() { if (!UI.Title) Save(); }   // quitting from the title must not create a save
    }
}
