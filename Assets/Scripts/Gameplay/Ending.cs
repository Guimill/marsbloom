using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Victory cinematic: the astronaut reads a breathable atmosphere on the visor, takes the helmet off,
    /// breathes Mars' air for the first time, closes their eyes... and opens them on an army of little
    /// green men in spacesuits aiming laser rifles at them.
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

        Transform cam, head;
        PlayerMotor motor;
        CameraFx camFx;
        float baseFov;
        Canvas canvas;
        RawImage visor;
        Image fog, black, lidTop, lidBottom;
        Text hud, subtitle;
        readonly List<AlienTrooper> troopers = new List<AlienTrooper>();
        Transform army;

        void Start() => StartCoroutine(Run());

        IEnumerator Run()
        {
            UI.Cinematic = true;
            UI.CheatOpen = false;
            UI.UpdateCursor();
            motor = FindAnyObjectByType<PlayerMotor>();
            var camera = Settings.GameCamera ? Settings.GameCamera : Camera.main;
            cam = camera.transform;
            head = cam.parent;
            baseFov = camera.fieldOfView;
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
            camera.fieldOfView = 70f;

            yield return FadeImage(black, 1f, 0f, 1.6f);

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

            // ---- a long breath of Martian air
            Sfx.Play(Sfx.Inhale, 1f, 0f);
            for (float t = 0f; t < 2.4f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.4f);
                cam.SetPositionAndRotation(eye + Vector3.up * 0.07f * k, look * Quaternion.Euler(-7f * k, 0f, 0f));
                camera.fieldOfView = Mathf.Lerp(70f, 64f, k);
                yield return null;
            }
            yield return Wait(0.7f, null);
            Sfx.Play(Sfx.Exhale, 0.9f, 0f);
            var breath = BreathFx();
            for (float t = 0f; t < 2.2f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2.2f);
                // the cloud swells out of the mouth, strongest at the start of the breath
                breath.transform.SetPositionAndRotation(cam.position + cam.forward * 0.22f + cam.up * -0.11f, Quaternion.LookRotation(cam.forward + cam.up * 0.05f));
                var em = breath.emission;
                em.rateOverTime = 90f * Mathf.Sin(Mathf.Clamp01(t / 1.7f) * Mathf.PI) * (1f - t / 2.6f);
                cam.SetPositionAndRotation(eye + Vector3.up * 0.07f * (1f - k), look * Quaternion.Euler(-7f * (1f - k), 0f, 0f));
                camera.fieldOfView = Mathf.Lerp(64f, 70f, k);
                yield return null;
            }
            Subtitle("");
            Destroy(breath.gameObject, 4f);
            { var em = breath.emission; em.rateOverTime = 0f; }

            // ---- eyes close
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = t / 1.5f;
                SetLids(k * k);
                cam.rotation = Quaternion.Slerp(look, Quaternion.Euler(6f, yaw, 0f), Mathf.SmoothStep(0f, 1f, k));
                yield return null;
            }
            SetLids(1f);
            look = Quaternion.Euler(6f, yaw, 0f);
            cam.SetPositionAndRotation(eye, look);
            SpawnArmy(spot, yaw);
            yield return Wait(1.8f, null);
            Sfx.Play(Sfx.Chatter, 0.25f, 0f);         // something whispers in the dark...
            yield return Wait(1.4f, null);

            // ---- eyes open (with a blink)
            yield return Lids(1f, 0.6f, 0.35f);
            yield return Lids(0.6f, 1f, 0.18f);
            yield return Wait(0.25f, null);
            foreach (var tr in troopers) tr.Aim(cam, 0f);
            Sfx.Play(Sfx.Charge, 0.7f, 0f);
            yield return Lids(1f, 0f, 0.7f);

            // ---- they are everywhere: all around you, all around the lander
            yield return Wait(0.4f, null);
            Sfx.Play(Sfx.Thud, 0.5f, 0f);
            cam.position = eye - cam.forward * 0.15f;           // startled step back
            eye = cam.position;
            foreach (var tr in troopers) tr.Hop(Random.Range(0f, 0.3f));
            Sfx.Play(Sfx.Chatter, 0.8f, 0f);
            yield return Wait(0.8f, null);

            // slow full turn: the ring of furious Martians closes all the way round
            const float pan = 7.5f;
            for (float t = 0f; t < pan; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / pan);
                cam.SetPositionAndRotation(eye, Quaternion.Euler(4f + Mathf.Sin(k * Mathf.PI * 2f) * 3f, yaw + 360f * k, 0f));
                if (Mathf.Repeat(t, 1.6f) < Time.deltaTime) Sfx.Play(Sfx.Chatter, 0.5f, 0.2f);
                yield return null;
            }
            foreach (var tr in troopers) tr.Enrage(Random.Range(0f, 0.5f));
            look = Quaternion.Euler(4f, yaw, 0f);
            System.Action tremble = () => cam.SetPositionAndRotation(eye + Random.insideUnitSphere * 0.003f, look);

            // no words: just the circle of rifles, the hum of the charging lasers, and the realisation
            Sfx.Play(Sfx.Charge, 0.8f, 0f);
            yield return Wait(2.2f, tremble);
            Sfx.Play(Sfx.Chatter, 0.6f, 0.2f);
            yield return Wait(2.4f, tremble);
            Sfx.Play(Sfx.Charge, 1f, 0.1f);
            yield return Wait(1.6f, tremble);
            Sfx.Play(Sfx.Zap, 0.7f, 0f);
            black.color = Color.black;                        // hard cut

            d.endingSeen = true;
            Game.I.Save();
            if (army) Destroy(army.gameObject);
            yield return Wait(1.5f, null);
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
                $"{H("Conception & direction")}\nToi\n\n" +
                $"{H("Programmation & intégration")}\nCréé avec l'aide de Claude (Anthropic)\n\n" +
                $"{H("Modèles 3D")}\nMachines, vaisseau et rovers modelés en code\nRoches et plantes : scans Poly Haven (CC0)\nArtefacts : Stable Fast 3D via ComfyUI · Powered by Stability AI\n\n" +
                $"{H("Moteur")}\nUnity {Application.unityVersion} · Universal Render Pipeline · glTFast\n\n" +
                $"{H("Sons")}\nSynthétisés en temps réel par le jeu\n\n" +
                $"{H("Les Martiens")}\nToujours très en colère\n\n\n\n" +
                "<i>Mars est respirable… pour nous.</i>\n\n\n\n\n" +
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

        // ------------------------------------------------------------ army

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// Rings of Martians around the astronaut, and a much bigger ring around the whole lander.
        void SpawnArmy(Vector3 spot, float yaw)
        {
            army = new GameObject("MartianArmy").transform;
            var b = World.I.Builder;
            Vector3 headPos = spot + Vector3.up * 1.6f;
            Vector3 ship = b.ShipPos;
            void Add(Vector3 xz, float scale, bool close)
            {
                Vector3 p = b.Ground(xz.x, xz.z);
                var tr = AlienTrooper.Spawn(army, p, headPos, scale, close);
                troopers.Add(tr);
            }
            // the leader, right in front
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Add(spot + fwd * 3.4f, 1.15f, true);
            // tight rings around the player
            float[] radii = { 4.6f, 6.4f, 8.3f };
            int[] counts = { 13, 19, 25 };
            for (int r = 0; r < radii.Length; r++)
                for (int i = 0; i < counts[r]; i++)
                {
                    float a = (i + (r % 2) * 0.5f) / counts[r] * 360f + yaw + Random.Range(-3f, 3f);
                    Vector3 off = Quaternion.Euler(0f, a, 0f) * Vector3.forward * (radii[r] + Random.Range(-0.3f, 0.3f));
                    if (r == 0 && Vector3.Angle(off, fwd) < 18f) continue;          // leave the leader's spot
                    Add(spot + off, Random.Range(0.9f, 1.08f), true);
                }
            // and the lander itself is surrounded
            float[] big = { 37f, 43f };
            for (int r = 0; r < big.Length; r++)
            {
                int n = Mathf.RoundToInt(2f * Mathf.PI * big[r] / 2.6f);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + 0.5f * r) / n * 360f + Random.Range(-1f, 1f);
                    Vector3 p = ship + Quaternion.Euler(0f, a, 0f) * Vector3.forward * (big[r] + Random.Range(-0.6f, 0.6f));
                    if (Vector3.Distance(Flat(p), Flat(spot)) < 10f) continue;       // the inner rings cover this
                    Add(p, Random.Range(0.9f, 1.1f), false);
                }
            }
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

            var lidTex = LidTexture();
            lidTop = UI.Panel(root, "LidTop", Color.black); lidTop.sprite = Sprite.Create(lidTex, new Rect(0, 0, lidTex.width, lidTex.height), new Vector2(0.5f, 0.5f));
            lidTop.type = Image.Type.Simple; lidTop.raycastTarget = false;
            lidTop.rectTransform.anchorMin = new Vector2(0f, 1f); lidTop.rectTransform.anchorMax = new Vector2(1f, 1f);
            lidTop.rectTransform.pivot = new Vector2(0.5f, 1f);
            lidBottom = UI.Panel(root, "LidBottom", Color.black); lidBottom.sprite = lidTop.sprite;
            lidBottom.type = Image.Type.Simple; lidBottom.raycastTarget = false;
            lidBottom.rectTransform.anchorMin = Vector2.zero; lidBottom.rectTransform.anchorMax = new Vector2(1f, 0f);
            lidBottom.rectTransform.pivot = new Vector2(0.5f, 1f);
            lidBottom.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            SetLids(0f);

            subtitle = UI.Label(root, "", 30, UI.Text, TextAnchor.MiddleCenter, FontStyle.Italic);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 0f); subtitle.rectTransform.anchorMax = new Vector2(1f, 0f);
            subtitle.rectTransform.pivot = new Vector2(0.5f, 0f);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, 110f);
            subtitle.rectTransform.sizeDelta = new Vector2(-120f, 80f);       // full width minus 60 px each side

            black = UI.Panel(root, "Black", Color.clear); black.sprite = null; black.rectTransform.Stretch(); black.raycastTarget = false;
        }

        void SetLids(float closed)
        {
            // each lid covers a bit more than half the screen when closed (soft edges overlap)
            float h = 1080f * 1.05f * closed;
            lidTop.rectTransform.anchoredPosition = Vector2.zero;
            lidTop.rectTransform.sizeDelta = new Vector2(0f, h);
            lidBottom.rectTransform.anchoredPosition = Vector2.zero;
            lidBottom.rectTransform.sizeDelta = new Vector2(0f, h);
            lidTop.enabled = lidBottom.enabled = closed > 0.001f;
            var c = Color.Lerp(Color.black, new Color(0.09f, 0.015f, 0.01f), Mathf.InverseLerp(0.8f, 1f, closed));
            lidTop.color = lidBottom.color = c;
        }

        IEnumerator Lids(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime) { SetLids(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / time))); yield return null; }
            SetLids(to);
        }

        void Subtitle(string s) => subtitle.text = s;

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

        static IEnumerator FadeImage(Image img, float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime) { img.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time)); yield return null; }
            img.color = new Color(0f, 0f, 0f, to);
        }

        static IEnumerator FadeGroup(CanvasGroup g, float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Time.deltaTime) { g.alpha = Mathf.Lerp(from, to, t / time); yield return null; }
            g.alpha = to;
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
                    float rim = Mathf.SmoothStep(0.88f, 1.0f, e);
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

        /// Eyelid with a curved edge: the lid comes down further in the middle than at the corners, so the two
        /// lids leave an almond-shaped opening (texture row 0 = the lid's edge side). White so the Image tints it.
        static Texture2D LidTexture()
        {
            const int W = 256, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (W - 1f) * 2f - 1f, v = y / (H - 1f);
                    float edge = 0.42f * Mathf.Pow(Mathf.Abs(u), 1.6f);        // 0 in the middle, high at the corners
                    float a = Mathf.SmoothStep(0f, 1f, (v - edge) / 0.07f);
                    float lash = Mathf.Clamp01(1f - (v - edge) / 0.05f) * a;     // darker rim along the lash line
                    px[y * W + x] = new Color(1f - lash * 0.6f, 1f - lash * 0.6f, 1f - lash * 0.6f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// Condensation cloud for the first breath of Martian air.
        static ParticleSystem BreathFx()
        {
            var ps = Art.Particles("Breath", null, Vector3.zero, new Color(1f, 1f, 1f, 0.32f), 0f, 0.09f, 0.9f, 1.8f, -0.03f);
            var main = ps.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 2.2f);
            main.maxParticles = 400;
            var sh = ps.shape; sh.angle = 22f; sh.radius = 0.02f;
            var sz = ps.sizeOverLifetime;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 6f));
            var vel = ps.limitVelocityOverLifetime; vel.enabled = true; vel.limit = 0.35f; vel.dampen = 0.08f;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 1.4f; noise.scrollSpeed = 0.6f;
            var col = ps.colorOverLifetime;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.95f, 0.95f, 1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.35f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.GetComponent<ParticleSystemRenderer>().sortingFudge = -10f;
            return ps;
        }
    }

    /// One little green soldier: idle bobbing, a startled hop, then a laser sight on the camera.
    public class AlienTrooper : MonoBehaviour
    {
        Transform body, beam, aimAt, dot;
        Renderer dotR;
        Vector3 muzzleLocal;
        float phase, hopAt = -1f, aimFrom = -1f, rageFrom = -1f, nextHop;
        public bool Aiming => aimAt;
        MaterialPropertyBlock mpb;
        Renderer beamR;

        public const float GlbYaw = 180f;   // SF3D models face -Z once imported

        public static AlienTrooper Spawn(Transform parent, Vector3 ground, Vector3 faceTarget, float scale, bool shadows)
        {
            var go = new GameObject("Alien");
            go.transform.SetParent(parent, false);
            go.transform.position = ground;
            Vector3 to = faceTarget - ground; to.y = 0f;
            go.transform.rotation = Quaternion.LookRotation(to.normalized) * Quaternion.Euler(0f, Random.Range(-6f, 6f), 0f);
            go.transform.localScale = Vector3.one * scale;
            var a = go.AddComponent<AlienTrooper>();
            a.body = new GameObject("Body").transform;
            a.body.SetParent(go.transform, false);
            a.phase = Random.Range(0f, 10f);

            var model = ModelLibrary.Spawn("npc_alien", a.body);
            if (model)
            {
                model.localRotation = Quaternion.Euler(0f, GlbYaw, 0f);
                // the generated figures come unarmed: give each one a ray rifle held across the chest
                var bb = ModelFit.LocalBounds(a.body, model);
                a.muzzleLocal = Rifle(a.body, bb.min.y + bb.size.y * 0.36f, bb.max.z - bb.size.z * 0.15f, bb.size.y / 1.25f);
            }
            else a.muzzleLocal = BuildProcedural(a.body);
            if (!shadows) Art.NoShadows(go);
            return a;
        }

        public void Hop(float delay) => hopAt = Time.time + delay;

        /// Furious: stamping, shaking the rifle, hopping with rage.
        public void Enrage(float delay) { rageFrom = Time.time + delay; nextHop = rageFrom + Random.Range(0.2f, 1.2f); }

        public void Aim(Transform target, float delay)
        {
            aimAt = target;
            aimFrom = Time.time + delay;
        }

        void Update()
        {
            float t = Time.time + phase;
            float hop = 0f;
            if (hopAt > 0f && Time.time > hopAt)
            {
                float k = (Time.time - hopAt) / 0.35f;
                hop = k < 1f ? Mathf.Sin(k * Mathf.PI) * 0.22f : 0f;
            }
            float rage = rageFrom > 0f ? Mathf.Clamp01((Time.time - rageFrom) * 2f) : 0f;
            if (rage > 0f && Time.time > nextHop) { hopAt = Time.time; nextHop = Time.time + Random.Range(0.7f, 1.6f); }
            float stomp = Mathf.Abs(Mathf.Sin(t * (2.2f + 9f * rage))) * (0.025f + 0.04f * rage);
            body.localPosition = Vector3.up * (stomp + hop);
            body.localRotation = Quaternion.Euler(Mathf.Sin(t * 13f) * 6f * rage, Mathf.Sin(t * 0.8f) * 3f + Mathf.Sin(t * 17f) * 5f * rage,
                Mathf.Sin(t * 1.7f) * 2f + Mathf.Sin(t * 11f) * 7f * rage);

            if (aimAt && Time.time > aimFrom)
            {
                if (!beam)
                {
                    beam = Art.Prim(PrimitiveType.Cylinder, "LaserSight", transform, Art.A.glowMaterial, Vector3.zero, Vector3.one).transform;
                    Art.NoShadows(beam.gameObject);
                    beamR = beam.GetComponent<Renderer>();
                    mpb = new MaterialPropertyBlock();
                    if (Random.value < 0.03f) Sfx.Play(Sfx.Beep, 0.08f, 0.3f);
                    dot = Art.Prim(PrimitiveType.Sphere, "LaserDot", null, Art.A.glowMaterial, Vector3.zero, Vector3.one * 0.03f).transform;
                    dot.SetParent(transform, true);
                    Art.NoShadows(dot.gameObject);
                    dotR = dot.GetComponent<Renderer>();
                }
                Vector3 from = body.TransformPoint(muzzleLocal);
                // every sight stops on the astronaut's chest, trembling a little
                Vector3 to = aimAt.position + Vector3.down * 0.42f + new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, (Mathf.PerlinNoise(0f, t) - 0.5f) * 0.6f, Mathf.PerlinNoise(t, t) - 0.5f) * 0.22f;
                to -= (to - body.TransformPoint(muzzleLocal)).normalized * 0.14f;   // stop on the suit's surface, not inside it
                beam.position = (from + to) * 0.5f;
                beam.up = (to - from).normalized;
                float w = 0.012f + 0.004f * Mathf.Sin(t * 40f);
                beam.localScale = new Vector3(w / transform.localScale.x, Vector3.Distance(from, to) * 0.5f / transform.localScale.x, w / transform.localScale.x);
                mpb.SetColor("_Color", new Color(5f, 0.25f, 0.2f) * Mathf.Clamp01((Time.time - aimFrom) * 4f));
                dot.position = to;
                dot.localScale = Vector3.one * 0.035f / transform.localScale.x;
                dotR.SetPropertyBlock(mpb);
                beamR.SetPropertyBlock(mpb);
            }
        }

        /// Chunky ray rifle pointing along +Z, its stock at (0, y, z). Returns the muzzle.
        static Vector3 Rifle(Transform t, float y, float z, float k)
        {
            var dark = Art.Lit(new Color(0.12f, 0.12f, 0.15f), 0.6f, 0.5f);
            var trim = Art.Lit(new Color(0.55f, 0.3f, 0.8f), 0.5f, 0.3f);
            var glow = Art.Emissive(new Color(0.3f, 1f, 0.4f), new Color(1f, 4f, 1.2f));
            var r = new GameObject("RayRifle").transform;
            r.SetParent(t, false);
            r.localPosition = new Vector3(0.03f * k, y, z);
            r.localScale = Vector3.one * k;
            Art.Prim(PrimitiveType.Cube, "Body", r, dark, new Vector3(0f, 0f, 0.2f), new Vector3(0.09f, 0.11f, 0.42f));
            Art.Prim(PrimitiveType.Cube, "Stock", r, trim, new Vector3(0f, -0.03f, -0.03f), new Vector3(0.08f, 0.13f, 0.12f));
            Art.Prim(PrimitiveType.Cube, "Grip", r, trim, new Vector3(0f, -0.1f, 0.12f), new Vector3(0.06f, 0.12f, 0.06f), false, Quaternion.Euler(-15f, 0f, 0f));
            Art.Prim(PrimitiveType.Cylinder, "Barrel", r, dark, new Vector3(0f, 0.01f, 0.47f), new Vector3(0.05f, 0.1f, 0.05f), false, Quaternion.Euler(90f, 0f, 0f));
            for (int i = 0; i < 3; i++)
                Art.Prim(PrimitiveType.Cylinder, "Coil", r, glow, new Vector3(0f, 0.01f, 0.4f + i * 0.06f), new Vector3(0.1f, 0.012f, 0.1f), false, Quaternion.Euler(90f, 0f, 0f));
            Art.Prim(PrimitiveType.Sphere, "Tip", r, Art.Emissive(new Color(1f, 0.3f, 0.25f), new Color(5f, 0.6f, 0.4f)), new Vector3(0f, 0.01f, 0.58f), Vector3.one * 0.05f);
            Art.NoShadows(r.gameObject);
            return r.localPosition + new Vector3(0f, 0.01f, 0.6f) * k;
        }

        /// Placeholder trooper (faces +Z) used until npc_alien.glb is assigned. Returns the rifle muzzle.
        static Vector3 BuildProcedural(Transform t)
        {
            var skin = Art.Lit(new Color(0.45f, 0.85f, 0.3f), 0.45f);
            var suit = Art.Panel(new Color(0.78f, 0.8f, 0.86f), 0.6f, 0.5f);
            var trim = Art.Lit(new Color(0.55f, 0.3f, 0.8f), 0.5f, 0.2f);
            var dark = Art.Lit(new Color(0.12f, 0.12f, 0.15f), 0.6f, 0.4f);
            var eye = Art.Lit(new Color(0.02f, 0.02f, 0.03f), 0.95f);
            var glow = Art.Emissive(new Color(0.3f, 1f, 0.4f), new Color(1f, 4f, 1.2f));
            for (int s = -1; s <= 1; s += 2)
            {
                Art.Prim(PrimitiveType.Capsule, "Leg", t, suit, new Vector3(s * 0.1f, 0.2f, 0f), new Vector3(0.13f, 0.2f, 0.13f));
                Art.Prim(PrimitiveType.Sphere, "Boot", t, trim, new Vector3(s * 0.1f, 0.04f, 0.04f), new Vector3(0.15f, 0.09f, 0.22f));
            }
            Art.Prim(PrimitiveType.Capsule, "Torso", t, suit, new Vector3(0f, 0.58f, 0f), new Vector3(0.42f, 0.27f, 0.32f));
            Art.Prim(PrimitiveType.Cylinder, "Belt", t, trim, new Vector3(0f, 0.43f, 0f), new Vector3(0.4f, 0.03f, 0.3f));
            Art.Prim(PrimitiveType.Cube, "Badge", t, glow, new Vector3(0.09f, 0.66f, 0.155f), new Vector3(0.06f, 0.06f, 0.01f));
            Art.Prim(PrimitiveType.Sphere, "Head", t, skin, new Vector3(0f, 1.0f, 0f), new Vector3(0.36f, 0.4f, 0.34f));
            for (int s = -1; s <= 1; s += 2)
                Art.Prim(PrimitiveType.Sphere, "Eye", t, eye, new Vector3(s * 0.085f, 1.01f, 0.14f), new Vector3(0.1f, 0.15f, 0.06f), false, Quaternion.Euler(0f, 0f, s * -28f));
            var helmet = Art.Prim(PrimitiveType.Sphere, "Helmet", t, Art.A.bubbleMaterial, new Vector3(0f, 1.0f, 0f), Vector3.one * 0.52f);
            Art.NoShadows(helmet);
            Art.Prim(PrimitiveType.Cylinder, "Collar", t, trim, new Vector3(0f, 0.78f, 0f), new Vector3(0.36f, 0.04f, 0.36f));
            Art.Prim(PrimitiveType.Cylinder, "Antenna", t, dark, new Vector3(0f, 1.33f, 0f), new Vector3(0.015f, 0.08f, 0.015f));
            Art.Prim(PrimitiveType.Sphere, "AntennaTip", t, glow, new Vector3(0f, 1.42f, 0f), Vector3.one * 0.05f);
            // arms forward, holding the rifle at chest height
            for (int s = -1; s <= 1; s += 2)
                Art.Prim(PrimitiveType.Capsule, "Arm", t, suit, new Vector3(s * 0.16f, 0.62f, 0.14f), new Vector3(0.09f, 0.16f, 0.09f), false, Quaternion.Euler(75f, s * -18f, 0f));
            Art.Prim(PrimitiveType.Cube, "Rifle", t, dark, new Vector3(0f, 0.64f, 0.32f), new Vector3(0.08f, 0.1f, 0.46f));
            Art.Prim(PrimitiveType.Cube, "Stock", t, trim, new Vector3(0f, 0.6f, 0.08f), new Vector3(0.07f, 0.12f, 0.12f));
            for (int i = 0; i < 3; i++)
                Art.Prim(PrimitiveType.Cylinder, "Coil", t, glow, new Vector3(0f, 0.64f, 0.38f + i * 0.06f), new Vector3(0.11f, 0.012f, 0.11f), false, Quaternion.Euler(90f, 0f, 0f));
            Art.Prim(PrimitiveType.Sphere, "Tip", t, Art.Emissive(new Color(1f, 0.3f, 0.25f), new Color(5f, 0.6f, 0.4f)), new Vector3(0f, 0.64f, 0.57f), Vector3.one * 0.05f);
            return new Vector3(0f, 0.64f, 0.6f);
        }
    }

}
