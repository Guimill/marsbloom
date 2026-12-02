using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Title screen: menu column on the left, Mars turning in space on the right.
    /// The game world is already built behind it, frozen (timeScale 0) until the player picks an entry.
    public class TitleScreen : MonoBehaviour
    {
        /// Set before reloading the scene to skip the title and go straight into a new game.
        public static bool AutoStart;

        public GameBootstrap boot;
        public Camera gameCam;

        Transform rig, planet, moonPivot;
        Camera menuCam;
        Canvas canvas;
        CanvasGroup fade, menuGroup;
        RectTransform panelArea;
        GameObject panel;
        bool fogWas, leaving;
        Vector3 planetCenter;

        static readonly Vector3 LightDir = new Vector3(-0.85f, 0.38f, -0.55f).normalized;
        const float PlanetRadius = 16f;

        bool HasProgress => Game.SaveExists && Game.I.Data.introDone;

        void Start()
        {
            UI.Title = true;
            UI.UpdateCursor();
            Time.timeScale = 0f;
            gameCam.enabled = false;
            fogWas = RenderSettings.fog;
            RenderSettings.fog = false;
            BuildSpace();
            BuildUI();
            StartCoroutine(Fade(1f, 0f, 1.2f));
        }

        void OnDestroy()
        {
            if (rig) Destroy(rig.gameObject);
        }

        // ============================================================ space

        void BuildSpace()
        {
            rig = new GameObject("TitleSpace").transform;
            rig.position = new Vector3(0f, -9000f, 0f);

            var camGo = new GameObject("TitleCamera");
            camGo.transform.SetParent(rig, false);
            menuCam = camGo.AddComponent<Camera>();
            menuCam.clearFlags = CameraClearFlags.SolidColor;
            menuCam.backgroundColor = new Color(0.004f, 0.005f, 0.012f);
            menuCam.fieldOfView = 50f;
            menuCam.nearClipPlane = 0.5f;
            menuCam.farClipPlane = 2500f;
            menuCam.allowHDR = true;
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(menuCam);
            data.renderPostProcessing = true;
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            // planet on the right of the frame, slightly below the horizon line
            planetCenter = rig.position + new Vector3(15.5f, -2.5f, 46f);
            var tilt = new GameObject("PlanetTilt").transform;
            tilt.SetParent(rig, false);
            tilt.position = planetCenter;
            tilt.rotation = Quaternion.Euler(0f, 0f, -25f);
            var sphere = SphereMesh(128, 64);

            var planetMat = new Material(Shader.Find("MarsBloom/MenuPlanet") ?? Shader.Find("Universal Render Pipeline/Unlit"));
            planetMat.SetTexture("_MainTex", MarsTexture());
            planetMat.SetVector("_LightDir", LightDir);
            planet = Art.MeshObject("Mars", tilt, sphere, planetMat, Vector3.zero, Vector3.one * PlanetRadius).transform;
            planet.localRotation = Quaternion.Euler(0f, 140f, 0f);

            var atmoShader = Shader.Find("MarsBloom/MenuAtmosphere");
            if (atmoShader)
            {
                var atmo = new Material(atmoShader);
                atmo.SetVector("_LightDir", LightDir);
                atmo.SetVector("_Center", planetCenter);
                atmo.SetFloat("_PlanetRadius", PlanetRadius);
                atmo.SetFloat("_ShellRadius", PlanetRadius * 1.11f);
                Art.MeshObject("Atmosphere", tilt, sphere, atmo, Vector3.zero, Vector3.one * PlanetRadius * 1.11f);
            }

            // Phobos, a lumpy little moon on an inclined orbit
            moonPivot = new GameObject("MoonOrbit").transform;
            moonPivot.SetParent(rig, false);
            moonPivot.position = planetCenter;
            moonPivot.rotation = Quaternion.Euler(14f, 0f, 8f);
            var moonMat = new Material(planetMat);
            moonMat.SetTexture("_MainTex", Flat(new Color(0.42f, 0.36f, 0.32f)));
            moonMat.SetColor("_RimColor", new Color(0.3f, 0.25f, 0.22f));
            var moon = Art.MeshObject("Phobos", moonPivot, Art.Rock(3), moonMat, new Vector3(0f, 0f, -PlanetRadius * 1.75f), new Vector3(0.9f, 0.7f, 0.75f));
            moon.AddComponent<UnscaledSpin>().speed = new Vector3(4f, 11f, 2f);

            // star field + a couple of faint nebula clouds
            var stars = Art.Particles("Stars", rig, Vector3.zero, Color.white, 0f, 1f, 0f, 1f, 0f);
            var main = stars.main;
            main.maxParticles = 4000;
            main.useUnscaledTime = true;
            main.startLifetime = 1e6f;
            var col = stars.colorOverLifetime; col.enabled = false;
            var sz = stars.sizeOverLifetime; sz.enabled = false;
            var rnd = new System.Random(42);
            float R() => (float)rnd.NextDouble();
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < 2600; i++)
            {
                var d = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f);
                if (d.sqrMagnitude < 0.01f || d.sqrMagnitude > 1f) { i--; continue; }
                d.Normalize();
                if (d.z < -0.3f) continue;   // behind the camera: never seen
                ep.position = rig.position + d * 900f;
                float b = Mathf.Pow(R(), 6f);
                ep.startSize = 1.4f + b * 7f;
                float tint = R();
                Color c = tint < 0.15f ? new Color(0.7f, 0.8f, 1f) : tint > 0.9f ? new Color(1f, 0.85f, 0.65f) : Color.white;
                c *= 0.55f + 0.45f * R() + b * 2.5f;
                c.a = 1f;
                ep.startColor = c;
                stars.Emit(ep, 1);
            }
            Color[] neb = { new Color(0.35f, 0.25f, 0.6f, 0.05f), new Color(0.2f, 0.35f, 0.65f, 0.045f), new Color(0.6f, 0.3f, 0.35f, 0.035f) };
            for (int i = 0; i < 26; i++)
            {
                var d = new Vector3(-0.9f + R() * 1.3f, -0.2f + R() * 0.9f, 1f).normalized;
                ep.position = rig.position + d * 850f;
                ep.startSize = 220f + R() * 320f;
                ep.startColor = neb[i % neb.Length];
                stars.Emit(ep, 1);
            }
            stars.Pause();
            Art.SetLayer(rig.gameObject, 0);
        }

        void Update()
        {
            if (!rig) return;
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            planet.Rotate(0f, -dt * 2.2f, 0f, Space.Self);
            moonPivot.Rotate(0f, dt * 7f, 0f, Space.Self);
            menuCam.transform.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.11f) * 0.8f, Mathf.Sin(t * 0.07f) * 1.2f, 0f);

            if (Input.GetKeyDown(KeyCode.Escape) && panel && !leaving) ClosePanel();
        }

        // =============================================================== UI

        void BuildUI()
        {
            canvas = HUD.CreateCanvas("TitleMenu", 40);
            var root = canvas.transform;

            // dark gradient behind the column so the text reads over the stars
            var shade = UI.Rect("Shade", root);
            shade.anchorMin = Vector2.zero; shade.anchorMax = new Vector2(0f, 1f);
            shade.pivot = new Vector2(0f, 0.5f);
            shade.sizeDelta = new Vector2(1100f, 0f);
            shade.anchoredPosition = Vector2.zero;
            var shadeImg = shade.gameObject.AddComponent<RawImage>();
            shadeImg.texture = Gradient();
            shadeImg.raycastTarget = false;

            menuGroup = UI.Rect("Menu", root).gameObject.AddComponent<CanvasGroup>();
            var menu = (RectTransform)menuGroup.transform;
            menu.Stretch();

            var title = UI.Label(menu, "MARS BLOOM", 112, UI.Orange, TextAnchor.LowerLeft, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(104f, 296f), new Vector2(1000f, 140f));
            var tsh = title.gameObject.GetComponent<Shadow>(); tsh.effectDistance = new Vector2(4f, -4f); tsh.effectColor = new Color(0.25f, 0.05f, 0f, 0.8f);
            if (Demo.On)
            {
                var badge = UI.Label(menu, L.T("DÉMO", "DEMO"), 40, UI.Gold, TextAnchor.LowerLeft, FontStyle.Bold);
                badge.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(822f, 316f), new Vector2(240f, 60f));
            }
            var sub = UI.Label(menu, (L.En ? "Terraform the red planet, one bubble at a time." : "Terraformer la planète rouge, une bulle à la fois."), 26, UI.Dim, TextAnchor.UpperLeft, FontStyle.Italic);
            sub.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(112f, 200f), new Vector2(900f, 40f));

            var column = UI.Rect("Column", menu).Place(new Vector2(0f, 0.5f), new Vector2(96f, -160f), new Vector2(460f, 420f));
            column.pivot = new Vector2(0f, 1f);
            column.anchoredPosition = new Vector2(96f, 150f);
            UI.VList(column, 2f);

            if (HasProgress)
            {
                var d = Game.I.Data;
                Item(column, (L.En ? "Continue" : "Continuer"), Continue, (L.En ? $"{Mathf.FloorToInt(d.playTime / 60f)} min played · {d.treasuresFound} treasures" : $"{Mathf.FloorToInt(d.playTime / 60f)} min de jeu · {d.treasuresFound} trésors"));
            }
            Item(column, HasProgress ? (L.En ? "New game" : "Nouvelle partie") : (L.En ? "Start" : "Commencer"), OnStart);
            Item(column, "Options", () => OpenPanel(BuildOptions));
            Item(column, (L.En ? "Credits" : "Crédits"), () => OpenPanel(BuildCredits));
            Item(column, (L.En ? "Quit" : "Quitter"), Quit);

            var ver = UI.Label(menu, (Demo.On ? L.T("Démo Steam · la partie continue dans le jeu complet · Unity ", "Steam demo · your save carries over to the full game · Unity ")
                                       : (L.En ? "Development build · Unity " : "Version de développement · Unity ")) + Application.unityVersion, 16, new Color(1f, 1f, 1f, 0.35f));
            ver.rectTransform.Place(new Vector2(0f, 0f), new Vector2(110f, 34f), new Vector2(800f, 30f));

            panelArea = UI.Rect("PanelArea", root).Place(new Vector2(0f, 0.5f), new Vector2(620f, 0f), new Vector2(760f, 900f));
            panelArea.pivot = new Vector2(0f, 0.5f);
            panelArea.anchoredPosition = new Vector2(600f, -10f);

            var f = UI.Panel(root, "Fade", Color.black);
            f.sprite = null;
            f.rectTransform.Stretch();
            fade = f.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 1f;
            fade.blocksRaycasts = false;
        }

        void Item(Transform parent, string text, Action onClick, string note = null)
        {
            var img = UI.Panel(parent, text, new Color(1f, 1f, 1f, 0f));
            UI.Size(img, 460f, note == null ? 62f : 78f);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                if (leaving) return;
                Sfx.Play(Sfx.Click, 0.7f);
                onClick();
            });
            var accent = UI.Panel(img.transform, "Accent", UI.Orange);
            accent.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, note == null ? 0f : 8f), new Vector2(5f, 36f));
            var label = UI.Label(img.transform, text, 38, Color.white, note == null ? TextAnchor.MiddleLeft : TextAnchor.UpperLeft, FontStyle.Bold);
            label.rectTransform.Stretch(24f, 0f, 0f, note == null ? 0f : 8f);
            if (note != null)
            {
                var n = UI.Label(label.transform, note, 17, UI.Dim, TextAnchor.LowerLeft, FontStyle.Normal);
                n.rectTransform.Stretch(2f, 2f, 0f, 0f);
            }
            var fx = img.gameObject.AddComponent<MenuItemFx>();
            fx.label = label;
            fx.accent = accent;
        }

        // ---------------------------------------------------------- panels

        /// The language changed (from its options panel): the menu rebuilt in the new one, the options reopened.
        public void Relocalize()
        {
            if (canvas) UI.Retire(canvas.gameObject);
            panel = null;
            BuildUI();
            if (fade) { fade.alpha = 0f; fade.blocksRaycasts = false; }
            if (menuGroup) menuGroup.alpha = 1f;
            OpenPanel(BuildOptions);
        }

        void OpenPanel(Action<Transform> build)
        {
            if (panel) Destroy(panel);
            var bg = UI.Panel(panelArea, "Panel", new Color(0.06f, 0.045f, 0.05f, 0.9f));
            bg.rectTransform.Stretch();
            panel = bg.gameObject;
            var cg = panel.AddComponent<CanvasGroup>();
            UI.VList(bg.transform, 10f, new RectOffset(44, 44, 36, 36));
            build(bg.transform);
            StartCoroutine(SlideIn(bg.rectTransform, cg));
        }

        void ClosePanel()
        {
            if (panel) Destroy(panel);
            panel = null;
            Sfx.Play(Sfx.Click, 0.4f);
        }

        IEnumerator SlideIn(RectTransform r, CanvasGroup cg)
        {
            for (float k = 0f; k < 1f && r; k += Time.unscaledDeltaTime / 0.22f)
            {
                float e = 1f - Mathf.Pow(1f - k, 3f);
                cg.alpha = e;
                r.offsetMin = new Vector2(-40f * (1f - e), 0f);
                r.offsetMax = new Vector2(-40f * (1f - e), 0f);
                yield return null;
            }
            if (r) { cg.alpha = 1f; r.Stretch(); }
        }

        static Text Heading(Transform p, string s)
        {
            var t = UI.Label(p, s, 40, UI.Orange, TextAnchor.MiddleLeft, FontStyle.Bold);
            UI.Size(t, -1, 58);
            return t;
        }

        void BackButton(Transform p, string label = null)
        {
            label ??= L.T("Retour", "Back");
            var spacer = UI.Rect("Spacer", p);
            UI.Size(spacer, -1, 10).flexibleHeight = 1f;
            UI.Size(UI.Button(p, label, new Color(0.25f, 0.22f, 0.23f), ClosePanel, 24), -1, 56);
        }

        void BuildOptions(Transform p)
        {
            Heading(p, "Options");
            OptionsPanel.Build(p);
            BackButton(p);
        }

        void BuildControls(Transform p)
        {
            Heading(p, (L.En ? "Controls" : "Commandes"));
            string K(string k) => UI.Col($"<b>{k}</b>", UI.Gold);
            var t = UI.Label(p,
                (L.En ? $"{K("WASD / ZQSD")}   move                 {K("Mouse")}   look\n" : $"{K("ZQSD / WASD")}   se déplacer          {K("Souris")}   regarder\n") +
                (L.En ? $"{K("Shift")}   run                             {K("Space")}   jump · jetpack (hold)\n\n" : $"{K("Maj")}   courir                          {K("Espace")}   sauter · jetpack (maintenir)\n\n") +
                (L.En ? $"{K("Left click")}   use the tool in hand        {K("1 – 9 / wheel")}   switch tool\n" : $"{K("Clic gauche")}   utiliser l'outil en main        {K("1 – 9 / molette")}   changer d'outil\n") +
                (L.En ? $"{K("E")}   interact · get in the rover · plug in a cable\n" : $"{K("E")}   interagir · monter dans le rover · brancher un câble\n") +
                (L.En ? $"{K("Hold E")}   search a wreck · clean · unplug\n" : $"{K("E maintenu")}   fouiller une épave · nettoyer · débrancher\n") +
                (L.En ? $"{K("R")}   secondary action: drop the cable, PIP's antenna\n" : $"{K("R")}   action secondaire : lâcher le câble, antenne de PIP\n") +
                (L.En ? $"{K("F")}   sonar (once bought)          {K("V")}   sun visor\n" : $"{K("F")}   sonar (après achat)          {K("V")}   visière solaire\n") +
                (L.En ? $"{K("Tab")}   logbook      {K("J")}   missions      {K("M")}   map\n" : $"{K("Tab")}   journal de bord      {K("J")}   missions      {K("M")}   carte\n") +
                (L.En ? $"{K("Esc")}   pause · close a menu\n\n" : $"{K("Échap")}   pause · fermer un menu\n\n") +
                (L.En ? $"{K("Earth order")}   click: drop the capsule · {K("R")} rotate · {K("Tab")} next machine\n" : $"{K("Commande Terre")}   clic : poser la capsule · {K("R")} tourner · {K("Tab")} machine suivante\n") +
                (L.En ? $"{K("Rover")}   WASD to drive · {K("Space")} brake · {K("E")} get out\n\n" : $"{K("Rover")}   ZQSD conduire · {K("Espace")} frein · {K("E")} descendre\n\n") +
                UI.Col((L.En ? "Cutscenes: Space, Enter or click to skip." : "Cinématiques : Espace, Entrée ou clic pour passer."), UI.Dim),
                23, UI.Text, TextAnchor.UpperLeft);
            UI.Size(t, -1, 600);
            BackButton(p);
        }

        void BuildCredits(Transform p)
        {
            Heading(p, (L.En ? "Credits" : "Crédits"));
            string H(string s) => UI.Col($"<b>{s}</b>", UI.Gold);
            var t = UI.Label(p,
                (L.En ? $"{H("MARS BLOOM")}\nA terraforming game on the red planet.\n\n" : $"{H("MARS BLOOM")}\nUn jeu de terraformation sur la planète rouge.\n\n") +
                (L.En ? $"{H("Design & direction")}\nYou, from your base in Arcadia Planitia\n\n" : $"{H("Conception & direction")}\nToi, depuis ta base d'Arcadia Planitia\n\n") +
                (L.En ? $"{H("Programming & integration")}\nMade with the help of Claude (Anthropic)\n\n" : $"{H("Programmation & intégration")}\nCréé avec l'aide de Claude (Anthropic)\n\n") +
                (L.En ? $"{H("3D models")}\nMachines, lander and rovers modelled in code · rocks and plants: Poly Haven (CC0)\nArtefacts: Stable Fast 3D via ComfyUI · Powered by Stability AI\n\n" : $"{H("Modèles 3D")}\nMachines, vaisseau et rovers modelés en code · roches et plantes : Poly Haven (CC0)\nArtefacts : Stable Fast 3D via ComfyUI · Powered by Stability AI\n\n") +
                (L.En ? $"{H("Engine")}\nUnity {Application.unityVersion} · Universal Render Pipeline · glTFast\n\n" : $"{H("Moteur")}\nUnity {Application.unityVersion} · Universal Render Pipeline · glTFast\n\n") +
                (L.En ? $"{H("Sounds")}\nSynthesised in real time by the game\n\n" : $"{H("Sons")}\nSynthétisés en temps réel par le jeu\n\n") +
                UI.Col((L.En ? "Thanks for playing — and good luck turning Mars blue!" : "Merci de jouer — et bon courage pour rendre Mars bleue !"), UI.Orange),
                22, UI.Text, TextAnchor.UpperLeft);
            UI.Size(t, -1, 520);
            BackButton(p);
        }

        void ConfirmNewGame(Transform p)
        {
            Heading(p, (L.En ? "New game?" : "Nouvelle partie ?"));
            var d = Game.I.Data;
            var t = UI.Label(p, (L.En ? $"Your current mission will be erased:\n{Mathf.FloorToInt(d.playTime / 60f)} minutes played, {d.treasuresFound} treasures, {d.machines.Count} machines installed.\n\nThis cannot be undone." : $"Ta mission actuelle sera effacée :\n{Mathf.FloorToInt(d.playTime / 60f)} minutes de jeu, {d.treasuresFound} trésors, {d.machines.Count} machines installées.\n\nCette action est définitive."),
                24, UI.Text, TextAnchor.UpperLeft);
            UI.Size(t, -1, 200);
            UI.Size(UI.Button(p, (L.En ? "Yes, start over from the landing" : "Oui, recommencer depuis l'atterrissage"), UI.Red * 0.65f, NewGame, 24), -1, 60);
            BackButton(p, (L.En ? "Cancel" : "Annuler"));
        }

        // --------------------------------------------------------- actions

        void OnStart()
        {
            if (HasProgress) OpenPanel(ConfirmNewGame);
            else NewGame();
        }

        void NewGame()
        {
            leaving = true;
            if (!Game.SaveExists) { StartCoroutine(LeaveThen(EnterGame)); return; }
            StartCoroutine(LeaveThen(() =>
            {
                Game.DeleteSave();
                AutoStart = true;
                Time.timeScale = 1f;
                UI.Title = false;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }));
        }

        /// Enters the game as if "Commencer" had been clicked on a fresh save (screenshot tour).
        public void DebugEnter()
        {
            leaving = true;
            StartCoroutine(LeaveThen(EnterGame));
        }

        void Continue()
        {
            leaving = true;
            StartCoroutine(LeaveThen(EnterGame));
        }

        void Quit()
        {
            leaving = true;
            StartCoroutine(LeaveThen(() =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }));
        }

        IEnumerator LeaveThen(Action then)
        {
            Sfx.Play(Sfx.Whoosh, 0.5f, 0f);
            yield return Fade(0f, 1f, 0.6f);
            then();
        }

        void EnterGame()
        {
            if (panel) Destroy(panel);
            menuGroup.gameObject.SetActive(false);
            Destroy(rig.gameObject);
            gameCam.enabled = true;
            RenderSettings.fog = fogWas;
            Time.timeScale = 1f;
            UI.Title = false;
            UI.UpdateCursor();
            boot.BeginPlay();
            StartCoroutine(FadeOutAndDie());
        }

        IEnumerator FadeOutAndDie()
        {
            yield return Fade(1f, 0f, 0.9f);
            Destroy(canvas.gameObject);
            Destroy(this);
        }

        IEnumerator Fade(float from, float to, float time)
        {
            for (float k = 0f; k < 1f; k += Time.unscaledDeltaTime / time)
            {
                fade.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            fade.alpha = to;
        }

        // ------------------------------------------------------- textures

        static Texture2D Gradient()
        {
            var t = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 256; x++)
            {
                float k = x / 255f;
                t.SetPixel(x, 0, new Color(0.01f, 0.005f, 0.01f, 0.88f * Mathf.Pow(1f - k, 1.6f)));
            }
            t.Apply();
            return t;
        }

        static Texture2D Flat(Color c)
        {
            var t = new Texture2D(2, 2);
            t.SetPixels(new[] { c, c, c, c });
            t.Apply();
            return t;
        }

        /// UV sphere with an equirectangular mapping (u = longitude, v = latitude).
        internal static Mesh SphereMesh(int cols, int rows)
        {
            var v = new Vector3[(cols + 1) * (rows + 1)];
            var uv = new Vector2[v.Length];
            for (int i = 0; i <= rows; i++)
            {
                float lat = -Mathf.PI / 2f + Mathf.PI * i / rows;
                for (int j = 0; j <= cols; j++)
                {
                    float lon = 2f * Mathf.PI * j / cols;
                    int k = i * (cols + 1) + j;
                    v[k] = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    uv[k] = new Vector2((float)j / cols, (float)i / rows);
                }
            }
            var tris = new int[cols * rows * 6];
            int n = 0;
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    int a = i * (cols + 1) + j, b = a + cols + 1;
                    tris[n++] = a; tris[n++] = b; tris[n++] = b + 1;
                    tris[n++] = a; tris[n++] = b + 1; tris[n++] = a + 1;
                }
            var m = new Mesh { name = "TitleSphere", vertices = v, uv = uv, triangles = tris, normals = v };
            m.RecalculateBounds();
            return m;
        }

        static float Noise(Vector3 p)
        {
            float a = Mathf.PerlinNoise(p.x + 31.4f, p.y + 17.1f);
            float b = Mathf.PerlinNoise(p.y + 52.7f, p.z + 8.3f);
            float c = Mathf.PerlinNoise(p.z + 3.9f, p.x + 71.2f);
            return (a + b + c) / 3f;
        }

        static float Fbm(Vector3 p, int oct)
        {
            float s = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < oct; i++) { s += Noise(p) * amp; norm += amp; amp *= 0.5f; p *= 2.03f; }
            return Mathf.Clamp01((s / norm - 0.5f) * 2.6f + 0.5f);
        }

        /// Procedural Mars albedo map, cached on disk after the first launch.
        internal static Texture2D MarsTexture()
        {
            const int W = 1024, H = 512;
            string cache = Path.Combine(Application.persistentDataPath, "title_mars_v1.png");
            var tex = new Texture2D(W, H, TextureFormat.RGB24, true) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 4 };
            try
            {
                if (File.Exists(cache) && tex.LoadImage(File.ReadAllBytes(cache)))
                {
                    tex.wrapModeU = TextureWrapMode.Repeat; tex.wrapModeV = TextureWrapMode.Clamp;
                    return tex;
                }
            }
            catch { }

            var shade = new float[W * H];
            for (int i = 0; i < shade.Length; i++) shade[i] = 1f;

            // craters: dark floors with a bright rim, stamped in their own bounding box
            var rnd = new System.Random(7);
            for (int c = 0; c < 140; c++)
            {
                float clat = Mathf.Asin((float)rnd.NextDouble() * 1.8f - 0.9f);
                float clon = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(0.012f, 0.09f, Mathf.Pow((float)rnd.NextDouble(), 3f));
                var cd = Dir(clat, clon);
                int y0 = Mathf.Max(0, (int)((clat - r * 1.4f + Mathf.PI / 2f) / Mathf.PI * H));
                int y1 = Mathf.Min(H - 1, (int)((clat + r * 1.4f + Mathf.PI / 2f) / Mathf.PI * H));
                float span = r * 1.4f / Mathf.Max(0.15f, Mathf.Cos(clat));
                int xs = (int)((clon - span) / (Mathf.PI * 2f) * W), xe = (int)((clon + span) / (Mathf.PI * 2f) * W);
                for (int y = y0; y <= y1; y++)
                {
                    float lat = (y + 0.5f) / H * Mathf.PI - Mathf.PI / 2f;
                    for (int xx = xs; xx <= xe; xx++)
                    {
                        int x = ((xx % W) + W) % W;
                        float lon = (x + 0.5f) / W * Mathf.PI * 2f;
                        float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(Dir(lat, lon), cd), -1f, 1f)) / r;
                        if (ang > 1.4f) continue;
                        float f = ang < 0.85f ? Mathf.Lerp(0.78f, 0.9f, ang / 0.85f)
                                : ang < 1.05f ? 1.18f
                                : Mathf.Lerp(1.08f, 1f, (ang - 1.05f) / 0.35f);
                        shade[y * W + x] *= f;
                    }
                }
            }

            var px = new Color32[W * H];
            Color dark = new Color(0.30f, 0.12f, 0.07f), mid = new Color(0.68f, 0.32f, 0.16f), light = new Color(0.88f, 0.58f, 0.36f);
            Color ice = new Color(0.95f, 0.93f, 0.9f);
            for (int y = 0; y < H; y++)
            {
                float lat = (y + 0.5f) / H * Mathf.PI - Mathf.PI / 2f;
                for (int x = 0; x < W; x++)
                {
                    float lon = (x + 0.5f) / W * Mathf.PI * 2f;
                    var p = Dir(lat, lon);
                    float n = Fbm(p * 2.4f, 5);
                    float big = Fbm(p * 1.2f + new Vector3(5f, 9f, 2f), 3);
                    Color col = n < 0.5f ? Color.Lerp(dark, mid, n * 2f) : Color.Lerp(mid, light, (n - 0.5f) * 2f);
                    col *= Mathf.Lerp(0.55f, 1.05f, Mathf.SmoothStep(0.25f, 0.6f, big));          // dark albedo regions
                    // a long canyon system just south of the equator
                    float canyon = -0.13f + 0.05f * Mathf.Sin(lon * 3f) - lat;
                    if (lon > 1.0f && lon < 2.3f)
                    {
                        float w = 0.012f + 0.01f * Noise(p * 14f);
                        float fadeEnds = Mathf.Min(lon - 1.0f, 2.3f - lon) / 0.25f;
                        col *= 1f - 0.45f * Mathf.Clamp01(fadeEnds) * (1f - Mathf.SmoothStep(w * 0.4f, w, Mathf.Abs(canyon)));
                    }
                    col *= shade[y * W + x] * (0.92f + 0.16f * Noise(p * 22f));
                    // polar caps with ragged edges
                    float cap = Mathf.Abs(lat) - (1.27f - 0.1f * Noise(p * 6f) - (lat > 0f ? 0.04f : 0f));
                    col = Color.Lerp(col, ice, Mathf.SmoothStep(0f, 0.05f, cap));
                    px[y * W + x] = col;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true);
            try { File.WriteAllBytes(cache, tex.EncodeToPNG()); } catch { }
            return tex;
        }

        static Vector3 Dir(float lat, float lon) => new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
    }

    /// Hover juice for title-menu entries: the label slides right and turns orange, an accent bar grows in.
    public class MenuItemFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Text label;
        public Image accent;
        bool over;
        float k;
        Vector2 basePos;
        bool init;

        public void OnPointerEnter(PointerEventData e) { over = true; Sfx.Play(Sfx.Click, 0.2f, 0.15f); }
        public void OnPointerExit(PointerEventData e) => over = false;
        void OnDisable() { over = false; k = 0f; }

        void Update()
        {
            if (!init) { basePos = label.rectTransform.anchoredPosition; init = true; }
            k = Mathf.MoveTowards(k, over ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            float e = Mathf.SmoothStep(0f, 1f, k);
            label.rectTransform.anchoredPosition = basePos + Vector2.right * 18f * e;
            label.color = Color.Lerp(Color.white, UI.Orange, e);
            accent.color = new Color(UI.Orange.r, UI.Orange.g, UI.Orange.b, e);
            accent.rectTransform.localScale = new Vector3(1f, Mathf.Lerp(0.3f, 1f, e), 1f);
        }
    }

    public class UnscaledSpin : MonoBehaviour
    {
        public Vector3 speed;
        void Update() => transform.Rotate(speed * Time.unscaledDeltaTime, Space.Self);
    }

    /// Settings widgets, shared by the title screen and the pause menu.
    public static class OptionsPanel
    {
        public static void Build(Transform p)
        {
            // the language is read at launch (the catalogues are built from it): a change applies at the next one
            CycleRow(p, L.T("Langue · Language", "Language · Langue"), () => L.En ? "English" : "Français", dir => L.Set(!L.En), false);
            SliderRow(p, (L.En ? "Master volume" : "Volume général"), 0f, 1f, Settings.Volume, v => $"{v * 100f:0} %", v => Settings.Volume = v);
            SliderRow(p, (L.En ? "Mouse sensitivity" : "Sensibilité de la souris"), 0.3f, 6f, Settings.Sensitivity, v => $"{v:0.0}", v => Settings.Sensitivity = v);
            SliderRow(p, (L.En ? "Field of view" : "Champ de vision"), 55f, 100f, Settings.Fov, v => $"{v:0}°", v => Settings.Fov = Mathf.Round(v));
            ToggleRow(p, (L.En ? "Invert vertical axis" : "Inverser l'axe vertical"), () => Settings.InvertY, v => Settings.InvertY = v);
            ToggleRow(p, (L.En ? "Camera shake" : "Secousses de caméra"), () => Settings.CameraShake, v => Settings.CameraShake = v);
            // in steps (a slider would resize the menu under the mouse while dragging)
            CycleRow(p, (L.En ? "Interface size" : "Taille de l'interface"), () => $"{Settings.UiScale * 100f:0} %",
                dir => Settings.UiScale = Mathf.Clamp(Mathf.Round((Settings.UiScale + dir * 0.1f) * 10f) / 10f, 0.8f, 1.3f), false);
            SliderRow(p, (L.En ? "Visor effects" : "Effets sur la visière"), 0f, 1f, Settings.VisorFx, v => $"{v * 100f:0} %", v => Settings.VisorFx = v);
            ToggleRow(p, (L.En ? "PIP's tips" : "Conseils de PIP"), () => Settings.PipTips, v => Settings.PipTips = v);
            CycleRow(p, (L.En ? "Graphics quality" : "Qualité graphique"), () => Settings.QualityName, dir =>
            {
                int n = QualitySettings.names.Length;
                if (n == 0) return;
                int cur = Settings.Quality < 0 ? QualitySettings.GetQualityLevel() : Settings.Quality;
                Settings.Quality = (cur + dir + n) % n;
            }, false);
            CycleRow(p, (L.En ? "Resolution" : "Résolution"), () =>
            {
                var r = Settings.Resolutions();
                return Settings.ResolutionIndex >= 0 && Settings.ResolutionIndex < r.Length
                    ? $"{r[Settings.ResolutionIndex].width} × {r[Settings.ResolutionIndex].height}" : $"{Screen.width} × {Screen.height}";
            }, dir =>
            {
                var r = Settings.Resolutions();
                if (r.Length == 0) return;
                int cur = Settings.ResolutionIndex;
                if (cur < 0) cur = Mathf.Max(0, Array.FindIndex(r, x => x.width == Screen.width && x.height == Screen.height));
                Settings.ResolutionIndex = (cur + dir + r.Length) % r.Length;
            }, true);
            ToggleRow(p, (L.En ? "Fullscreen" : "Plein écran"), () => Settings.Fullscreen, v => Settings.Fullscreen = v, true);
            ToggleRow(p, (L.En ? "Vertical sync" : "Synchronisation verticale"), () => Settings.VSync, v => Settings.VSync = v);
        }

        public static Transform Row(Transform p, string label)
        {
            var row = UI.Rect("Row", p);
            UI.Size(row, -1, 40);
            UI.HList(row, 16f, TextAnchor.MiddleLeft);
            var l = UI.Label(row, label, 22, UI.Text);
            UI.Size(l, 300, 40);
            return row;
        }

        static void Changed(bool display)
        {
            Settings.Apply(display);
            Settings.Save();
        }

        public static Text SliderRow(Transform p, string label, float min, float max, float value, Func<float, string> fmt, Action<float> set, bool isSetting = true)
        {
            var row = Row(p, label);
            var root = UI.Rect("Slider", row);
            UI.Size(root, 250, 34);
            var s = root.gameObject.AddComponent<Slider>();

            var bg = UI.Panel(root, "Background", new Color(1f, 1f, 1f, 0.14f));
            bg.rectTransform.anchorMin = new Vector2(0f, 0.5f); bg.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(0f, 10f); bg.rectTransform.anchoredPosition = Vector2.zero;
            var area = UI.Rect("FillArea", root);
            area.anchorMin = new Vector2(0f, 0.5f); area.anchorMax = new Vector2(1f, 0.5f);
            area.sizeDelta = new Vector2(0f, 10f); area.anchoredPosition = Vector2.zero;
            var fill = UI.Panel(area, "Fill", UI.Orange);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var handleArea = UI.Rect("HandleArea", root);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(10f, 4f); handleArea.offsetMax = new Vector2(-10f, -4f);
            var handle = UI.Panel(handleArea, "Handle", Color.white);
            handle.rectTransform.sizeDelta = new Vector2(20f, 0f);

            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max;
            s.value = value;

            var val = UI.Label(row, fmt(value), 22, UI.Gold, TextAnchor.MiddleRight, FontStyle.Bold);
            UI.Size(val, 90, 46);
            s.onValueChanged.AddListener(v =>
            {
                set(v);
                val.text = fmt(v);
                if (isSetting) Changed(false);
            });
            return val;
        }

        static void ToggleRow(Transform p, string label, Func<bool> get, Action<bool> set, bool display = false)
        {
            var row = Row(p, label);
            Button b = null;
            b = UI.Button(row, get() ? (L.En ? "Yes" : "Oui") : (L.En ? "No" : "Non"), get() ? UI.Orange * 0.7f : new Color(0.25f, 0.22f, 0.23f), () =>
            {
                set(!get());
                b.GetComponentInChildren<Text>().text = get() ? (L.En ? "Yes" : "Oui") : (L.En ? "No" : "Non");
                b.GetComponent<Image>().color = get() ? UI.Orange * 0.7f : new Color(0.25f, 0.22f, 0.23f);
                Changed(display);
            }, 20);
            UI.Size(b, 120, 38);
        }

        static void CycleRow(Transform p, string label, Func<string> get, Action<int> step, bool display)
        {
            var row = Row(p, label);
            Text value = null;
            var prev = UI.Button(row, "<", new Color(0.25f, 0.22f, 0.23f), () => { step(-1); value.text = get(); Changed(display); }, 22);
            UI.Size(prev, 44, 38);
            value = UI.Label(row, get(), 21, UI.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UI.Size(value, 190, 38);
            var next = UI.Button(row, ">", new Color(0.25f, 0.22f, 0.23f), () => { step(1); value.text = get(); Changed(display); }, 22);
            UI.Size(next, 44, 38);
        }
    }
}
