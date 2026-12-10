using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Hotbar: the hand tools only (bubble launcher, pick/laser, vacuum, area scanner, bubble bazooka, seed gun). The machines stay in
    /// the ship's hold and are deployed from the ship terminal (DeployView). Also handles E-interaction.
    public class ToolBelt : MonoBehaviour
    {
        public static ToolBelt I;
        /// Last time the mining tool was aimed at water ice (the HUD shows the mining tank then).
        public static float AimIceAt = -99f;
        public const string BubbleToy = "bubble";

        public Camera cam;
        public readonly List<string> Slots = new List<string>();
        public int Selected { get; private set; }
        public string SelectedId => Slots.Count > 0 ? Slots[Mathf.Clamp(Selected, 0, Slots.Count - 1)] : "";      // (none: empty hands)

        public IInteractable Target { get; private set; }
        public float HoldProgress { get; private set; }
        public DigSite NearestSite { get; private set; }
        public float NearestDistance { get; private set; }
        /// The scanner is bought from the UN: without it there is no detection at all (dig sites are found by eye).
        /// The area scanner is part of the base equipment (handed out with the bubble cannon once the flag stands);
        /// the UN only sells upgrades for it.
        public static bool HasScanner => Game.I.Data.flagPlanted;
        public float ScanRange => HasScanner ? 90f + 35f * Game.I.Level("scanner") : 0f;
        public string PlacementHint { get; private set; }

        Transform wand;
        float blowTimer;
        float wandKick;

        // view model ("juice"): every hand-held tool hangs under this root, which bobs, sways and plays the draw animation
        Transform viewRoot;
        CharacterController cc;
        float bobPhase, equipT = 1f;
        Vector3 swayPos;
        Quaternion swayRot = Quaternion.identity;
        string lastSel;

        // SF3D models face the camera the way the source image did (image right = Unity +X once glTFast has
        // mirrored X). A barrel pointing to the image's right needs -90 degrees of yaw to point forward, +90 if it
        // points left. Tuned per model from its source image.
        public static float LaserYaw = 90f, VacuumYaw = 90f, SeedGunYaw = 90f, PickYaw = 90f;
        Vector3 wandMouth = new Vector3(0f, 0.09f, 0.08f);

        void Awake() { I = this; DevHoldFire = false; }

        static Transform SpawnTool(string key, Transform parent, float yaw, Vector3 offset)
        {
            var m = ModelLibrary.Spawn(key, parent);
            if (!m) return null;
            m.localRotation = Quaternion.Euler(0f, yaw, 0f);
            m.localPosition = offset;
            return m;
        }

        /// Front point of a spawned model (barrel tip / nozzle) in `space` coordinates.
        static Vector3 FrontPoint(Transform space, Transform model)
        {
            var b = ModelFit.LocalBounds(space, model);
            return new Vector3(b.center.x, b.center.y + b.extents.y * 0.25f, b.max.z);
        }

        static float EaseOut(float x) => 1f - (1f - x) * (1f - x);
        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        void ViewModel(string sel)
        {
            if (lastSel != null && sel != lastSel) { equipT = 0f; Sfx.Play(Sfx.Swish, 0.2f, 0.15f); }
            lastSel = sel;
            equipT = Mathf.MoveTowards(equipT, 1f, Time.deltaTime * 4f);
            float e = 1f - Mathf.Pow(1f - equipT, 3f);

            Vector3 v = cc ? cc.velocity : Vector3.zero;
            v.y = 0f;
            float speed = cc && cc.isGrounded ? v.magnitude : 0f;
            bobPhase += Time.deltaTime * speed * 1.8f;
            float amt = Mathf.Clamp(speed / 4.5f, 0f, 1.5f);
            Vector3 bob = new Vector3(Mathf.Sin(bobPhase) * 0.012f, -Mathf.Abs(Mathf.Cos(bobPhase)) * 0.016f, 0f) * amt;

            float mx = UI.Blocking ? 0f : Mathf.Clamp(Input.GetAxis("Mouse X"), -3f, 3f);
            float my = UI.Blocking ? 0f : Mathf.Clamp(Input.GetAxis("Mouse Y"), -3f, 3f);
            float k = 1f - Mathf.Exp(-Time.deltaTime * 10f);
            swayPos = Vector3.Lerp(swayPos, new Vector3(-mx * 0.008f, -my * 0.008f, 0f), k);
            swayRot = Quaternion.Slerp(swayRot, Quaternion.Euler(my * 1.5f, -mx * 1.5f, mx * 2.5f), k);

            viewRoot.localPosition = bob + swayPos + new Vector3(0.02f * (1f - e), -0.3f * (1f - e), 0f);
            viewRoot.localRotation = swayRot * Quaternion.Euler(30f * (1f - e), 0f, -10f * (1f - e));
        }

        void Start()
        {
            cc = GetComponent<CharacterController>();
            viewRoot = new GameObject("ViewModel").transform;
            viewRoot.SetParent(cam.transform, false);
            BuildWand();
            // all the hand tools are built now (they used to be built on the first playable frame: a pause right
            // after the landing cinematic)
            BuildGun();
            BuildMiningTools();
            gun.gameObject.SetActive(false);
            pick.gameObject.SetActive(false);
            laserGun.gameObject.SetActive(false);
            vacuumTool.gameObject.SetActive(false);
            BuildBazooka();
            bazooka.gameObject.SetActive(false);
            gameObject.AddComponent<AreaScanner>().Init(viewRoot);
            BuildHeldFlag();
            UNFlag.Restore();
        }

        // ------------------------------------------------------------ UN flag (first mission)

        Transform heldFlag;

        void BuildHeldFlag()
        {
            heldFlag = new GameObject("HeldFlag").transform;
            heldFlag.SetParent(viewRoot, false);
            var model = new GameObject("Model").transform;
            model.SetParent(heldFlag, false);
            // a small flag held low on the right, the cloth in the lower right corner (never over the HUD panels)
            model.localScale = Vector3.one * 0.2f;          // the 3,4 m flag folded down to hand size
            model.localPosition = new Vector3(0f, -0.44f, 0f);
            UNFlag.Build(model);
            heldFlag.localPosition = new Vector3(0.3f, -0.3f, 0.62f);
            heldFlag.localRotation = Quaternion.Euler(8f, -25f, -12f);
            Art.NoShadows(heldFlag.gameObject);
            Art.SetLayer(heldFlag.gameObject, 2);
            heldFlag.gameObject.SetActive(false);
        }

        /// Flag in hand: aim at bare Martian ground within reach (not the lander, not a machine) and click.
        void FlagUse()
        {
            PlacementHint = "";
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            bool ok = Physics.Raycast(ray, out var hit, UNFlag.Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                      && hit.collider is TerrainCollider && hit.normal.y > 0.75f;
            if (ShipInterior.I && ShipInterior.I.Inside) { PlacementHint = (L.En ? "Step out of the lander to plant the UN flag" : "Sors du vaisseau pour planter le drapeau de l'ONU"); return; }
            PlacementHint = ok ? (L.En ? "[Left click] Plant the UN flag here" : "[Clic gauche] Planter le drapeau de l'ONU ici") : (L.En ? "Aim at the Martian ground to plant the flag" : "Vise le sol martien pour planter le drapeau");
            if (!ok || !Input.GetMouseButtonDown(0)) return;
            Vector3 face = -cam.transform.forward; face.y = 0f;
            float yaw = face.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(face).eulerAngles.y - 90f : 0f;   // the cloth shows its face to the planter
            heldFlag.gameObject.SetActive(false);
            UNFlag.PlantHere(hit.point, yaw);
        }

        string wandKey;

        /// The bubble launcher for the current "bubble_up" level: the v1 wand at first, the two-shot pistol (1), then the
        /// rotary machine gun with 4 barrels (2+), 6 barrels (3+), 8 barrels and bigger tanks (5+).
        public static string WandKeyForLevel() => LauncherKey(Game.I ? Game.I.Level("bubble_up") : 0);

        /// The launcher's model at an upgrade level: the v1 wand, the two-shot pistol, then the 4, 6 and 8-barrel guns.
        public static string LauncherKey(int lvl) =>
            lvl >= 5 ? "tool_bubblegun3" : lvl >= 3 ? "tool_bubblegun2" : lvl >= 2 ? "tool_bubblegun1" : lvl >= 1 ? PistolKey : WandV1Key;

        /// The mining laser's model for a "laser" level (Mk I to Mk V), and the vacuum's for a "vacuum_up" level (the
        /// first vacuum, then turbines I to III): each one its own sculpture.
        public static string LaserKey(int lvl) => "tool_laser" + Mathf.Clamp(lvl, 1, 5);
        /// The mining laser is out of the game (no crate, not sold): mining is the pick's job. Old saves that had
        /// bought it keep their levels in the save but use the pick.
        public const bool LaserEnabled = false;
        public static int LaserLevel => LaserEnabled && Game.I ? Game.I.Level("laser") : 0;
        public static string VacuumKey(int lvl) => lvl <= 0 ? "tool_vacuum" : "tool_vacuum" + Mathf.Clamp(lvl, 1, 3);

        /// The guns' power for a launcher level: the v1 wand came before the pistol, which still fires at gun level 0.
        public static int GunLevel(int lvl) => Mathf.Max(0, lvl - 1);

        void BuildWand()
        {
            if (wand) Destroy(wand.gameObject);
            wandKey = WandKeyForLevel();
            bool pistol = wandKey == PistolKey, v1 = wandKey == WandV1Key;
            wand = new GameObject(v1 ? "BubbleWand" : pistol ? "BubblePistol" : "BubbleCannon").transform;
            wand.SetParent(viewRoot, false);
            wand.localPosition = v1 ? WandV1Home : pistol ? PistolHome : GunHome;
            wand.localRotation = v1 ? WandV1HomeRot : pistol ? PistolHomeRot : GunHomeRot;
            if (v1) wand.localScale = Vector3.one * 0.75f;       // the ring wand filled too much of the view (the bubbles still leave its loop)
            Toy.Tool(wandKey, wand, out wandMouth);
            barrels = muzzleTop = muzzleBottom = null;
            foreach (var tr in wand.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name == "Barrels") barrels = tr;
                else if (tr.name == "Muzzle0") muzzleTop = tr;
                else if (tr.name == "Muzzle1") muzzleBottom = tr;
            }
            Art.NoShadows(wand.gameObject);
            Art.SetLayer(wand.gameObject, 2);
        }

        public const string SeedGun = "seedgun";
        public const string Mining = "mining";
        public const string Vacuum = "vacuum";
        public const string ScanTool = "scantool";     // area scanner (bought from the UN)
        public const string FlagTool = "unflag";       // the UN flag, alone in hand until it is planted (first mission)
        Transform pick, laserGun, vacuumTool, beam;
        Vector3 laserTip, vacNozzle, gunMuzzle = new Vector3(0f, 0.02f, 0.3f);
        float swingT, pickRecoil, laserHeat, zapTimer;
        const float SwingTime = 0.5f;
        static readonly Vector3 PickPos = new Vector3(0.3f, -0.3f, 0.55f), LaserPos = new Vector3(0.28f, -0.25f, 0.5f),
                                VacPos = new Vector3(0.3f, -0.28f, 0.5f), GunPos = new Vector3(0.28f, -0.25f, 0.5f);
        ParticleSystem mineFx, steamFx, vacuumFx;
        VacuumVortex vortex;
        AudioSource suckLoop;
        MaterialPropertyBlock beamMpb;
        float toolSound;

        void BuildMiningTools()
        {
            var metal = Art.Lit(new Color(0.75f, 0.76f, 0.8f), 0.7f, 0.8f);
            var dark = Art.Lit(new Color(0.15f, 0.15f, 0.18f), 0.5f, 0.5f);
            var orange = Art.Lit(new Color(1f, 0.5f, 0.16f), 0.4f);

            pick = new GameObject("IcePick").transform;
            pick.SetParent(viewRoot, false);
            pick.localPosition = new Vector3(0.3f, -0.3f, 0.55f);
            pick.localScale = Vector3.one * 1.05f;       // bigger, chunkier pick
            var pickModel = ModelLibrary.Spawn("tool_icepick", pick);
            if (pickModel)
            {
                // Upright model (handle down, blades along X): the long pick (image left) points forward, head leans away.
                pickModel.localPosition = new Vector3(0f, -0.12f, 0f);
                pickModel.localRotation = Quaternion.Euler(20f, 0f, 0f) * Quaternion.Euler(0f, PickYaw, 0f);
            }
            else if (!Toy.Tool("tool_icepick", pick, out _))
            {
                Art.Prim(PrimitiveType.Cylinder, "Shaft", pick, orange, Vector3.zero, new Vector3(0.03f, 0.2f, 0.03f), false, Quaternion.Euler(-60f, 0f, 0f));
                Art.Prim(PrimitiveType.Cube, "Head", pick, metal, new Vector3(0f, 0.17f, 0.1f), new Vector3(0.03f, 0.04f, 0.28f), false, Quaternion.Euler(-60f, 0f, 0f));
                Art.MeshObject("Spike", pick, Art.Cone, metal, new Vector3(0f, 0.08f, 0.24f), new Vector3(0.04f, 0.12f, 0.04f), Quaternion.Euler(30f, 0f, 0f));
            }

            laserGun = new GameObject("MiningLaser").transform;
            laserGun.SetParent(viewRoot, false);
            laserGun.localPosition = new Vector3(0.28f, -0.25f, 0.5f);
            laserGun.localScale = Vector3.one * 0.6f;
            BuildLaserModel();

            vacuumTool = new GameObject("Vacuum").transform;
            vacuumTool.SetParent(viewRoot, false);
            vacuumTool.localPosition = new Vector3(0.3f, -0.28f, 0.5f);
            BuildVacuumModel();

            foreach (var t in new[] { pick, laserGun, vacuumTool }) { Art.NoShadows(t.gameObject); Art.SetLayer(t.gameObject, 2); }

            beam = Art.Prim(PrimitiveType.Cylinder, "LaserBeam", null, Art.A.glowMaterial, Vector3.zero, Vector3.one).transform;
            Art.NoShadows(beam.gameObject);
            Art.SetLayer(beam.gameObject, 2);
            beamMpb = new MaterialPropertyBlock();
            beamMpb.SetColor("_Color", new Color(6f, 0.5f, 0.3f));
            beam.GetComponent<Renderer>().SetPropertyBlock(beamMpb);
            beam.gameObject.SetActive(false);
            mineFx = Art.Particles("IceChips", null, Vector3.zero, new Color(0.85f, 0.95f, 1f, 0.9f), 0f, 0.06f, 3f, 0.8f, 0.4f);
            // the mined ice flying into the suit's tank: small bright shards, shrinking as they reach it
            tankFx = Art.Particles("IceToTank", null, Vector3.zero, new Color(0.72f, 0.94f, 1f, 1f), 0f, 0.05f, 0f, 0.6f, 0f);
            var tsz = tankFx.sizeOverLifetime;
            tsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.25f));
            steamFx = Art.Particles("Steam", null, Vector3.zero, new Color(1f, 1f, 1f, 0.5f), 0f, 0.6f, 1f, 1.8f, -0.05f);
            vacuumFx = Art.Particles("Swirl", vacuumTool, vacNozzle, new Color(0.75f, 0.85f, 0.7f, 0.5f), 0f, 0.12f, -2f, 0.5f, 0f, false);
            vortex = VacuumVortex.Create();
            suckLoop = Sfx.Loop(Sfx.SuckLoop);
        }

        int laserModelLvl = -1, vacModelLvl = -1;
        Transform vacFan;
        float fanSpin;

        /// The laser in hand, rebuilt when a new model is bought (its own sculpture per Mk).
        void BuildLaserModel()
        {
            int l = Mathf.Clamp(LaserLevel, 1, 5);
            laserModelLvl = l;
            var old = laserGun.Find("Model");
            if (old) { old.name = "Old"; Destroy(old.gameObject); }
            var m = new GameObject("Model").transform;
            m.SetParent(laserGun, false);
            if (!Toy.Tool(LaserKey(l), m, out laserTip)) laserTip = new Vector3(0f, 0f, 0.29f);
            Art.NoShadows(m.gameObject);
            Art.SetLayer(m.gameObject, 2);
        }

        /// The vacuum in hand, rebuilt when a new turbine is bought; its fan spins while it sucks.
        void BuildVacuumModel()
        {
            int l = Game.I ? Mathf.Clamp(Game.I.Level("vacuum_up"), 0, 3) : 0;
            vacModelLvl = l;
            var old = vacuumTool.Find("Model");
            if (old) { old.name = "Old"; Destroy(old.gameObject); }
            var m = new GameObject("Model").transform;
            m.SetParent(vacuumTool, false);
            if (!Toy.Tool(VacuumKey(l), m, out vacNozzle)) vacNozzle = new Vector3(0f, 0f, 0.6f);
            vacFan = null;
            foreach (var tr in m.GetComponentsInChildren<Transform>(true)) if (tr.name == "Fan") vacFan = tr;
            vacuumTool.localScale = Vector3.one * 0.55f * (l >= 3 ? 0.84f : l == 2 ? 0.92f : 1f);     // the big turbines sit a bit smaller in the view
            if (vacuumFx) vacuumFx.transform.localPosition = vacNozzle;
            Art.NoShadows(m.gameObject);
            Art.SetLayer(m.gameObject, 2);
        }

        // the mining laser's five models (shop levels 1-5), from the hand cutter to the heavy plasma lance: each one
        // its own machine, with a fatter, hotter beam (red, orange, yellow, white, blue-white), more power and reach;
        // the two lances also melt the ice round the spot they hit (the blocks next to it in the quarry)
        public static string[] LaserNames => new[] { "", (L.En ? "Mk I · cutter" : "Mk I · découpeur"), (L.En ? "Mk II · drill" : "Mk II · foreuse"), (L.En ? "Mk III · melter" : "Mk III · fondeuse"), (L.En ? "Mk IV · thermal lance" : "Mk IV · lance thermique"), (L.En ? "Mk V · plasma lance" : "Mk V · lance à plasma") };
        static float LaserSize(int l) => 0.6f * (l >= 5 ? 0.86f : l >= 4 ? 0.92f : 1f);      // (the long lances a bit smaller in the view)
        static float LaserPower(int l) => 6f * Mathf.Pow(1.65f, Mathf.Max(0, l - 1)) * Game.ModK("mod_laser_power", 0.12f);   // litres a second: 6 to 44
        static float LaserReach(int l) => (12f + 4f * l) * Game.ModK("mod_laser_reach", 0.1f);
        static float LaserSplash(int l) => l >= 5 ? 3.2f : l >= 4 ? 1.8f : 0f;
        static Color LaserColor(int l) => l <= 1 ? new Color(6f, 0.5f, 0.3f) : l == 2 ? new Color(6f, 1.2f, 0.35f)
            : l == 3 ? new Color(6f, 2.6f, 0.6f) : l == 4 ? new Color(5.5f, 4.6f, 2.4f) : new Color(3.2f, 4.5f, 7f);

        void Mine(bool laser)
        {
            int lvl = LaserLevel;
            float range = laser ? LaserReach(lvl) : 3.2f;
            IceRock ice = null;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            bool hitSomething = Physics.Raycast(ray, out var hit, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hitSomething) ice = hit.collider.GetComponentInParent<IceRock>();
            // the bare ice of the crater's slopes: the ground itself is the ice lens
            if (hitSomething && !ice && hit.collider is TerrainCollider && World.I && World.I.Builder.IceAt(hit.point) > 0.45f) ice = IceRock.CraterIce;
            if (ice && !ice.nitrate) AimIceAt = Time.time;
            // a buried find (flagged) or a meteorite: dug with this same tool
            DigSite site = hitSomething && !ice ? hit.collider.GetComponentInParent<DigSite>() : null;
            if (site && site.IsDone) site = null;
            PlacementHint = ice ? (L.En ? $"{ice.Label}   ·   [hold left click] {(laser ? (ice.nitrate ? "break up with the laser" : "melt with the laser") + " " + LaserNames[Mathf.Clamp(lvl, 1, 5)] : "mine")}" : $"{ice.Label}   ·   [clic gauche maintenu] {(laser ? (ice.nitrate ? "désagréger au laser" : "faire fondre au laser") + " " + LaserNames[Mathf.Clamp(lvl, 1, 5)] : "piocher")}")
                                : laser ? (L.En ? "Aim at an ice block (blue-grey) or a nitrate block (yellow-green) (reach " : "Vise un bloc de glace (bleu-gris) ou de nitrates (jaune-vert) (portée ") + range.ToString("0") + " m)" : (L.En ? "Walk up to an ice block (blue-grey) or a nitrate block (yellow-green) and mine it" : "Approche-toi d'un bloc de glace (bleu-gris) ou de nitrates (jaune-vert) et pioche");

            if (site)
                PlacementHint = site.Label + L.T($"   ·   [clic gauche maintenu] {(laser ? "creuser au laser" : "creuser à la pioche")}",
                                                 $"   ·   [hold left click] {(laser ? "dig with the laser" : "dig with the pick")}")
                                + (site.Progress > 0f ? $"  {site.Progress * 100f:0} %" : "");
            if (ice && !ice.nitrate && Game.I.CarryRoom <= 0f)
                PlacementHint = UI.Col((L.En ? $"Mining tank full ({Game.I.CarryCapacity:0} L): empty it into the lander's hopper or a propellant tank" : $"Cuve de minage pleine ({Game.I.CarryCapacity:0} L) : vide-la à la trémie du vaisseau ou à un réservoir d'ergols"), UI.Orange);
            bool use = Input.GetMouseButton(0) || DevHoldFire;
            if (!laser) { PickSwing(use, ice, hitSomething, hit); return; }
            // a bubble in the beam's way (even one still being blown in a wind turbine's ring): the laser bursts it
            float bubble = SoapInBeam(ray, hitSomething ? hit.distance : range, out int which, out var turbine, out bool looseOne);
            if (bubble >= 0f)
            {
                PlacementHint = (L.En ? "Soap bubble   ·   [left click] pop it with the laser" : "Bulle de savon   ·   [clic gauche] l'éclater au laser");
                if (use)
                {
                    LaserUse(true, null, false, hit, ray, bubble, lvl);
                    if (turbine) turbine.LaserPop(looseOne);
                    else if (Bubbles.I) Bubbles.I.PopAt(which);
                    return;
                }
            }
            LaserUse(use, ice, hitSomething, hit, ray, range, lvl);
        }

        /// The nearest soap along the ray within maxDist: a bubble (small or giant), or a wind turbine's film or bubble.
        static float SoapInBeam(Ray ray, float maxDist, out int which, out BubbleTurbine turbine, out bool looseOne)
        {
            turbine = null;
            looseOne = false;
            which = 0;
            float best = Bubbles.I ? Bubbles.I.Nearest(ray, maxDist, out which) : -1f;
            foreach (var t in BubbleTurbine.All)
            {
                if (!t) continue;
                float d = t.LaserHit(ray, best >= 0f ? best : maxDist, out bool lo);
                if (d >= 0f && (best < 0f || d < best)) { best = d; turbine = t; looseOne = lo; }
            }
            return best;
        }

        /// Wind-up, strike, impact, recover - one full cycle per SwingTime while the button is held.
        void PickSwing(bool use, IceRock ice, bool hitSomething, RaycastHit hit)
        {
            if (use || swingT > 0f)
            {
                float prev = swingT;
                swingT += Time.deltaTime / SwingTime;
                if (prev < 0.45f && swingT >= 0.45f) Sfx.Play(Sfx.Swish, 0.3f, 0.15f);
                if (prev < 0.62f && swingT >= 0.62f) PickImpact(ice, hitSomething, hit);
                if (swingT >= 1f) swingT = use ? swingT - 1f : 0f;
            }
            float t = swingT, a;
            if (t < 0.45f) a = Mathf.Lerp(0f, -50f, EaseOut(t / 0.45f));
            else if (t < 0.62f) { float k = (t - 0.45f) / 0.17f; a = Mathf.Lerp(-50f, 65f, k * k); }
            else a = Mathf.Lerp(65f, 0f, Smooth((t - 0.62f) / 0.38f));
            pickRecoil = Mathf.MoveTowards(pickRecoil, 0f, Time.deltaTime * 110f);
            a -= pickRecoil;
            pick.localRotation = Quaternion.Euler(a, 0f, -a * 0.12f);
            pick.localPosition = PickPos + new Vector3(0f, Mathf.Min(0f, a) * -0.0012f, Mathf.Max(0f, a) * 0.0016f);
        }

        void PickImpact(IceRock ice, bool hitSomething, RaycastHit hit)
        {
            if (!hitSomething) return;
            Vector3 p = hit.point, n = hit.normal;
            pickRecoil = 24f;
            if (ice)
            {
                ice.Impact(1f);
                Juice.Sparks(p, n, 10, 6f);
                Juice.IceChips(p, n, 16, 4.5f);
                Juice.Debris(p, n, new Color(0.45f, 0.24f, 0.15f), 6, 3f);
                Juice.Dust(p, n, new Color(0.85f, 0.92f, 1f, 0.5f), 3, 0.6f);
                Sfx.IceHit(0.75f);
                Sfx.Play(Sfx.Crack, 0.45f, 0.15f);
                Juice.Shake(0.06f, 0.18f);
                Juice.HitStop(0.05f);
                Collect(ice, 2.5f * SwingTime * 1.2f, p);
            }
            else if (hit.collider && hit.collider.GetComponentInParent<Machine>() is Machine mach && !mach.Living)
            {
                // a machine: the pick dents it (about ten blows break it)
                mach.Hit(0.1f, p, n);
                Sfx.Play(Sfx.Clink, 0.6f, 0.15f);
                Sfx.Play(Sfx.Thud, 0.35f, 0.15f);
                Juice.Shake(0.04f, 0.12f);
                Juice.HitStop(0.03f);
            }
            else if (hit.collider && hit.collider.GetComponentInParent<DigSite>() is DigSite site && !site.IsDone)
            {
                // a buried find: each blow digs it out a little more (a spray of red soil, chips of the find's colour)
                site.Excavate(SwingTime * 1.1f);
                Juice.Dust(p, n, new Color(0.72f, 0.45f, 0.32f, 0.6f), 6, 1.1f);
                Juice.Debris(p, n, new Color(0.42f, 0.23f, 0.15f), 7, 3f);
                Sfx.Play(Sfx.Dig, 0.7f, 0.2f);
                Sfx.Play(Sfx.Thud, 0.3f, 0.2f);
                Juice.Shake(0.045f, 0.14f);
                Juice.HitStop(0.03f);
            }
            else
            {
                // bare rock or ground: sparks and a puff of red dust, nothing to collect
                Juice.Sparks(p, n, 16, 6.5f);
                Juice.Dust(p, n, new Color(0.72f, 0.45f, 0.32f, 0.6f), 5, 0.8f);
                Juice.Debris(p, n, new Color(0.4f, 0.22f, 0.14f), 4, 2.5f);
                Sfx.Play(Sfx.Clink, 0.5f, 0.2f);
                Juice.Shake(0.035f, 0.12f);
                Juice.HitStop(0.03f);
            }
        }

        void LaserUse(bool use, IceRock ice, bool hitSomething, RaycastHit hit, Ray ray, float range, int lvl)
        {
            if (!use)
            {
                laserHeat = Mathf.MoveTowards(laserHeat, 0f, Time.deltaTime * 3f);
                laserGun.localPosition = LaserPos;
                laserGun.localRotation = Quaternion.identity;
                return;
            }
            if (laserHeat <= 0f) Juice.Puff(laserGun.TransformPoint(laserTip), cam.transform.forward, new Color(1f, 0.6f, 0.4f, 0.5f), 4, 1.5f);
            laserHeat = Mathf.MoveTowards(laserHeat, 1f, Time.deltaTime * 4f);

            Vector3 end = hitSomething ? hit.point : ray.GetPoint(range);
            Vector3 tip = laserGun.TransformPoint(laserTip);
            beam.gameObject.SetActive(true);
            beam.position = (tip + end) * 0.5f;
            beam.up = (end - tip).normalized;
            float width = (0.026f + 0.01f * Mathf.Sin(Time.time * 70f) + Random.Range(0f, 0.008f)) * laserHeat * (1f + 0.55f * Mathf.Max(0, lvl - 1));
            beam.localScale = new Vector3(width, Vector3.Distance(tip, end) * 0.5f, width);
            beamMpb.SetColor("_Color", LaserColor(lvl) * Random.Range(0.8f, 1.35f));
            beam.GetComponent<Renderer>().SetPropertyBlock(beamMpb);
            laserGun.localPosition = LaserPos + Random.insideUnitSphere * 0.004f + new Vector3(0f, 0f, -0.012f * laserHeat);
            laserGun.localRotation = Quaternion.Euler(-1.5f * laserHeat + Random.Range(-0.4f, 0.4f), Random.Range(-0.3f, 0.3f), 0f);
            Juice.Shake(0.01f, 0.08f);
            zapTimer -= Time.deltaTime;
            if (zapTimer <= 0f) { zapTimer = 0.19f; Sfx.Play(Sfx.Zap, 0.3f, 0.08f); }

            if (hitSomething)
            {
                Color lc = LaserColor(lvl);
                Juice.Flash(end + hit.normal * 0.25f, new Color(lc.r / 6f, lc.g / 6f, lc.b / 6f), 3f * (1f + 0.3f * Mathf.Max(0, lvl - 1)), 0.06f);
                if (Random.value < Time.deltaTime * 25f) Juice.Embers(end, hit.normal, 2);
                if (Random.value < Time.deltaTime * 6f) Juice.Sparks(end, hit.normal, 5, 3.5f);
            }
            if (hitSomething && !ice && hit.collider.GetComponentInParent<Machine>() is Machine mach && !mach.Living)
                mach.Hit(Time.deltaTime * 0.3f * (1f + 0.3f * Mathf.Max(0, lvl - 1)), hit.point, hit.normal);     // ~3 s of beam
            if (hitSomething && !ice && hit.collider.GetComponentInParent<DigSite>() is DigSite site && !site.IsDone)
            {
                // a buried find: the beam melts the soil off it (faster with the bigger lasers)
                site.Excavate(Time.deltaTime * (1f + 0.3f * Mathf.Max(0, lvl - 1)));
                if (Random.value < Time.deltaTime * 8f) Juice.Dust(hit.point, hit.normal, new Color(0.72f, 0.45f, 0.32f, 0.6f), 2, 1f);
                if (Random.value < Time.deltaTime * 5f) Juice.Debris(hit.point, hit.normal, new Color(0.42f, 0.23f, 0.15f), 3, 2.5f);
                if (Random.value < Time.deltaTime * 4f) Sfx.Play(Sfx.Dig, 0.4f, 0.3f);
            }
            if (!ice) return;

            float rate = LaserPower(lvl);
            // the lances melt everything round the spot: the neighbouring ice too, at half power
            float splash = LaserSplash(lvl);
            if (splash > 0f)
            {
                splashed.Clear();
                foreach (var r in IceRock.All)
                    if (r && r != ice && (r.transform.position - hit.point).sqrMagnitude < (splash + r.Size * 0.6f) * (splash + r.Size * 0.6f)) splashed.Add(r);
                foreach (var r in splashed) if (r) { Collect(r, rate * 0.5f * Time.deltaTime); if (r && Random.value < Time.deltaTime * 3f) r.Impact(0.2f); }
            }
            Collect(ice, rate * Time.deltaTime, end);
            if (!ice) return;
            if (Random.value < Time.deltaTime * 4f) { ice.Impact(0.3f); Sfx.Play(Sfx.Crack, 0.2f, 0.25f); }
            steamFx.transform.position = hit.point;
            if (Random.value < Time.deltaTime * 30f) steamFx.Emit(2);
        }

        static readonly System.Collections.Generic.List<IceRock> splashed = new System.Collections.Generic.List<IceRock>();

        static void Collect(IceRock rock, float amount, Vector3? at = null)
        {
            bool nitrate = rock.nitrate;
            if (!nitrate) { amount = Mathf.Min(amount, Game.I.CarryRoom); if (amount <= 0f) return; }    // the mining tank is full
            Vector3 from = at ?? rock.transform.position + Vector3.up * rock.Size * 0.3f;
            float got = rock.Mine(amount);
            if (nitrate) Game.I.ReleaseNitrates(got);
            else
            {
                Game.I.AddCarried(got);
                if (got > 0f && I) I.StreamToTank(from, got);
            }
        }

        ParticleSystem tankFx;
        float tankFxAcc, bloopAcc;

        /// The melted ice seen going where it goes: a stream of shards from the block into the suit (under the
        /// visor, where the mining tank rides), about five a litre, and a soft "bloop" every few litres.
        void StreamToTank(Vector3 from, float litres)
        {
            if (!tankFx || !cam) return;
            var ct = cam.transform;
            Vector3 dest = ct.position - ct.up * 0.45f + ct.forward * 0.15f;
            tankFxAcc = Mathf.Min(tankFxAcc + litres * 5f, 14f);
            int count = (int)tankFxAcc;
            tankFxAcc -= count;
            for (int i = 0; i < count; i++)
            {
                Vector3 p = from + Random.insideUnitSphere * 0.2f;
                float life = Mathf.Clamp(Vector3.Distance(p, dest) / 8f, 0.25f, 0.9f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = p,
                    velocity = (dest - p) / life,
                    startLifetime = life,
                    startSize = Random.Range(0.035f, 0.07f),
                };
                tankFx.Emit(ep, 1);
            }
            bloopAcc += litres;
            if (bloopAcc >= 3f) { bloopAcc = 0f; Sfx.Play(Sfx.Pop, 0.14f, 0.25f); }
        }

        void VacuumUse()
        {
            int lvl = Game.I.Level("vacuum_up");
            // no aim assist: only the gas the beam actually goes through, straight ahead, within the nozzle's reach
            float range = (7f + 4f * lvl) * Game.ModK("mod_vacuum_reach", 0.12f);
            Vector3 o = cam.transform.position, f = cam.transform.forward;
            GasCloud target = null;
            float best = float.MaxValue, centre = 0f;
            Vector3 hitAt = Vector3.zero;
            foreach (var c in GasCloud.All)
            {
                if (!c) continue;
                float r = c.radius * c.transform.localScale.x * 0.85f;
                // the cloud is a flattened bank: test the beam against it with the height stretched back
                Vector3 oc = o - c.transform.position; oc.y /= 0.42f;
                Vector3 fd = f; fd.y /= 0.42f;
                float fl = fd.magnitude;
                Vector3 fn = fd / fl;
                float t = -Vector3.Dot(oc, fn);
                float perp = (oc + fn * t).magnitude;
                if (perp > r) continue;
                float half = Mathf.Sqrt(r * r - perp * perp);
                float enter = Mathf.Max(0f, t - half) / fl;          // back in real metres along the view
                if (t + half < 0f || enter > range) continue;
                if (enter < best)
                {
                    best = enter; target = c; centre = 1f - perp / r;
                    hitAt = o + f * Mathf.Min(enter + 2f, range);
                }
            }
            GasCloud nearest = null;
            float nd = float.MaxValue;
            foreach (var c in GasCloud.All)
            {
                float d = Vector3.Distance(c.transform.position, transform.position) - c.radius;
                if (d < nd) { nd = d; nearest = c; }
            }
            PlacementHint = target ? (L.En ? $"{target.Name} — {target.amount * 100f:0} %   ·   [hold left click] vacuum (aim at the heart of the cloud)" : $"{target.Name} — {target.amount * 100f:0} %   ·   [clic gauche maintenu] aspirer (vise le cœur du nuage)")
                : nearest ? (L.En ? $"{nearest.Name} {Mathf.Max(0f, nd):0} m away — get closer and aim at it (reach {range:0} m)" : $"{nearest.Name} à {Mathf.Max(0f, nd):0} m — approche-toi et vise-le (portée {range:0} m)") : (L.En ? "Atmospheric vacuum — no gas cloud for now" : "Aspirateur atmosphérique — aucun nuage de gaz pour l'instant");

            bool use = Input.GetMouseButton(0) || DevHoldFire;
            fanSpin = Mathf.MoveTowards(fanSpin, use ? 1f : 0.05f, Time.deltaTime * (use ? 2.5f : 0.7f));
            // each turbine sucks visibly harder: a longer, wider, faster whirl, a fan spinning faster, the tool
            // shaking more in the hand, the ground's dust drawn up, a louder, higher whine
            int tier = Mathf.Clamp(lvl, 0, 3);
            float funnel = 2.5f + 2.2f * tier, wide = 0.8f + 0.25f * tier, rattle = 1f + 0.45f * tier;
            if (vacFan) vacFan.Rotate(0f, 0f, fanSpin * (1100f + 400f * tier) * Time.deltaTime, Space.Self);
            var em = vacuumFx.emission;
            em.rateOverTime = use ? 25f + 20f * tier : 0f;
            vacuumTool.localPosition = VacPos + (use ? Random.insideUnitSphere * (target ? 0.007f : 0.003f) * rattle : Vector3.zero);
            vacuumTool.localRotation = use ? Quaternion.Euler(-2f - 0.6f * tier, 0f, Mathf.Sin(Time.time * (40f + 8f * tier)) * (target ? 2.5f : 0.7f) * rattle) : Quaternion.identity;
            {
                // the whirl always goes straight ahead from the nozzle (it does not bend towards a cloud)
                Vector3 nz = vacuumTool.TransformPoint(vacNozzle);
                Vector3 from = nz + f * funnel;
                float mouth = (target ? 2.2f : 1.5f) * wide;
                Color gas = target && target.monoxide ? new Color(0.62f, 0.72f, 0.5f) : new Color(0.5f, 0.48f, 0.5f);
                // no gas cloud in the beam: the vacuum digs a path through the dust storm (fog of war)
                bool dust = !target && DustFog.I && (use ? DustFog.I.Suck(cam.transform.position, cam.transform.forward, 22f + 10f * lvl, Time.deltaTime)
                                                         : DustFog.BaseDensity(cam.transform.position + cam.transform.forward * 15f) > 0.3f);
                if (dust)
                {
                    gas = new Color(0.62f, 0.42f, 0.3f);
                    mouth = 2.2f * wide;
                    PlacementHint = (L.En ? "Dust storm — [hold left click] suck it up to clear a path (it slowly closes again)" : "Tempête de poussière — [clic gauche maintenu] aspire-la pour t'ouvrir un chemin (il se referme lentement)");
                }
                vortex.Tick(use, nz, from, mouth, gas, target || (dust && use), tier);
                if (suckLoop)
                {
                    suckLoop.volume = Mathf.MoveTowards(suckLoop.volume, use ? (target ? 0.5f : 0.3f) * (0.85f + 0.12f * tier) : 0f, Time.deltaTime * 4f);
                    suckLoop.pitch = Mathf.MoveTowards(suckLoop.pitch, use ? (target ? 1.25f : 1f) * (0.88f + 0.1f * tier) : 0.7f, Time.deltaTime * 1.5f);
                }
                // the turbines draw up the ground's dust where the whirl touches it (aim at your feet)
                if (use && !target && tier >= 1 && Random.value < Time.deltaTime * 9f * tier
                    && Physics.Raycast(o, f, out var gh, funnel + 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Vector3 at = gh.point + gh.normal * 0.08f + Random.insideUnitSphere * 0.25f * tier;
                    Juice.Puff(at, (nz - at).normalized, new Color(0.72f, 0.5f, 0.36f, 0.6f), 1 + tier, 2f + 2.5f * tier);
                }
            }
            if (use && target)
            {
                Vector3 nozzle = vacuumTool.TransformPoint(vacNozzle);
                // weak at first (about a minute for a whole cloud), the turbine upgrades make it much stronger;
                // aiming at the dense heart of the cloud draws more
                float rate = (0.016f + 0.03f * lvl) * Mathf.Lerp(0.4f, 1.2f, centre) * Game.ModK("mod_vacuum_power", 0.15f);
                target.Suck(rate, nozzle, hitAt);
                if (Random.value < Time.deltaTime * (20f + 14f * tier))
                {
                    Vector3 from = Vector3.Lerp(hitAt, nozzle, Random.Range(0.2f, 0.8f)) + Random.insideUnitSphere * 0.5f * wide;
                    Juice.Puff(from, (nozzle - from).normalized, new Color(0.7f, 0.72f, 0.65f, 0.45f), 1 + tier / 2, 6f + 3f * tier);
                }
                Juice.Shake(0.006f + 0.004f * tier, 0.08f);
            }
            if (use)
            {
                toolSound -= Time.deltaTime;
                if (toolSound <= 0f) { toolSound = 1f; Sfx.Play(Sfx.Whoosh, 0.25f, 0.1f); }
            }
        }
        Transform gun;
        float gunKick;

        void BuildGun()
        {
            gun = new GameObject("SeedGun").transform;
            gun.SetParent(viewRoot, false);
            gun.localPosition = new Vector3(0.28f, -0.25f, 0.5f);
            var gunModel = SpawnTool("tool_seedgun", gun, SeedGunYaw, new Vector3(0f, -0.12f, -0.1f));
            if (gunModel) gunMuzzle = FrontPoint(gun, gunModel);
            else if (Toy.Tool("tool_seedgun", gun, out gunMuzzle)) { }
            else
            {
                var body = Art.Lit(new Color(0.88f, 0.88f, 0.9f), 0.6f, 0.3f);
                var dark = Art.Lit(new Color(0.15f, 0.15f, 0.18f), 0.5f, 0.5f);
                var green = Art.Emissive(new Color(1f, 0.55f, 0.2f), new Color(3f, 1.4f, 0.4f));   // orange canister
                Art.Prim(PrimitiveType.Cube, "Body", gun, body, new Vector3(0f, 0f, 0f), new Vector3(0.1f, 0.12f, 0.32f));
                Art.Prim(PrimitiveType.Cylinder, "Barrel", gun, dark, new Vector3(0f, 0.02f, 0.24f), new Vector3(0.06f, 0.1f, 0.06f), false, Quaternion.Euler(90f, 0f, 0f));
                Art.Prim(PrimitiveType.Cylinder, "Canister", gun, green, new Vector3(0f, 0.11f, -0.04f), new Vector3(0.07f, 0.06f, 0.07f), false, Quaternion.Euler(90f, 0f, 0f));
                Art.Prim(PrimitiveType.Cube, "Grip", gun, dark, new Vector3(0f, -0.1f, -0.08f), new Vector3(0.06f, 0.14f, 0.07f), false, Quaternion.Euler(-15f, 0f, 0f));
                Art.Prim(PrimitiveType.Cube, "Stripe", gun, Art.Lit(new Color(1f, 0.55f, 0.25f), 0.4f), new Vector3(0.051f, 0f, 0.02f), new Vector3(0.005f, 0.03f, 0.2f));
            }
            Art.NoShadows(gun.gameObject);
            Art.SetLayer(gun.gameObject, 2);
        }

        void RefreshSlots()
        {
            string prev = SelectedId;
            Slots.Clear();
            if (Game.I && !Game.I.Data.flagPlanted)
            {
                // the first mission: nothing but the flag until it stands on Mars
                Slots.Add(FlagTool);
                Selected = 0;
                return;
            }
            // the tools were left on a fallen commander's body: empty hands until they are fetched
            if (Game.I.Data.toolsBody >= 0) { Selected = 0; return; }
            // only the pick comes with the suit: the other tools are found on Mars (Discoveries)
            if (Discoveries.Found("bubble")) Slots.Add(BubbleToy);
            Slots.Add(Mining);
            if (Discoveries.Found("vacuum")) Slots.Add(Vacuum);
            if (HasScanner && Discoveries.Found("scanner")) Slots.Add(ScanTool);
            if (Game.I.Level("bazooka") > 0) Slots.Add(BubbleBazooka);        // bought from the museum
            if (Game.I.Level("seedgun") > 0) Slots.Add(SeedGun);
            int idx = Slots.IndexOf(prev);
            Selected = idx >= 0 ? idx : Mathf.Clamp(Selected, 0, Slots.Count - 1);
        }

        void Update()
        {
            RefreshSlots();
            // orbital deployment: the camera has left the body, the tools stay behind
            if (viewRoot) viewRoot.gameObject.SetActive(!DeployView.Active && !LunarRover.Driving);
            // at the wheel of the rover: no tools, no aiming at things (the rover takes the keys)
            if (LunarRover.Driving) { Target = null; HoldProgress = 0f; CannonIdle(); return; }
            if (UI.Cinematic)
            {
                if (wand) wand.gameObject.SetActive(false);
                if (bazooka) bazooka.gameObject.SetActive(false);
                if (gun) gun.gameObject.SetActive(false);
                if (pick) { pick.gameObject.SetActive(false); laserGun.gameObject.SetActive(false); vacuumTool.gameObject.SetActive(false); }
                if (heldFlag) heldFlag.gameObject.SetActive(false);
                if (AreaScanner.I) AreaScanner.I.Hide();
            }
            if (UI.Blocking)
            {
                if (beam) beam.gameObject.SetActive(false);
                CannonIdle();
                HoldProgress = 0f;
                return;
            }

            // in the lander's cabin the tools stay holstered: only the interactions (terminal, bed, the ramp...)
            if (ShipInterior.I && ShipInterior.I.Inside)
            {
                if (viewRoot) viewRoot.gameObject.SetActive(false);
                if (beam) beam.gameObject.SetActive(false);
                if (bazookaBlowing) { bazookaBlowing = false; bazookaCool = 0.3f; }
                CannonIdle();
                if (AreaScanner.I) AreaScanner.I.Tick(false, cam);
                if (vacuumFx) { var vem0 = vacuumFx.emission; vem0.rateOverTime = 0f; }
                if (suckLoop) suckLoop.volume = Mathf.MoveTowards(suckLoop.volume, 0f, Time.deltaTime * 4f);
                PlacementHint = "";
                Interaction();
                return;
            }

            for (int i = 0; i < Mathf.Min(9, Slots.Count); i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Selected = i; Sfx.Play(Sfx.Click, 0.5f); }
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && Slots.Count > 0)          // (no slots: the tools are on a fallen body)
            {
                Selected = (Selected + (wheel < 0 ? 1 : -1) + Slots.Count) % Slots.Count;
                Sfx.Play(Sfx.Click, 0.5f);
            }

            string sel = SelectedId;
            if (wand && WandKeyForLevel() != wandKey) BuildWand();   // upgrade bought: swap the model
            ViewModel(sel);
            wand.gameObject.SetActive(sel == BubbleToy);
            if (bazooka) bazooka.gameObject.SetActive(sel == BubbleBazooka);
            if (sel != BubbleBazooka && bazookaBlowing) { bazookaBlowing = false; bazookaCool = 0.3f; }   // put away: it deflates
            if (!gun) BuildGun();
            if (!pick) BuildMiningTools();
            gun.gameObject.SetActive(sel == SeedGun);
            bool laser = LaserLevel > 0;
            pick.gameObject.SetActive(sel == Mining && !laser);
            laserGun.gameObject.SetActive(sel == Mining && laser);
            if (laser && Mathf.Clamp(LaserLevel, 1, 5) != laserModelLvl) BuildLaserModel();     // a new model bought
            if (Mathf.Clamp(Game.I.Level("vacuum_up"), 0, 3) != vacModelLvl) BuildVacuumModel();
            if (laser) laserGun.localScale = Vector3.one * LaserSize(LaserLevel);
            vacuumTool.gameObject.SetActive(sel == Vacuum);
            if (heldFlag) heldFlag.gameObject.SetActive(sel == FlagTool);
            if (AreaScanner.I) AreaScanner.I.Tick(sel == ScanTool, cam);
            if (sel != BubbleToy) CannonIdle();
            if (beam) beam.gameObject.SetActive(false);
            if (sel != Vacuum)
            {
                var vem = vacuumFx.emission; vem.rateOverTime = 0f;
                if (vortex) vortex.Tick(false, vacuumTool.TransformPoint(vacNozzle), vacuumTool.TransformPoint(vacNozzle) + cam.transform.forward * 3f, 0.8f, Color.gray, false);
                if (suckLoop) suckLoop.volume = Mathf.MoveTowards(suckLoop.volume, 0f, Time.deltaTime * 4f);
            }
            if (sel == SeedGun && !Game.I.Data.seedInfoShown)
            {
                Game.I.Data.seedInfoShown = true;
                Game.I.ShowBanner((L.En ? "GMO SEED LAUNCHER" : "LANCEUR DE GRAINES OGM"),
                    (L.En ? "Seeds genetically modified by the UN for Mars: they resist cold, UV and salty soil, sprout in the regolith and absorb CO₂." : "Graines génétiquement modifiées par l'ONU pour Mars : elles résistent au froid, aux UV et au sol salé, germent dans le régolithe et absorbent le CO₂."), UI.Green);
            }
            if (sel == FlagTool) FlagUse();
            else if (sel == BubbleToy) FireBubbles();
            else if (sel == BubbleBazooka) FireBazooka();
            else if (sel == Mining) Mine(laser);
            else if (sel == Vacuum) VacuumUse();
            else if (sel == ScanTool) PlacementHint = AreaScanner.I ? AreaScanner.I.Hint : "";
            else if (sel == SeedGun)
            {
                gunKick = Mathf.MoveTowards(gunKick, 0f, Time.deltaTime * 8f);
                if (Input.GetMouseButton(0) && Gadgets.I.TryFireSeed())
                {
                    gunKick = 1f;
                    Vector3 muzzle = gun.TransformPoint(gunMuzzle);
                    Juice.Puff(muzzle, cam.transform.forward, new Color(0.75f, 1f, 0.65f, 0.6f), 7, 2.5f);
                    Juice.Flash(muzzle, new Color(0.5f, 1f, 0.4f), 1.5f, 0.08f);
                }
                float kick = gunKick * gunKick;
                gun.localPosition = GunPos + new Vector3(0f, kick * 0.02f, -kick * 0.07f);
                gun.localRotation = Quaternion.Euler(-kick * 14f, 0f, kick * 4f);
            }

            Interaction();
            Scanner();
        }

        // ---------------------------------------------------------- bubble cannon

        // The UN's terraforming technology is a heavy rotary bubble gun: its barrels spin up, then it fires a stream of
        // membrane bubbles, one of oxygen (blue) for every three of nitrogen (violet), the mix of the air we breathe.
        // Each bubble bursts in the thin air and releases its gas into the atmosphere.
        Transform barrels;
        float spin;
        AudioSource gunLoop;
        int shotCount;
        static readonly Vector3 GunHome = new Vector3(0.3f, -0.34f, 0.5f);
        float barrelAngle;
        /// Barrels of the gun in hand: 4, 6 or 8.
        int BarrelCount => wandKey == "tool_bubblegun3" ? 8 : wandKey == "tool_bubblegun2" ? 6 : 4;
        static readonly Quaternion GunHomeRot = Quaternion.Euler(-3f, -5f, 0f);

        /// Gas the cannon releases per second of fire at this level (Pa/s): the oxygen the old bubble blower gave,
        /// and the nitrogen that goes with it in breathable air (78 % N₂ for 21 % O₂).
        public static float CannonO2PerSec(int lvl) => 0.008f * (1f + 0.6f * lvl) * (5f + 3f * lvl) * BubbleRateK * Game.ModK("mod_bubble_power", 0.15f);
        static float BubbleRateK => Game.ModK("mod_bubble_rate", 0.12f);
        public static float CannonN2PerSec(int lvl) => CannonO2PerSec(lvl) * 3.7f;
        static float CannonRate(int lvl) => (10f + 4f * lvl) * BubbleRateK;

        /// Dev: holds the trigger (screenshots and measurements driven from the editor, which cannot press the mouse).
        public static bool DevHoldFire;

        void FireBubbles()
        {
            int lvl = Game.I.Level("bubble_up");
            if (wandKey == WandV1Key) { BlowBubbles(); return; }
            if (wandKey == PistolKey) { FirePistol(GunLevel(lvl)); return; }
            lvl = GunLevel(lvl);
            bool trigger = Input.GetMouseButton(0) || DevHoldFire;
            spin = Mathf.MoveTowards(spin, trigger ? 1f : 0f, Time.deltaTime * (trigger ? 2.6f : 4f));     // released, they stop at once
            // the barrels turn exactly as fast as the gun fires: a bubble leaves each time a barrel comes past the top
            float rate = CannonRate(lvl), perShot = 360f / BarrelCount;
            float turn = spin * rate * perShot * Time.deltaTime;
            if (barrels) barrels.localRotation *= Quaternion.Euler(0f, 0f, turn);
            int shots = Mathf.FloorToInt((barrelAngle + turn) / perShot) - Mathf.FloorToInt(barrelAngle / perShot);
            barrelAngle = Mathf.Repeat(barrelAngle + turn, 360f);
            // the only sound of the gatling: its barrels turning (the loop ticks 8 times a second at pitch 1: pitched
            // so each tick is a barrel passing the top, a bubble leaving)
            if (!gunLoop) gunLoop = Sfx.Loop(Sfx.BarrelLoop);
            if (gunLoop)
            {
                gunLoop.volume = Mathf.MoveTowards(gunLoop.volume, Mathf.Sqrt(spin) * 0.22f, Time.deltaTime * 3f);
                gunLoop.pitch = Mathf.Clamp(spin * rate / 8f, 0.25f, 3f);
            }

            bool firing = trigger && spin > 0.02f;
            wandKick = Mathf.MoveTowards(wandKick, firing ? 1f : 0f, Time.deltaTime * 8f);
            float buzz = firing ? Mathf.Sin(Time.time * 57f) * 0.0035f : 0f;
            wand.localPosition = GunHome + new Vector3(buzz * 0.5f, buzz, -wandKick * 0.03f);
            wand.localRotation = GunHomeRot * Quaternion.Euler(-wandKick * 2f + buzz * 50f, 0f, Mathf.Sin(Time.time * 29f) * wandKick * 1.1f);

            if (!firing) return;
            float mean = 0.22f + 0.05f * lvl;
            float o2Each = CannonO2PerSec(lvl) * 4f / rate;              // one bubble in four is oxygen...
            float n2Each = CannonN2PerSec(lvl) * 4f / (3f * rate);       // ...the other three nitrogen
            for (int s = 0; s < shots; s++)
            {
                bool oxygen = (shotCount++ & 3) == 0;
                Vector3 origin = wand.TransformPoint(wandMouth);
                Vector3 v = cam.transform.forward * Random.Range(7f, 10f) + Random.insideUnitSphere * 0.7f + Vector3.up * 0.4f;
                float size = mean * Random.Range(0.7f, 1.3f), k = size / mean;
                Bubbles.I.Spawn(origin, v, size, oxygen ? o2Each * k : 0f, oxygen ? 0f : n2Each * k);
                if ((shotCount & 1) == 0) Juice.Puff(origin, cam.transform.forward, new Color(0.85f, 0.93f, 1f, 0.3f), 2, 1.6f);
            }
        }

        // The first stage of the launcher, before the machine gun: a two-shot bubble pistol. Each pull fires both
        // barrels, an oxygen bubble from the top one and a nitrogen bubble from the bottom one (which carries the
        // nitrogen of three, so the air keeps its mix). It fires as fast as the trigger allows, no faster.
        const string PistolKey = "tool_bubblepistol";
        Transform muzzleTop, muzzleBottom;
        static readonly Vector3 PistolHome = new Vector3(0.23f, -0.2f, 0.42f);
        static readonly Quaternion PistolHomeRot = Quaternion.Euler(-2f, -6f, 0f);
        static float PistolPairsPerSec => 2.5f * BubbleRateK;

        void FirePistol(int lvl)
        {
            bool trigger = Input.GetMouseButton(0) || DevHoldFire;
            if (gunLoop) gunLoop.volume = 0f;
            wandKick = Mathf.MoveTowards(wandKick, 0f, Time.deltaTime * 7f);
            float kick = wandKick * wandKick;
            wand.localPosition = PistolHome + new Vector3(0f, kick * 0.012f, -kick * 0.03f);
            wand.localRotation = PistolHomeRot * Quaternion.Euler(-kick * 10f, 0f, kick * 2f);
            blowTimer = Mathf.Max(0f, blowTimer - Time.deltaTime);
            if (!trigger || blowTimer > 0f) return;

            blowTimer = 1f / PistolPairsPerSec;
            wandKick = 1f;
            const float mean = 0.22f;
            Vector3 fwd = cam.transform.forward;
            for (int b = 0; b < 2; b++)
            {
                bool oxygen = b == 0;
                var m = oxygen ? muzzleTop : muzzleBottom;
                Vector3 origin = m ? m.position : wand.TransformPoint(wandMouth);
                Vector3 v = fwd * Random.Range(6f, 8f) + Random.insideUnitSphere * 0.35f + Vector3.up * 0.35f;
                float size = mean * Random.Range(0.8f, 1.2f), k = size / mean;
                Bubbles.I.Spawn(origin, v, size, oxygen ? CannonO2PerSec(lvl) / PistolPairsPerSec * k : 0f,
                    oxygen ? 0f : CannonN2PerSec(lvl) / PistolPairsPerSec * k);
                Juice.Puff(origin, fwd, new Color(0.85f, 0.93f, 1f, 0.3f), 2, 1.2f);
            }
            Sfx.BubblePop(0.18f, 0.22f);                     // a soft "blub" as the pair leaves, not a gunshot
        }

        // ---------------------------------------------------------- the v1 ring wand (the launcher's first stage)

        // The bubble launcher as the UN first shipped it, the v1 ring wand (the bubble wind turbines are this very wand
        // grown giant): hold the trigger and a stream of bubbles leaves its soap ring, one of oxygen for three of
        // nitrogen like the guns, while the wand quivers forward.
        public const string WandV1Key = "tool_bubblewand";
        static readonly Vector3 WandV1Home = new Vector3(0.3f, -0.27f, 0.55f);
        static readonly Quaternion WandV1HomeRot = Quaternion.Euler(-15f, -8f, 0f);
        static float WandRate => 1.3f * BubbleRateK;                       // one bubble at a time, blown like the turbine's

        /// Gas the wand blows per second (Pa/s): a little less than the pistol it becomes.
        public static float WandO2PerSec => CannonO2PerSec(0) * 0.85f;

        Transform wandFilm;
        Renderer wandFilmR;
        float wandBlow;

        /// The v1 wand works like the wind turbine's ring: with the trigger held, the soap film in the ring swells
        /// into a bubble (flat, then a dome, then a ball on a neck, wobbling), necks off and lets go - one bubble at a
        /// time, a little more than one a second. Let go of the trigger mid-way and the film sinks back flat.
        void BlowBubbles()
        {
            bool trigger = Input.GetMouseButton(0) || DevHoldFire;
            if (gunLoop) gunLoop.volume = 0f;
            wandKick = Mathf.MoveTowards(wandKick, trigger ? 1f : 0f, Time.deltaTime * 6f);
            wand.localPosition = WandV1Home + new Vector3(0f, wandKick * 0.04f + Mathf.Sin(Time.time * 18f) * 0.004f * wandKick, wandKick * 0.08f);
            wand.localRotation = Quaternion.Euler(-15f - wandKick * 8f, -8f, Mathf.Sin(Time.time * 13f) * 4f * wandKick);
            if (!wandFilm)
            {
                var go = Art.Prim(PrimitiveType.Sphere, "WandBubble", wand, Art.A.bubbleMaterial, wandMouth, Vector3.one * 0.01f);
                Object.Destroy(go.GetComponent<Collider>());
                Art.NoShadows(go);
                Art.SetLayer(go, 2);
                wandFilm = go.transform;
                wandFilmR = go.GetComponent<Renderer>();
            }
            wandBlow = trigger ? wandBlow + Time.deltaTime * WandRate : Mathf.MoveTowards(wandBlow, 0f, Time.deltaTime * 3f);
            Vector3 mouth = wand.TransformPoint(wandMouth), fwd = cam.transform.forward;
            float g = Mathf.Clamp01(wandBlow);
            float swell = g * g * (3f - 2f * g);
            float r = Mathf.Lerp(0.022f, 0.07f, swell);                              // world radius of the growing bubble
            float wob = Mathf.Sin(Time.time * 17f) * 0.08f * swell;
            wandFilm.position = mouth + fwd * r * swell * 0.95f;
            wandFilm.rotation = Quaternion.LookRotation(fwd);
            float lossy = Mathf.Max(1e-4f, wand.lossyScale.x);
            wandFilm.localScale = new Vector3(2f * r * (1f + wob), 2f * r * (1f - wob), 2f * r * Mathf.Lerp(0.08f, 1f, swell)) / lossy;
            wandFilmR.enabled = wandBlow > 0.01f || trigger;
            if (wandBlow < 1f) return;
            // full: it necks off and flies away, carrying the gas of its share of a second
            wandBlow = 0f;
            float o2Each = WandO2PerSec / WandRate * 4f / 4f, n2Each = WandO2PerSec * 3.7f / WandRate;
            bool oxygen = (shotCount++ & 1) == 0;
            Vector3 v = fwd * Random.Range(2.4f, 3.4f) + Random.insideUnitSphere * 0.3f + Vector3.up * 0.35f;
            Bubbles.I.Spawn(wandFilm.position, v, 0.3f, oxygen ? o2Each * 2f : 0f, oxygen ? 0f : n2Each * 2f);
            Sfx.BubblePop(0.35f, 0.18f);                                            // "blub" as it lets go
            wandFilm.localScale = Vector3.one * 0.001f;
        }

        /// Another tool in hand, a menu open, at the wheel: the barrels run down and the motor falls silent.
        void CannonIdle()
        {
            spin = 0f;
            if (gunLoop) gunLoop.volume = 0f;
        }

        // ---------------------------------------------------------- bubble bazooka

        // On the shoulder, the cannon's big brother, blown like a bubble with the mouth: hold the trigger and a bubble
        // swells in the bell, bigger the longer you hold (it takes in the launcher's gas output for that time); let go
        // and it flies, the bigger the slower and the longer it floats. Held too long at full size, it bursts in your
        // face. The giant bursts on whatever it meets in a shower of small bubbles, releasing all its gas at once.
        public const string BubbleBazooka = "bazooka";
        Transform bazooka, bazookaCharge;
        Vector3 bazookaBell;
        float bazookaHeld, bazookaBlown, bazookaOver, bazookaCool, bazookaKick;
        bool bazookaBlowing;
        static readonly Vector3 BazookaHome = new Vector3(0.27f, -0.25f, 0.56f);
        static readonly Quaternion BazookaHomeRot = Quaternion.Euler(-2f, -4f, 0f);

        /// Seconds of blowing (at level 0) for the biggest bubble; the launcher's upgrades blow faster.
        public const float BazookaFull = 5f;
        public static float BazookaBlowRate(int lvl) => 1f + 0.12f * lvl;
        /// Diameter (m) of the giant after `held` seconds (0..BazookaFull) of blowing.
        public static float BazookaSize(float held) => 0.8f + 4.2f * Mathf.Pow(Mathf.Clamp01(held / BazookaFull), 0.6f);

        void BuildBazooka()
        {
            bazooka = new GameObject("BubbleBazooka").transform;
            bazooka.SetParent(viewRoot, false);
            bazooka.localPosition = BazookaHome;
            bazooka.localRotation = BazookaHomeRot;
            Toy.Tool("tool_bubblebazooka", bazooka, out bazookaBell);
            bazookaCharge = Art.Prim(PrimitiveType.Sphere, "Charge", bazooka, Art.A.bubbleMaterial, bazookaBell, Vector3.one * 0.2f).transform;
            Art.NoShadows(bazooka.gameObject);
            Art.SetLayer(bazooka.gameObject, 2);
        }

        void FireBazooka()
        {
            int lvl = GunLevel(Game.I.Level("bubble_up"));
            float dt = Time.deltaTime;
            bool trigger = Input.GetMouseButton(0) || DevHoldFire;
            bazookaCool = Mathf.Max(0f, bazookaCool - dt);
            bazookaKick = Mathf.MoveTowards(bazookaKick, 0f, dt * 2.5f);
            float k = bazookaKick * bazookaKick;
            bazooka.localPosition = BazookaHome + new Vector3(0f, k * 0.03f, -k * 0.12f);
            bazooka.localRotation = BazookaHomeRot * Quaternion.Euler(-k * 9f, 0f, k * 3f);

            if (trigger && !bazookaBlowing && bazookaCool <= 0f)
            {
                bazookaBlowing = true;
                bazookaHeld = bazookaBlown = bazookaOver = 0f;
                Sfx.Play(Sfx.Inhale, 0.3f, 0.1f);                                   // the bell draws breath
            }
            if (bazookaBlowing && trigger)
            {
                if (bazookaHeld < BazookaFull)
                {
                    bazookaHeld = Mathf.Min(BazookaFull, bazookaHeld + dt * BazookaBlowRate(lvl));
                    bazookaBlown += dt;                                              // the gas goes in while it swells
                    if (bazookaHeld >= BazookaFull) Sfx.Play(Sfx.Clink, 0.3f, 0.1f);    // full: the film creaks
                }
                else bazookaOver += dt;
            }
            float f = Mathf.Clamp01(bazookaHeld / BazookaFull), strain = Mathf.Clamp01(bazookaOver / 1.5f);
            // the bubble in the bell: a film at first, then a ball much wider than the tube; full, it strains and trembles
            float wob = Mathf.Sin(Time.time * (7f + 16f * strain)) * (0.03f + 0.04f * f + 0.08f * strain);
            float sz = bazookaBlowing ? 0.07f + 0.58f * Mathf.Pow(f, 0.6f) : 0.05f;
            bazookaCharge.localScale = new Vector3(sz * (1f + wob), sz * (1f - wob), sz * (1f + wob * 0.5f));
            bazookaCharge.localPosition = bazookaBell + new Vector3(0f, 0f, 0.04f + sz * 0.45f);
            if (!bazookaBlowing) return;

            float o2 = CannonO2PerSec(lvl) * bazookaBlown, n2 = CannonN2PerSec(lvl) * bazookaBlown;
            Vector3 fwd = cam.transform.forward;
            if (strain >= 1f)
            {
                // blown too long: it bursts in your face (its air goes into the sky all the same)
                bazookaBlowing = false;
                bazookaCool = 0.9f;
                Vector3 at = bazooka.TransformPoint(bazookaCharge.localPosition);
                Game.I.Apply(MachineEffect.AddO2, o2);
                Game.I.Apply(MachineEffect.AddN2, n2);
                HUD.Bubbled();
                HelmetView.Splash(0.45f);
                Juice.Puff(at, -fwd, new Color(0.9f, 0.96f, 1f, 0.7f), 14, 2.5f);
                Juice.Shake(0.04f, 0.2f);
                Sfx.Play(Sfx.Pop, 0.9f, 0.1f);
                return;
            }
            if (trigger) return;

            // let go: the giant flies off, the bigger the slower (and the longer it floats)
            bazookaBlowing = false;
            bazookaCool = 0.35f;
            bazookaKick = 0.35f + 0.65f * f;
            float size = BazookaSize(bazookaHeld);
            Vector3 origin = bazooka.TransformPoint(bazookaBell) + fwd * (0.3f + size * 0.25f);
            Bubbles.I.Launch(origin, fwd * Mathf.Lerp(18f, 7f, f) + Vector3.up * Mathf.Lerp(1.2f, 0.5f, f), size, o2, n2,
                3.2f + 2.5f * f, 0.2f + 0.25f * f);
            Sfx.Play(Sfx.Whoosh, 0.45f + 0.3f * f, 0.1f);
            Juice.Puff(origin, fwd, new Color(0.85f, 0.93f, 1f, 0.45f), 10, 3f);
            Juice.Shake(0.02f + 0.03f * f, 0.2f);
        }

        // ------------------------------------------------------ interaction

        const float TapTime = 0.25f;           // a press shorter than this is a quick press
        float eHeld;
        bool eSpent;
        object eTarget;

        void Interaction()
        {
            Target = null;
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out var hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                Target = hit.collider.GetComponentInParent<IInteractable>();

            if (Target == null) { HoldProgress = 0f; eHeld = 0f; eTarget = null; return; }
            if (!ReferenceEquals(Target, eTarget)) { eTarget = Target; eHeld = 0f; eSpent = Input.GetKey(KeyCode.E); }   // (a key already down does nothing to a new target)
            var tap = Target as ITapInteractable;
            bool tappable = tap != null && tap.CanTap;
            if (Target.HoldToUse)
            {
                bool down = Input.GetKey(KeyCode.E);
                if (!down)
                {
                    // a quick press on a target that also has a held action
                    if (Input.GetKeyUp(KeyCode.E) && !eSpent && tappable && eHeld > 0f && eHeld < TapTime + 0.2f) tap.Tap();
                    eSpent = false;
                    eHeld = 0f;
                    HoldProgress = 0f;
                }
                else if (!eSpent)
                {
                    eHeld += Time.deltaTime;
                    HoldProgress = Mathf.Max(0f, eHeld - (tappable ? TapTime : 0f)) / Target.HoldDuration;    // (after a moment if a quick press does something else)
                    if (HoldProgress > 0f && Random.value < Time.deltaTime * 6f)
                    {
                        Sfx.Play(Sfx.Dig, 0.5f, 0.3f);
                        if (Target is DigSite)
                        {
                            Juice.Dust(hit.point, hit.normal, new Color(0.72f, 0.45f, 0.32f, 0.6f), 3, 1f);
                            Juice.Debris(hit.point, hit.normal, new Color(0.42f, 0.23f, 0.15f), 3, 2.5f);
                            Juice.Shake(0.015f, 0.08f);
                        }
                    }
                    if (HoldProgress >= 1f)
                    {
                        HoldProgress = 0f;
                        eHeld = 0f;
                        eSpent = true;           // released afterwards, it is not a quick press; held on, no second action
                        Target.Interact();
                    }
                }
            }
            else
            {
                HoldProgress = 0f;
                if (!Input.GetKey(KeyCode.E)) { eSpent = false; eHeld = 0f; }
                if (Input.GetKeyDown(KeyCode.E))
                {
                    // one press, one action: the target may change its mind under the key (a cable just plugged makes
                    // a machine offer to take one back): its release must not count as a new quick press
                    eSpent = true;
                    if (tappable) tap.Tap(); else Target.Interact();
                }
            }
            if (Target is ISecondaryInteractable second && Input.GetKeyDown(KeyCode.R)) second.Secondary();
        }

        // ---------------------------------------------------------- scanner

        void Scanner()
        {
            NearestSite = null;
            NearestDistance = float.MaxValue;
            foreach (var s in DigSite.All)
            {
                float d = Vector3.Distance(transform.position, s.transform.position);
                if (d < NearestDistance) { NearestDistance = d; NearestSite = s; }
            }
            // (the bleeping scanner was replaced by the area scanner: flags)
        }
    }
}
