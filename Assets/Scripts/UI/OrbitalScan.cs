using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Orbital strike command (ship terminal): the whole of Mars seen from the relay satellite. Turn the globe; the
    /// round reticle stays on its middle. A click sends a scan out round the reticle (held down, it keeps scanning):
    /// the hidden sources it sweeps over light up on the globe (ice, nitrates, artefacts). A short right click on a
    /// source found plants a flag on it (again to pull it out). With orbital bombs bought from the UN, a click on a
    /// flag drops one: on an ice field it vaporises the ice (water vapour), on nitrates it frees nitrogen, on an
    /// artefact it digs out a rare find for the collection.
    public class OrbitalScan : MonoBehaviour
    {
        public static OrbitalScan I;
        public static bool Active => I && I.active;
        /// The frame [Échap] closed it (that key press must not open the pause menu as well).
        public static int ClosedFrame = -1;
        public const string BombId = "orbital_bomb";

        enum Kind { Ice, Nitrogen, Artifact }
        struct Deposit { public Vector3 dir; public Kind kind; public float strength; }

        static readonly string[] KindName = { "GLACE", "AZOTE", "ARTEFACT" };
        static readonly Color[] KindColor = { new Color(0.45f, 0.85f, 1f), new Color(0.55f, 1f, 0.45f), new Color(1f, 0.8f, 0.3f) };

        // ---- the planet, far from the world (only the orbit camera sees it)
        static readonly Vector3 Origin = new Vector3(0f, -12000f, 0f);
        const float Radius = 16f;
        const float CamDist = 75f;      // the whole globe in view, clear of the panels: a round planet
        const float ShiftY = 0.15f;     // the globe sits a little above the middle of the screen
        const float ScanReach = 22f;    // degrees of arc a scan sweeps round the reticle
        const float AimReach = 4.5f;    // degrees: what counts as "under the reticle"
        float shake;

        bool active;
        Camera cam;
        Transform globe, markers;
        GameObject canvas;
        List<Deposit> deposits;
        Quaternion spin = Quaternion.Euler(20f, 0f, 0f);
        Vector2 spinVel;
        readonly Dictionary<int, Transform> blips = new Dictionary<int, Transform>();
        readonly Dictionary<int, GameObject> flags = new Dictionary<int, GameObject>();

        // ---- UI
        Text bombsText, readout, log;
        RectTransform reticle, wave;
        RawImage reticleImg, waveImg;
        float waveT = -1f, scanTimer, rightDownAt;
        Vector2 rightDownPos;
        bool rightDrag;
        readonly List<string> lines = new List<string>();

        public static void Open()
        {
            if (!I) I = new GameObject("OrbitalScan").AddComponent<OrbitalScan>();
            I.Begin();
        }

        // ------------------------------------------------------------------ the hidden deposits

        /// Always the same planet for a given game: the deposits are drawn from a fixed seed; the ones found, flagged
        /// and struck are kept in the save.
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

        static GameData D => Game.I.Data;
        bool Spent(int i) => D.orbitHits.Contains(i);
        bool Found(int i) => D.orbitFound.Contains(i);
        bool Flagged(int i) => D.orbitFlags.Contains(i);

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
            for (int i = 0; i < deposits.Count; i++)
            {
                if (Spent(i)) { Scar(i, false); continue; }
                if (Found(i)) Blip(i);
                if (Flagged(i)) PlantFlag(i);
            }

            BuildUI();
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
                    // four ticks pointing in, at the compass points
                    bool tick = (Mathf.Abs(dx) < 0.012f || Mathf.Abs(dy) < 0.012f) && r > 0.74f && r < 0.9f;
                    if (tick) a = Mathf.Max(a, 0.9f);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            ringTex.SetPixels32(px);
            ringTex.Apply();
            return ringTex;
        }

        void BuildUI()
        {
            var c = HUD.CreateCanvas("OrbitalScan", 16);
            canvas = c.gameObject;
            var root = canvas.transform;
            Codex.Header(root, "FRAPPE ORBITALE  <size=18><color=#ffffff88>//  SATELLITE RELAIS ONU · MARS ENTIÈRE</color></size>");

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
            wave = UI.Rect("ScanWave", reticle);
            wave.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(84f, 84f));
            waveImg = wave.gameObject.AddComponent<RawImage>();
            waveImg.texture = RingTexture();
            waveImg.raycastTarget = false;
            waveImg.color = Color.clear;

            readout = UI.Label(root, "", 22, UI.Text, TextAnchor.UpperCenter, FontStyle.Bold);
            readout.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(700f, 60f));
            readout.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);

            // right: the bombs in store, the log
            var side = Codex.Frame(root, "Strike");
            side.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-30f, 40f), new Vector2(380f, 360f));
            bombsText = UI.Label(side.transform, "", 28, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            bombsText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -14f), new Vector2(350f, 80f));
            log = UI.Label(side.transform, "", 15, Codex.Faint, TextAnchor.UpperLeft);
            log.font = Codex.Mono;
            log.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -100f), new Vector2(350f, 250f));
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
            Say("LIAISON ÉTABLIE.");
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

            // what lies under the reticle: the nearest source found (and not struck yet), if close enough
            Vector3 under = Quaternion.Inverse(spin) * Vector3.back;
            int aimed = -1; float bestAng = AimReach;
            for (int i = 0; i < deposits.Count; i++)
            {
                if (Spent(i) || !Found(i)) continue;
                float ang = Vector3.Angle(under, deposits[i].dir);
                if (ang < bestAng) { bestAng = ang; aimed = i; }
            }

            // left click: on a flag, a bomb; anywhere else, a scan (held down, it keeps scanning)
            if (Input.GetMouseButtonDown(0) && aimed >= 0 && Flagged(aimed)) Strike(aimed);
            else if (Input.GetMouseButton(0) && !(aimed >= 0 && Flagged(aimed)))
            {
                scanTimer -= dt;
                if (Input.GetMouseButtonDown(0) || scanTimer <= 0f) { scanTimer = 0.75f; Scan(under); }
            }
            else scanTimer = 0f;
            // a short right click (no drag): plant a flag on the source under the reticle, or pull it out
            if (Input.GetMouseButtonUp(1) && !rightDrag && Time.unscaledTime - rightDownAt < 0.35f)
            {
                if (aimed >= 0) ToggleFlag(aimed);
                else { Sfx.Play(Sfx.Click, 0.3f); Say("RIEN À MARQUER ICI : SCANNE D'ABORD."); }
            }

            // the scan wave: a ring growing out of the reticle over the swept arc, fading
            if (waveT >= 0f)
            {
                waveT += dt / 0.7f;
                float k = Mathf.Clamp01(waveT);
                float size = Mathf.Lerp(84f, ArcPixels(ScanReach) * 2f, 1f - (1f - k) * (1f - k));
                wave.sizeDelta = new Vector2(size, size);
                waveImg.color = new Color(0.45f, 1f, 0.95f, 0.9f * (1f - k));
                if (waveT >= 1f) { waveT = -1f; waveImg.color = Color.clear; }
            }
            // the sources found pulse softly on the globe
            float pulse = 1f + 0.18f * Mathf.Sin(Time.unscaledTime * 4f);
            foreach (var kv in blips) if (kv.Value) kv.Value.localScale = new Vector3(0.5f * pulse, 0.02f, 0.5f * pulse);

            bombsText.text = $"BOMBES  {D.orbitBombs}\n<size=15><color=#ffffff80>commandées à l'ONU, au terminal</color></size>";
            Color rc = aimed >= 0 ? KindColor[(int)deposits[aimed].kind] : new Color(1f, 1f, 1f, 0.75f);
            reticleImg.color = rc;
            reticle.localScale = Vector3.one * (aimed >= 0 ? 0.88f + 0.06f * Mathf.Sin(Time.unscaledTime * 10f) : 1f);
            if (aimed >= 0)
            {
                var dp = deposits[aimed];
                readout.text = UI.Col($"{KindName[(int)dp.kind]} — SIGNAL {Mathf.RoundToInt(dp.strength * 100f)} %", KindColor[(int)dp.kind])
                    + (Flagged(aimed) ? $"\n<size=17>{(D.orbitBombs > 0 ? "CIBLE MARQUÉE" : "CIBLE MARQUÉE — AUCUNE BOMBE")}</size>" : "");
            }
            else readout.text = "";
        }

        /// A scan round the point under the reticle: the hidden sources within its reach light up on the globe.
        void Scan(Vector3 under)
        {
            waveT = 0f;
            Sfx.Play(Sfx.Sonar, 0.45f, 0.05f);
            int found = 0;
            for (int i = 0; i < deposits.Count; i++)
            {
                if (Spent(i) || Found(i)) continue;
                if (Vector3.Angle(under, deposits[i].dir) > ScanReach) continue;
                D.orbitFound.Add(i);
                Blip(i);
                found++;
            }
            if (found > 0)
            {
                Sfx.Play(Sfx.Found, 0.5f, 0.05f);
                Say(found == 1 ? "SCAN : UNE SOURCE DÉTECTÉE." : $"SCAN : {found} SOURCES DÉTECTÉES.");
                Game.I.Save();
            }
        }

        void ToggleFlag(int i)
        {
            if (Flagged(i))
            {
                D.orbitFlags.Remove(i);
                if (flags.TryGetValue(i, out var f) && f) Destroy(f);
                flags.Remove(i);
                Sfx.Play(Sfx.Click, 0.4f);
                Say($"DRAPEAU RETIRÉ ({KindName[(int)deposits[i].kind]}).");
            }
            else
            {
                D.orbitFlags.Add(i);
                PlantFlag(i);
                Sfx.Play(Sfx.Clink, 0.5f, 0.1f);
                Say($"CIBLE MARQUÉE : {KindName[(int)deposits[i].kind]}.");
            }
            Game.I.Save();
        }

        /// The glow of a source found: a small disc in its colour, flat on the ground of the globe.
        void Blip(int i)
        {
            if (blips.ContainsKey(i)) return;
            var dp = deposits[i];
            var c = KindColor[(int)dp.kind];
            var b = Art.Prim(PrimitiveType.Cylinder, "Source", markers, Art.Emissive(c * 0.5f, c * 2.2f), dp.dir * Radius * 1.003f,
                new Vector3(0.5f, 0.02f, 0.5f), false, Quaternion.FromToRotation(Vector3.up, dp.dir));
            Destroy(b.GetComponent<Collider>());
            blips[i] = b.transform;
        }

        /// A target flag on the globe: a little pole and its pennant, standing on the source.
        void PlantFlag(int i)
        {
            if (flags.ContainsKey(i)) return;
            var dp = deposits[i];
            var f = new GameObject("Flag").transform;
            f.SetParent(markers, false);
            f.localPosition = dp.dir * Radius;
            f.localRotation = Quaternion.FromToRotation(Vector3.up, dp.dir);
            var pole = Art.Prim(PrimitiveType.Cylinder, "Pole", f, Toy.White, new Vector3(0f, 0.6f, 0f), new Vector3(0.06f, 0.6f, 0.06f), false);
            var cloth = Art.Prim(PrimitiveType.Cube, "Pennant", f, Art.Emissive(new Color(1f, 0.45f, 0.15f), new Color(2.2f, 0.8f, 0.2f)), new Vector3(0.24f, 1.05f, 0f), new Vector3(0.44f, 0.26f, 0.03f), false);
            Destroy(pole.GetComponent<Collider>());
            Destroy(cloth.GetComponent<Collider>());
            flags[i] = f.gameObject;
        }

        /// A bomb on a flagged source.
        void Strike(int i)
        {
            if (D.orbitBombs <= 0) { Sfx.Play(Sfx.Zap, 0.3f); Say("AUCUNE BOMBE : COMMANDE-EN À L'ONU."); return; }
            var g = Game.I;
            var d = D;
            var dp = deposits[i];
            d.orbitBombs--;
            d.orbitHits.Add(i);
            d.orbitFlags.Remove(i);
            if (flags.TryGetValue(i, out var f) && f) Destroy(f);
            flags.Remove(i);
            if (blips.TryGetValue(i, out var b) && b) Destroy(b.gameObject);
            blips.Remove(i);
            Scar(i, true);
            Sfx.Play(Sfx.Thud, 0.8f, 0.1f);
            switch (dp.kind)
            {
                case Kind.Ice:
                {
                    float kept = g.AddVapour(14f * dp.strength);
                    g.AddAtmosphere(0f, 0f, 0.15f * dp.strength);
                    Say($"FRAPPE SUR LA GLACE : +{kept:0.0} PA DE VAPEUR.");
                    break;
                }
                case Kind.Nitrogen:
                {
                    float pa = 32f * dp.strength;
                    d.n2 += pa;
                    d.producedN2 += pa;
                    Say($"FRAPPE SUR LES NITRATES : +{pa:0} PA D'AZOTE.");
                    break;
                }
                default:
                {
                    var pool = GameDB.Treasures.FindAll(t => t.rarity >= Rarity.Rare);
                    var t = pool[Random.Range(0, pool.Count)];
                    g.AddTreasure(t);
                    Say($"ARTEFACT DÉTERRÉ : {t.name.ToUpperInvariant()} ({GameDB.RarityName[(int)t.rarity].ToUpperInvariant()}).");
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
