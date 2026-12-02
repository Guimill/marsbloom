using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Orbital strike command (ship terminal): the whole of Mars seen from the relay satellite. Turn the globe; the
    /// round reticle stays on its middle. Nothing is hidden at precise points: water ice, nitrates and buried
    /// artefacts are spread over the planet in broad fields, richer here, poorer there. Hold the left button to scan:
    /// a radar sweep turns in the reticle, rings of the scan pulse out over the ground in the colour of what they
    /// read, and the two signal traces at the bottom (water, nitrogen, read out in %) rise and fall with what lies
    /// under it; the artefacts are not shown (a surprise of the bombs). Plant your flags with a short right click
    /// (again on a flag to pull it out). With orbital bombs
    /// bought from the UN, a click on a flag drops one, and so does each [E] while scanning (right under the reticle,
    /// one after another without letting go): its yield is what the field holds there (water vapour,
    /// nitrogen, a chance at a rare artefact), and the ground round the crater is spent for good.
    public class OrbitalScan : MonoBehaviour
    {
        public static OrbitalScan I;
        public static bool Active => I && I.active;
        /// The frame [Échap] closed it (that key press must not open the pause menu as well).
        public static int ClosedFrame = -1;
        public const string BombId = "orbital_bomb";

        static string[] KindName => new[] { (L.En ? "WATER" : "EAU"), (L.En ? "NITROGEN" : "AZOTE"), (L.En ? "ARTEFACTS" : "ARTEFACTS") };
        static readonly Color[] KindColor = { new Color(0.45f, 0.85f, 1f), new Color(0.55f, 1f, 0.45f), new Color(1f, 0.8f, 0.3f) };
        struct Lobe { public Vector3 dir; public float width, amp; }
        readonly List<Lobe>[] lobes = { new List<Lobe>(), new List<Lobe>(), new List<Lobe>() };

        // ---- the planet, far from the world (only the orbit camera sees it)
        static readonly Vector3 Origin = new Vector3(0f, -12000f, 0f);
        const float Radius = 16f;
        const float CamDist = 75f;      // the whole globe in view, clear of the panels: a round planet
        const float ShiftY = 0.15f;     // the globe sits a little above the middle of the screen (the traces below it)
        const float Brush = 9f;         // degrees of arc the scan reads round the reticle
        const float FlagReach = 3.5f;   // degrees: a flag "under the reticle"
        const int MaxFlags = 10;
        float shake;

        bool active;
        Camera cam;
        Transform globe, markers;
        GameObject canvas;
        Quaternion spin = Quaternion.Euler(20f, 0f, 0f);
        Vector2 spinVel;
        readonly List<GameObject> flagObjs = new List<GameObject>();

        // ---- UI
        Text bombsText, readout, log, buyLabel;
        Button buyButton;
        RectTransform reticle, sweep;
        RawImage reticleImg, sweepImg;
        const int Waves = 4;
        readonly RectTransform[] waves = new RectTransform[Waves];
        readonly RawImage[] waveImgs = new RawImage[Waves];
        readonly float[] waveAge = { -1f, -1f, -1f, -1f };
        readonly Color[] waveCol = new Color[Waves];
        int nextWave;
        float scanK, punch, readPunch, sweepAngle, spinAngle;
        readonly float[] shown = new float[3];
        const int Bars = 96;
        const int Shown = 2;            // the traces shown: water and nitrogen (the artefacts stay a surprise of the bombs)
        readonly Image[,] bars = new Image[3, Bars];
        readonly float[,] trace = new float[3, Bars];
        float traceTimer, beepTimer, waveTimer, rightDownAt;
        Vector2 rightDownPos;
        bool rightDrag, struckThisPress;
        readonly List<string> lines = new List<string>();

        /// The language changed: the screen thrown away (rebuilt in the new one when next opened).
        public static void Relocalize()
        {
            if (!I || Active) return;
            if (I.canvas) Destroy(I.canvas);
            Destroy(I.gameObject);
            I = null;
        }

        public static void Open()
        {
            if (!I) I = new GameObject("OrbitalScan").AddComponent<OrbitalScan>();
            I.Begin();
        }

        static SaveData D => Game.I.Data;

        // ------------------------------------------------------------------ the fields

        /// Always the same planet for a given game (a fixed seed): each resource is a sum of broad soft patches,
        /// artefacts in fewer, tighter ones.
        void MakeFields()
        {
            var rng = new System.Random(73311);
            int[] count = { 9, 9, 6 };
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < count[k]; i++)
                {
                    float z = (float)rng.NextDouble() * 2f - 1f, a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt(1f - z * z);
                    lobes[k].Add(new Lobe
                    {
                        dir = new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a)),
                        width = k == 2 ? 6f + 7f * (float)rng.NextDouble() : 10f + 20f * (float)rng.NextDouble(),
                        amp = 0.45f + 0.55f * (float)rng.NextDouble(),
                    });
                }
        }

        /// What the field of resource k holds in direction dir (0..1), less what the strikes nearby have taken.
        float Field(int k, Vector3 dir)
        {
            float f = 0f;
            foreach (var l in lobes[k])
            {
                float ang = Vector3.Angle(dir, l.dir) / l.width;
                if (ang < 3f) f += l.amp * Mathf.Exp(-ang * ang);
            }
            f = Mathf.Clamp01(f);
            foreach (var s in D.orbitStrikes)
            {
                float ang = Vector3.Angle(dir, s) / 9f;
                if (ang < 3f) f *= 1f - 0.9f * Mathf.Exp(-ang * ang);
            }
            return f;
        }

        // ------------------------------------------------------------------ building

        void Build()
        {
            MakeFields();
            var root = new GameObject("OrbitWorld").transform;
            root.SetParent(transform, false);
            root.position = Origin;

            var camGo = new GameObject("OrbitCamera");
            camGo.transform.SetParent(root, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -CamDist);
            cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.004f, 0.005f, 0.012f);
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 140f;
            cam.depth = 30f;
            var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam);
            data.renderPostProcessing = true;
            cam.enabled = false;

            globe = new GameObject("Globe").transform;
            globe.SetParent(root, false);
            var mat = new Material(Shader.Find("MarsBloom/MenuPlanet") ?? Shader.Find("Universal Render Pipeline/Unlit"));
            MakeSurface();
            mat.SetTexture("_MainTex", surface);
            mat.SetTexture("_BaseMap", surface);
            mat.SetTexture("_HeightMap", relief);
            mat.SetFloat("_HeightScale", 1f);
            mat.SetVector("_LightDir", new Vector3(-0.55f, 0.35f, -0.75f).normalized);
            Art.MeshObject("Mars", globe, TitleScreen.SphereMesh(128, 64), mat, Vector3.zero, Vector3.one * Radius);
            markers = new GameObject("Markers").transform;
            markers.SetParent(globe, false);
            foreach (var s in D.orbitStrikes) Dig(s, DominantColor(s));
            ApplySurface();
            foreach (var f in D.orbitFlagDirs) flagObjs.Add(PlantFlag(f));

            BuildUI();
        }

        Color DominantColor(Vector3 dir)
        {
            int best = 0; float bv = -1f;
            for (int k = 0; k < 3; k++) { float f = Field(k, dir); if (f > bv) { bv = f; best = k; } }
            return KindColor[best];
        }

        /// A round ring (the reticle and the scan wave): a soft circle line with four short ticks.
        static Texture2D ringTex;
        static Texture2D RingTexture()
        {
            if (ringTex) return ringTex;
            const int N = 256;
            ringTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "OrbitRing" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.92f) / 0.025f);
                    bool tick = (Mathf.Abs(dx) < 0.012f || Mathf.Abs(dy) < 0.012f) && r > 0.74f && r < 0.9f;
                    if (tick) a = Mathf.Max(a, 0.9f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            ringTex.SetPixels32(px);
            ringTex.Apply();
            return ringTex;
        }

        /// The radar sweep: a bright edge trailing a fading wedge of light round the centre.
        static Texture2D sweepTex;
        static Texture2D SweepTexture()
        {
            if (sweepTex) return sweepTex;
            const int N = 256;
            sweepTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "OrbitSweep" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 360f);      // 0 = the leading edge
                    float trail = ang < 80f ? Mathf.Pow(1f - ang / 80f, 2.2f) : 0f;
                    float edge = Mathf.Clamp01(1f - ang / 2.5f);
                    float a = (trail * 0.55f + edge) * Mathf.Clamp01((0.92f - r) / 0.06f) * Mathf.Clamp01(r / 0.08f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            sweepTex.SetPixels32(px);
            sweepTex.Apply();
            return sweepTex;
        }

        void BuildUI()
        {
            var c = HUD.CreateCanvas("OrbitalScan", 16);
            canvas = c.gameObject;
            var root = canvas.transform;
            Codex.Header(root, (L.En ? "ORBITAL STRIKE  <size=18><color=#ffffff88>//  UN RELAY SATELLITE · ALL OF MARS</color></size>" : "FRAPPE ORBITALE  <size=18><color=#ffffff88>//  SATELLITE RELAIS ONU · MARS ENTIÈRE</color></size>"));

            // the round reticle and its centre dot, on the middle of the globe; the scan wave grows out of it
            reticle = UI.Rect("Reticle", root);
            reticle.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            reticleImg = reticle.gameObject.AddComponent<RawImage>();
            reticleImg.texture = RingTexture();
            reticleImg.raycastTarget = false;
            var dot = UI.Panel(reticle, "Dot", Color.white);
            dot.sprite = null;
            dot.raycastTarget = false;
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
            sweep = UI.Rect("Sweep", reticle);
            sweep.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            sweepImg = sweep.gameObject.AddComponent<RawImage>();
            sweepImg.texture = SweepTexture();
            sweepImg.raycastTarget = false;
            sweepImg.color = Color.clear;
            for (int i = 0; i < Waves; i++)
            {
                waves[i] = UI.Rect("ScanWave", root);
                waves[i].Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
                waveImgs[i] = waves[i].gameObject.AddComponent<RawImage>();
                waveImgs[i].texture = RingTexture();
                waveImgs[i].raycastTarget = false;
                waveImgs[i].color = Color.clear;
            }
            reticle.SetAsLastSibling();

            readout = UI.Label(root, "", 22, UI.Text, TextAnchor.UpperCenter, FontStyle.Bold);
            readout.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(800f, 60f));
            readout.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);

            // the three signal traces, bottom centre: what lies under the reticle while scanning
            var graph = Codex.Frame(root, "Signals");
            graph.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(980f, 168f));
            var head = Codex.TsoLine(graph.transform, (L.En ? "SPECTROMETER ─── SIGNALS UNDER THE RETICLE" : "SPECTROMÈTRE ─── SIGNAUX SOUS LE RÉTICULE"), 15);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(900f, 22f));
            const float rowH = 56f, barW = 8f;
            for (int k = 0; k < Shown; k++)
            {
                float y = -40f - k * (rowH + 6f);
                var lbl = UI.Label(graph.transform, KindName[k], 15, KindColor[k], TextAnchor.MiddleLeft, FontStyle.Bold);
                lbl.font = Codex.Mono;
                lbl.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, y), new Vector2(110f, rowH));
                var baseLine = UI.Panel(graph.transform, "Base", new Color(1f, 1f, 1f, 0.08f));
                baseLine.sprite = null;
                baseLine.rectTransform.Place(new Vector2(0f, 1f), new Vector2(130f, y - rowH + 1f), new Vector2(Bars * barW, 1f));
                for (int b = 0; b < Bars; b++)
                {
                    var bar = UI.Panel(graph.transform, "Bar", KindColor[k]);
                    bar.sprite = null;
                    bar.raycastTarget = false;
                    var rt = bar.rectTransform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                    rt.pivot = new Vector2(0f, 0f);
                    rt.anchoredPosition = new Vector2(130f + b * barW, y - rowH);
                    rt.sizeDelta = new Vector2(barW - 2f, 1f);
                    bars[k, b] = bar;
                }
            }

            // right: the bombs in store, the log
            var side = Codex.Frame(root, "Strike");
            side.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-30f, 40f), new Vector2(380f, 420f));
            bombsText = UI.Label(side.transform, "", 28, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            bombsText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(350f, 80f));
            log = UI.Label(side.transform, "", 15, Codex.Faint, TextAnchor.UpperLeft);
            log.font = Codex.Mono;
            // buy a bomb from the UN right here
            buyButton = UI.Button(side.transform, "", UI.Blue * 0.6f, BuyBomb, 18);
            ((RectTransform)buyButton.transform).Place(new Vector2(0f, 1f), new Vector2(18f, -96f), new Vector2(344f, 46f));
            buyLabel = buyButton.GetComponentInChildren<Text>();
            log.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -156f), new Vector2(350f, 250f));
            BuildHelp(root);
            canvas.SetActive(false);
        }

        Text helpCursor;

        /// Left: the terminal's help screen - every control as keys, the way an old console lists its commands.
        void BuildHelp(Transform root)
        {
            var panel = Codex.Frame(root, "Commands");
            panel.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(30f, 40f), new Vector2(420f, 520f));
            var t = panel.transform;
            var head = Codex.TsoLine(t, L.T("AIDE ─── COMMANDES DU TERMINAL", "HELP ─── TERMINAL COMMANDS"), 15);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(390f, 22f));

            // the direction keys, laid out as on the keyboard
            string up = L.En ? "W" : "Z", left = L.En ? "A" : "Q";
            Cap(t, up, 70f, -46f);
            Cap(t, left, 34f, -82f);
            Cap(t, "S", 70f, -82f);
            Cap(t, "D", 106f, -82f);
            Cap(t, "↑", 196f, -46f);
            Cap(t, "←", 160f, -82f);
            Cap(t, "↓", 196f, -82f);
            Cap(t, "→", 232f, -82f);
            HelpText(t, L.T("faire tourner Mars", "turn Mars"), 274f, -66f, 140f);

            float y = -134f;
            Row(t, ref y, new[] { L.T("CLIC D", "R-CLICK"), "+", L.T("GLISSER", "DRAG") }, L.T("tourner Mars à la main", "turn Mars by hand"));
            Row(t, ref y, new[] { L.T("CLIC G", "L-CLICK"), L.T("maintenu", "held") }, L.T("scanner le sol sous le réticule", "scan the ground under the reticle"));
            Row(t, ref y, new[] { L.T("CLIC G", "L-CLICK"), "+", "E" }, L.T("TIRER : frappe sous le réticule", "FIRE: strike under the reticle"), UI.Orange);
            Row(t, ref y, new[] { L.T("CLIC D", "R-CLICK"), L.T("bref", "tap") }, L.T("poser / retirer une sonde", "drop / pull a probe"));
            Row(t, ref y, new[] { L.T("CLIC G", "L-CLICK"), L.T("sur sonde", "on probe") }, L.T("frappe sur la sonde", "strike on the probe"), UI.Orange);
            Row(t, ref y, new[] { L.T("ÉCHAP", "ESC") }, L.T("couper la liaison", "close the link"));

            helpCursor = UI.Label(t, "", 15, new Color(0.45f, 1f, 0.7f), TextAnchor.MiddleLeft, FontStyle.Bold, false);
            helpCursor.font = Codex.Mono;
            helpCursor.rectTransform.Place(new Vector2(0f, 0f), new Vector2(16f, 14f), new Vector2(390f, 22f));
        }

        static void Cap(Transform t, string key, float x, float y)
        {
            var c = UI.KeyCap(t, key, 32f);
            c.anchorMin = c.anchorMax = c.pivot = new Vector2(0f, 1f);
            c.anchoredPosition = new Vector2(x - 16f, y + 16f);
        }

        static void HelpText(Transform t, string s, float x, float y, float w, Color? c = null)
        {
            var l = UI.Label(t, s, 15, c ?? UI.Text, TextAnchor.MiddleLeft, FontStyle.Normal, false);
            l.font = Codex.Mono;
            l.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, y + 15f), new Vector2(w, 30f));
        }

        /// One command line: its keys (words in small caps between them), then what it does.
        static void Row(Transform t, ref float y, string[] keys, string what, Color? c = null)
        {
            float x = 16f;
            foreach (var k in keys)
            {
                bool word = k == "+" || k == k.ToLowerInvariant();
                if (word)
                {
                    var l = UI.Label(t, k, 13, Codex.Faint, TextAnchor.MiddleLeft, FontStyle.Normal, false);
                    l.font = Codex.Mono;
                    float w = k.Length * 8f + 8f;
                    l.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, y), new Vector2(w, 30f));
                    x += w;
                }
                else
                {
                    var cap = UI.KeyCap(t, k, 28f);
                    cap.anchorMin = cap.anchorMax = cap.pivot = new Vector2(0f, 1f);
                    cap.anchoredPosition = new Vector2(x, y);
                    x += cap.sizeDelta.x + 6f;
                }
            }
            var d = UI.Label(t, "> " + what, 14, c ?? new Color(0.75f, 0.95f, 0.9f), TextAnchor.MiddleLeft, FontStyle.Normal, false);
            d.font = Codex.Mono;
            d.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, y - 30f), new Vector2(390f, 20f));
            y -= 56f;
        }

        // ------------------------------------------------------------------ open / close

        void Begin()
        {
            if (!cam) Build();
            active = true;
            cam.enabled = true;
            canvas.SetActive(true);
            UI.MenuOpen = true;
            UI.UpdateCursor();
            Sfx.Play(Sfx.Whoosh, 0.4f, 0.1f);
            Say((L.En ? "LINK ESTABLISHED." : "LIAISON ÉTABLIE."));
        }

        /// Lifts the picture (an off-centre projection: the camera still looks straight at the planet, so the point
        /// under the reticle stays the one facing it) and puts the reticle on the globe's centre.
        void Frame()
        {
            cam.ResetProjectionMatrix();
            var p = cam.projectionMatrix;
            p.m12 = -ShiftY;
            cam.projectionMatrix = p;
            float h = ((RectTransform)canvas.transform).rect.height;
            float y = h * 0.5f * ShiftY;
            reticle.anchoredPosition = new Vector2(0f, y);
            readout.rectTransform.anchoredPosition = new Vector2(0f, y - 70f);
        }

        /// Screen pixels (canvas units) of `deg` degrees of arc seen at the middle of the globe.
        float ArcPixels(float deg)
        {
            float h = ((RectTransform)canvas.transform).rect.height;
            float halfView = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * (CamDist - Radius);
            return Radius * Mathf.Sin(deg * Mathf.Deg2Rad) / halfView * h * 0.5f;
        }

        void End()
        {
            Game.I.Save();
            ClosedFrame = Time.frameCount;
            active = false;
            cam.enabled = false;
            canvas.SetActive(false);
            UI.MenuOpen = false;
            UI.UpdateCursor();
            Sfx.Play(Sfx.Whoosh, 0.3f, 0.1f);
            if (ShipMenu.I) ShipMenu.I.Open(ShipMenu.Tab.Museum, ShipMenu.Source.Ship);
        }

        void Say(string s)
        {
            lines.Insert(0, $"SOL {Game.I.Data.sol:000}> {s}");
            if (lines.Count > 11) lines.RemoveAt(lines.Count - 1);
            log.text = string.Join("\n", lines);
        }

        // ------------------------------------------------------------------ play

        void Update()
        {
            if (!active) return;
            float dt = Time.unscaledDeltaTime;
            if (helpCursor) helpCursor.text = L.T("> EN ATTENTE DE COMMANDE", "> AWAITING COMMAND") + (Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f ? "_" : "");
            if (UI.Paused) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { End(); return; }
            Frame();
            shake = Mathf.Max(0f, shake - dt);
            cam.transform.localPosition = new Vector3(0f, 0f, -CamDist) + (shake > 0f ? Random.insideUnitSphere * 0.35f * shake : Vector3.zero);

            // turning the planet: keys, or dragging with the right button, with a little inertia
            Vector2 input = Vector2.zero;
            if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            Vector2 target = input * 55f;
            if (Input.GetMouseButtonDown(1)) { rightDownAt = Time.unscaledTime; rightDownPos = Input.mousePosition; rightDrag = false; }
            if (Input.GetMouseButton(1))
            {
                if (((Vector2)Input.mousePosition - rightDownPos).sqrMagnitude > 36f) rightDrag = true;
                if (rightDrag) target = new Vector2(-Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y")) * 0.6f / Mathf.Max(dt, 0.001f);
            }
            spinVel = Vector2.Lerp(spinVel, target, 1f - Mathf.Exp(-dt * 8f));
            spin = Quaternion.AngleAxis(spinVel.x * dt, Vector3.up) * Quaternion.AngleAxis(-spinVel.y * dt, Vector3.right) * spin;
            globe.localRotation = spin;

            // the point under the reticle, in the planet's frame, and the flag there if any
            Vector3 under = Quaternion.Inverse(spin) * Vector3.back;
            int flag = -1; float bestAng = FlagReach;
            for (int i = 0; i < D.orbitFlagDirs.Count; i++)
            {
                float ang = Vector3.Angle(under, D.orbitFlagDirs[i]);
                if (ang < bestAng) { bestAng = ang; flag = i; }
            }

            // left click on a flag: a bomb. Held down anywhere else: the scan reads the ground under the reticle
            // (a click on the buy button is not a scan)
            bool overUi = UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (Input.GetMouseButtonDown(0)) struckThisPress = overUi;
            if (Input.GetMouseButtonDown(0) && !overUi && flag >= 0) { Strike(flag); struckThisPress = true; flag = -1; }
            bool scanning = Input.GetMouseButton(0) && !struckThisPress;
            // scanning, [E] drops a bomb right under the reticle (no flag needed)
            if (scanning && Input.GetKeyDown(KeyCode.E)) StrikeAt(under);
            var sig = new float[3];
            scanK = Mathf.MoveTowards(scanK, scanning ? 1f : 0f, dt * (scanning ? 5f : 2.5f));
            float strongest = 0f;
            Color readCol = new Color(0.45f, 1f, 0.95f);
            if (scanning)
            {
                for (int k = 0; k < 3; k++) sig[k] = Field(k, under);
                strongest = Mathf.Max(sig[0], sig[1]);
                float sum = sig[0] + sig[1];
                if (sum > 0.05f) readCol = Color.Lerp(readCol, (KindColor[0] * sig[0] + KindColor[1] * sig[1]) / sum, Mathf.Clamp01(strongest * 1.6f));
                // a ring of the scan pulses out every beat (faster on a rich ground), the reticle kicks with it
                waveTimer -= dt;
                if (waveTimer <= 0f)
                {
                    waveTimer = Mathf.Lerp(0.55f, 0.3f, strongest);
                    int w = nextWave; nextWave = (nextWave + 1) % Waves;
                    waveAge[w] = 0f;
                    waveCol[w] = readCol;
                    punch = 1f;
                }
                beepTimer -= dt;
                if (beepTimer <= 0f)
                {
                    beepTimer = Mathf.Lerp(0.6f, 0.07f, strongest);
                    Sfx.Play(Sfx.Beep, 0.06f + 0.2f * strongest, 0.05f + 0.5f * strongest);
                }
                // a rich reading makes the view tremble a little
                if (strongest > 0.6f) shake = Mathf.Max(shake, 0.12f * (strongest - 0.6f) / 0.4f);
            }
            else waveTimer = 0f;
            // the view leans in while scanning
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, scanning ? 36.5f : 40f, 1f - Mathf.Exp(-dt * 4f));
            // the radar sweep turns in the reticle
            sweepAngle -= dt * 300f;
            sweep.localEulerAngles = new Vector3(0f, 0f, sweepAngle);
            sweepImg.color = new Color(readCol.r, readCol.g, readCol.b, 0.9f * scanK);
            // the rings: easing out over the read arc and a bit beyond, thinning and fading
            float reach = ArcPixels(Brush) * 2.6f;
            Vector2 centre = reticle.anchoredPosition;
            for (int i = 0; i < Waves; i++)
            {
                if (waveAge[i] < 0f) continue;
                waveAge[i] += dt / 0.9f;
                float k = Mathf.Clamp01(waveAge[i]);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                float size = Mathf.Lerp(70f, reach, e);
                waves[i].anchoredPosition = centre;
                waves[i].sizeDelta = new Vector2(size, size);
                var wc = waveCol[i]; wc.a = 0.95f * (1f - k) * (1f - k);
                waveImgs[i].color = wc;
                if (waveAge[i] >= 1f) { waveAge[i] = -1f; waveImgs[i].color = Color.clear; }
            }

            // a short right click (no drag): a flag where the reticle is, or pull out the one there
            if (Input.GetMouseButtonUp(1) && !rightDrag && Time.unscaledTime - rightDownAt < 0.35f)
            {
                if (flag >= 0)
                {
                    D.orbitFlagDirs.RemoveAt(flag);
                    if (flagObjs[flag]) Destroy(flagObjs[flag]);
                    flagObjs.RemoveAt(flag);
                    Sfx.Play(Sfx.Click, 0.4f);
                    Say((L.En ? "PROBE RECALLED." : "SONDE RAPPELÉE."));
                }
                else if (D.orbitFlagDirs.Count >= MaxFlags) { Sfx.Play(Sfx.Zap, 0.3f); Say((L.En ? $"{MaxFlags} PROBES AT MOST: RECALL ONE." : $"{MaxFlags} SONDES AU PLUS : RAPPELLES-EN UNE.")); }
                else
                {
                    D.orbitFlagDirs.Add(under);
                    var fo = PlantFlag(under);
                    flagObjs.Add(fo);
                    StartCoroutine(Land(fo.transform));
                    shake = Mathf.Max(shake, 0.15f);
                    Sfx.Play(Sfx.Clink, 0.5f, 0.1f);
                    Say((L.En ? "MARKER PROBE DEPLOYED." : "SONDE DE MARQUAGE POSÉE."));
                }
                Game.I.Save();
            }

            // the traces scroll; a small noise floor keeps them alive
            traceTimer -= dt;
            if (traceTimer <= 0f)
            {
                traceTimer = 0.035f;
                for (int k = 0; k < Shown; k++)
                {
                    for (int b = 0; b < Bars - 1; b++) trace[k, b] = trace[k, b + 1];
                    trace[k, Bars - 1] = Mathf.Clamp01(sig[k] * (0.88f + 0.24f * Random.value) + Random.value * 0.05f);
                    for (int b = 0; b < Bars; b++)
                    {
                        float v = trace[k, b];
                        bars[k, b].rectTransform.sizeDelta = new Vector2(6f, 1f + v * 54f);
                        var col = Color.Lerp(KindColor[k], Color.white, v * v * 0.5f * b / (float)Bars);
                        col.a = 0.25f + 0.75f * v * (0.4f + 0.6f * b / (float)Bars);
                        bars[k, b].color = col;
                    }
                }
            }

            bombsText.text = (L.En ? $"BOMBS  {D.orbitBombs}\n<size=15><color=#ffffff80>marker probes {D.orbitFlagDirs.Count}/{MaxFlags}</color></size>" : $"BOMBES  {D.orbitBombs}\n<size=15><color=#ffffff80>sondes de marquage {D.orbitFlagDirs.Count}/{MaxFlags}</color></size>");
            var bombDef = GameDB.Item(BombId);
            if (bombDef != null && buyButton)
            {
                bool can = Game.I.CanBuy(bombDef, out _);
                buyButton.interactable = can;
                buyLabel.text = can ? (L.En ? $"BUY A BOMB   {Game.I.Price(bombDef)} GRANTS" : $"ACHETER UNE BOMBE   {Game.I.Price(bombDef)} SUBV.")
                    : (L.En ? $"BUY A BOMB   <color=#ff8a70>{Game.I.Price(bombDef)} GRANTS</color>" : $"ACHETER UNE BOMBE   <color=#ff8a70>{Game.I.Price(bombDef)} SUBV.</color>");
            }
            punch = Mathf.MoveTowards(punch, 0f, dt * 4f);
            spinAngle -= dt * (20f + 140f * scanK);
            reticle.localEulerAngles = new Vector3(0f, 0f, spinAngle);
            reticleImg.color = flag >= 0 ? new Color(1f, 0.55f, 0.2f) : Color.Lerp(new Color(1f, 1f, 1f, 0.75f), readCol, scanK);
            float beat = flag >= 0 ? 0.06f * Mathf.Sin(Time.unscaledTime * 10f) - 0.12f : 0f;
            reticle.localScale = Vector3.one * (1f + beat + 0.16f * punch * punch + 0.06f * scanK);
            // the read-out: the numbers roll towards what is read, and jump when the ground gets richer
            for (int k = 0; k < 2; k++)
            {
                float before = shown[k];
                shown[k] = Mathf.Lerp(shown[k], sig[k], 1f - Mathf.Exp(-dt * 6f));
                if (scanning && sig[k] - before > 0.08f) readPunch = 1f;
            }
            readPunch = Mathf.MoveTowards(readPunch, 0f, dt * 3f);
            readout.rectTransform.localScale = Vector3.one * (1f + 0.18f * readPunch * readPunch);
            if (flag >= 0) readout.text = UI.Col(D.orbitBombs > 0 ? (L.En ? "TARGET MARKED" : "CIBLE MARQUÉE") : (L.En ? "TARGET MARKED — NO BOMB" : "CIBLE MARQUÉE — AUCUNE BOMBE"), new Color(1f, 0.55f, 0.2f));
            else if (scanK > 0.05f)
            {
                string a = UI.Col($"{KindName[0]} {shown[0] * 100f:0} %", KindColor[0]), b = UI.Col($"{KindName[1]} {shown[1] * 100f:0} %", KindColor[1]);
                readout.text = $"{a}        {b}";
            }
            else readout.text = "";
        }

        /// A marker probe coming down: the capsule drops out of the sky along the vertical, braking hard on its
        /// retro-rockets (a flickering flame under it) and settling on its legs; at touchdown the flame dies, a ring of
        /// dust blows out round it, the view gives a little jolt and its orange ring lights up on the ground.
        IEnumerator Land(Transform f)
        {
            var cap = f ? f.Find("Capsule") : null;
            var mark = f ? f.Find("Mark") : null;
            if (!cap) yield break;
            if (mark) mark.gameObject.SetActive(false);
            var flame = Art.MeshObject("Flame", cap, Art.Cone, Art.A.glowMaterial, new Vector3(0f, 0.15f, 0f), new Vector3(0.9f, 1.6f, 0.9f), Quaternion.Euler(180f, 0f, 0f));
            Art.NoShadows(flame);
            var fr = flame.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            Vector3 rest = cap.localPosition;
            const float fall = 1.3f, from = 9f;
            Sfx.Play(Sfx.Whoosh, 0.35f, 0.1f);
            for (float t = 0f; t < fall && cap; t += Time.unscaledDeltaTime)
            {
                float k = t / fall;
                float h = from * Mathf.Pow(1f - k, 3f);                       // fast at first, braking to a soft touchdown
                cap.localPosition = rest + Vector3.up * h;
                float burn = Mathf.Lerp(0.6f, 1.2f, k) * (0.8f + 0.4f * Random.value);
                flame.transform.localScale = new Vector3(0.9f, 1.6f * burn, 0.9f);
                mpb.SetColor("_Color", new Color(3f, 1.6f, 0.6f) * burn);
                fr.SetPropertyBlock(mpb);
                yield return null;
            }
            if (!cap) yield break;
            cap.localPosition = rest;
            Destroy(flame);
            // touchdown
            Sfx.Play(Sfx.Thud, 0.5f, 0.1f);
            shake = Mathf.Max(shake, 0.25f);
            var dust = Blast.Emitter("DustRing", f, Blast.Smoke, 30, 0f, true);
            Blast.Fade(dust, Blast.SmokeFade);
            Blast.Grow(dust, Blast.Curve(0f, 0.6f, 1f, 1.6f));
            Blast.Drag(dust, 0.8f);
            for (int k = 0; k < 18; k++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Blast.Puff1(dust, o * 0.2f + Vector3.up * 0.05f, o * Random.Range(0.6f, 1.1f) + Vector3.up * Random.Range(0f, 0.1f),
                    Random.Range(0.25f, 0.45f), Random.Range(1.2f, 1.8f), new Color(0.8f, 0.63f, 0.5f, 0.7f));
            }
            Destroy(dust.gameObject, 3f);
            if (mark)
            {
                mark.gameObject.SetActive(true);
                for (float t = 0f; t < 0.35f && mark; t += Time.unscaledDeltaTime)
                {
                    float k = t / 0.35f, s2 = 1f + 0.4f * Mathf.Sin(k * Mathf.PI) * (1f - k);
                    mark.localScale = new Vector3(1.1f * s2 * k, 0.08f, 1.1f * s2 * k);
                    yield return null;
                }
                if (mark) mark.localScale = new Vector3(1.1f, 0.08f, 1.1f);
            }
        }

        /// A target on the globe: a marker probe set down there, a small Colibri capsule (the UN's delivery capsule),
        /// its petals shut, a thin orange ring glowing on the ground round its feet.
        GameObject PlantFlag(Vector3 dir)
        {
            var f = new GameObject("Probe").transform;
            f.SetParent(markers, false);
            f.localPosition = dir * Radius;
            f.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var holder = new GameObject("Capsule").transform;
            holder.SetParent(f, false);
            holder.localScale = Vector3.one * 0.32f;
            var parts = Toy.Capsule(0, holder);
            if (parts.shield) parts.shield.gameObject.SetActive(false);          // dropped on the way down
            foreach (var c in f.GetComponentsInChildren<Collider>()) Destroy(c);
            var ring = Art.MeshObject("Mark", f, Art.Torus, Art.Emissive(new Color(1f, 0.45f, 0.15f), new Color(2.4f, 0.9f, 0.25f)),
                new Vector3(0f, 0.03f, 0f), new Vector3(1.1f, 0.08f, 1.1f));
            Art.NoShadows(ring);
            return f.gameObject;
        }

        /// A bomb on a flag: it yields what the fields hold there, and spends the ground round it.
        void Strike(int flag)
        {
            if (D.orbitBombs <= 0) { Sfx.Play(Sfx.Zap, 0.3f); Say((L.En ? "NO BOMB: ORDER ONE FROM THE UN." : "AUCUNE BOMBE : COMMANDE-EN À L'ONU.")); return; }
            Vector3 dir = D.orbitFlagDirs[flag];
            D.orbitFlagDirs.RemoveAt(flag);
            if (flagObjs[flag]) Destroy(flagObjs[flag]);
            flagObjs.RemoveAt(flag);
            StrikeAt(dir);
        }

        /// Buys one orbital bomb from the UN (subsidies), straight from the strike screen.
        void BuyBomb()
        {
            var def = GameDB.Item(BombId);
            if (def == null) return;
            if (!Game.I.Buy(def)) { Sfx.Play(Sfx.Zap, 0.3f); Say((L.En ? "NOT ENOUGH GRANTS." : "PAS ASSEZ DE SUBVENTIONS.")); return; }
            Say((L.En ? $"BOMB DELIVERED TO THE SATELLITE. IN STOCK: {D.orbitBombs}." : $"BOMBE LIVRÉE AU SATELLITE. EN STOCK : {D.orbitBombs}."));
            punch = 1f;
        }

        /// A bomb straight down on a point of the planet (a flag, or the reticle while scanning).
        void StrikeAt(Vector3 dir)
        {
            if (D.orbitBombs <= 0) { Sfx.Play(Sfx.Zap, 0.3f); Say((L.En ? "NO BOMB: ORDER ONE FROM THE UN." : "AUCUNE BOMBE : COMMANDE-EN À L'ONU.")); return; }
            var g = Game.I;
            var d = D;
            float water = Field(0, dir), nitro = Field(1, dir), art = Field(2, dir);
            Color c = DominantColor(dir);
            d.orbitBombs--;
            d.orbitStrikes.Add(dir);
            Scar(dir, c, true);
            Sfx.Play(Sfx.Thud, 0.8f, 0.1f);
            float kept = g.AddVapour(18f * water);
            if (water > 0.05f) g.AddAtmosphere(0f, 0f, 0.15f * water);
            float pa = 40f * nitro;
            d.n2 += pa;
            d.producedN2 += pa;
            string found = "";
            if (Random.value < art)
            {
                var pool = GameDB.Treasures.FindAll(t => t.rarity >= Rarity.Rare);
                var t = pool[Random.Range(0, pool.Count)];
                g.AddTreasure(t);
                found = (L.En ? $" ARTEFACT UNEARTHED: {t.name.ToUpperInvariant()}." : $" ARTEFACT DÉTERRÉ : {t.name.ToUpperInvariant()}.");
                Sfx.Play(Sfx.Fanfare, 0.5f);
            }
            Say(water + nitro + art < 0.08f ? (L.En ? "STRIKE INTO THE VOID: NOTHING AT THIS SPOT." : "FRAPPE DANS LE VIDE : RIEN À CET ENDROIT.")
                : (L.En ? $"STRIKE: +{kept:0.0} PA OF VAPOUR, +{pa:0} PA OF NITROGEN.{found}" : $"FRAPPE : +{kept:0.0} PA DE VAPEUR, +{pa:0} PA D'AZOTE.{found}"));
            g.RaiseChanged();
            g.Save();
        }

        /// The mark a strike leaves: a crater dug into the planet itself (its relief lit by the planet's light as the
        /// globe turns), and at the strike the blast, the crater appearing under the flash.
        void Scar(Vector3 dir, Color c, bool flash)
        {
            if (flash) StartCoroutine(DigUnderFlash(dir, c));
            else { Dig(dir, c); ApplySurface(); }
        }

        System.Collections.IEnumerator DigUnderFlash(Vector3 dir, Color c)
        {
            StartCoroutine(GlobeBlast(dir, c));
            yield return new WaitForSecondsRealtime(0.12f);
            Dig(dir, c);
            ApplySurface();
        }

        // ------------------------------------------------------------------ the craters

        Texture2D surface, relief;
        Color32[] surfacePx;
        float[] heights;
        const int MapW = 1024, MapH = 512;
        const float CraterR = 0.058f;         // radians (about 3.3 degrees of arc): the bowl's radius

        /// This game's Mars: a copy of the title map (which stays untouched) and a flat height map.
        void MakeSurface()
        {
            var src = TitleScreen.MarsTexture();
            surfacePx = src.GetPixels32();
            Destroy(src);
            surface = new Texture2D(MapW, MapH, TextureFormat.RGB24, true) { name = "OrbitMars", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, anisoLevel = 4 };
            relief = new Texture2D(MapW, MapH, TextureFormat.RHalf, false, true) { name = "OrbitRelief", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            heights = new float[MapW * MapH];
        }

        void ApplySurface()
        {
            surface.SetPixels32(surfacePx);
            surface.Apply(true);
            var hp = new Color[heights.Length];
            for (int i = 0; i < hp.Length; i++) hp[i] = new Color(heights[i], 0f, 0f, 1f);
            relief.SetPixels(hp);
            relief.Apply(false);
        }

        static Vector3 MapDir(float lat, float lon) => new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));

        /// Digs one crater where a bomb fell (dir: the globe's frame, the same as the map's sphere): a bowl with a
        /// raised rim and a small central peak, its outline a little irregular; on the map a dark scorched floor,
        /// a pale blanket of ejecta streaked with rays, faintly tinted by what was there (frost, nitrate salts or
        /// the glint of metal).
        void Dig(Vector3 dir, Color kind)
        {
            dir.Normalize();
            float clat = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f));
            float clon = Mathf.Atan2(dir.z, dir.x);
            if (clon < 0f) clon += Mathf.PI * 2f;
            var e0 = Vector3.Cross(Vector3.up, dir);
            e0 = e0.sqrMagnitude < 1e-4f ? Vector3.right : e0.normalized;
            var e1 = Vector3.Cross(dir, e0);
            var rnd = new System.Random(Mathf.RoundToInt(dir.x * 9973f) ^ Mathf.RoundToInt(dir.y * 7919f) * 31 ^ Mathf.RoundToInt(dir.z * 6007f) * 17);
            float ph1 = (float)rnd.NextDouble() * 6.283f, ph2 = (float)rnd.NextDouble() * 6.283f, rayPh = (float)rnd.NextDouble() * 6.283f;
            int rays = 7 + rnd.Next(5);
            const float Depth = 0.016f, RimH = 0.0045f, Reach = 2.6f;
            Color frost = Color.Lerp(new Color(0.9f, 0.86f, 0.8f), kind, 0.35f);

            float span = CraterR * Reach;
            int y0 = Mathf.Max(0, (int)((clat - span + Mathf.PI / 2f) / Mathf.PI * MapH) - 1);
            int y1 = Mathf.Min(MapH - 1, (int)((clat + span + Mathf.PI / 2f) / Mathf.PI * MapH) + 1);
            float lspan = span / Mathf.Max(0.12f, Mathf.Cos(clat));
            int xs = (int)((clon - lspan) / (Mathf.PI * 2f) * MapW) - 1, xe = (int)((clon + lspan) / (Mathf.PI * 2f) * MapW) + 1;
            for (int y = y0; y <= y1; y++)
            {
                float lat = (y + 0.5f) / MapH * Mathf.PI - Mathf.PI / 2f;
                for (int xx = xs; xx <= xe; xx++)
                {
                    int x = ((xx % MapW) + MapW) % MapW;
                    float lon = (x + 0.5f) / MapW * Mathf.PI * 2f;
                    var p = MapDir(lat, lon);
                    float ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(p, dir), -1f, 1f));
                    if (ang > span) continue;
                    float th = Mathf.Atan2(Vector3.Dot(p, e1), Vector3.Dot(p, e0));
                    float r = CraterR * (1f + 0.07f * Mathf.Sin(3f * th + ph1) + 0.04f * Mathf.Sin(7f * th + ph2));
                    float u = ang / r;                                              // 0 centre, 1 rim
                    // the relief (planet radii)
                    float h = u < 1f ? -Depth * (1f - u * u) + RimH * Mathf.Exp(-(u - 1f) * (u - 1f) / 0.03f)
                                     : RimH / (u * u * u) * Mathf.Clamp01((Reach - u) / 0.6f);
                    h += 0.22f * Depth * Mathf.Exp(-u * u / 0.025f);               // the central peak
                    int k = y * MapW + x;
                    heights[k] += h;
                    // the colours
                    Color col = surfacePx[k];
                    if (u < 1f)
                        col *= Mathf.Lerp(0.74f, 0.97f, u);                                         // scorched floor (the relief does the rest)
                    else
                    {
                        float ray = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(th * rays + rayPh + 0.6f * Mathf.Sin(th * 3f))), 10f);
                        float blanket = Mathf.Exp(-(u - 1f) * 2f) * 0.5f + ray * Mathf.Exp(-(u - 1f) * 1.1f) * 0.35f;
                        blanket *= Mathf.Clamp01((Reach - u) / 0.5f);
                        Color pale = col * 1.25f * 0.8f + frost * 0.2f;                          // the ground thrown out, paler
                        col = Color.Lerp(col, pale, blanket * 0.5f);
                        col *= 1f + 0.12f * Mathf.Exp(-(u - 1f) * (u - 1f) / 0.02f);              // the rim's crest
                    }
                    surfacePx[k] = col;
                }
            }
        }

        /// A launch seen from orbit (Mars is small: it shows). A white flash, a shock ring racing over the ground, sparks
        /// thrown out and falling back, a ring of dust, then a plume of smoke climbing and spreading, which the planet
        /// carries round as it turns.
        IEnumerator GlobeBlast(Vector3 dir, Color c)
        {
            Color hot = Color.Lerp(c, new Color(1f, 0.8f, 0.5f), 0.55f);
            var holder = new GameObject("Blast").transform;
            holder.SetParent(markers, false);
            holder.localPosition = dir * Radius;
            holder.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            var flash = Art.Prim(PrimitiveType.Sphere, "Flash", holder, Art.A.glowMaterial, Vector3.zero, Vector3.one * 0.4f);
            var fr = flash.GetComponent<Renderer>();
            var mpb = new MaterialPropertyBlock();
            var ringMat = new Material(Art.A.glowMaterial);
            ringMat.SetFloat("_Rim", 1f);
            var ring = Art.MeshObject("ShockRing", holder, SoapFilm.FineSphere, ringMat, Vector3.zero, Vector3.one * 0.1f);
            // the particles live in the globe's frame: they turn with it
            var fire = Blast.Emitter("Fire", holder, Blast.Fire, 80, 0f, true);
            Blast.Fade(fire, Blast.FireFade);
            Blast.Grow(fire, Blast.Curve(0f, 0.6f, 0.3f, 1.2f, 1f, 1.6f));
            Blast.Drag(fire, 1.2f);
            var smoke = Blast.Emitter("Smoke", holder, Blast.Smoke, 160, 0f, true);
            Blast.Fade(smoke, Blast.SmokeFade);
            Blast.Grow(smoke, Blast.Curve(0f, 0.5f, 0.25f, 1f, 1f, 2.3f));
            Blast.Drag(smoke, 0.6f);
            var sparks = Blast.Emitter("Sparks", holder, Blast.Fire, 80, 0f, true);
            Blast.Fade(sparks, Blast.Grad(new[] { new Color(1f, 0.9f, 0.6f), new Color(1f, 0.4f, 0.1f) }, new[] { 0f, 1f }, new[] { 1f, 0f }, new[] { 0.5f, 1f }));
            var pull = sparks.forceOverLifetime;
            pull.enabled = true;
            pull.space = ParticleSystemSimulationSpace.Local;
            pull.x = 0f; pull.y = -9f; pull.z = 0f;
            var dust = Blast.Emitter("DustRing", holder, Blast.Smoke, 60, 0f, true);
            Blast.Fade(dust, Blast.SmokeFade);
            Blast.Grow(dust, Blast.Curve(0f, 0.6f, 1f, 1.6f));
            Blast.Drag(dust, 0.8f);

            for (int k = 0; k < 18; k++)
                Blast.Puff1(fire, Random.insideUnitSphere * 0.3f + Vector3.up * 0.15f, Random.onUnitSphere * 0.7f + Vector3.up * Random.Range(0.6f, 1.4f),
                    Random.Range(1.4f, 2.4f), Random.Range(1.2f, 2.2f), hot);
            for (int k = 0; k < 36; k++)
            {
                Vector3 d = Random.onUnitSphere;
                d.y = Mathf.Abs(d.y) * 0.8f + 0.25f;
                Blast.Puff1(sparks, Vector3.up * 0.1f, d.normalized * Random.Range(2.5f, 5.5f), Random.Range(0.08f, 0.18f), Random.Range(0.7f, 1.3f), Color.white);
            }
            for (int k = 0; k < 44; k++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                var o = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Blast.Puff1(dust, o * Random.Range(0.2f, 0.5f) + Vector3.up * 0.06f, o * Random.Range(1.6f, 2.6f) + Vector3.up * Random.Range(0f, 0.15f),
                    Random.Range(0.9f, 1.6f), Random.Range(2.6f, 3.8f), new Color(0.8f, 0.63f, 0.5f, 0.75f));
            }
            shake = 0.6f;
            float acc = 0f;
            Color dark = new Color(0.68f, 0.6f, 0.54f, 0.88f);              // a light dust-and-smoke plume over the red ground
            for (float t = 0f; t < 3.2f; t += Time.deltaTime)
            {
                float f = Mathf.Clamp01(t / 0.25f);
                flash.transform.localScale = Vector3.one * Mathf.Lerp(0.4f, 3.6f, 1f - (1f - f) * (1f - f));
                mpb.SetColor("_Color", new Color(hot.r, hot.g, hot.b) * 9f * Mathf.Exp(-t * 3f));
                fr.SetPropertyBlock(mpb);
                float rk = Mathf.Clamp01(t / 2.2f);
                float rr = Mathf.Lerp(0.2f, 4.2f, 1f - Mathf.Pow(1f - rk, 2.5f));
                ring.transform.localScale = new Vector3(rr, rr * 0.12f, rr);
                ringMat.SetColor("_Color", new Color(1f, 0.92f, 0.8f) * 3.2f * (1f - rk));
                // the plume: smoke climbing out of the crater, lit by the fire at first
                acc += Time.deltaTime;
                while (t < 2.8f && acc > 1f / 20f)
                {
                    acc -= 1f / 20f;
                    Color sc = Color.Lerp(new Color(0.95f, 0.6f, 0.32f, 0.9f), dark, Mathf.Clamp01(t / 1.2f));
                    Blast.Puff1(smoke, new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0.1f, 0.4f), Random.Range(-0.25f, 0.25f)),
                        Vector3.up * Random.Range(0.7f, 1.4f) + Random.insideUnitSphere * 0.3f, Random.Range(1.2f, 2.2f), Random.Range(7f, 10f), sc);
                }
                yield return null;
            }
            Destroy(flash);
            Destroy(ring);
            Destroy(ringMat, 0.1f);
            Destroy(holder.gameObject, 10f);
        }
    }
}
