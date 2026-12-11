using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;

namespace MarsBloom
{
    /// Scene-level access to the generated world.
    public class World : MonoBehaviour
    {
        public static World I;
        [System.NonSerialized] public WorldBuilder Builder;
        public Transform MachinesRoot;
        void Awake() => I = this;
    }

    /// Entry point: assembles the whole game at runtime from a handful of assets.
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Materials (assigned by Mars Bloom > Rebuild Scene)")]
        public Material litMaterial;
        public Material litEmissiveMaterial;
        public Material skyMaterial;
        public Material bubbleMaterial;
        public Material glowMaterial;
        public Material particleMaterial;
        public Material terrainMaterial;
        public Material waterMaterial;
        public Material iceMaterial;
        public Material worldTextMaterial;
        public Material panelMaterial;
        public Material floorMaterial;

        [Header("Terrain layers")]
        public TerrainLayer dustLayer;
        public TerrainLayer rockLayer;
        public TerrainLayer greenLayer;

        [Header("UI")]
        public Sprite uiSprite;

        [Header("3D models (optional — empty slots use the procedural placeholders)")]
        public ModelLibrary models;

        void Awake()
        {
            Demo.Apply();                    // (the Steam demo build: the big means locked in the catalogue)
            Art.Reset();
            Art.A = this;
            UI.Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UI.Rounded = uiSprite;
            UI.MenuOpen = UI.Paused = UI.Cinematic = UI.CheatOpen = UI.Title = UI.DebugOpen = false;
            Time.timeScale = 1f;
            LoadingScreen.Show();            // on screen at the first frame; the game is built under it (Start)
        }

        /// Builds the game over several frames, the loading screen telling how far it got: the world step by step,
        /// then the base and its systems in one go, then the models and the pictures in slices. The game stays frozen
        /// (time stopped, the Game component off) until everything is there, as when it was all built in one frame.
        IEnumerator Start()
        {
            var loading = LoadingScreen.I;
            float t0 = Time.realtimeSinceStartup;
            UI.Title = true;                 // (nothing listens to the keys or shows the HUD while loading)
            yield return null;
            Time.timeScale = 0f;

            var game = gameObject.AddComponent<Game>();
            game.enabled = false;

            // --- world
            var builder = new WorldBuilder();
            yield return builder.BuildRoutine((k, s) => loading.Set(0.02f + 0.33f * k, s));
            loading.Set(0.36f, L.T("Mise en route de la base", "Starting up the base"));
            yield return null;
            var world = gameObject.AddComponent<World>();
            world.Builder = builder;
            world.MachinesRoot = new GameObject("Machines").transform;

            // --- sun
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.9f;
            sun.transform.rotation = Quaternion.Euler(24f, 205f, 0f);   // low golden sun, long shadows

            // --- player
            var player = new GameObject("Astronaut") { layer = 2 };
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = Vector3.up * 0.9f;
            cc.stepOffset = 0.45f;
            cc.slopeLimit = 50f;
            var head = new GameObject("Head").transform;
            head.SetParent(player.transform, false);
            head.localPosition = Vector3.up * 1.65f;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(head, false);
            var cam = camGo.AddComponent<Camera>();
            Settings.GameCamera = cam;
            Settings.Load();
            cam.fieldOfView = Settings.Fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 5000f;
            cam.allowHDR = true;
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.TemporalAntiAliasing;
            camData.antialiasingQuality = AntialiasingQuality.High;
            if (loading) loading.DropListener();         // (it heard the bubbles pop while loading)
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraFx>();
            Sfx.Init(camGo);

            var motor = player.AddComponent<PlayerMotor>();
            motor.head = head;
            motor.spawn = builder.SpawnPos;
            var belt = player.AddComponent<ToolBelt>();
            belt.cam = cam;
            player.AddComponent<Gadgets>().cam = cam;

            // night lighting: faint Phobos moonlight + suit headlamp
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.65f, 1f);
            moon.shadows = LightShadows.None;
            moon.intensity = 0f;
            var lamp = new GameObject("Headlamp").AddComponent<Light>();
            lamp.transform.SetParent(camGo.transform, false);
            lamp.transform.localPosition = new Vector3(0.15f, 0.1f, 0f);
            lamp.type = LightType.Spot;
            lamp.spotAngle = 70f;
            lamp.innerSpotAngle = 35f;
            lamp.range = 35f;
            lamp.color = new Color(1f, 0.95f, 0.85f);
            lamp.shadows = LightShadows.Soft;
            lamp.intensity = 0f;

            var data = game.Data;
            if (data.hasPlayerPos) motor.Teleport(data.playerPos + Vector3.up * 0.5f, data.playerYaw);
            else motor.Teleport(builder.SpawnPos, 0f);

            // --- dust motes around the player
            var dust = Art.Particles("Dust", player.transform, Vector3.up * 2f, new Color(0.85f, 0.6f, 0.45f, 0.35f), 40f, 0.05f, 0.3f, 6f, 0f);
            var sh = dust.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = new Vector3(40f, 8f, 40f);

            // --- systems
            foreach (var m in data.machines) Machine.Spawn(m, world.MachinesRoot);
            Discoveries.Migrate();           // (games started before: everything they had stays theirs)
            ToolCache.SpawnAll();            // the tools still lying out there
            Death.SpawnAll();                // the commanders who fell, where they fell
            LunarRover.SpawnSaved();         // the exploration rover, where it was parked
            new GameObject("Bubbles").AddComponent<Bubbles>();
            GroundFizz.Ensure();                                     // bubbles seeping out of the foamy ground
            var ice = gameObject.AddComponent<IceSpawner>();
            ice.world = builder;
            ice.player = player.transform;
            gameObject.AddComponent<ShipInterior>().Build(Ship.Root, player.transform);
            gameObject.AddComponent<DustFog>().player = player.transform;     // before the dig sites: they hide in it
            var spawner = gameObject.AddComponent<DigSiteSpawner>();
            spawner.world = builder;
            spawner.player = player.transform;

            var director = gameObject.AddComponent<EventDirector>();
            director.sun = sun;
            director.moon = moon;
            director.headlamp = lamp;
            director.player = player.transform;

            var visuals = gameObject.AddComponent<TerraformVisuals>();
            visuals.sun = sun;
            visuals.sky = new Material(skyMaterial);   // runtime copy so the asset is never modified
            visuals.world = builder;
            visuals.dust = dust;
            visuals.Init();

            // --- UI
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
            gameObject.AddComponent<HUD>();
            gameObject.AddComponent<ShipMenu>();
            gameObject.AddComponent<PauseMenu>();
            gameObject.AddComponent<CheatMenu>();
            gameObject.AddComponent<DebugMenu>();
            gameObject.AddComponent<Places>().player = player.transform;
            gameObject.AddComponent<Objectives>().player = player.transform;
            PipTips.Ensure();
            Achievements.Ensure();            // the secret achievements, watched                // PIP's tips and jokes at the right moments
            SaveIndicator.Ensure();          // the "saving" ring, bottom right
            gameObject.AddComponent<Compass>().player = player.transform;
            gameObject.AddComponent<Journal>().player = player.transform;
            gameObject.AddComponent<Minimap>().player = player.transform;
            gameObject.AddComponent<HelmetView>();          // the helmet's visor frames the view, the HUD is on its glass
            Rover.Spawn(player.transform);
            // every coded model built now, at launch (nothing left to build in game), then their 3D pictures
            yield return Preload.Routine((k, s) => loading.Set(0.4f + 0.45f * k, s));
            yield return Thumbs.PrewarmRoutine(k => loading.Set(0.85f + 0.14f * k, L.T("Vignettes du catalogue", "Catalogue pictures")));

            game.enabled = true;
            Time.timeScale = 1f;
            UI.Title = false;
            loading.Finish();
            Debug.Log($"[MarsBloom] chargement : {Time.realtimeSinceStartup - t0:0.0} s");

            gameCam = cam;
            gameHead = head;
            if (TitleScreen.AutoStart)
            {
                TitleScreen.AutoStart = false;
                BeginPlay();
            }
            else
            {
                var title = gameObject.AddComponent<TitleScreen>();
                title.boot = this;
                title.gameCam = cam;
            }
        }

        Camera gameCam;
        Transform gameHead;

        /// Called when the player leaves the title screen: a fresh game opens on the landing cinematic.
        public void BeginPlay()
        {
            var data = Game.I.Data;
            if (EndingSequence.FreePlayJustStarted)
            {
                EndingSequence.FreePlayJustStarted = false;
                Game.I.ShowBanner((L.En ? "FREE PLAY" : "JEU LIBRE"), (L.En ? "Mars is breathable. Keep greening it, complete the museum, explore: no rush." : "Mars est respirable. Continue à la verdir, complète le musée, explore : rien ne presse."), UI.Gold);
            }
            if (data.introDone || data.playTime >= 5f) { if (Rover.I) Rover.I.Begin(false); return; }
            var motor = FindAnyObjectByType<PlayerMotor>();
            if (motor) motor.Teleport(World.I.Builder.SpawnPos, 0f);
            var intro = gameObject.AddComponent<IntroSequence>();
            intro.cam = gameCam.transform;
            intro.head = gameHead;
        }
    }
}
