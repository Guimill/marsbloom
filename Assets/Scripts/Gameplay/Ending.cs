using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Victory cinematic: the astronaut reads a breathable atmosphere on the visor, takes the helmet off, breathes
    /// Mars' air for the first time and breathes it out in a soap bubble that drifts up into the sky. Up there, from
    /// orbit, Mars is wrapped in one giant bubble that swells out of the base until it holds the whole planet; and
    /// a bubble man floats up to the camera to say hello.
    public class EndingSequence : MonoBehaviour
    {
        public static bool Running { get; private set; }
        /// Set when the player picked "free play" on the mission report: the next session greets them.
        public static bool FreePlayJustStarted;
        static float calm;

        /// Called every frame once the game is won: starts the ending after a quiet moment with no menu open.
        public static void TryBegin()
        {
            if (Running) return;
            bool busy = UI.Blocking || IntroSequence.Playing || NukeSequence.Running;
            calm = busy ? 0f : calm + Time.deltaTime;
            if (calm > 9f) Begin();
        }

        public static void Begin()
        {
            if (Running) return;
            Running = true;
            new GameObject("EndingSequence").AddComponent<EndingSequence>();
        }

        // ----------------------------------------------------------- state

        Transform cam;
        Camera gameCamera;
        CameraFx camFx;
        Canvas canvas;
        RawImage visor;
        Image fog, black;
        Text hud, speechText;
        RectTransform speech;
        Transform space, planet;
        Mesh planetSphere;
        Light sun;
        /// Towards the light, in space: from the front, above and to the left of the planet.
        static readonly Vector4 SpaceLight = new Vector4(-0.55f, 0.35f, -0.75f, 0f);
        Camera spaceCam;
        Material planetMat;
        Vector3 planetCenter;
        const float PlanetRadius = 40f;
        static readonly Vector3 SpaceOrigin = new Vector3(0f, -15000f, 0f);
        static readonly Color MarsRim = new Color(1f, 0.55f, 0.35f), LivingRim = new Color(0.55f, 0.85f, 1f);

        void Start() => StartCoroutine(Run());

        IEnumerator Run()
        {
            UI.Cinematic = true;
            UI.CheatOpen = false;
            UI.UpdateCursor();
            var motor = FindAnyObjectByType<PlayerMotor>();
            gameCamera = Settings.GameCamera ? Settings.GameCamera : Camera.main;
            cam = gameCamera.transform;
            camFx = cam.GetComponent<CameraFx>();
            BuildOverlay();

            // ---- staging: a calm, sunlit spot facing away from the lander, sun at our back
            black.color = Color.black;
            var d = Game.I.Data;
            d.dayTime = 0.4f;
            float yaw = d.dayTime * 360f + 120f;
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            var b = World.I.Builder;
            Vector3 spot = b.Ground(b.ShipPos.x + dir.x * 24f, b.ShipPos.z + dir.z * 24f);
            motor.Teleport(spot + Vector3.up * 0.3f, yaw);
            if (camFx) camFx.enabled = false;
            yield return null;
            yield return null;
            cam.SetParent(null, true);
            Vector3 eye = spot + Vector3.up * 1.65f;
            Quaternion look = Quaternion.Euler(-12f, yaw, 0f);
            cam.SetPositionAndRotation(eye, look);
            gameCamera.fieldOfView = 70f;
            BuildSpace();                                     // ready and waiting far below the map

            yield return FadeImage(black, Color.black, 1f, 0f, 1.6f);

            // ---- the visor reads the air
            yield return Type(hud, "ANALYSE ATMOSPHÉRIQUE…\n" +
                $"O₂ {Game.I.Pct(d.o2):0.0} %   N₂ {Game.I.Pct(d.n2):0.0} %   {Game.I.TemperatureC:0} °C   humidité {Game.I.Humidity:0} %\n" +
                "<color=#7CFF8A><b>AIR RESPIRABLE</b></color>", 0.035f);
            yield return Wait(1.4f, () => Drift(look, eye));

            // ---- latches, pressure hiss, helmet off
            Sfx.Play(Sfx.Click, 0.8f, 0f);
            yield return Wait(0.25f, () => Drift(look, eye));
            Sfx.Play(Sfx.Click, 0.8f, 0f);
            Sfx.Play(Sfx.Hiss, 0.7f, 0f);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                fog.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(Mathf.Clamp01(t / 1.1f) * Mathf.PI));
                hud.color = new Color(1f, 1f, 1f, Random.value < 0.5f ? 1f - t : 0.2f);
                Drift(look, eye);
                yield return null;
            }
            hud.text = "";
            Sfx.Play(Sfx.Swish, 0.6f, 0f);
            var vr = visor.rectTransform;
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.5f);
                vr.anchoredPosition = new Vector2(0f, k * k * 1300f);
                vr.localScale = Vector3.one * (1f + 0.25f * k);
                float dip = Mathf.Sin(k * Mathf.PI);
                cam.SetPositionAndRotation(eye + Vector3.down * 0.06f * dip, look * Quaternion.Euler(10f * dip, 0f, -2f * dip));
                fog.color = new Color(1f, 1f, 1f, 0.15f * (1f - k));
                yield return null;
            }
            visor.enabled = false;
            fog.color = Color.clear;

            // ---- a long breath of Martian air...
            Sfx.Play(Sfx.Inhale, 1f, 0f);
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.4f);
                cam.SetPositionAndRotation(eye + Vector3.up * 0.07f * k, look * Quaternion.Euler(-7f * k, 0f, 0f));
                gameCamera.fieldOfView = Mathf.Lerp(70f, 64f, k);
                yield return null;
            }
            yield return Wait(0.7f, null);

            // ---- ...breathed out in a soap bubble, which swells in front of the face, lets go and drifts up
            Sfx.Play(Sfx.Exhale, 0.9f, 0f);
            Vector3 mouth = cam.position + cam.forward * 0.26f - cam.up * 0.1f;
            // (a fine sphere: right in front of the eyes, the coarse primitive's facets would show)
            var breath = Art.MeshObject("BreathBubble", null, SoapFilm.FineSphere, SoapFilm.Tinted(new Color(0.9f, 0.97f, 1f)), mouth, Vector3.one * 0.01f).transform;
            Art.NoShadows(breath.gameObject);
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2f);
                float wob = Mathf.Sin(t * 11f) * 0.04f * k;
                float s = Mathf.Lerp(0.01f, 0.17f, k);                // radius
                breath.localScale = new Vector3(s * (1f + wob), s * (1f - wob), s);
                breath.position = mouth + cam.forward * s * 0.9f;
                cam.SetPositionAndRotation(eye + Vector3.up * 0.07f * (1f - k), look * Quaternion.Euler(-7f * (1f - k), 0f, 0f));
                gameCamera.fieldOfView = Mathf.Lerp(64f, 66f, k);
                yield return null;
            }
            Sfx.Play(Sfx.Pop, 0.25f, 0.2f);
            Vector3 drift = cam.forward * 0.35f + Vector3.up * 0.9f;
            Quaternion from = cam.rotation;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 3.4f);
                breath.position += drift * Time.deltaTime * (0.6f + t);
                float wob = Mathf.Sin(t * 7f) * 0.05f;
                breath.localScale = new Vector3(0.17f * (1f + wob), 0.17f * (1f - wob), 0.17f);
                // the eyes follow it up into the sky
                var toBubble = Quaternion.LookRotation(breath.position - cam.position);
                cam.rotation = Quaternion.Slerp(from, toBubble, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.2f)));
                if (t > 2.4f) black.color = new Color(1f, 1f, 1f, Mathf.InverseLerp(2.4f, 3.4f, t));
                yield return null;
            }
            black.color = Color.white;
            Destroy(breath.gameObject);

            // ---- from orbit: Mars, and the base's bubble swelling until it holds the whole planet
            gameCamera.enabled = false;
            RenderSettings.fog = false;
            spaceCam.enabled = true;
            Vector3 camHome = space.position;
            yield return FadeImage(black, Color.white, 1f, 0f, 1.3f);
            Vector3 n = new Vector3(-0.38f, 0.3f, -0.87f).normalized;           // the base, on the face we see
            Vector3 basePoint = planetCenter + n * PlanetRadius;
            var beacon = Art.Prim(PrimitiveType.Sphere, "Base", space, Art.Emissive(new Color(1f, 0.8f, 0.5f), new Color(6f, 4.5f, 2.5f)), basePoint - space.position, Vector3.one);
            Art.NoShadows(beacon);
            yield return Wait(1.4f, () => { SpaceDrift(camHome, 0f); beacon.transform.localScale = Vector3.one * (0.9f + 0.35f * Mathf.Sin(Time.time * 6f)); });
            // the planet's bubble: the fine sphere of the planet itself, a few broad colour bands drifting over the film
            // (the film's usual bands, one every 5 m, would stripe a bubble this size like a bauble)
            var shellMat = new Material(Art.A.bubbleMaterial) { name = "PlanetBubble" };
            shellMat.SetColor("_Tint", new Color(0.82f, 0.95f, 1f));
            shellMat.SetFloat("_BandScale", 0.012f);
            shellMat.SetFloat("_BandSpeed", 0.05f);
            var shell = Art.MeshObject("GiantBubble", space, planetSphere, shellMat, basePoint - space.position, Vector3.one * 0.3f).transform;
            Art.NoShadows(shell.gameObject);
            Sfx.Play(Sfx.Inhale, 0.8f, 0f);
            const float grow = 7.5f;
            for (float t = 0f; t < grow; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / grow);
                float r = Mathf.Lerp(0.3f, PlanetRadius * 1.13f, k);
                shell.position = Vector3.Lerp(basePoint, planetCenter, k);
                float wob = Mathf.Sin(t * 3.2f) * 0.012f * (1f - k * 0.6f);
                shell.localScale = new Vector3(r * (1f + wob), r * (1f - wob), r);       // (unit-radius sphere)
                // under the closing film the planet's rim turns from dust to sky
                planetMat.SetColor("_RimColor", Color.Lerp(MarsRim, LivingRim, Mathf.InverseLerp(0.55f, 1f, k)));
                beacon.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0f, Mathf.InverseLerp(0.1f, 0.4f, k));
                SpaceDrift(camHome, k * 22f);
                yield return null;
            }
            Destroy(beacon);
            Sfx.Play(Sfx.Fanfare, 0.55f, 0f);
            yield return Wait(1.6f, () => { SpaceDrift(camHome, 22f); Breathe(shell, PlanetRadius * 1.13f); });

            // ---- a bubble man floats in from the dark, right up to the camera, and says hello
            var man = BubbleMan(out var waveArm);
            Vector3 manFrom = space.position + new Vector3(60f, -12f, 30f), manTo = space.position + new Vector3(6.2f, -2.5f, -8f);
            Sfx.Play(Sfx.Whoosh, 0.4f, 0f);
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 3.4f), 3f);
                man.position = Vector3.Lerp(manFrom, manTo, k) + Vector3.up * Mathf.Sin(t * 2.2f) * 0.2f;
                man.rotation = Quaternion.LookRotation(ToCamera(man)) * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.7f) * 4f - 14f * (1f - k));
                waveArm.localRotation = Quaternion.Euler(0f, 0f, -70f * (1f - k));
                SpaceDrift(camHome, 22f);
                Breathe(shell, PlanetRadius * 1.13f);
                yield return null;
            }
            float wave = 0f;
            System.Action alive = () =>
            {
                wave += Time.deltaTime;
                man.position = manTo + Vector3.up * Mathf.Sin(Time.time * 2.2f) * 0.2f;
                man.rotation = Quaternion.LookRotation(ToCamera(man)) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.7f) * 4f);
                waveArm.localRotation = Quaternion.Euler(0f, 0f, 20f * Mathf.Clamp01(wave * 3f) + Mathf.Sin(wave * 9f) * 24f * Mathf.Clamp01(wave * 2f));
                float wob = Mathf.Sin(Time.time * 4f) * 0.025f;
                man.localScale = new Vector3(1f + wob, 1f - wob, 1f);
                SpaceDrift(camHome, 22f);
                Breathe(shell, PlanetRadius * 1.13f);
                PlaceSpeech(man);
            };
            yield return Wait(0.6f, alive);
            // "Bonjour !" in a speech bubble that blows up beside his head... and pops once it is said
            speechText.text = "Bonjour !";
            Sfx.Play(Sfx.Pop, 0.5f, 0.35f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                float k = t / 0.4f;
                speech.localScale = Vector3.one * (k < 0.7f ? Mathf.Lerp(0f, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f));
                alive();
                yield return null;
            }
            speech.localScale = Vector3.one;
            yield return Wait(3.6f, alive);
            Sfx.Play(Sfx.Pop, 0.6f, 0.3f);
            for (float t = 0f; t < 0.12f; t += Time.deltaTime) { speech.localScale = Vector3.one * (1f + t * 2.5f); alive(); yield return null; }
            speech.gameObject.SetActive(false);
            yield return Wait(1.8f, alive);
            for (float t = 0f; t < 1.8f; t += Time.deltaTime) { alive(); black.color = new Color(0f, 0f, 0f, t / 1.8f); yield return null; }
            black.color = Color.black;

            d.endingSeen = true;
            Game.I.Save();
            gameCamera.enabled = true;                       // under the black: the space set goes, the game camera is back
            if (space) Destroy(space.gameObject);
            yield return Wait(1.2f, null);
            yield return Credits();
            // the mission report: free play (straight back into the saved game) or the title screen
            int choice = -1;
            MissionReport.Show(canvas.transform, free => choice = free ? 1 : 0);
            UI.MenuOpen = true;
            UI.UpdateCursor();
            while (choice < 0) yield return null;
            Sfx.Play(Sfx.Whoosh, 0.5f, 0f);
            Cleanup();
            UI.UpdateCursor();
            if (choice == 1) { TitleScreen.AutoStart = true; FreePlayJustStarted = true; }
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        Vector3 ToCamera(Transform t) => (spaceCam.transform.position - t.position).normalized;

        /// Keeps the speech bubble over the bubble man's head.
        void PlaceSpeech(Transform man)
        {
            Vector3 sp = spaceCam.WorldToScreenPoint(man.TransformPoint(new Vector3(0f, 6.35f, 0f)));
            if (sp.z <= 0f) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform, sp, null, out var local))
                speech.anchoredPosition = local;
        }

        /// Scrolling end credits over black; Space / Enter / Escape / click speeds them up.
        IEnumerator Credits()
        {
            string H(string x) => $"<size=26><color=#{UI.Hex(UI.Gold)}><b>{x}</b></color></size>";
            string text =
                $"<size=110><color=#{UI.Hex(UI.Orange)}><b>MARS BLOOM</b></color></size>\n\n\n" +
                $"{H("Conception & direction")}\nToi\n\n" +
                $"{H("Programmation & intégration")}\nCréé avec l'aide de Claude (Anthropic)\n\n" +
                $"{H("Modèles 3D")}\nMachines, vaisseau, rovers, épaves et arbres à bulles modelés en code\nRoches et plantes : scans Poly Haven (CC0)\nArtefacts : Stable Fast 3D via ComfyUI · Powered by Stability AI\n\n" +
                $"{H("Moteur")}\nUnity {Application.unityVersion} · Universal Render Pipeline · glTFast\n\n" +
                $"{H("Sons")}\nSynthétisés en temps réel par le jeu\n\n" +
                $"{H("L'homme bulle")}\nLui-même\n\n\n\n" +
                "<i>Mars respire. Elle fait même des bulles.</i>\n\n\n\n\n" +
                "Merci d'avoir joué.";
            var roll = UI.Label(canvas.transform, text, 30, UI.Text, TextAnchor.UpperCenter);
            var r = roll.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
            r.pivot = new Vector2(0.5f, 1f);
            r.sizeDelta = new Vector2(1400f, 10f);
            Canvas.ForceUpdateCanvases();
            float height = roll.preferredHeight;
            float y = -20f, end = 1080f + height + 40f;
            while (y < end)
            {
                bool fast = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.Return) || Input.GetMouseButton(0);
                if (Input.GetKeyDown(KeyCode.Escape)) break;
                y += Time.deltaTime * (fast ? 520f : 70f);
                r.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            yield return Wait(0.6f, null);
        }

        void Drift(Quaternion look, Vector3 eye)
        {
            float t = Time.time;
            cam.SetPositionAndRotation(eye + Vector3.up * Mathf.Sin(t * 1.3f) * 0.008f,
                look * Quaternion.Euler(Mathf.Sin(t * 0.7f) * 0.6f, Mathf.Sin(t * 0.5f) * 0.8f, 0f));
        }

        /// The orbit camera: a slow pull back (by `back` metres) and the faintest sway.
        void SpaceDrift(Vector3 home, float back)
        {
            float t = Time.time;
            spaceCam.transform.SetPositionAndRotation(home + new Vector3(Mathf.Sin(t * 0.21f) * 0.6f, Mathf.Sin(t * 0.17f) * 0.4f, -back),
                Quaternion.LookRotation(planetCenter + new Vector3(10f, 0f, 0f) - (home + new Vector3(0f, 0f, -back))));
            if (planet) planet.Rotate(0f, 1.2f * Time.deltaTime, 0f, Space.Self);
            // the game's sun shines from where the planet is lit, so the bubbles' highlights agree with it (set after
            // the day cycle has turned it this frame: coroutines resume after Update)
            if (sun)
            {
                sun.transform.rotation = Quaternion.LookRotation(-((Vector3)SpaceLight).normalized);
                sun.intensity = 0.55f;          // a soft glint on the films, not a blinding blob
            }
        }

        static void Breathe(Transform shell, float r)
        {
            float wob = Mathf.Sin(Time.time * 1.6f) * 0.006f;
            shell.localScale = new Vector3(r * (1f + wob), r * (1f - wob), r);
        }

        // ----------------------------------------------------------- space

        /// Mars from orbit, far below the map: the title screen's planet (same shader, atmosphere, star field),
        /// seen from its own camera, which takes over when the breath bubble has floated away.
        void BuildSpace()
        {
            space = new GameObject("EndingSpace").transform;
            space.position = SpaceOrigin;
            var camGo = new GameObject("EndingCamera");
            camGo.transform.SetParent(space, false);
            spaceCam = camGo.AddComponent<Camera>();
            spaceCam.clearFlags = CameraClearFlags.SolidColor;
            spaceCam.backgroundColor = new Color(0.004f, 0.005f, 0.012f);
            spaceCam.fieldOfView = 45f;
            spaceCam.nearClipPlane = 0.3f;
            spaceCam.farClipPlane = 3000f;
            spaceCam.allowHDR = true;
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(spaceCam);
            data.renderPostProcessing = true;
            data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            spaceCam.enabled = false;

            planetCenter = space.position + new Vector3(0f, 0f, 150f);
            var tilt = new GameObject("PlanetTilt").transform;
            tilt.SetParent(space, false);
            tilt.position = planetCenter;
            tilt.rotation = Quaternion.Euler(0f, 0f, -20f);
            var sphere = planetSphere = TitleScreen.SphereMesh(128, 64);
            Vector4 light = SpaceLight;
            sun = RenderSettings.sun;
            if (!sun) foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Exclude)) if (l.type == LightType.Directional) { sun = l; break; }
            planetMat = new Material(Shader.Find("MarsBloom/MenuPlanet") ?? Shader.Find("Universal Render Pipeline/Unlit"));
            planetMat.SetTexture("_MainTex", TitleScreen.MarsTexture());
            planetMat.SetVector("_LightDir", light);
            planetMat.SetColor("_RimColor", MarsRim);
            planet = Art.MeshObject("Mars", tilt, sphere, planetMat, Vector3.zero, Vector3.one * PlanetRadius).transform;
            planet.localRotation = Quaternion.Euler(0f, 140f, 0f);
            var atmoShader = Shader.Find("MarsBloom/MenuAtmosphere");
            if (atmoShader)
            {
                var atmo = new Material(atmoShader);
                atmo.SetVector("_LightDir", light);
                atmo.SetVector("_Center", planetCenter);
                atmo.SetFloat("_PlanetRadius", PlanetRadius);
                atmo.SetFloat("_ShellRadius", PlanetRadius * 1.11f);
                Art.MeshObject("Atmosphere", tilt, sphere, atmo, Vector3.zero, Vector3.one * PlanetRadius * 1.11f);
            }

            // the star field
            var stars = Art.Particles("Stars", space, Vector3.zero, Color.white, 0f, 1f, 0f, 1f, 0f);
            var main = stars.main;
            main.maxParticles = 3000;
            main.startLifetime = 1e6f;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;     // (kept simulating: still, but its bounds stay right)
            var col = stars.colorOverLifetime; col.enabled = false;
            var sz = stars.sizeOverLifetime; sz.enabled = false;
            var rnd = new System.Random(7);
            float R() => (float)rnd.NextDouble();
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < 2200; i++)
            {
                var v = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f);
                if (v.sqrMagnitude < 0.01f || v.sqrMagnitude > 1f || v.normalized.z < -0.2f) continue;
                ep.position = space.position + v.normalized * 1200f;
                float bright = Mathf.Pow(R(), 6f);
                ep.startSize = 1.6f + bright * 8f;
                float tint = R();
                Color c = tint < 0.15f ? new Color(0.7f, 0.8f, 1f) : tint > 0.9f ? new Color(1f, 0.85f, 0.65f) : Color.white;
                c *= 0.55f + 0.45f * R() + bright * 2.5f;
                c.a = 1f;
                ep.startColor = c;
                stars.Emit(ep, 1);
            }
            Art.SetLayer(space.gameObject, 0);
        }

        /// A soap bubble (the bubble film shader) with its own tint.
        static Transform BubbleSphere(string name, Transform parent, Vector3 pos, float diameter, Color tint)
        {
            var go = Art.Prim(PrimitiveType.Sphere, name, parent, Art.A.bubbleMaterial, Vector3.zero, Vector3.one * diameter);
            go.transform.position = pos;
            Art.NoShadows(go);
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_Tint", tint);
            go.GetComponent<MeshRenderer>().SetPropertyBlock(mpb);
            return go.transform;
        }

        /// The bubble man: a round body and a big round head of soap film, arms and legs of smaller bubbles, two
        /// dark eyes, a smile of beads, pink cheeks; the right arm hangs from a shoulder that waves.
        Transform BubbleMan(out Transform waveArm)
        {
            var root = new GameObject("BubbleMan").transform;
            root.SetParent(space, true);
            Color skin = new Color(0.78f, 0.95f, 1f);
            Transform B(Transform p, Vector3 at, Vector3 size, Color c)
            {
                var t = BubbleSphere("Bubble", p, Vector3.zero, 1f, c);
                t.localPosition = at;
                t.localScale = size;
                return t;
            }
            B(root, new Vector3(0f, 2.6f, 0f), new Vector3(2.1f, 2.6f, 1.9f), skin);                   // body
            B(root, new Vector3(0f, 4.75f, 0f), Vector3.one * 1.9f, skin);                              // head
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 2; k++) B(root, new Vector3(s * 0.55f, 1.15f - k * 0.62f, 0f), Vector3.one * (0.78f - k * 0.08f), skin);   // legs
                B(root, new Vector3(s * 0.62f, 0.2f, 0.18f), new Vector3(0.7f, 0.42f, 0.9f), skin);      // feet
            }
            // the left arm hangs, the right one waves
            for (int k = 0; k < 3; k++) B(root, new Vector3(-1.25f - k * 0.22f, 3.35f - k * 0.55f, 0f), Vector3.one * (0.62f - k * 0.05f), skin);
            B(root, new Vector3(-1.85f, 1.75f, 0.05f), Vector3.one * 0.6f, skin);
            waveArm = new GameObject("Shoulder").transform;
            waveArm.SetParent(root, false);
            waveArm.localPosition = new Vector3(1.05f, 3.45f, 0f);
            for (int k = 0; k < 3; k++) B(waveArm, new Vector3(0.35f + k * 0.3f, 0.3f + k * 0.42f, 0f), Vector3.one * (0.62f - k * 0.05f), skin);
            B(waveArm, new Vector3(1.32f, 1.62f, 0f), Vector3.one * 0.66f, skin);                       // the waving hand
            // eyes and smile: the only opaque bits, facing the camera (local +Z)
            var ink = Art.Lit(new Color(0.06f, 0.07f, 0.1f), 0.9f, 0.2f);
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = Art.Prim(PrimitiveType.Sphere, "Eye", root, ink, new Vector3(s * 0.35f, 5.0f, 0.83f), new Vector3(0.32f, 0.44f, 0.14f));
                Art.NoShadows(eye);
                var glint = Art.Prim(PrimitiveType.Sphere, "Glint", root, Art.Emissive(Color.white, new Color(2f, 2f, 2f)), new Vector3(s * 0.35f + 0.06f, 5.1f, 0.9f), Vector3.one * 0.09f);
                Art.NoShadows(glint);
            }
            // a wide smile of beads that touch: one line
            for (int k = 0; k < 9; k++)
            {
                float x = -0.44f + k * 0.11f;
                var bead = Art.Prim(PrimitiveType.Sphere, "Smile", root, ink, new Vector3(x, 4.4f + 0.95f * x * x, 0.88f - x * x * 0.3f), Vector3.one * 0.14f);
                Art.NoShadows(bead);
            }
            return root;
        }

        void Cleanup()
        {
            UI.MenuOpen = false;
            UI.Cinematic = false;
            Running = false;
            if (canvas) Destroy(canvas.gameObject);
            Destroy(gameObject);
        }

        void OnDestroy() => Running = false;

        // ---------------------------------------------------------- overlay

        void BuildOverlay()
        {
            canvas = HUD.CreateCanvas("Ending", 35);
            var root = canvas.transform;

            visor = UI.Rect("Visor", root).gameObject.AddComponent<RawImage>();
            visor.texture = VisorTexture();
            visor.raycastTarget = false;
            visor.rectTransform.anchorMin = Vector2.zero; visor.rectTransform.anchorMax = Vector2.one;
            visor.rectTransform.offsetMin = new Vector2(-60f, -60f); visor.rectTransform.offsetMax = new Vector2(60f, 60f);

            hud = UI.Label(root, "", 26, new Color(0.55f, 1f, 0.65f), TextAnchor.UpperLeft, FontStyle.Bold);
            // stretched between 10 % and 95 % of the width: never cut off in a narrow window
            hud.rectTransform.anchorMin = new Vector2(0.1f, 1f); hud.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            hud.rectTransform.pivot = new Vector2(0f, 1f);
            hud.rectTransform.anchoredPosition = new Vector2(0f, -190f);
            hud.rectTransform.sizeDelta = new Vector2(0f, 160f);

            fog = UI.Panel(root, "Fog", Color.clear); fog.sprite = null; fog.rectTransform.Stretch(); fog.raycastTarget = false;

            // the bubble man's speech bubble: a real bubble, an oval with a blue rim, its tail two little round bubbles
            // going down to his head
            Color balloon = new Color(0.94f, 0.98f, 1f, 0.94f);
            var oval = UI.Panel(root, "Speech", balloon);
            oval.sprite = Disc;
            oval.type = Image.Type.Simple;
            speech = oval.rectTransform;
            speech.anchorMin = speech.anchorMax = new Vector2(0.5f, 0.5f);
            speech.pivot = new Vector2(0.5f, 0f);              // centred over his head
            speech.sizeDelta = new Vector2(360f, 132f);
            var rim = speech.gameObject.AddComponent<Outline>();
            rim.effectColor = new Color(0.5f, 0.78f, 1f, 0.9f);
            rim.effectDistance = new Vector2(3f, -3f);
            for (int i = 0; i < 2; i++)
            {
                var dot = UI.Panel(speech, "Tail", balloon);
                dot.sprite = Disc;
                dot.type = Image.Type.Simple;
                var dr = dot.rectTransform;
                dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0f);
                dr.sizeDelta = Vector2.one * (i == 0 ? 32f : 19f);
                dr.anchoredPosition = i == 0 ? new Vector2(14f, -10f) : new Vector2(-2f, -36f);
                var dotRim = dot.gameObject.AddComponent<Outline>();
                dotRim.effectColor = rim.effectColor;
                dotRim.effectDistance = new Vector2(2f, -2f);
            }
            speechText = UI.Label(speech, "", 46, new Color(0.1f, 0.16f, 0.32f), TextAnchor.MiddleCenter, FontStyle.Bold, false);
            speechText.rectTransform.Stretch();
            speech.localScale = Vector3.zero;

            black = UI.Panel(root, "Black", Color.clear); black.sprite = null; black.rectTransform.Stretch(); black.raycastTarget = false;
        }

        static Sprite disc;
        /// A smooth-edged white disc (the speech bubble and its tail).
        static Sprite Disc
        {
            get
            {
                if (disc) return disc;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f).magnitude;
                        px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(n * 0.5f - 1f - d));
                    }
                tex.SetPixels(px);
                tex.Apply();
                disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return disc;
            }
        }

        static IEnumerator Type(Text t, string s, float perChar)
        {
            t.color = Color.white;
            // rich-text tags are revealed whole so they never show half-typed
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<') { int j = s.IndexOf('>', i); sb.Append(s, i, j - i + 1); i = j; continue; }
                sb.Append(s[i]);
                t.text = sb.ToString() + (CountOpen(sb) ? "</b></color>" : "");
                if (s[i] != ' ' && s[i] != '\n') Sfx.Play(Sfx.Click, 0.12f, 0.2f);
                yield return new WaitForSeconds(perChar);
            }
            t.text = s;
        }

        static bool CountOpen(System.Text.StringBuilder sb)
        {
            var s = sb.ToString();
            return s.LastIndexOf("<color") > s.LastIndexOf("</color>");
        }

        static IEnumerator Wait(float time, System.Action each)
        {
            for (float t = 0f; t < time; t += Time.deltaTime) { each?.Invoke(); yield return null; }
        }

        static IEnumerator FadeImage(Image img, Color c, float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime) { img.color = new Color(c.r, c.g, c.b, Mathf.Lerp(from, to, t / time)); yield return null; }
            img.color = new Color(c.r, c.g, c.b, to);
        }

        /// Helmet visor seen from inside: dark padded rim, faint blue glass tint, a reflection streak.
        static Texture2D VisorTexture()
        {
            const int W = 480, H = 270;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                    float e = Mathf.Pow(Mathf.Pow(Mathf.Abs(u) * 1.02f, 3f) + Mathf.Pow(Mathf.Abs(v) * 1.08f, 3f), 1f / 3f);
                    // (Mathf.SmoothStep(a, b, t) blends from a to b: it is not an edge, and made the whole glass 88 % dark)
                    float re = Mathf.InverseLerp(0.88f, 1.0f, e), rim = re * re * (3f - 2f * re);
                    Color glass = new Color(0.55f, 0.75f, 1f, 0.07f);
                    float streak = Mathf.Exp(-Mathf.Pow((u + v * 0.6f + 0.55f) * 9f, 2f)) * Mathf.Clamp01(1f - e) * 0.13f;
                    Color c = Color.Lerp(glass, new Color(0.08f, 0.09f, 0.11f, 0.97f), rim);
                    c += new Color(1f, 1f, 1f, 0f) * streak;
                    c.a = Mathf.Clamp01(c.a + streak);
                    px[y * W + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
