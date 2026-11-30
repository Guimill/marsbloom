using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The orbital scanner (ship terminal): the whole of Mars seen from the relay satellite, a way to pass the time
    /// while a dust storm pins the commander in the cabin. Turn the globe, watch the three signal traces at the
    /// bottom (ice, nitrogen, artefacts) spike as the reticle passes over a hidden deposit, and fire on it:
    /// a thermal bomb on an ice field (water vapour), an impactor on a nitrate field (nitrogen), a recovery probe
    /// on an artefact (a rare find for the collection). Launches are limited; every dust storm refills them.
    public class OrbitalScan : MonoBehaviour
    {
        public static OrbitalScan I;
        public static bool Active => I && I.active;
        /// The frame [Échap] closed it (that key press must not open the pause menu as well).
        public static int ClosedFrame = -1;
        public const int MaxProbes = 5;

        enum Kind { Ice, Nitrogen, Artifact }
        struct Deposit { public Vector3 dir; public Kind kind; public float strength; }

        static readonly string[] KindName = { "GLACE", "AZOTE", "ARTEFACT" };
        static readonly Color[] KindColor = { new Color(0.45f, 0.85f, 1f), new Color(0.55f, 1f, 0.45f), new Color(1f, 0.8f, 0.3f) };
        static readonly string[] Payload = { "BOMBE THERMIQUE", "IMPACTEUR", "SONDE DE RÉCUPÉRATION" };

        // ---- the planet, far from the world (only the orbit camera sees it)
        static readonly Vector3 Origin = new Vector3(0f, -12000f, 0f);
        const float Radius = 16f;
        const float CamDist = 75f;      // the whole globe in view, clear of the panels: a round planet
        const float ShiftY = 0.15f;     // the globe sits a little above the middle of the screen (the signal traces below it)
        float shake;

        bool active;
        Camera cam;
        Transform globe, markers;
        GameObject canvas;
        List<Deposit> deposits;
        Quaternion spin = Quaternion.Euler(20f, 0f, 0f);
        Vector2 spinVel;

        // ---- UI
        Text probesText, readout, keysLine, log;
        RectTransform reticle;
        Image[] reticleParts;
        const int Bars = 96;
        readonly Image[,] bars = new Image[3, Bars];
        readonly float[,] trace = new float[3, Bars];
        float traceTimer, beepTimer;
        readonly List<string> lines = new List<string>();

        public static void Open()
        {
            if (!I) I = new GameObject("OrbitalScan").AddComponent<OrbitalScan>();
            I.Begin();
        }

        // ------------------------------------------------------------------ the hidden deposits

        /// Always the same planet for a given game: the deposits are drawn from a fixed seed; the ones already
        /// fired on are kept in the save.
        void MakeDeposits()
        {
            deposits = new List<Deposit>();
            var rng = new System.Random(73311);
            Kind[] order = { Kind.Ice, Kind.Nitrogen, Kind.Ice, Kind.Nitrogen, Kind.Artifact };
            for (int i = 0; i < 40; i++)
            {
                // uniform on the sphere
                float z = (float)rng.NextDouble() * 2f - 1f, a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt(1f - z * z);
                var k = order[i % order.Length];
                deposits.Add(new Deposit { dir = new Vector3(r * Mathf.Cos(a), z, r * Mathf.Sin(a)), kind = k, strength = 0.55f + 0.45f * (float)rng.NextDouble() });
            }
        }

        bool Spent(int i) => Game.I.Data.orbitHits.Contains(i);

        // ------------------------------------------------------------------ building

        void Build()
        {
            MakeDeposits();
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
            mat.SetTexture("_MainTex", TitleScreen.MarsTexture());
            mat.SetTexture("_BaseMap", TitleScreen.MarsTexture());
            mat.SetVector("_LightDir", new Vector3(-0.55f, 0.35f, -0.75f).normalized);
            Art.MeshObject("Mars", globe, TitleScreen.SphereMesh(128, 64), mat, Vector3.zero, Vector3.one * Radius);
            markers = new GameObject("Markers").transform;
            markers.SetParent(globe, false);
            for (int i = 0; i < deposits.Count; i++) if (Spent(i)) Scar(i, false);

            BuildUI();
        }

        void BuildUI()
        {
            var c = HUD.CreateCanvas("OrbitalScan", 16);
            canvas = c.gameObject;
            var root = canvas.transform;
            Codex.Header(root, "SCANNER ORBITAL  <size=18><color=#ffffff88>//  SATELLITE RELAIS ONU · MARS ENTIÈRE</color></size>");

            // reticle: four brackets and a dot, in the middle of the globe
            reticle = UI.Rect("Reticle", root);
            reticle.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            Codex.Brackets(reticle, 16f);
            var dot = UI.Panel(reticle, "Dot", Color.white);
            dot.sprite = null;
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
            reticleParts = reticle.GetComponentsInChildren<Image>();

            readout = UI.Label(root, "", 22, UI.Text, TextAnchor.UpperCenter, FontStyle.Bold);
            readout.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(700f, 60f));
            readout.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);

            // the three signal traces, bottom centre
            var graph = Codex.Frame(root, "Signals");
            graph.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(980f, 230f));
            var head = Codex.TsoLine(graph.transform, "SPECTROMÈTRE ─── SIGNAUX SOUS LE RÉTICULE", 15);
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(900f, 22f));
            const float rowH = 56f, barW = 8f;
            for (int k = 0; k < 3; k++)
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

            // right: probes left, the log of launches
            var side = Codex.Frame(root, "Probes");
            side.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-30f, 40f), new Vector2(380f, 420f));
            probesText = UI.Label(side.transform, "", 30, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            probesText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(350f, 80f));
            var legend = UI.Label(side.transform,
                UI.Col("GLACE", KindColor[0]) + " → bombe thermique : vapeur d'eau\n" +
                UI.Col("AZOTE", KindColor[1]) + " → impacteur : azote\n" +
                UI.Col("ARTEFACT", KindColor[2]) + " → sonde : trésor rare", 16, UI.Text, TextAnchor.UpperLeft);
            legend.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -100f), new Vector2(350f, 80f));
            log = UI.Label(side.transform, "", 15, Codex.Faint, TextAnchor.UpperLeft);
            log.font = Codex.Mono;
            log.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -190f), new Vector2(350f, 220f));

            keysLine = Codex.TsoLine(root, "ZQSD / CLIC D=TOURNER MARS   CLIC G=LANCER SUR LE SIGNAL   ÉCHAP=TERMINAL", 16);
            keysLine.alignment = TextAnchor.MiddleCenter;
            keysLine.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(1500f, 24f));
            canvas.SetActive(false);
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
            Say(Game.I.Data.orbitProbes > 0 ? "LIAISON ÉTABLIE. BALAYAGE EN COURS." : "AUCUNE SONDE : RECHARGE À LA PROCHAINE TEMPÊTE.");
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
            readout.rectTransform.anchoredPosition = new Vector2(0f, y - 60f);
        }

        void End()
        {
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
            if (lines.Count > 9) lines.RemoveAt(lines.Count - 1);
            log.text = string.Join("\n", lines);
        }

        // ------------------------------------------------------------------ play

        void Update()
        {
            if (!active) return;
            float dt = Time.unscaledDeltaTime;
            if (UI.Paused) return;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { End(); return; }
            Frame();
            // a launch shakes the view a little
            shake = Mathf.Max(0f, shake - dt);
            cam.transform.localPosition = new Vector3(0f, 0f, -CamDist) + (shake > 0f ? Random.insideUnitSphere * 0.35f * shake : Vector3.zero);

            // turning the planet: keys (ZQSD / WASD / arrows) or the right mouse button, with a little inertia
            Vector2 input = Vector2.zero;
            if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            Vector2 target = input * 55f;
            if (Input.GetMouseButton(1)) target = new Vector2(-Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y")) * 0.6f / Mathf.Max(dt, 0.001f);
            spinVel = Vector2.Lerp(spinVel, target, 1f - Mathf.Exp(-dt * 8f));
            spin = Quaternion.AngleAxis(spinVel.x * dt, Vector3.up) * Quaternion.AngleAxis(-spinVel.y * dt, Vector3.right) * spin;
            globe.localRotation = spin;

            // what is under the reticle: the point of the globe facing the camera, in the planet's frame
            Vector3 under = Quaternion.Inverse(spin) * Vector3.back;
            var sig = new float[3];
            int best = -1; float bestAng = 999f;
            for (int i = 0; i < deposits.Count; i++)
            {
                if (Spent(i)) continue;
                var dp = deposits[i];
                float ang = Vector3.Angle(under, dp.dir);
                float width = dp.kind == Kind.Artifact ? 5f : 8f;
                sig[(int)dp.kind] = Mathf.Max(sig[(int)dp.kind], dp.strength * Mathf.Exp(-(ang / width) * (ang / width)));
                if (ang < bestAng) { bestAng = ang; best = i; }
            }
            bool locked = best >= 0 && bestAng < (deposits[best].kind == Kind.Artifact ? 2.6f : 4f);

            // the traces scroll; a small noise floor keeps them alive
            traceTimer -= dt;
            if (traceTimer <= 0f)
            {
                traceTimer = 0.035f;
                for (int k = 0; k < 3; k++)
                {
                    for (int b = 0; b < Bars - 1; b++) trace[k, b] = trace[k, b + 1];
                    trace[k, Bars - 1] = Mathf.Clamp01(sig[k] * (0.85f + 0.3f * Random.value) + Random.value * 0.06f);
                    for (int b = 0; b < Bars; b++)
                    {
                        float v = trace[k, b];
                        bars[k, b].rectTransform.sizeDelta = new Vector2(6f, 1f + v * 54f);
                        var col = KindColor[k]; col.a = 0.25f + 0.75f * v * (0.4f + 0.6f * b / (float)Bars);
                        bars[k, b].color = col;
                    }
                }
            }
            // the scanner beeps faster as a signal grows
            float strongest = Mathf.Max(sig[0], Mathf.Max(sig[1], sig[2]));
            beepTimer -= dt;
            if (strongest > 0.15f && beepTimer <= 0f)
            {
                beepTimer = Mathf.Lerp(0.7f, 0.08f, strongest);
                Sfx.Play(Sfx.Beep, 0.08f + 0.2f * strongest, 0f);
            }

            var d = Game.I.Data;
            probesText.text = $"SONDES  {d.orbitProbes} / {MaxProbes}\n<size=15><color=#ffffff80>rechargées à chaque tempête de poussière</color></size>";
            Color rc = locked ? KindColor[(int)deposits[best].kind] : new Color(1f, 1f, 1f, 0.7f);
            foreach (var p in reticleParts) p.color = rc;
            reticle.localScale = Vector3.one * (locked ? 0.85f + 0.08f * Mathf.Sin(Time.unscaledTime * 10f) : 1f);
            if (locked)
            {
                var k = deposits[best].kind;
                readout.text = UI.Col($"{KindName[(int)k]} — SIGNAL {Mathf.RoundToInt(deposits[best].strength * 100f)} %", KindColor[(int)k])
                    + $"\n<size=17>{(d.orbitProbes > 0 ? "[CLIC GAUCHE] " + Payload[(int)k] : "plus de sonde")}</size>";
            }
            else readout.text = strongest > 0.2f ? "<size=18><color=#ffffffaa>signal proche… affine le réticule</color></size>" : "";

            if (Input.GetMouseButtonDown(0))
            {
                if (d.orbitProbes <= 0) { Sfx.Play(Sfx.Zap, 0.3f); Say("AUCUNE SONDE DISPONIBLE."); }
                else if (!locked) { d.orbitProbes--; Sfx.Play(Sfx.Whoosh, 0.4f, 0.1f); Say("TIR DANS LE VIDE : RIEN SOUS LE RÉTICULE."); Game.I.Save(); }
                else Fire(best);
            }
        }

        void Fire(int i)
        {
            var g = Game.I;
            var d = g.Data;
            var dp = deposits[i];
            d.orbitProbes--;
            d.orbitHits.Add(i);
            Scar(i, true);
            Sfx.Play(Sfx.Thud, 0.8f, 0.1f);
            switch (dp.kind)
            {
                case Kind.Ice:
                {
                    float kept = g.AddVapour(14f * dp.strength);
                    g.AddAtmosphere(0f, 0f, 0.15f * dp.strength);
                    Say($"BOMBE THERMIQUE : CHAMP DE GLACE VAPORISÉ. +{kept:0.0} PA DE VAPEUR.");
                    break;
                }
                case Kind.Nitrogen:
                {
                    float pa = 32f * dp.strength;
                    d.n2 += pa;
                    d.producedN2 += pa;
                    Say($"IMPACT SUR LES NITRATES : +{pa:0} PA D'AZOTE.");
                    break;
                }
                default:
                {
                    var pool = GameDB.Treasures.FindAll(t => t.rarity >= Rarity.Rare);
                    var t = pool[Random.Range(0, pool.Count)];
                    g.AddTreasure(t);
                    Say($"SONDE RÉCUPÉRÉE : {t.name.ToUpperInvariant()} ({GameDB.RarityName[(int)t.rarity].ToUpperInvariant()}).");
                    Sfx.Play(Sfx.Fanfare, 0.5f);
                    break;
                }
            }
            g.RaiseChanged();
            g.Save();
        }

        /// The mark a launch leaves on the globe: a small dark crater rimmed in the deposit's colour (and, at the launch,
        /// the blast).
        void Scar(int i, bool flash)
        {
            var dp = deposits[i];
            var c = KindColor[(int)dp.kind];
            var at = dp.dir * Radius * 1.002f;
            var rot = Quaternion.FromToRotation(Vector3.up, dp.dir);
            var rim = Art.Prim(PrimitiveType.Cylinder, "ScarRim", markers, Art.Emissive(c * 0.4f, c * 1.2f), at, new Vector3(0.75f, 0.02f, 0.75f), false, rot);
            var hole = Art.Prim(PrimitiveType.Cylinder, "Scar", markers, Art.Lit(new Color(0.12f, 0.07f, 0.05f), 0.1f), at + dp.dir * 0.01f, new Vector3(0.55f, 0.02f, 0.55f), false, rot);
            Destroy(rim.GetComponent<Collider>());
            Destroy(hole.GetComponent<Collider>());
            if (flash) StartCoroutine(GlobeBlast(i));
        }

        /// A launch seen from orbit (Mars is small: it shows). A white flash, a shock ring racing over the ground, sparks
        /// thrown out and falling back, a ring of dust, then a plume of smoke climbing and spreading, which the planet
        /// carries round as it turns.
        IEnumerator GlobeBlast(int i)
        {
            var dp = deposits[i];
            Color c = KindColor[(int)dp.kind];
            Color hot = Color.Lerp(c, new Color(1f, 0.8f, 0.5f), 0.55f);
            var holder = new GameObject("Blast").transform;
            holder.SetParent(markers, false);
            holder.localPosition = dp.dir * Radius;
            holder.localRotation = Quaternion.FromToRotation(Vector3.up, dp.dir);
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
