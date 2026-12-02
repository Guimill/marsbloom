using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Victory cinematic: the astronaut reads a breathable atmosphere on the visor and takes the helmet off; a man
    /// made of one blown soap bubble floats down out of the sky, lands in front of them and waves hello. A long breath
    /// of Mars' air, breathed out in a soap bubble that drifts up into the sky (he waves it goodbye)... and from orbit,
    /// Mars is wrapped in one giant bubble that swells out of the base until it holds the whole planet.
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
        Text hud;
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

        // the bubble man: where he lands, which way he faces, his arrival, his waves, how far he leans back to look up
        Transform man, waveArm;
        Vector3 manGround;
        Quaternion manFace;
        float manT0 = -1f, waveT0 = -1f, waveEnd = -1f, manLookUp;
        const float ManDrop = 3.4f;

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
            // the bubble man waits high in the sky, out of sight, 3.6 m in front of us
            Vector3 flat = new Vector3(dir.x, 0f, dir.z).normalized;
            manGround = b.Ground(spot.x + flat.x * 3.6f, spot.z + flat.z * 3.6f);
            manFace = Quaternion.LookRotation(-flat, Vector3.up);
            man = BuildBubbleMan(out waveArm);
            ManTick();

            yield return FadeImage(black, Color.black, 1f, 0f, 1.6f);

            // ---- the visor reads the air
            yield return Type(hud, (L.En ? "ATMOSPHERIC ANALYSIS…\n" : "ANALYSE ATMOSPHÉRIQUE…\n") +
                (L.En ? $"O₂ {Game.I.Pct(d.o2):0.0} %   N₂ {Game.I.Pct(d.n2):0.0} %   {Game.I.TemperatureC:0} °C   humidity {Game.I.Humidity:0} %\n" : $"O₂ {Game.I.Pct(d.o2):0.0} %   N₂ {Game.I.Pct(d.n2):0.0} %   {Game.I.TemperatureC:0} °C   humidité {Game.I.Humidity:0} %\n") +
                (L.En ? "<color=#7CFF8A><b>BREATHABLE AIR</b></color>" : "<color=#7CFF8A><b>AIR RESPIRABLE</b></color>"), 0.035f);
            yield return Wait(1.4f, () => Drift(look, eye));

            // ---- latches, pressure hiss, helmet off... and someone floats down out of the sky
            manT0 = Time.time;
            Sfx.Play(Sfx.Click, 0.8f, 0f);
            yield return Wait(0.25f, () => { Drift(look, eye); ManTick(); });
            Sfx.Play(Sfx.Click, 0.8f, 0f);
            Sfx.Play(Sfx.Hiss, 0.7f, 0f);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                fog.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Sin(Mathf.Clamp01(t / 1.1f) * Mathf.PI));
                hud.color = new Color(1f, 1f, 1f, Random.value < 0.5f ? 1f - t : 0.2f);
                Drift(look, eye);
                ManTick();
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
                ManTick();
                yield return null;
            }
            visor.enabled = false;
            fog.color = Color.clear;

            // ---- eyes on him: he lands softly in front of us, and waves hello
            Quaternion lookMan = Quaternion.LookRotation(manGround + Vector3.up * 1.0f - eye);
            Quaternion from = cam.rotation;
            for (float t = 0f; t < 1.3f; t += Time.deltaTime)
            {
                cam.SetPositionAndRotation(eye, Quaternion.Slerp(from, lookMan, Mathf.SmoothStep(0f, 1f, t / 1.3f)));
                ManTick();
                yield return null;
            }
            while (Time.time < manT0 + ManDrop + 0.5f) { Drift(lookMan, eye); ManTick(); yield return null; }
            waveT0 = Time.time;
            Sfx.Play(Sfx.Pop, 0.35f, 0.4f);
            yield return Wait(2.9f, () => { Drift(lookMan, eye); ManTick(); });
            waveEnd = Time.time;
            yield return Wait(0.9f, () => { Drift(lookMan, eye); ManTick(); });

            // ---- a long breath of Martian air...
            Sfx.Play(Sfx.Inhale, 1f, 0f);
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.4f);
                cam.SetPositionAndRotation(eye + Vector3.up * 0.07f * k, lookMan * Quaternion.Euler(-4f * k, 0f, 0f));
                gameCamera.fieldOfView = Mathf.Lerp(70f, 64f, k);
                ManTick();
                yield return null;
            }
            yield return Wait(0.5f, ManTick);

            // ---- ...breathed out in a soap bubble, which swells in front of the face, lets go and drifts up; he looks
            // up at it with us and waves it goodbye
            Sfx.Play(Sfx.Exhale, 0.9f, 0f);
            Quaternion held = cam.rotation;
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
                cam.SetPositionAndRotation(eye + Vector3.up * 0.07f * (1f - k), held);
                gameCamera.fieldOfView = Mathf.Lerp(64f, 66f, k);
                ManTick();
                yield return null;
            }
            Sfx.Play(Sfx.Pop, 0.25f, 0.2f);
            Vector3 drift = cam.forward * 0.35f + Vector3.up * 0.9f;
            from = cam.rotation;
            waveT0 = Time.time;
            waveEnd = -1f;
            for (float t = 0f; t < 3.4f; t += Time.deltaTime)
            {
                breath.position += drift * Time.deltaTime * (0.6f + t);
                float wob = Mathf.Sin(t * 7f) * 0.05f;
                breath.localScale = new Vector3(0.17f * (1f + wob), 0.17f * (1f - wob), 0.17f);
                manLookUp = 16f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.6f));
                // the eyes follow it up into the sky
                var toBubble = Quaternion.LookRotation(breath.position - cam.position);
                cam.rotation = Quaternion.Slerp(from, toBubble, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 2.2f)));
                if (t > 2.4f) black.color = new Color(1f, 1f, 1f, Mathf.InverseLerp(2.4f, 3.4f, t));
                ManTick();
                yield return null;
            }
            black.color = Color.white;
            Destroy(breath.gameObject);
            Destroy(man.gameObject);
            man = null;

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
            shellMat.SetFloat("_Specular", 0.45f);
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
            // a last look at the planet in its bubble, drawing slowly away
            for (float t = 0f; t < 4.5f; t += Time.deltaTime) { SpaceDrift(camHome, 22f + t * 3f); Breathe(shell, PlanetRadius * 1.13f); yield return null; }
            for (float t = 0f; t < 1.8f; t += Time.deltaTime)
            {
                SpaceDrift(camHome, 35.5f + t * 3f);
                Breathe(shell, PlanetRadius * 1.13f);
                black.color = new Color(0f, 0f, 0f, t / 1.8f);
                yield return null;
            }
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

        /// Scrolling end credits over black; Space / Enter / Escape / click speeds them up.
        IEnumerator Credits()
        {
            string H(string x) => $"<size=26><color=#{UI.Hex(UI.Gold)}><b>{x}</b></color></size>";
            string text =
                $"<size=110><color=#{UI.Hex(UI.Orange)}><b>MARS BLOOM</b></color></size>\n\n\n" +
                (L.En ? $"{H("Design & direction")}\nYou\n\n" : $"{H("Conception & direction")}\nToi\n\n") +
                (L.En ? $"{H("Programming & integration")}\nMade with the help of Claude (Anthropic)\n\n" : $"{H("Programmation & intégration")}\nCréé avec l'aide de Claude (Anthropic)\n\n") +
                (L.En ? $"{H("3D models")}\nMachines, lander, rovers, wrecks, plants and bubble trees modelled in code\nRocks: Poly Haven scans (CC0)\nArtefacts: Stable Fast 3D via ComfyUI · Powered by Stability AI\n\n" : $"{H("Modèles 3D")}\nMachines, vaisseau, rovers, épaves, plantes et arbres à bulles modelés en code\nRoches : scans Poly Haven (CC0)\nArtefacts : Stable Fast 3D via ComfyUI · Powered by Stability AI\n\n") +
                (L.En ? $"{H("Engine")}\nUnity {Application.unityVersion} · Universal Render Pipeline · glTFast\n\n" : $"{H("Moteur")}\nUnity {Application.unityVersion} · Universal Render Pipeline · glTFast\n\n") +
                (L.En ? $"{H("Sounds")}\nSynthesised in real time by the game\n\n" : $"{H("Sons")}\nSynthétisés en temps réel par le jeu\n\n") +
                (L.En ? $"{H("The bubble man")}\nHimself\n\n\n\n" : $"{H("L'homme bulle")}\nLui-même\n\n\n\n") +
                (L.En ? "<i>Mars breathes. It even blows bubbles.</i>\n\n\n\n\n" : "<i>Mars respire. Elle fait même des bulles.</i>\n\n\n\n\n") +
                (L.En ? "Thanks for playing." : "Merci d'avoir joué.");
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
                Quaternion.LookRotation(planetCenter + new Vector3(4f, 0f, 0f) - (home + new Vector3(0f, 0f, -back))));
            if (planet) planet.Rotate(0f, 1.2f * Time.deltaTime, 0f, Space.Self);
            // the game's sun shines from where the planet is lit, so the bubble's highlight agrees with it (set after
            // the day cycle has turned it this frame: coroutines resume after Update)
            if (sun)
            {
                sun.transform.rotation = Quaternion.LookRotation(-((Vector3)SpaceLight).normalized);
                sun.intensity = 0.55f;          // a soft glint on the film, not a blinding blob
            }
        }

        static void Breathe(Transform shell, float r)
        {
            float wob = Mathf.Sin(Time.time * 1.6f) * 0.006f;
            shell.localScale = new Vector3(r * (1f + wob), r * (1f - wob), r);
        }

        // ----------------------------------------------------------- the bubble man

        /// Floating down, the landing, breathing, the waves; leaning back to look up at the breath bubble.
        void ManTick()
        {
            if (!man) return;
            float now = Time.time;
            float a = manT0 < 0f ? 0f : Mathf.Clamp01((now - manT0) / ManDrop);
            float ease = 1f - (1f - a) * (1f - a) * (1f - a);
            float height = Mathf.Lerp(9f, 0f, ease);
            float sway = (1f - a) * Mathf.Sin(now * 1.7f) * 0.3f;
            // a soft squash when he touches down, then he breathes
            float land = manT0 < 0f || a < 1f ? 0f : Mathf.Clamp01((now - manT0 - ManDrop) / 0.7f);
            float squash = Mathf.Sin(land * Mathf.PI) * 0.07f * (1f - land * 0.5f);
            float breathe = Mathf.Sin(now * 2.1f) * 0.012f;
            man.position = manGround + Vector3.up * height + manFace * Vector3.right * sway;
            man.rotation = manFace * Quaternion.Euler(-manLookUp, Mathf.Sin(now * 0.9f) * 4f, Mathf.Sin(now * 1.3f) * 2f + sway * 8f);
            man.localScale = new Vector3(1f + squash * 0.6f + breathe, 1f - squash - breathe, 1f + squash * 0.6f + breathe);
            // the wave: the right arm swings up, waves, and comes back down
            float w = 0f;
            if (waveT0 >= 0f)
            {
                float wt = now - waveT0;
                float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(wt / 0.45f));
                if (waveEnd >= 0f) up *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((now - waveEnd) / 0.6f));
                w = up * (142f + Mathf.Sin(wt * 8.5f) * 22f);
            }
            waveArm.localRotation = Quaternion.Euler(0f, 0f, 8f + w);
        }

        /// The bubble man, blown in one piece like a soap bubble: a soft column of a body with no neck (wider at the hips,
        /// rounded on top), stubby legs on round feet, stubby arms ending in round hands; a blue film with a white
        /// outline. The right arm is its own piece, hinged at the shoulder, to wave; the left hand holds a little v1
        /// bubble wand (the launcher every colonist started with). A cartoon face on the front of the body: two big
        /// eyes looking at us, raised eyebrows, a wide smile. Origin between the feet, facing +Z.
        Transform BuildBubbleMan(out Transform arm)
        {
            var root = new GameObject("BubbleMan").transform;
            var film = new Material(Art.A.bubbleMaterial) { name = "BubbleManFilm" };
            film.SetColor("_Tint", new Color(0.92f, 0.97f, 1f));
            film.SetColor("_FillColor", new Color(0.42f, 0.6f, 1f, 0.3f));
            film.SetFloat("_RimWhite", 0.72f);
            film.SetFloat("_Specular", 0.55f);
            film.SetFloat("_BandScale", 0.9f);
            film.SetFloat("_BandSpeed", 0.1f);

            // the body: two soft volumes melted into one column, the top leaning a touch forward
            Vector3 uc = new Vector3(0f, 1.3f, 0.03f), ur = new Vector3(0.27f, 0.42f, 0.22f);
            var s = new Sdf(0.012f);
            s.Ellipsoid(film, new Vector3(0f, 0.74f, 0f), new Vector3(0.33f, 0.42f, 0.25f));
            s.Ellipsoid(film, uc, ur, new Vector3(-3f, 0f, 0f), 0.2f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                s.Rod(film, new Vector3(sd * 0.13f, 0.42f, 0f), new Vector3(sd * 0.14f, 0.13f, 0.02f), 0.115f, 0.1f, 0.12f);
                s.Ellipsoid(film, new Vector3(sd * 0.14f, 0.07f, 0.06f), new Vector3(0.11f, 0.07f, 0.14f), default, 0.06f);
            }
            // the left arm, stubby, its round hand holding the wand
            s.Rod(film, new Vector3(-0.27f, 1.07f, 0f), new Vector3(-0.43f, 0.84f, 0.08f), 0.088f, 0.078f, 0.09f);
            s.Ball(film, new Vector3(-0.455f, 0.78f, 0.1f), 0.078f, 0.04f);
            s.Build("Sdf_BubbleMan", root, "ending_bubbleman2");

            // the waving arm, hinged at the shoulder (its shoulder melts into the body's when it hangs)
            arm = new GameObject("RightShoulder").transform;
            arm.SetParent(root, false);
            arm.localPosition = new Vector3(0.27f, 1.07f, 0f);
            var a = new Sdf(0.01f);
            a.Ball(film, Vector3.zero, 0.088f);
            a.Rod(film, Vector3.zero, new Vector3(0.15f, -0.23f, 0.06f), 0.088f, 0.078f, 0.05f);
            a.Ball(film, new Vector3(0.175f, -0.29f, 0.08f), 0.08f, 0.04f);
            a.Build("Sdf_BubbleManArm", arm, "ending_bubbleman2_arm");

            // the little v1 wand in the left hand: white stick, orange grip, bronze ring with its film
            var wand = new GameObject("Wand").transform;
            wand.SetParent(root, false);
            wand.localPosition = new Vector3(-0.455f, 0.78f, 0.1f);
            wand.localRotation = Quaternion.Euler(8f, 0f, 22f);
            var w = new Sdf(0.004f);
            w.Rod(Toy.White, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.2f, 0f), 0.011f, 0.01f);
            w.Rod(Toy.Orange, new Vector3(0f, -0.11f, 0f), new Vector3(0f, -0.02f, 0f), 0.016f, 0.016f, 0.004f);
            w.Ball(Toy.Orange, new Vector3(0f, -0.115f, 0f), 0.017f, 0.004f);
            w.Torus(Toy.Bronze, new Vector3(0f, 0.27f, 0f), 0.065f, 0.009f, new Vector3(90f, 0f, 0f), 0.004f);
            w.Build("Sdf_BubbleManWand", wand, "ending_bubbleman2_wand");
            var wf = Art.MeshObject("WandFilm", wand, SoapFilm.Sphere, SoapFilm.Tinted(new Color(0.9f, 0.96f, 1f)), new Vector3(0f, 0.27f, 0f), new Vector3(0.06f, 0.06f, 0.004f));
            Art.NoShadows(wf);

            // the face, on the front of the body
            Vector3 OnBody(float x, float y, float lift)
            {
                float u = x / ur.x, v = (y - uc.y) / ur.y;
                return new Vector3(x, y, uc.z + ur.z * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u - v * v)) + lift);
            }
            var ink = Toy.Matte(new Color(0.07f, 0.08f, 0.14f), 0.85f);
            var white = Toy.Matte(new Color(0.97f, 0.98f, 1f), 0.8f);
            var glint = Toy.Glow(Color.white, 2f);
            var f = new Sdf(0.004f);
            for (int sd = -1; sd <= 1; sd += 2)
            {
                Vector3 e = OnBody(sd * 0.085f, 1.47f, -0.004f);
                var turn = new Vector3(0f, sd * 18f, 0f);
                f.Ellipsoid(white, e, new Vector3(0.052f, 0.07f, 0.022f), turn);
                f.Ellipsoid(ink, e + new Vector3(-sd * 0.012f, -0.008f, 0.016f), new Vector3(0.026f, 0.034f, 0.012f), turn);
                f.Ball(glint, e + new Vector3(-sd * 0.012f + 0.009f, 0.004f, 0.026f), 0.008f);
                f.Path(ink, new[] { OnBody(sd * 0.045f, 1.565f, 0.003f), OnBody(sd * 0.087f, 1.585f, 0.003f), OnBody(sd * 0.126f, 1.57f, 0.003f) }, 0.007f, 0.006f);
            }
            var smile = new System.Collections.Generic.List<Vector3>();
            for (int k = 0; k <= 8; k++)
            {
                float x = -0.1f + k * 0.025f;
                smile.Add(OnBody(x, 1.335f + 2.3f * x * x, 0.002f));
            }
            f.Path(ink, smile, 0.0095f, 0.0095f);
            f.Build("Sdf_BubbleManFace", root, "ending_bubbleman2_face");

            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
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
            black = UI.Panel(root, "Black", Color.clear); black.sprite = null; black.rectTransform.Stretch(); black.raycastTarget = false;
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
