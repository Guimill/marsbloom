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
        public const int MaxProbes = 5;

        enum Kind { Ice, Nitrogen, Artifact }
        struct Deposit { public Vector3 dir; public Kind kind; public float strength; }

        static readonly string[] KindName = { "GLACE", "AZOTE", "ARTEFACT" };
        static readonly Color[] KindColor = { new Color(0.45f, 0.85f, 1f), new Color(0.55f, 1f, 0.45f), new Color(1f, 0.8f, 0.3f) };
        static readonly string[] Payload = { "BOMBE THERMIQUE", "IMPACTEUR", "SONDE DE RÉCUPÉRATION" };

        // ---- the planet, far from the world (only the orbit camera sees it)
        static readonly Vector3 Origin = new Vector3(0f, -12000f, 0f);
        const float Radius = 16f;
        const float CamDist = 66f;      // the whole globe in view, with a margin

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
            graph.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(980f, 230f));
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

        void End()
        {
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

        /// The mark a launch leaves on the globe: a flash, then a small dark crater rimmed in the deposit's colour.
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
            if (flash)
            {
                var f = Art.Prim(PrimitiveType.Sphere, "Flash", markers, Art.Emissive(c, c * 6f), at, Vector3.one * 2.2f);
                Destroy(f.GetComponent<Collider>());
                f.AddComponent<Fade>();
            }
        }

        class Fade : MonoBehaviour
        {
            float t;
            void Update()
            {
                t += Time.unscaledDeltaTime;
                transform.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.1f, t / 0.8f);
                if (t > 0.8f) Destroy(gameObject);
            }
        }
    }
}
