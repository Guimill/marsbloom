using UnityEngine;

namespace MarsBloom
{
    /// A placed terraforming machine: produces/converts gas every frame.
    public class Machine : MonoBehaviour, IInteractable, ISecondaryInteractable, ITapInteractable, ICableKeys
    {
        [System.NonSerialized] public ItemDef def;
        public PlacedMachine record;
        Transform spinner;
        Transform growth;

        public bool Living => def.id == "tree" || def.id == "sprout";
        /// Wind-driven (the bubble wind turbine): no cable, no ergols; its gas leaves in its giant bubbles.
        public bool Wind => def.id == BubbleTurbine.Id;
        float GrowTime => def.id == "sprout" ? 60f : 180f;
        float Grown => Mathf.Clamp01(record.age / GrowTime);
        public float Efficiency => Living ? 1f : 1f - 0.7f * record.dust;

        public float Multiplier
        {
            get
            {
                // living things ramp up as they grow; machines lose output when dusty
                if (Living) return Mathf.Lerp(def.id == "sprout" ? 0.1f : 0.25f, 1f, Grown);
                return Efficiency * (1f + 0.2f * Game.I.Level("catalyst"))     // UN catalysts: +20 % per level
                       * GameDB.UpgradeK(def.id)                                  // its own output upgrades: +25 % per rank
                       * CraterK;
            }
        }

        string extra0 = "";

        /// Every machine standing in the world (active), for the ergols network.
        public static readonly System.Collections.Generic.List<Machine> All = new System.Collections.Generic.List<Machine>();
        void OnEnable() { All.Add(this); FuelNetwork.Ensure(); }
        void OnDisable() => All.Remove(this);

        bool OnNetwork => FuelNetwork.Linked(this);

        /// Radius of the machine's body at its foot (where a cable plugs in).
        public float FootRadius
        {
            get
            {
                if (footRadius > 0f) return footRadius;
                bool any = false;
                var b = new Bounds(transform.position, Vector3.zero);
                foreach (var c in GetComponentsInChildren<Collider>())
                {
                    if (c.isTrigger) continue;
                    if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
                }
                footRadius = any ? Mathf.Clamp(Mathf.Min(b.extents.x, b.extents.z) * 0.95f, 0.4f, 3f) : 1f;
                return footRadius;
            }
        }
        float footRadius;

        /// Running: plugged into the ergols network (the living ones need no cable).
        public bool Powered => Living || Wind || OnNetwork;

        /// The cable part of the prompt: plug the cable in hand, take one from here, unplug, or why it is stopped.
        string CableLine()
        {
            if (Living || Wind) return "";
            if (FuelNetwork.Carrying >= 0) return "  ·  " + FuelNetwork.PlugPrompt(this);
            if (OnNetwork)
                return "  ·  " + UI.Col((L.En ? "plugged in" : "branchée"), UI.Green)
                     + (GivesCables ? "  ·  " + UI.Col(L.T($"câbles {FuelNetwork.CablesFrom(record.uid)}/{FuelNetwork.MaxCables}", $"cables {FuelNetwork.CablesFrom(record.uid)}/{FuelNetwork.MaxCables}"),
                                                      FuelNetwork.HasFreePort(record.uid) ? UI.Text : UI.Orange) : "");
            if (FuelNetwork.HasFeed(this)) return "  ·  " + UI.Col((L.En ? "STOPPED: the machine feeding it is no longer plugged in" : "À L'ARRÊT : la machine qui l'alimente n'est plus branchée"), UI.Red);
            return "  ·  " + UI.Col((L.En ? "NOT PLUGGED IN: take a cable from the propellant inlet, on the lander's right flank" : "NON BRANCHÉE : prends un câble à la prise d'ergols, sur le flanc droit du vaisseau"), UI.Red);
        }

        bool Dusty => !Living && !def.network && record.dust > 0.01f;

        /// Compost: a plant's fallen leaves rot in the soil and its bacteria give off nitrogen (Pa/s), more as it grows.
        float CompostRate => Living ? (def.id == "tree" ? 0.004f : 0.0003f) * Grown : 0f;
        bool CanUnplug => FuelNetwork.HasFeed(this);

        string NetworkPrompt()
        {
            var g = Game.I;
            switch (def.id)
            {
                case "fuel_tank":
                    return (L.En ? $"{def.name} — empty your mining tank here · reserve {g.Data.hydrogen:0.0} kg{CableLine()}" : $"{def.name} — vide ici ta cuve de minage · réserve {g.Data.hydrogen:0.0} kg{CableLine()}");
                case "fuel_station":
                    var motor = ToolBelt.I ? ToolBelt.I.GetComponent<PlayerMotor>() : null;
                    string suit = motor ? (L.En ? $" · suit {motor.Fuel:0.00} / {motor.MaxFuel:0.0} kg" : $" · combinaison {motor.Fuel:0.00} / {motor.MaxFuel:0.0} kg") : "";
                    return (L.En ? $"{def.name} — aim at its hose (on the left) to plug in your suit{suit}{CableLine()}" : $"{def.name} — vise son tuyau (à gauche) pour brancher ta combinaison{suit}{CableLine()}");
                default:
                    return (L.En ? $"{def.name} — extends the network by {FuelNetwork.Range:0} m{CableLine()}" : $"{def.name} — prolonge le réseau de {FuelNetwork.Range:0} m{CableLine()}");
            }
        }

        /// The bubble wind turbine: what its giant bubbles carry, the wind, how far the next one is blown.
        string WindPrompt()
        {
            var bt = GetComponent<BubbleTurbine>();
            float n2 = def.rate * Multiplier, o2 = n2 * BubbleTurbine.O2PerN2;
            string wind = bt ? (L.En ? $" · wind {bt.WindSpeed:0.0} m/s · bubble {bt.Progress * 100f:0} %" : $" · vent {bt.WindSpeed:0.0} m/s · bulle {bt.Progress * 100f:0} %") : "";
            string state = Dusty ? (L.En ? $" · {UI.Col($"film clogged {record.dust * 100f:0} % — [hold E] clean", UI.Red)}" : $" · {UI.Col($"film encrassé {record.dust * 100f:0} % — [E maintenu] nettoyer", UI.Red)}") : " · propre";
            return (L.En ? $"{def.name} — +O₂ {o2:0.####} · +N₂ {n2:0.####} Pa/s in giant bubbles{wind}{state}" : $"{def.name} — +O₂ {o2:0.####} · +N₂ {n2:0.####} Pa/s en bulles géantes{wind}{state}");
        }

        public string Prompt => (damage > 0.01f ? UI.Col(L.T($"INTÉGRITÉ {Integrity * 100f:0} %  ·  ", $"INTEGRITY {Integrity * 100f:0} %  ·  "), UI.Red) : "") + BasePrompt;

        string BasePrompt
        {
            get
            {
                if (FuelNetwork.Carrying >= 0 && !Living && !Wind) return $"{def.name}  ·  {FuelNetwork.PlugPrompt(this)}";
                if (def.network) return NetworkPrompt();
                if (Wind) return WindPrompt();
                extra0 = "";
                string verb = def.effect switch
                {
                    MachineEffect.ConvertCO2toO2 => "CO₂ → O₂",
                    MachineEffect.AddN2 => "+N₂",
                    MachineEffect.AddHeat => "+chaleur",
                    MachineEffect.AddWater => "+eau",
                    MachineEffect.None => "+H₂O",
                    MachineEffect.AddH2O => (L.En ? "water → vapour" : "eau → vapeur"),
                    _ => "+O₂"
                };
                string unit = def.effect == MachineEffect.AddHeat ? "°C/s" : def.effect == MachineEffect.AddWater ? "L/s" : "Pa/s";
                if (!Powered) return (L.En ? $"{def.name} — stopped{CableLine()}" : $"{def.name} — à l'arrêt{CableLine()}");
                if (def.fuel > 0f && !fueled) extra0 = " · " + UI.Col((L.En ? "NO PROPELLANT (40 %)" : "SANS ERGOLS (40 %)"), UI.Red);
                else if (def.fuel > 0f) extra0 = L.T(" · ergols ", " · propellant ") + (def.fuel * EventDirector.SolLength).ToString("0.0") + " kg/sol";
                string extra = Living ? (L.En ? $" · growth {Grown * 100f:0} % · compost +N₂ {CompostRate:0.####} Pa/s" : $" · croissance {Grown * 100f:0} % · compost +N₂ {CompostRate:0.####} Pa/s")
                    : Dusty ? (L.En ? $" · {UI.Col($"dusty {record.dust * 100f:0} % — [hold E] clean", UI.Red)}" : $" · {UI.Col($"encrassé {record.dust * 100f:0} % — [E maintenu] nettoyer", UI.Red)}") : " · propre";
                return $"{def.name} — {verb} {def.rate * Multiplier:0.####} {unit}{extra0}{extra}{CableLine()}";
            }
        }

        /// The atmospheric gas works: Pa of O₂ for every Pa of N₂ it releases.
        public const float GasWorksO2 = 0.5f;

        public bool HoldToUse => !Living && FuelNetwork.Carrying < 0 && Dusty;          // (held: cleaning; unplugging is [R])
        public float HoldDuration => 1.2f;

        public void Interact()
        {
            if (Living) return;
            if (FuelNetwork.Carrying >= 0) { if (!Wind) FuelNetwork.PlugInto(this); return; }
            if (Dusty)
            {
                record.dust = 0f;
                Game.I.Progress(ContractType.CleanMachines, 1f);
                var puff = Art.Particles("Clean", transform, Vector3.up * 1.2f, new Color(0.8f, 0.55f, 0.4f, 0.8f), 0f, 0.6f, 3f, 1.5f, 0.05f);
                var sh = puff.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1f;
                puff.Emit(50);
                Destroy(puff.gameObject, 3f);
                Sfx.Play(Sfx.Whoosh, 0.5f);
                return;
            }
        }

        /// Its cable actions, with their keys (shown as key caps): plug the cable in hand, take one, unplug.
        public void CableKeys(System.Collections.Generic.List<(string key, string label)> k)
        {
            if (Living || Wind) return;
            if (FuelNetwork.Carrying >= 0)
            {
                if (FuelNetwork.Carrying == record.uid) k.Add(("E", L.T("ranger le câble", "stow the cable")));
                else if (FuelNetwork.CanPlug(this)) k.Add(("E", L.T("brancher ici", "plug in here")));
                return;
            }
            if (GivesCables && FuelNetwork.CanTakeFrom(this)) k.Add(("E", L.T("prendre un câble", "take a cable")));
            if (CanUnplug) k.Add(("R", L.T("débrancher", "unplug")));
        }

        /// A quick [E] on a plugged machine (a cable relay too): takes a cable from it, to plug another machine.
        /// Only the network's relays (cable relays, ergols tanks) hand out cables; the machines don't.
        bool GivesCables => def.id == "cable_relay" || def.id == "fuel_tank";
        public bool CanTap => !Living && !Wind && GivesCables && FuelNetwork.Carrying < 0 && FuelNetwork.CanTakeFrom(this);
        public void Tap() => FuelNetwork.TakeCable(record.uid);

        /// [R]: lets go of the cable in hand, or else unplugs this machine (cables are taken and plugged with [E]).
        public void Secondary()
        {
            if (Living) return;
            if (FuelNetwork.Carrying >= 0) FuelNetwork.DropCable();
            else if (CanUnplug) FuelNetwork.Unplug(this);
        }

        // ---- the ice crater: the machines that work the ice (the permafrost extractor, the ice electrolyser) sit
        // right on the great ice lens there, and give five times as much. Nothing in the game says so: it is for
        // whoever runs relays all the way down there and notices the numbers.
        float craterK = -1f;
        float CraterK
        {
            get
            {
                if (craterK >= 0f) return craterK;
                bool iceWork = def.id == "permafrost" || def.id == "electrolyser";
                Vector2 p = new Vector2(transform.position.x, transform.position.z);
                craterK = iceWork && Vector2.Distance(p, WorldBuilder.LakeCenter) < WorldBuilder.LakeRadius ? 5f : 1f;
                return craterK;
            }
        }

        // ---- blows: hit long enough with the pick or the laser, a machine breaks apart
        float damage, damagedAt = -99f;
        static float warnedAt = -99f;

        /// A blow (pick) or a moment of beam (laser): `amount` of its integrity (1 = destroyed). It mends by itself
        /// after a few quiet seconds.
        public void Hit(float amount, Vector3 at, Vector3 normal)
        {
            if (Living || damage >= 1f) return;
            damage += amount;
            damagedAt = Time.time;
            if (Random.value < 0.6f) Juice.Sparks(at, normal, 6, 4f);
            if (Time.time - warnedAt > 8f)
            {
                warnedAt = Time.time;
                Game.I.Notify(L.T($"Tu abîmes « {def.name} » : continue et elle sera détruite.", $"You're damaging \"{def.name}\": keep going and it will be destroyed."), UI.Orange);
            }
            if (damage >= 1f) BreakApart();
        }

        /// Integrity left, 0..1 (shown in the prompt once damaged).
        public float Integrity => 1f - Mathf.Clamp01(damage);

        void BreakApart()
        {
            Vector3 p = transform.position + Vector3.up * 1f;
            Juice.Flash(p, new Color(1f, 0.6f, 0.3f), 8f, 0.25f);
            Juice.Sparks(p, Vector3.up, 30, 8f);
            Juice.Debris(p, Vector3.up, new Color(0.55f, 0.55f, 0.58f), 22, 6f);
            Juice.Dust(p, Vector3.up, new Color(0.72f, 0.45f, 0.32f, 0.6f), 10, 1.5f);
            Juice.Shake(0.12f, 0.4f);
            Sfx.Play(Sfx.Boom, 0.6f, 0.1f);
            FuelNetwork.Forget(this);
            Game.I.Data.machines.Remove(record);
            Game.I.Notify(L.T($"« {def.name} » est détruite.", $"\"{def.name}\" is destroyed."), UI.Red);
            Game.I.RaiseChanged();
            Game.I.Save();
            Destroy(gameObject);
        }

        bool fueled = true;
        public bool Fueled => fueled;
        ParticleSystem[] fx;
        bool fxOn = true;

        void Start()
        {
            fx = GetComponentsInChildren<ParticleSystem>(true);
            if (def.id == "fuel_station") SuitDock.OnStation(this);       // its hose: a socket for the suit
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (damage > 0f && Time.time - damagedAt > 6f) damage = Mathf.Max(0f, damage - dt * 0.1f);
            float warm = Living ? Mathf.Lerp(0.5f, 2f, Game.I.AirProgress) : 1f;      // the living grow faster as the air thickens (not the temperature: it is no goal)
            if (Living) warm *= 1f + 0.5f * Game.I.Level("fertiliser");           // nitrogen fertiliser: grows faster
            record.age += dt * warm;
            bool powered = Powered;
            if (!Living && !def.network && powered)
            {
                float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
                record.dust = Mathf.Min(1f, record.dust + dt * (1f / 2400f + storm / 70f));
            }
            // a machine only runs plugged into the network; the ergols reach it down the cables
            fueled = def.fuel <= 0f || (powered && Game.I.BurnFuel(def.fuel * dt));
            if (powered)
            {
                if (!Wind) Game.I.Apply(def.effect, def.rate * Multiplier * (fueled ? 1f : 0.4f) * dt);   // (a turbine's gas: in its bubbles)
                if (def.id == "ghg_factory") Game.I.Apply(MachineEffect.AddO2, def.rate * GasWorksO2 * Multiplier * (fueled ? 1f : 0.4f) * dt);   // its oxides: O₂ too
                if (def.id == "ammonia") Game.I.AddErgols(0.2f / 60f * Efficiency * dt);   // NH3 -> N2 + H2, sent down the cables
                if (Living) Game.I.Apply(MachineEffect.AddN2, CompostRate * dt);           // fallen leaves rot: the soil's bacteria release N2
                if (def.id == "steam")                                                    // burning ergols: vapour
                {
                    Game.I.AddVapour(def.rate * Efficiency * (fueled ? 1f : 0.4f) * dt);   // mostly frost while it's this cold
                }
                if (spinner) spinner.Rotate(0f, 180f * Efficiency * dt, 0f, Space.Self);
            }
            if (fx != null && fxOn != powered)
            {
                fxOn = powered;
                foreach (var p in fx) { if (!p) continue; var em = p.emission; em.enabled = powered; }
            }
            if (growth) growth.localScale = Vector3.one * Mathf.Lerp(def.id == "sprout" ? 0.1f : 0.3f, 1f, Grown);
            UpdateDust(dt);
        }

        // ------------------------------------------------------------ dust

        // The dust the machine gathers shows on it: a shell of MarsBloom/MachineDust over each of its meshes (same mesh,
        // same transform), its _Dust set from record.dust. Built once there is dust to show, and again if the model's
        // meshes change (sculptures finish building asynchronously); cleaning takes it off at once.
        static Material dustMat;
        static readonly int DustId = Shader.PropertyToID("_Dust");
        readonly System.Collections.Generic.List<MeshRenderer> dustShells = new System.Collections.Generic.List<MeshRenderer>();
        MaterialPropertyBlock dustBlock;
        int dustMeshes = -1;
        float dustShown = -1f, dustCheck;

        void UpdateDust(float dt)
        {
            if (Living || def.network) return;
            float d = record.dust;
            dustCheck -= dt;
            if (dustCheck <= 0f)
            {
                dustCheck = 2f;
                if (d > 0.01f && CountDustable() != dustMeshes) BuildDust();
            }
            if (dustShells.Count == 0 || Mathf.Abs(d - dustShown) < 0.003f) return;
            dustShown = d;
            dustBlock.SetFloat(DustId, d);
            foreach (var r in dustShells)
            {
                if (!r) continue;
                r.SetPropertyBlock(dustBlock);
                r.enabled = d > 0.01f;
            }
        }

        /// The meshes that take dust: opaque, shown, not a dust shell themselves (glass, soap film, glows stay clean).
        static bool Dustable(MeshFilter mf)
        {
            if (!mf.sharedMesh || mf.name == "Dust") return false;
            var mr = mf.GetComponent<MeshRenderer>();
            return mr && mr.enabled && mr.sharedMaterial && mr.sharedMaterial.renderQueue < 2450;
        }

        int CountDustable()
        {
            int n = 0;
            foreach (var mf in GetComponentsInChildren<MeshFilter>()) if (Dustable(mf)) n++;
            return n;
        }

        void BuildDust()
        {
            if (!dustMat) dustMat = Resources.Load<Material>("Fx/MachineDust");
            if (!dustMat) return;
            foreach (var r in dustShells) if (r) Destroy(r.gameObject);
            dustShells.Clear();
            if (dustBlock == null) dustBlock = new MaterialPropertyBlock();
            var sources = new System.Collections.Generic.List<MeshFilter>();
            foreach (var mf in GetComponentsInChildren<MeshFilter>()) if (Dustable(mf)) sources.Add(mf);
            foreach (var mf in sources)
            {
                var go = new GameObject("Dust");
                go.transform.SetParent(mf.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                var mats = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
                for (int k = 0; k < mats.Length; k++) mats[k] = dustMat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = true;
                // a scanned model fades out with its LOD group: its dust goes with it
                var lod = mf.GetComponentInParent<LODGroup>();
                if (lod)
                {
                    var lods = lod.GetLODs();
                    if (lods.Length > 0)
                    {
                        var list = new System.Collections.Generic.List<Renderer>(lods[0].renderers) { r };
                        lods[0].renderers = list.ToArray();
                        lod.SetLODs(lods);
                    }
                }
                dustShells.Add(r);
            }
            dustMeshes = sources.Count;
            dustShown = -1f;
        }

        // ----------------------------------------------------------- models

        public static Machine Spawn(PlacedMachine rec, Transform parent)
        {
            var def = GameDB.Item(rec.id);
            if (rec.uid <= 0) rec.uid = Game.I.Data.nextUid++;          // (old saves: given on load)
            else Game.I.Data.nextUid = Mathf.Max(Game.I.Data.nextUid, rec.uid + 1);
            Toy.VariantSeed = rec.uid;                     // a tree keeps its shape from one session to the next
            var go = BuildModel(def, parent, out Transform spin, out Transform grow);
            Toy.VariantSeed = 0;
            // standing on the ground as it lies: tilted with the slope (plants grow straight up)
            bool living = def.id == "tree" || def.id == "sprout";
            go.transform.SetPositionAndRotation(rec.pos, living ? Quaternion.Euler(0f, rec.yaw, 0f) : OnGround(rec.pos, rec.yaw));
            var m = go.AddComponent<Machine>();
            m.def = def;
            m.record = rec;
            m.spinner = spin;
            m.growth = grow;
            return m;
        }

        /// A machine's rotation on the ground: its yaw, tilted with the slope averaged under its footprint.
        public static Quaternion OnGround(Vector3 pos, float yaw, float radius = 1.3f)
        {
            var b = WorldBuilder.Current ?? (World.I ? World.I.Builder : null);
            if (b == null) return Quaternion.Euler(0f, yaw, 0f);
            Vector3 n = b.Normal(pos.x, pos.z);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                n += b.Normal(pos.x + Mathf.Cos(a) * radius, pos.z + Mathf.Sin(a) * radius);
            }
            n.Normalize();
            return Quaternion.FromToRotation(Vector3.up, n) * Quaternion.Euler(0f, yaw, 0f);
        }

        /// Builds the visual (and collider) for a machine type. Also used for the placement ghost.
        public static GameObject BuildModel(ItemDef def, Transform parent, out Transform spinner, out Transform growth)
        {
            spinner = null;
            growth = null;
            var root = new GameObject(def.name);
            root.transform.SetParent(parent, false);
            var t = root.transform;

            if (TryCustomModel(def, t, out growth)) return root;
            // hand-built model: Toy adds one tight collider per significant part (no more walking through pumps or legs)
            if (Toy.Machine(def, t, out spinner, out growth, out _, out _)) return root;
            var metal = Art.Panel(new Color(0.8f, 0.81f, 0.83f), 0.55f, 0.5f);
            var dark = Art.Lit(new Color(0.18f, 0.19f, 0.22f), 0.5f, 0.4f);
            Color c = def.color;
            var glow = Art.Emissive(c * 0.5f, c * 2.5f);
            float colliderH = 1.5f, colliderR = 0.9f;

            switch (def.id)
            {
                case "algae":
                    Art.Prim(PrimitiveType.Cylinder, "Base", t, dark, new Vector3(0, 0.15f, 0), new Vector3(1.6f, 0.15f, 1.6f));
                    Art.Prim(PrimitiveType.Cylinder, "Tank", t, Art.Emissive(new Color(0.2f, 0.6f, 0.25f), new Color(0.3f, 1.4f, 0.4f)),
                        new Vector3(0, 0.75f, 0), new Vector3(1.3f, 0.5f, 1.3f));
                    Art.Prim(PrimitiveType.Cylinder, "Rim", t, metal, new Vector3(0, 1.27f, 0), new Vector3(1.4f, 0.04f, 1.4f));
                    SoapFilm.Plume("Bubbles", t, new Vector3(0, 1.3f, 0), new Color(0.7f, 1f, 0.8f, 0.6f), 8f, 0.07f, 0.6f, 2f, -0.03f);
                    break;
                case "bacteria":
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f * Mathf.Deg2Rad;
                        var p = new Vector3(Mathf.Cos(a) * 0.55f, 0f, Mathf.Sin(a) * 0.55f);
                        Art.Prim(PrimitiveType.Cylinder, "Vat", t, metal, p + Vector3.up * 0.5f, new Vector3(0.6f, 0.5f, 0.6f));
                        Art.Prim(PrimitiveType.Sphere, "Culture", t, glow, p + Vector3.up * 1f, new Vector3(0.55f, 0.25f, 0.55f));
                    }
                    SoapFilm.Plume("Gas", t, new Vector3(0, 1.1f, 0), new Color(0.85f, 0.7f, 1f, 0.35f), 4f, 0.35f, 0.4f, 3f, -0.02f);
                    break;
                case "electrolyser":
                    Art.Prim(PrimitiveType.Cube, "Body", t, metal, new Vector3(0, 0.6f, 0), new Vector3(1.4f, 1.2f, 1f));
                    Art.Prim(PrimitiveType.Cylinder, "CellA", t, glow, new Vector3(-0.35f, 1.5f, 0), new Vector3(0.35f, 0.4f, 0.35f));
                    Art.Prim(PrimitiveType.Cylinder, "CellB", t, glow, new Vector3(0.35f, 1.5f, 0), new Vector3(0.35f, 0.4f, 0.35f));
                    Art.Prim(PrimitiveType.Cube, "Pipe", t, dark, new Vector3(0, 0.15f, 0.7f), new Vector3(0.2f, 0.2f, 0.6f));
                    SoapFilm.Plume("Steam", t, new Vector3(0, 2f, 0), new Color(1f, 1f, 1f, 0.35f), 6f, 0.4f, 0.8f, 2.5f, -0.04f);
                    colliderH = 2f;
                    break;
                case "nitrate_drill":
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f, 0f);
                        Art.Prim(PrimitiveType.Cylinder, "Leg", t, dark, q * new Vector3(0, 1.3f, 0.6f), new Vector3(0.12f, 1.4f, 0.12f),
                            false, q * Quaternion.Euler(-22f, 0f, 0f));
                    }
                    Art.Prim(PrimitiveType.Cube, "Head", t, Art.Lit(c, 0.4f), new Vector3(0, 2.6f, 0), new Vector3(0.7f, 0.5f, 0.7f));
                    var drill = Art.Prim(PrimitiveType.Cylinder, "Drill", t, metal, new Vector3(0, 1.2f, 0), new Vector3(0.25f, 1.3f, 0.25f));
                    spinner = drill.transform;
                    Art.Prim(PrimitiveType.Sphere, "Lamp", t, glow, new Vector3(0, 2.95f, 0), Vector3.one * 0.2f);
                    Art.Particles("Dust", t, new Vector3(0, 0.1f, 0), new Color(0.8f, 0.5f, 0.35f, 0.4f), 5f, 0.5f, 0.6f, 2f, 0.02f);
                    colliderH = 3f;
                    break;
                case "converter":
                    Art.Prim(PrimitiveType.Cube, "Block", t, metal, new Vector3(0, 1.2f, 0), new Vector3(3.2f, 2.4f, 2.2f));
                    Art.Prim(PrimitiveType.Cube, "Stripe", t, glow, new Vector3(0, 1.6f, -1.11f), new Vector3(2.8f, 0.2f, 0.02f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Art.Prim(PrimitiveType.Cylinder, "Stack", t, dark, new Vector3(s * 0.9f, 3.4f, 0.3f), new Vector3(0.6f, 1.1f, 0.6f));
                        SoapFilm.Plume("O2", t, new Vector3(s * 0.9f, 4.5f, 0.3f), new Color(0.6f, 0.9f, 1f, 0.45f), 8f, 0.7f, 1.4f, 3f, -0.05f);
                    }
                    var fan = Art.Prim(PrimitiveType.Cube, "Fan", t, dark, new Vector3(0, 2.45f, -0.4f), new Vector3(1.4f, 0.05f, 0.25f));
                    spinner = fan.transform;
                    colliderH = 4.5f; colliderR = 1.8f;
                    break;
                case "tree":
                {
                    var g = new GameObject("Growth").transform;
                    g.SetParent(t, false);
                    growth = g;
                    var bark = Art.Lit(new Color(0.4f, 0.27f, 0.18f), 0.2f);
                    Art.Prim(PrimitiveType.Cylinder, "Trunk", g, bark, new Vector3(0, 1.5f, 0), new Vector3(0.35f, 1.5f, 0.35f));
                    var leaf = Art.Lit(new Color(0.3f, 0.65f, 0.3f), 0.25f);
                    var leaf2 = Art.Lit(new Color(0.45f, 0.75f, 0.35f), 0.25f);
                    Art.Prim(PrimitiveType.Sphere, "Canopy", g, leaf, new Vector3(0, 3.4f, 0), new Vector3(2.4f, 2f, 2.4f));
                    Art.Prim(PrimitiveType.Sphere, "Canopy", g, leaf2, new Vector3(0.7f, 3f, 0.3f), Vector3.one * 1.5f);
                    Art.Prim(PrimitiveType.Sphere, "Canopy", g, leaf2, new Vector3(-0.6f, 3.1f, -0.4f), Vector3.one * 1.4f);
                    Art.Prim(PrimitiveType.Sphere, "Canopy", g, leaf, new Vector3(0.1f, 4.2f, -0.2f), Vector3.one * 1.3f);
                    colliderH = 4f; colliderR = 0.4f;
                    break;
                }
                case "sprout":
                {
                    var g = new GameObject("Growth").transform;
                    g.SetParent(t, false);
                    growth = g;
                    var leaf = Art.Lit(new Color(0.35f, 0.75f, 0.3f), 0.3f);
                    var leaf2 = Art.Lit(new Color(0.5f, 0.85f, 0.35f), 0.3f);
                    for (int i = 0; i < 5; i++)
                    {
                        var q = Quaternion.Euler(Random.Range(20f, 50f), i * 72f + Random.Range(-15f, 15f), 0f);
                        Art.Prim(PrimitiveType.Sphere, "Leaf", g, i % 2 == 0 ? leaf : leaf2, q * Vector3.up * 0.25f, new Vector3(0.15f, 0.45f, 0.08f), false, q);
                    }
                    Art.Prim(PrimitiveType.Sphere, "Bud", g, Art.Emissive(new Color(0.9f, 0.4f, 0.8f), new Color(1.5f, 0.4f, 1.2f)), Vector3.up * 0.35f, Vector3.one * 0.12f);
                    Art.NoShadows(root);
                    return root;   // no collider: you can walk through sprouts
                }
                case "permafrost":
                {
                    Art.Prim(PrimitiveType.Cylinder, "Base", t, dark, new Vector3(0, 0.25f, 0), new Vector3(1.8f, 0.25f, 1.8f));
                    Art.Prim(PrimitiveType.Cube, "Frame", t, metal, new Vector3(0, 1.4f, 0), new Vector3(0.25f, 2.6f, 0.25f));
                    Art.Prim(PrimitiveType.Cylinder, "Tank", t, Art.Lit(new Color(0.7f, 0.85f, 1f), 0.8f, 0.2f), new Vector3(0.8f, 0.8f, 0f), new Vector3(0.8f, 0.6f, 0.8f));
                    Art.Prim(PrimitiveType.Cylinder, "Level", t, glow, new Vector3(0.8f, 0.8f, -0.39f), new Vector3(0.2f, 0.5f, 0.02f), false, Quaternion.Euler(90f, 0f, 0f));
                    var auger = Art.Prim(PrimitiveType.Cylinder, "Auger", t, metal, new Vector3(0, 0.9f, 0), new Vector3(0.3f, 1.1f, 0.3f));
                    spinner = auger.transform;
                    SoapFilm.Plume("Frost", t, new Vector3(0, 0.2f, 0), new Color(0.85f, 0.95f, 1f, 0.5f), 6f, 0.4f, 0.5f, 2f, -0.02f);
                    colliderH = 2.8f;
                    break;
                }
                case "humidifier":
                {
                    Art.Prim(PrimitiveType.Cylinder, "Body", t, metal, new Vector3(0, 0.9f, 0), new Vector3(1.4f, 0.9f, 1.4f));
                    Art.Prim(PrimitiveType.Cylinder, "Band", t, glow, new Vector3(0, 1.3f, 0), new Vector3(1.45f, 0.06f, 1.45f));
                    for (int i = 0; i < 3; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 120f, 0f);
                        Art.Prim(PrimitiveType.Cylinder, "Nozzle", t, dark, q * new Vector3(0f, 2.1f, 0.35f), new Vector3(0.22f, 0.3f, 0.22f));
                        SoapFilm.Plume("Vapour", t, q * new Vector3(0f, 2.5f, 0.35f), new Color(0.95f, 0.97f, 1f, 0.45f), 8f, 0.9f, 1.5f, 3.5f, -0.06f);
                    }
                    colliderH = 2.6f;
                    break;
                }
                case "ghg_factory":
                    Art.Prim(PrimitiveType.Cube, "Hall", t, metal, new Vector3(0, 1f, 0), new Vector3(3f, 2f, 2f));
                    Art.Prim(PrimitiveType.Cube, "Band", t, glow, new Vector3(0, 1.4f, -1.01f), new Vector3(2.6f, 0.15f, 0.02f));
                    for (int i = -1; i <= 1; i++)
                    {
                        Art.Prim(PrimitiveType.Cylinder, "Chimney", t, dark, new Vector3(i * 0.9f, 2.8f, 0.4f), new Vector3(0.45f, 0.8f, 0.45f));
                        SoapFilm.Plume("Gas", t, new Vector3(i * 0.9f, 3.6f, 0.4f), new Color(1f, 0.5f, 0.8f, 0.4f), 7f, 0.8f, 1.2f, 3.5f, -0.05f);
                    }
                    Art.Prim(PrimitiveType.Cylinder, "Tank", t, Art.Lit(new Color(0.9f, 0.4f, 0.7f), 0.5f, 0.3f), new Vector3(1.9f, 0.8f, -0.4f), new Vector3(0.9f, 0.8f, 0.9f));
                    colliderH = 3.6f; colliderR = 1.6f;
                    break;
                case "mirror":
                {
                    Art.Prim(PrimitiveType.Cylinder, "Pad", t, dark, new Vector3(0, 0.2f, 0), new Vector3(4f, 0.2f, 4f));
                    Art.Prim(PrimitiveType.Cylinder, "Mast", t, metal, new Vector3(0, 1.6f, 0), new Vector3(0.4f, 1.4f, 0.4f));
                    Art.Prim(PrimitiveType.Sphere, "Receiver", t, Art.Emissive(new Color(1f, 0.8f, 0.4f), new Color(6f, 4.5f, 1.5f)), new Vector3(0, 3.2f, 0), new Vector3(1.6f, 0.5f, 1.6f));
                    for (int i = 0; i < 6; i++)
                    {
                        var q = Quaternion.Euler(0f, i * 60f, 0f);
                        Art.Prim(PrimitiveType.Cube, "Petal", t, Art.Lit(new Color(0.85f, 0.85f, 0.9f), 0.95f, 1f), q * Vector3.forward * 1.3f + Vector3.up * 0.6f,
                            new Vector3(0.9f, 0.05f, 1.4f), false, q * Quaternion.Euler(-25f, 0f, 0f));
                    }
                    colliderH = 3.6f; colliderR = 2f;
                    break;
                }
                case "ammonia":
                {
                    var white = Art.Panel(new Color(0.92f, 0.93f, 0.95f), 0.6f, 0.3f);
                    Art.Prim(PrimitiveType.Cube, "Skid", t, dark, new Vector3(0, 0.12f, 0), new Vector3(3.2f, 0.24f, 1.8f));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Art.Prim(PrimitiveType.Sphere, "Tank", t, white, new Vector3(s * 0.95f, 1.05f, 0.1f), Vector3.one * 1.5f);
                        Art.Prim(PrimitiveType.Cylinder, "TankBand", t, Art.Lit(c, 0.4f), new Vector3(s * 0.95f, 1.05f, 0.1f), new Vector3(1.53f, 0.06f, 1.53f));
                        Art.Prim(PrimitiveType.Cylinder, "Pipe", t, metal, new Vector3(s * 0.45f, 1.7f, -0.45f), new Vector3(0.1f, 0.5f, 0.1f), false, Quaternion.Euler(0f, 0f, 90f));
                    }
                    Art.Prim(PrimitiveType.Cylinder, "Column", t, metal, new Vector3(0, 1.6f, -0.5f), new Vector3(0.45f, 1.5f, 0.45f));
                    var coil = Art.Prim(PrimitiveType.Cylinder, "Coil", t, Art.Emissive(new Color(1f, 0.85f, 0.3f), new Color(4f, 2.6f, 0.6f)),
                        new Vector3(0, 2.2f, -0.5f), new Vector3(0.52f, 0.35f, 0.52f));
                    spinner = coil.transform;
                    Art.Prim(PrimitiveType.Cylinder, "Vent", t, dark, new Vector3(0, 3.25f, -0.5f), new Vector3(0.25f, 0.15f, 0.25f));
                    SoapFilm.Plume("N2", t, new Vector3(0, 3.4f, -0.5f), new Color(0.8f, 0.92f, 1f, 0.4f), 9f, 0.7f, 1.3f, 3f, -0.05f);
                    colliderH = 3.4f; colliderR = 1.6f;
                    break;
                }
                case "steam":
                {
                    var white = Art.Panel(new Color(0.93f, 0.93f, 0.91f), 0.55f, 0.25f);
                    var orange = Art.Lit(new Color(1f, 0.5f, 0.16f), 0.45f);
                    var bronze = Art.Lit(new Color(0.78f, 0.52f, 0.28f), 0.75f, 0.9f);
                    Art.Prim(PrimitiveType.Cube, "Base", t, dark, new Vector3(0, 0.15f, 0), new Vector3(3f, 0.3f, 1.8f));
                    Art.Prim(PrimitiveType.Capsule, "Boiler", t, white, new Vector3(-0.3f, 1.05f, 0), new Vector3(1.3f, 1.1f, 1.3f), false, Quaternion.Euler(0f, 0f, 90f));
                    for (int b = -1; b <= 1; b++)
                        Art.Prim(PrimitiveType.Cylinder, "Band", t, orange, new Vector3(-0.3f + b * 0.55f, 1.05f, 0), new Vector3(1.33f, 0.06f, 1.33f), false, Quaternion.Euler(0f, 0f, 90f));
                    Art.Prim(PrimitiveType.Cylinder, "Chimney", t, bronze, new Vector3(-0.8f, 2.1f, 0), new Vector3(0.32f, 0.6f, 0.32f));
                    Art.Prim(PrimitiveType.Cylinder, "Piston", t, bronze, new Vector3(0.75f, 1f, 0.45f), new Vector3(0.22f, 0.4f, 0.22f));
                    Art.Prim(PrimitiveType.Cylinder, "Piston", t, bronze, new Vector3(0.75f, 1f, -0.45f), new Vector3(0.22f, 0.4f, 0.22f));
                    var wheel = Art.MeshObject("Flywheel", t, Art.Torus, orange, new Vector3(1.25f, 1.1f, 0f), new Vector3(1.1f, 0.6f, 1.1f), Quaternion.Euler(0f, 0f, 90f));
                    spinner = wheel.transform;
                    SoapFilm.Plume("Steam", t, new Vector3(-0.8f, 2.75f, 0), new Color(1f, 1f, 1f, 0.45f), 10f, 0.7f, 1.4f, 3f, -0.06f);
                    colliderH = 2.6f; colliderR = 1.5f;
                    break;
                }
                case "reactor":
                    Art.Prim(PrimitiveType.Cylinder, "Base", t, dark, new Vector3(0, 0.4f, 0), new Vector3(4f, 0.4f, 4f));
                    Art.Prim(PrimitiveType.Sphere, "Dome", t, metal, new Vector3(0, 1.4f, 0), new Vector3(3.5f, 3f, 3.5f));
                    var ring = Art.Prim(PrimitiveType.Cylinder, "Ring", t, glow, new Vector3(0, 1.6f, 0), new Vector3(3.7f, 0.08f, 3.7f));
                    spinner = ring.transform;
                    Art.Prim(PrimitiveType.Cylinder, "Tower", t, metal, new Vector3(1.5f, 3f, 0), new Vector3(0.5f, 2.2f, 0.5f));
                    Art.Prim(PrimitiveType.Sphere, "Beacon", t, glow, new Vector3(1.5f, 5.3f, 0), Vector3.one * 0.35f);
                    SoapFilm.Plume("N2", t, new Vector3(1.5f, 5.4f, 0), new Color(1f, 1f, 0.75f, 0.35f), 10f, 0.9f, 1.6f, 3.5f, -0.04f);
                    var lgo = new GameObject("Glow");
                    lgo.transform.SetParent(t, false);
                    lgo.transform.localPosition = Vector3.up * 2.5f;
                    var l = lgo.AddComponent<Light>();
                    l.type = LightType.Point; l.color = c; l.range = 12f; l.intensity = 3f;
                    colliderH = 5.5f; colliderR = 2f;
                    break;
            }

            var col = root.AddComponent<CapsuleCollider>();
            col.height = colliderH;
            col.radius = colliderR;
            col.center = Vector3.up * colliderH * 0.5f;
            return root;
        }

        /// Uses a model from the ModelLibrary ("machine_<id>", or a random tree for "tree") if available.
        static bool TryCustomModel(ItemDef def, Transform root, out Transform growth)
        {
            growth = null;
            var lib = ModelLibrary.Current;
            if (!lib) return false;
            string key = "machine_" + def.id;
            Transform holder = root;
            bool living = def.id == "tree" || def.id == "sprout";
            if (living)
            {
                growth = new GameObject("Growth").transform;
                growth.SetParent(root, false);
                holder = growth;
            }

            Transform model = ModelLibrary.Spawn(key, holder);
            if (!model && def.id == "tree" && lib.trees.Count > 0 && !Toy.Replaces("machine_tree"))
            {
                var prefab = lib.trees[Random.Range(0, lib.trees.Count)];
                model = ModelFit.Spawn(prefab, holder, ModelLibrary.DefaultFor(key).size * Random.Range(0.85f, 1.15f), true,
                    Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), 0f, true, true);
            }
            if (!model && def.id == "sprout" && lib.plants.Count > 0 && !Toy.Replaces("machine_sprout"))
            {
                var prefab = lib.plants[Random.Range(0, lib.plants.Count)];
                model = ModelFit.Spawn(prefab, holder, Random.Range(0.5f, 1.1f), true, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), 0.02f, true, true);
                return true;   // sprouts have no collider
            }
            if (!model)
            {
                if (growth) { Object.DestroyImmediate(growth.gameObject); growth = null; }
                return false;
            }

            var b = ModelFit.LocalBounds(root, model);
            if (def.id == "tree")
            {
                var col = root.gameObject.AddComponent<CapsuleCollider>();
                col.height = Mathf.Max(0.5f, b.size.y);
                col.radius = 0.4f;
                col.center = new Vector3(0f, b.size.y * 0.5f, 0f);
            }
            else ModelFit.AddTightColliders(model);      // exact mesh collision on the generated model

            // Keep the gas FX so the machine still reads as "working".
            if (def.id != "tree")
                SoapFilm.Plume("Gas", root, Vector3.up * b.max.y, new Color(def.color.r, def.color.g, def.color.b, 0.35f), 6f,
                    Mathf.Clamp(b.size.x * 0.25f, 0.2f, 0.9f), 1.2f, 3f, -0.04f);
            return true;
        }
    }
}
