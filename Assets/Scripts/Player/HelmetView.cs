using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The astronaut always wears the helmet (the one taken off in the ending): a light rim frames the view, and
    /// the in-game HUD is projected on the curved glass - rendered into a texture by a UI-only camera, then drawn
    /// bulged and semi-transparent (Resources/HelmetVisor.shader). Menus (terminal, journal, pause) stay flat.
    /// The visor also catches the world: a lens flare when looking at the Sun, dust grains when digging or walking
    /// in the dust storm, condensation building up near the atmosphere machines, a soap film when a bubble bursts
    /// on the glass. These build up slowly to a ceiling (never a blind visor), stay at least 4 s, then clear slowly.
    /// [V] lowers the UV filter: a yellow-grey tint that tames the midday glare.
    public class HelmetView : MonoBehaviour
    {
        /// The canvases that live on the visor.
        static readonly string[] OnVisor = { "HUD", "Minimap", "Compass", "PIP", "Objective", "Fanfare" };
        const int UILayer = 5;

        Camera uiCam;
        RenderTexture rt;
        RawImage glass, rim, dustImg, condImg, soapImg, uvImg;
        Text uvLabel;
        Canvas overlay;
        RectTransform overlayRect, flareRoot;
        Material mat;
        readonly HashSet<Canvas> moved = new HashSet<Canvas>();
        System.Threading.Tasks.Task<(Color[] dust, Color[] cond, Color[] soap)> fxJob;

        static Texture2D MakeTex(Color[] px, int w, int h, TextureWrapMode wrap)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = wrap };
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        // visor effects: each layer = level (shown), pending (still to settle), last time it was fed
        const float Hold = 2f;
        static float dustPending, dustFed = -99f, soapPending, soapFed = -99f;
        float dust, cond, condTarget, condTimer, condFed = -99f, soap;
        // how long one has stayed in a machine's vapour (0..1, minutes): it shapes the frost and the mist, a hint at
        // first, then thicker, up to a visor iced (or misted) over after a long stay right at a steaming machine
        float vapourExp;
        // sustained hard breathing (sprint, jetpack, emergency): the breath mist grows with it
        float breathStrain;
        // breathing: each breath out fogs the bottom of the visor, then it evaporates
        RawImage breathImg;
        System.Threading.Tasks.Task<Color[]> breathJob, condJob;
        VisorIce ice;
        float uvDown, uvTint;

        // ---- thick air and storm pebbles
        RawImage haze;
        static Texture2D chipTex;
        readonly List<(RawImage img, float born, float life)> chips = new List<(RawImage, float, float)>();
        readonly Stack<RawImage> chipPool = new Stack<RawImage>();
        ParticleSystem pebbles;

        /// A dust storm and a gas cloud thicken the air over the whole view (the sky as well as the ground);
        /// in a storm, small stones fly past and crack against the visor (a chip that fades, a tick).
        void UpdateStormAndGas(bool on, float dt, bool inside, Camera cam)
        {
            float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
            float day = EventDirector.I ? EventDirector.I.Daylight : 1f;
            Color gasTint = Color.grey;
            float gas = cam && !inside ? GasCloud.FogAt(cam.transform.position, out gasTint, out _) : 0f;
            float stormA = inside ? 0f : storm * 0.5f, gasA = gas * 0.62f;
            Color hc = gasA > stormA ? gasTint : new Color(0.62f, 0.41f, 0.27f);
            hc *= Mathf.Lerp(0.18f, 1f, day);
            float a = Mathf.Max(stormA, gasA);
            haze.enabled = on && a > 0.01f;
            haze.color = new Color(hc.r, hc.g, hc.b, a * Mathf.Lerp(0.5f, 1f, Settings.VisorFx));   // the storm still shows at 0
            Vector3 wind = EventDirector.I ? EventDirector.I.StormWind : Vector3.zero;
            haze.uvRect = new Rect(Time.time * (0.01f + wind.magnitude * 0.004f), Time.time * 0.003f, 1f, 1f);

            // stones against the visor
            if (on && !inside && storm > 0.25f && Random.value < (storm - 0.25f) * 5f * dt) Chip();
            for (int i = chips.Count - 1; i >= 0; i--)
            {
                var (img, born, life) = chips[i];
                float k = (Time.time - born) / life;
                if (k >= 1f || !on) { img.gameObject.SetActive(false); chipPool.Push(img); chips.RemoveAt(i); continue; }
                img.color = new Color(1f, 1f, 1f, 0.9f * (1f - k * k));
            }

            // stones flying past, with the wind
            if (cam && !pebbles)
            {
                pebbles = Art.Particles("StormPebbles", null, Vector3.zero, new Color(0.24f, 0.16f, 0.11f, 1f), 0f, 0.05f, 0f, 0.8f, 0f);
                var main = pebbles.main; main.maxParticles = 500;
                var col = pebbles.colorOverLifetime; col.enabled = false;
                var sz = pebbles.sizeOverLifetime; sz.enabled = false;
                pebbles.Play();
            }
            if (pebbles && cam && on && !inside && storm > 0.2f && wind.sqrMagnitude > 0.01f)
            {
                Vector3 wd = wind.normalized;
                int n = Mathf.RoundToInt(storm * 160f * dt + Random.value);
                for (int i = 0; i < n; i++)
                {
                    Vector3 p = cam.transform.position + cam.transform.forward * Random.Range(1.5f, 14f) + cam.transform.right * Random.Range(-7f, 7f)
                                + Vector3.up * Random.Range(-1.4f, 2.5f) - wd * 6f;
                    pebbles.Emit(new ParticleSystem.EmitParams
                    {
                        position = p,
                        velocity = wd * Random.Range(16f, 28f) + Random.insideUnitSphere * 2f,
                        startSize = Random.Range(0.025f, 0.07f),
                        startLifetime = 0.7f,
                        startColor = new Color(0.24f, 0.16f, 0.11f, 1f),
                    }, 1);
                }
            }
        }

        void Chip()
        {
            var img = chipPool.Count > 0 ? chipPool.Pop() : NewChip();
            img.gameObject.SetActive(true);
            var size = overlayRect.rect.size;
            var rt = img.rectTransform;
            rt.anchoredPosition = new Vector2(Random.Range(0.06f, 0.94f) * size.x, Random.Range(0.12f, 0.92f) * size.y);
            float s = Random.Range(14f, 42f);
            rt.sizeDelta = new Vector2(s, s);
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            chips.Add((img, Time.time, Random.Range(2.5f, 5f)));
            Sfx.Play(Sfx.Clink, Random.Range(0.07f, 0.18f), 0.45f);
            dustPending = Mathf.Min(0.25f, dustPending + 0.01f);
            dustFed = Time.time;
        }

        RawImage NewChip()
        {
            if (!chipTex) chipTex = ChipTexture();
            var img = UI.Rect("StoneChip", overlay.transform).gameObject.AddComponent<RawImage>();
            img.texture = chipTex;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.transform.SetSiblingIndex(Mathf.Max(0, uvImg.transform.GetSiblingIndex()));     // under the HUD and the sun visor
            return img;
        }

        /// A stone's chip on the glass (48×48): a bright pit, a few radial cracks, a frosted halo.
        static Texture2D ChipTexture()
        {
            const int S = 48;
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "StoneChip" };
            var px = new Color[S * S];
            var rng = new System.Random(9);
            int arms = 6;
            var ang = new float[arms]; var len = new float[arms];
            for (int i = 0; i < arms; i++) { ang[i] = i * Mathf.PI * 2f / arms + (float)rng.NextDouble() * 0.6f; len[i] = 0.45f + (float)rng.NextDouble() * 0.5f; }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                    float alpha = Mathf.Clamp01(1f - r / 0.14f) * 0.95f + Mathf.Clamp01(1f - r / 0.4f) * 0.22f;
                    for (int i = 0; i < arms; i++)
                    {
                        float da = Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, ang[i] * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                        float w = da * r;                                   // distance from the crack's line
                        if (r < len[i]) alpha = Mathf.Max(alpha, Mathf.Clamp01(1f - w / 0.025f) * (1f - r / len[i]) * 0.8f);
                    }
                    px[y * S + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        /// Thick air (256×144, tiles): soft billows of dust or gas, tinted by the caller.
        static Texture2D HazeTexture()
        {
            const int W = 256, H = 144;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, name = "AirHaze" };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    // tileable: noise on a torus
                    float u = x / (float)W * Mathf.PI * 2f, v = y / (float)H * Mathf.PI * 2f;
                    float n = Fbm(Mathf.Cos(u) * 1.2f + 10f + Mathf.Sin(v) * 0.6f, Mathf.Sin(u) * 1.2f + Mathf.Cos(v) * 0.9f + 4f, 4);
                    px[y * W + x] = new Color(1f, 1f, 1f, Mathf.Lerp(0.6f, 1f, n));
                }
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }
        /// How far the sun visor is down (0 up, 1 down).
        public static float VisorDown { get; private set; }

        /// The sun visor's glass: a gold reflective tint, darker towards the top, a faint diagonal reflection.
        static Texture2D SunVisorTexture()
        {
            const int W = 256, H = 144;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SunVisor" };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (W - 1f), v = y / (H - 1f);
                    Color c = Color.Lerp(new Color(0.62f, 0.5f, 0.26f, 0.2f), new Color(0.38f, 0.28f, 0.12f, 0.42f), v * v);
                    float streak = Mathf.Exp(-Mathf.Pow((u * 1.2f + v * 0.7f - 0.75f) * 7f, 2f)) * 0.07f;
                    c.r += streak; c.g += streak; c.b += streak * 0.8f; c.a += streak * 0.6f;
                    px[y * W + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }
        /// 1 when it is cold enough for vapour and breath to freeze on the glass (frost), 0 when warm (mist).
        static float Frostiness => Game.I ? Mathf.InverseLerp(2f, -12f, Game.I.SurfaceTempC) : 1f;
        float breathClock, breathFog, breathPeak, breathRate = 4.5f;
        bool exhaling;

        /// The language changed: the rebuilt screens are put back on the glass, the visor's label in the new one.
        public void Relocalize()
        {
            moved.Clear();
            nextCanvasSearch = 0f;
            if (uvLabel) uvLabel.text = L.T("FILTRE UV  [V]", "UV FILTER  [V]");
        }

        /// Visor UV filter (yellow-grey), toggled with [V]; kept between sessions.
        public static bool UVFilter
        {
            get => PlayerPrefs.GetInt("uv_filter", 0) == 1;
            set { PlayerPrefs.SetInt("uv_filter", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// A soap bubble burst on the visor.
        public static void Splash(float amount = 0.3f)
        {
            soapPending = Mathf.Min(0.5f, soapPending + amount * 0.5f);
            soapFed = Time.time;
        }
        readonly List<(Image img, float along, float size, Color color)> flare = new List<(Image, float, float, Color)>();
        Light sun;
        float nextCanvasSearch, nextSunSearch;   // (the scene searches: twice a second at most, until found)

        /// Something dusty happened at `pos` (digging, a pick or laser hit...): grains land on the visor if it was close.
        public static void Kick(Vector3 pos, float count)
        {
            var cam = Camera.main;
            if (!cam) return;
            float d = Vector3.Distance(cam.transform.position, pos);
            if (d > 4.5f) return;
            dustPending = Mathf.Min(0.25f, dustPending + count * 0.008f * (1f - d / 4.5f));
            dustFed = Time.time;
        }

        void Start()
        {
            var shader = Resources.Load<Shader>("HelmetVisor");
            if (shader) mat = new Material(shader);

            overlay = HUD.CreateCanvas("HelmetVisor", 5).GetComponent<Canvas>();
            overlayRect = (RectTransform)overlay.transform;
            Destroy(overlay.GetComponent<GraphicRaycaster>());
            haze = FullScreen("AirHaze", HazeTexture());          // thick air (dust storm, gas cloud) over the whole view
            haze.enabled = false;
            rim = FullScreen("Rim", RimTexture());
            condImg = FullScreen("Condensation", null);
            breathImg = FullScreen("BreathFog", null);
            breathImg.rectTransform.pivot = new Vector2(0.5f, 0.06f);         // the mist spreads up from the mouth, shrinks back to it
            breathImg.enabled = false;
            breathJob = System.Threading.Tasks.Task.Run(BreathTexture);
            dustImg = FullScreen("Dust", null);
            soapImg = FullScreen("Soap", null);
            condImg.enabled = dustImg.enabled = soapImg.enabled = false;
            // visor overlays baked by Tools/bake_visor_fx.py (dust from a CC0 smudge scan); generated on a worker
            // thread only if they are missing
            var rd = Resources.Load<Texture2D>("Visor/visor_dust");
            var rs = Resources.Load<Texture2D>("Visor/visor_soap");
            if (rd && rs) { dustImg.texture = rd; soapImg.texture = rs; }
            else fxJob = System.Threading.Tasks.Task.Run(() => (DustTexture(), (Color[])null, SoapTexture()));
            // the condensation is always made here (the old baked one, a grey veil of dark-rimmed bubbles, is not used)
            condJob = System.Threading.Tasks.Task.Run(CondensationTexture);
            // frost and thaw drops (vapour and breath freeze at -60 °C, the heated suit melts them)
            ice = gameObject.AddComponent<VisorIce>();
            ice.Build(overlay.transform);
            // the UV visor: a gold-tinted sun visor that slides down over the glass ([V]), with its bronze rim
            uvImg = FullScreen("UVFilter", SunVisorTexture());
            uvImg.color = Color.white;
            var edge = UI.Panel(uvImg.transform, "VisorEdge", new Color(0.3f, 0.21f, 0.11f, 0.92f));
            edge.sprite = null;
            edge.raycastTarget = false;
            edge.rectTransform.anchorMin = new Vector2(0f, 0f); edge.rectTransform.anchorMax = new Vector2(1f, 0f);
            edge.rectTransform.pivot = new Vector2(0.5f, 1f);
            edge.rectTransform.offsetMin = new Vector2(-10f, -14f); edge.rectTransform.offsetMax = new Vector2(10f, 0f);
            var shine = UI.Panel(edge.transform, "Shine", new Color(1f, 0.85f, 0.55f, 0.55f));
            shine.sprite = null;
            shine.raycastTarget = false;
            shine.rectTransform.anchorMin = new Vector2(0f, 1f); shine.rectTransform.anchorMax = new Vector2(1f, 1f);
            shine.rectTransform.pivot = new Vector2(0.5f, 1f);
            shine.rectTransform.offsetMin = new Vector2(0f, -3f); shine.rectTransform.offsetMax = new Vector2(0f, -1f);
            var shade = UI.Panel(edge.transform, "Shadow", new Color(0f, 0f, 0f, 0.25f));
            shade.sprite = null;
            shade.raycastTarget = false;
            shade.rectTransform.anchorMin = new Vector2(0f, 0f); shade.rectTransform.anchorMax = new Vector2(1f, 0f);
            shade.rectTransform.pivot = new Vector2(0.5f, 1f);
            shade.rectTransform.offsetMin = new Vector2(0f, -8f); shade.rectTransform.offsetMax = Vector2.zero;
            uvDown = UVFilter ? 1f : 0f;
            uvLabel = UI.Label(overlay.transform, (L.En ? "UV FILTER  [V]" : "FILTRE UV  [V]"), 15, new Color(1f, 0.85f, 0.4f, 0.8f), TextAnchor.UpperLeft, FontStyle.Bold);
            uvLabel.rectTransform.Place(new Vector2(0f, 1f), new Vector2(56f, -280f), new Vector2(240f, 22f));
            flareRoot = UI.Rect("Flare", overlay.transform);
            flareRoot.anchorMin = flareRoot.anchorMax = Vector2.zero;
            flareRoot.sizeDelta = Vector2.zero;
            BuildFlare();
            if (!mat) return;              // no shader: the HUD stays a flat overlay

            glass = FullScreen("Glass", null);
            mat.SetFloat("_Bulge", -0.06f);      // convex: the HUD bows towards the eye
            glass.material = mat;

            var go = new GameObject("HelmetUICamera");
            go.transform.position = new Vector3(0f, -5000f, 0f);       // far from the world: it only sees the HUD
            uiCam = go.AddComponent<Camera>();
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            uiCam.cullingMask = 1 << UILayer;
            uiCam.orthographic = true;
            uiCam.nearClipPlane = 0.1f;
            uiCam.farClipPlane = 50f;
            uiCam.depth = -50f;
            uiCam.allowHDR = false;
            uiCam.allowMSAA = false;
            var data = uiCam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            Resize();
        }

        RawImage FullScreen(string name, Texture tex)
        {
            var img = UI.Rect(name, overlay.transform).gameObject.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        void Resize()
        {
            if (rt) { uiCam.targetTexture = null; rt.Release(); Destroy(rt); }
            // twice the screen resolution: the curved resampling stays smooth (no stair-stepped lines)
            int ss = Screen.width * 2 <= 4096 ? 2 : 1;
            rt = new RenderTexture(Mathf.Max(64, Screen.width * ss), Mathf.Max(64, Screen.height * ss), 16, RenderTextureFormat.ARGB32) { name = "VisorHUD" };
            rt.Create();
            uiCam.targetTexture = rt;
            glass.texture = rt;
        }

        void LateUpdate()
        {
            bool helmetOn = !UI.Title && !UI.Cinematic && !EndingSequence.Running && !DeployView.Active && !OrbitalScan.Active;
            rim.enabled = helmetOn;
            if (helmetOn && !UI.Blocking && Input.GetKeyDown(KeyCode.V))
            {
                UVFilter = !UVFilter;
                Sfx.Play(Sfx.Swish, 0.5f, 0.1f);
            }
            // the sun visor slides down (or back up) over the glass
            float before = uvDown;
            uvDown = Mathf.MoveTowards(uvDown, UVFilter ? 1f : 0f, Time.unscaledDeltaTime * 2.2f);
            if (before != uvDown && (uvDown == 0f || uvDown == 1f)) Sfx.Play(Sfx.Clink, 0.35f, 0.1f);
            float e = uvDown * uvDown * (3f - 2f * uvDown);
            uvImg.enabled = helmetOn && e > 0.001f;
            uvImg.rectTransform.anchorMin = new Vector2(0f, 1f - e * 1.03f);
            uvImg.rectTransform.anchorMax = Vector2.one;
            // while it slides, only a faint glass; the filter itself comes on once the visor is fully down
            uvTint = Mathf.MoveTowards(uvTint, uvDown >= 1f ? 1f : 0f, Time.unscaledDeltaTime * (uvDown >= 1f ? 2.5f : 8f));
            uvImg.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.22f, 0.68f, uvTint));
            uvLabel.enabled = helmetOn && e > 0.98f;
            VisorDown = e;
            UpdateVisorFx(helmetOn);
            if (!uiCam) return;
            if (rt.height != Screen.height * (rt.width / Mathf.Max(1, Screen.width))) Resize();
            glass.enabled = helmetOn;
            // the HUD is projected on the inside of the glass: always over the dust, frost and chips outside
            if (glass.transform.GetSiblingIndex() != overlay.transform.childCount - 1) glass.transform.SetAsLastSibling();

            // the main camera no longer draws the UI layer; the visor canvases are handed to the UI camera
            var main = Settings.GameCamera ? Settings.GameCamera : Camera.main;
            if (main && (main.cullingMask & (1 << UILayer)) != 0) main.cullingMask &= ~(1 << UILayer);
            if (moved.Count < OnVisor.Length && Time.unscaledTime >= nextCanvasSearch)
            {
                nextCanvasSearch = Time.unscaledTime + 0.5f;
                foreach (var name in OnVisor)
                {
                    var go = GameObject.Find(name);
                    if (!go) continue;
                    var c = go.GetComponent<Canvas>();
                    if (!c || moved.Contains(c)) continue;
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = uiCam;
                    c.planeDistance = 10f;
                    go.layer = UILayer;
                    moved.Add(c);
                }
            }
        }

        void OnDestroy()
        {
            if (rt) rt.Release();
        }

        // ------------------------------------------------------- visor effects

        void UpdateVisorFx(bool on)
        {
            if (fxJob != null && fxJob.IsCompleted)
            {
                if (fxJob.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                {
                    var (pd, _, ps) = fxJob.Result;
                    dustImg.texture = MakeTex(pd, 1280, 720, TextureWrapMode.Repeat);
                    soapImg.texture = MakeTex(ps, 1024, 576, TextureWrapMode.Clamp);
                }
                fxJob = null;
            }
            if (condJob != null && condJob.IsCompleted)
            {
                if (condJob.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                    condImg.texture = MakeTex(condJob.Result, 1280, 720, TextureWrapMode.Clamp);
                condJob = null;
            }
            float dt = Time.deltaTime;
            var cam = Settings.GameCamera ? Settings.GameCamera : Camera.main;
            bool inside = ShipInterior.I && ShipInterior.I.Inside;

            // dust grains: kicked up by digging and mining, constant in the storm. They gather slowly: a few blows
            // leave a few grains, a long session at the rock face slowly covers the glass (the look grows faster than
            // the amount: a hint, then a veil, then the climax). They stay 2 s after the last kick, then slide off.
            const float DustMax = 0.8f;
            float settle = Mathf.Min(dustPending, dt * 0.02f);
            dustPending -= settle;
            dust = Mathf.Min(1f, dust + settle);
            // the storm wall's dust only once one is really in it (not while walking up to it)
            float stormFloor = Mathf.InverseLerp(0.55f, 1f, DustFog.Murk) * 0.6f;
            if (stormFloor > dust) { dust = Mathf.MoveTowards(dust, stormFloor, dt * 0.015f); dustFed = Time.time; }
            if (Time.time - dustFed > Hold) { dust = Mathf.MoveTowards(dust, stormFloor, dt * 0.15f); dustPending = 0f; }
            // at the wheel of the rover the wind of the drive sweeps the visor clean
            if (LunarRover.Driving && dust > stormFloor) dust = Mathf.MoveTowards(dust, stormFloor, dt * 0.25f);
            dustImg.enabled = on && dust > 0.01f && dustImg.texture;
            dustImg.color = new Color(1f, 1f, 1f, DustMax * Mathf.Pow(dust, 1.5f) * Settings.VisorFx);
            dustImg.uvRect = new Rect(0f, 0f, 1f, 0.5625f);   // square tile on a 16:9 screen; the grains stay where they landed

            // soap film from burst bubbles: spreads slowly, thicker with each one, holds, then drips away
            float sp = Mathf.Min(soapPending, dt * 0.12f);
            soapPending -= sp;
            soap = Mathf.Min(0.45f, soap + sp);
            if (Time.time - soapFed > Hold && soapPending <= 0f) soap = Mathf.MoveTowards(soap, 0f, dt * 0.07f);
            soapImg.enabled = on && soap > 0.01f && soapImg.texture;
            soapImg.color = new Color(1f, 1f, 1f, soap);
            soapImg.uvRect = new Rect(0f, Mathf.Max(0f, Time.time - soapFed - Hold) * 0.01f, 1f, 1f);

            // condensation: the vapour of the machines settles on the cold glass, builds up slowly, clears slowly
            condTimer -= dt;
            if (condTimer <= 0f && cam)
            {
                condTimer = 0.3f;
                condTarget = 0f;
                // only machines actually running give off vapour, and only the steamy ones much; close by only
                foreach (var m in Machine.All)
                {
                    if (!m || m.def == null || !m.Powered || m.Living || m.Wind) continue;
                    string id = m.def.id;
                    float k = id == "humidifier" ? 1f : id == "electrolyser" || id == "algae" ? 0.6f : 0.25f;   // (the steam engine blows bubbles)
                    // measured from the machine's side, not its centre: only right beside it (2,5 m -> 0,5 m),
                    // not as soon as one walks down the ramp past the steam engine
                    Vector3 rel = cam.transform.position - m.transform.position; rel.y = 0f;
                    float d = rel.magnitude - m.FootRadius;
                    condTarget = Mathf.Max(condTarget, Mathf.InverseLerp(2.5f, 0.5f, d) * k);
                }
                if (inside) condTarget *= 0.3f;
            }
            // staying in the vapour: the exposure climbs over minutes (faster at a very steamy machine), and falls
            // back when one walks away. A short visit leaves a hint; a long one, right at it, ices the glass over.
            if (condTarget > 0.05f) vapourExp = Mathf.Min(1f, vapourExp + dt * (0.3f + 0.7f * condTarget) / 100f);
            else vapourExp = Mathf.Max(0f, vapourExp - dt / 45f);
            float vapour = Mathf.Clamp01(condTarget * (0.4f + 2.6f * Mathf.Pow(vapourExp, 1.5f)));
            // below freezing the vapour turns to frost on the visor (VisorIce); the mist is only for a warm Mars
            float frosty = Frostiness;
            if (ice) ice.Tick(on && !UI.Blocking, dt, vapour, frosty, cam, inside);
            float mistTarget = vapour * (1f - frosty);
            const float CondMax = 0.7f;
            if (mistTarget * CondMax > cond) { cond = Mathf.MoveTowards(cond, mistTarget * CondMax, dt * 0.015f); condFed = Time.time; }
            else if (Time.time - condFed > Hold) cond = Mathf.MoveTowards(cond, mistTarget * CondMax, dt * 0.035f);
            condImg.enabled = on && cond > 0.01f && condImg.texture;
            condImg.color = new Color(1f, 1f, 1f, cond * Settings.VisorFx);
            UpdateBreath(on, dt, inside);
            UpdateStormAndGas(on, dt, inside, cam);

            // lens flare on the Sun
            if (!sun && Time.unscaledTime >= nextSunSearch)
            {
                nextSunSearch = Time.unscaledTime + 0.5f;
                var tv = FindAnyObjectByType<TerraformVisuals>(); if (tv) sun = tv.sun;
            }
            float fk = 0f;
            Vector2 vp = Vector2.zero;
            if (on && sun && cam && !inside)
            {
                Vector3 dir = -sun.transform.forward;
                Vector3 v = cam.WorldToViewportPoint(cam.transform.position + dir * 1000f);
                float day = EventDirector.I ? EventDirector.I.Daylight : 1f;
                if (v.z > 0f && dir.y > -0.05f)
                {
                    vp = new Vector2(v.x, v.y);
                    float edge = Mathf.Clamp01(1f - Mathf.Max(Mathf.Abs(v.x - 0.5f), Mathf.Abs(v.y - 0.5f)) * 2f + 0.15f);
                    bool hidden = Physics.Raycast(cam.transform.position, dir, 3000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    fk = hidden ? 0f : edge * Mathf.Clamp01(day * 1.5f) * (1f - DustFog.Murk) * (1f - (EventDirector.I ? EventDirector.I.Storm : 0f))
                                         * (1f - VisorDown) * (1f - dust * 0.5f);         // no flare at all under the sun visor
                }
            }
            Vector2 size = overlayRect.rect.size;
            Vector2 sunPx = Vector2.Scale(vp, size), centre = size * 0.5f;
            foreach (var (img, along, sz, col) in flare)
            {
                img.enabled = fk > 0.01f;
                if (!img.enabled) continue;
                img.rectTransform.anchoredPosition = Vector2.LerpUnclamped(sunPx, centre, along);
                var c = col; c.a *= fk;
                float bub = TerraformVisuals.Bubble;
                if (bub > 0f)            // the light came through the planet's bubble: prismatic ghosts, a little brighter
                {
                    var f = TerraformVisuals.FilmColor(along * 0.45f + Time.time * 0.03f);
                    c = new Color(Mathf.Lerp(c.r, f.r, bub * 0.7f), Mathf.Lerp(c.g, f.g, bub * 0.7f), Mathf.Lerp(c.b, f.b, bub * 0.7f), c.a * (1f + bub * 0.4f));
                }
                img.color = c;
            }
        }

        /// The astronaut's breath on the glass: a breathing rhythm that quickens with effort (sprint, jetpack) and
        /// panics on the emergency oxygen; every breath out blooms a mist up from the bottom of the visor (thicker
        /// when the air is cold, at night, and early in the terraforming), which then shrinks back and evaporates.
        /// Soft breath sounds go with it.
        void UpdateBreath(bool on, float dt, bool inside)
        {
            if (breathJob != null && breathJob.IsCompleted)
            {
                if (breathJob.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                    breathImg.texture = MakeTex(breathJob.Result, 640, 360, TextureWrapMode.Clamp);
                breathJob = null;
            }
            var motor = ToolBelt.I ? ToolBelt.I.GetComponent<PlayerMotor>() : null;
            if (!on || UI.Blocking || !motor || !Game.I) { breathImg.enabled = false; breathFog = 0f; return; }

            // effort sets the pace (seconds per breath): calm 4.5 s, sprint 2.6 s, jetpack 2.8 s, emergency 1.5 s
            float want = motor.Suffocating ? 1.5f : motor.Jetting ? 2.8f : motor.Sprinting ? 2.6f : 4.5f;
            breathRate = Mathf.MoveTowards(breathRate, want, dt * (want < breathRate ? 1.5f : 0.35f));
            float effort = Mathf.InverseLerp(4.5f, 1.5f, breathRate);
            // half a minute of hard breathing to fog up fully, a quarter of a minute of calm to settle down
            breathStrain = effort > 0.3f ? Mathf.Min(1f, breathStrain + dt / 50f) : Mathf.Max(0f, breathStrain - dt / 25f);
            breathClock += dt / breathRate;
            bool nowOut = Mathf.Repeat(breathClock, 1f) > 0.45f;       // in for 45 % of the cycle, then out
            if (nowOut && !exhaling)
            {
                // cold glass fogs more: the Martian air, the night, the cabin (warm) much less
                float cold = Mathf.InverseLerp(10f, -90f, Game.I.SurfaceTempC);
                float night = EventDirector.I ? 1f - EventDirector.I.Daylight : 0f;
                breathPeak = (0.04f + 0.09f * cold + 0.04f * night + 0.08f * effort) * (inside ? 0.2f : 1f) * Random.Range(0.85f, 1.1f)
                             * (0.35f + 0.65f * breathStrain);
                Sfx.Play(Sfx.Exhale, Mathf.Lerp(0.05f, 0.26f, effort), 0.06f);
            }
            else if (!nowOut && exhaling) Sfx.Play(Sfx.Inhale, Mathf.Lerp(0.035f, 0.2f, effort), 0.06f);
            exhaling = nowOut;

            // blooms in fast during the breath out, evaporates slowly the rest of the cycle
            if (exhaling) breathFog = Mathf.MoveTowards(breathFog, breathPeak, dt * breathPeak * 3.5f);
            else breathFog = Mathf.MoveTowards(breathFog, 0f, dt * Mathf.Max(0.04f, breathFog * 0.9f));
            breathImg.enabled = breathFog > 0.005f && breathImg.texture;
            breathImg.color = new Color(1f, 1f, 1f, Mathf.Clamp01(breathFog * 1.7f) * Settings.VisorFx);
            float k = breathPeak > 0.001f ? Mathf.Clamp01(breathFog / breathPeak) : 0f;
            breathImg.rectTransform.localScale = new Vector3(Mathf.Lerp(0.8f, 1.04f, k), Mathf.Lerp(0.65f, 1.05f, k), 1f);
        }

        /// Breath mist (640×360): a cloud rising from the bottom middle of the visor (the mouth), ragged at its edge,
        /// thicker near the mouth, beaded with fine droplets where it is densest.
        static Color[] BreathTexture()
        {
            const int W = 640, H = 360;
            var px = new Color[W * H];
            var rng = new System.Random(21);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (W - 1f), v = y / (H - 1f);
                    float dx = (u - 0.5f) / 0.3f, dy = (v - 0.02f) / 0.42f;
                    float n = Fbm(x * 0.012f, y * 0.012f, 5);
                    float r = Mathf.Sqrt(dx * dx + dy * dy) + (n - 0.5f) * 0.55f;
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.35f, 1f, r));
                    a *= 0.55f + 0.45f * Fbm(x * 0.03f + 7f, y * 0.03f, 3);        // a cloudy, uneven film
                    px[y * W + x] = new Color(0.92f, 0.95f, 1f, a * 0.85f);
                }
            // fine droplets in the dense part
            for (int i = 0; i < 900; i++)
            {
                float cx = (float)(0.5 + (rng.NextDouble() - 0.5) * 0.5) * W, cy = (float)System.Math.Pow(rng.NextDouble(), 1.6) * H * 0.55f;
                int idx0 = (int)cy * W + (int)cx;
                if (idx0 < 0 || idx0 >= px.Length || px[idx0].a < 0.25f) continue;
                float rr = 0.8f + (float)System.Math.Pow(rng.NextDouble(), 3) * 2.6f;
                int ri = Mathf.CeilToInt(rr) + 1;
                for (int oy = -ri; oy <= ri; oy++)
                    for (int ox = -ri; ox <= ri; ox++)
                    {
                        float d = Mathf.Sqrt(ox * ox + oy * oy) / rr;
                        if (d > 1.1f) continue;
                        int X = (int)cx + ox, Y = (int)cy + oy;
                        if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
                        float top = Mathf.Clamp01(oy / rr * 0.5f + 0.5f);
                        Over(px, W, H, X, Y, Color.white, Mathf.Exp(-Mathf.Pow((d - 0.85f) * 6f, 2f)) * 0.3f * top);
                    }
            }
            return px;
        }

        void BuildFlare()
        {
            var soft = SoftDisc(false);
            var ring = SoftDisc(true);
            void AddImg(Texture2D tex, float along, Vector2 size, Color c)
            {
                var img = UI.Panel(flareRoot, "FlareBit", c);
                img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                img.raycastTarget = false;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = size;
                flare.Add((img, along, size.x, c));
            }
            AddImg(soft, 0f, new Vector2(420f, 420f), new Color(1f, 0.85f, 0.65f, 0.55f));     // glow round the Sun
            AddImg(soft, 0f, new Vector2(1500f, 26f), new Color(1f, 0.8f, 0.6f, 0.35f));       // horizontal streak
            AddImg(ring, 0.55f, new Vector2(110f, 110f), new Color(1f, 0.6f, 0.3f, 0.18f));    // ghosts along the axis
            AddImg(soft, 0.85f, new Vector2(60f, 60f), new Color(0.6f, 0.9f, 1f, 0.22f));
            AddImg(ring, 1.25f, new Vector2(190f, 190f), new Color(0.5f, 0.8f, 1f, 0.12f));
            AddImg(soft, 1.6f, new Vector2(90f, 90f), new Color(1f, 0.7f, 0.4f, 0.16f));
            AddImg(ring, 2.0f, new Vector2(300f, 300f), new Color(1f, 0.55f, 0.3f, 0.08f));
        }

        // ------------------------------------------------------------ textures

        /// Helmet visor from inside: a light rim (thicker at the bottom, where the neck ring is), almost clear glass,
        /// a soft reflection streak.
        static Texture2D RimTexture()
        {
            const int W = 512, H = 288;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W * 2f - 1f, v = (y + 0.5f) / H * 2f - 1f;
                    float vb = v < 0f ? v * 1.05f : v;
                    float e = Mathf.Pow(Mathf.Pow(Mathf.Abs(u) * 0.985f, 4f) + Mathf.Pow(Mathf.Abs(vb), 4f), 0.25f);
                    float rimK = Mathf.SmoothStep(0.97f, 1.06f, e);
                    Color glassC = new Color(0.6f, 0.8f, 1f, 0.02f + 0.035f * Mathf.SmoothStep(0.65f, 0.97f, e));
                    float streak = Mathf.Exp(-Mathf.Pow((u + v * 0.6f + 0.6f) * 8f, 2f)) * Mathf.Clamp01(0.95f - e) * 0.05f;
                    Color c = Color.Lerp(glassC, new Color(0.08f, 0.085f, 0.1f, 0.52f), rimK);
                    c += new Color(1f, 1f, 1f, 0f) * streak;
                    c.a = Mathf.Clamp01(c.a + streak);
                    px[y * W + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// Alpha-over blend of a colour into a pixel buffer.
        static void Over(Color[] px, int W, int H, int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0f) return;
            int i = y * W + x;
            var d = px[i];
            float oa = a + d.a * (1f - a);
            if (oa < 1e-5f) return;
            px[i] = new Color((c.r * a + d.r * d.a * (1f - a)) / oa, (c.g * a + d.g * d.a * (1f - a)) / oa, (c.b * a + d.b * d.a * (1f - a)) / oa, oa);
        }

        static readonly int[] perm = BuildPerm();
        static int[] BuildPerm()
        {
            var p = new int[512];
            var r = new System.Random(1234);
            var b = new int[256];
            for (int i = 0; i < 256; i++) b[i] = i;
            for (int i = 255; i > 0; i--) { int k = r.Next(i + 1); (b[i], b[k]) = (b[k], b[i]); }
            for (int i = 0; i < 512; i++) p[i] = b[i & 255];
            return p;
        }
        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
        static float Grad(int h, float x, float y) { h &= 7; float u = h < 4 ? x : y, v = h < 4 ? y : x; return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v); }
        /// Thread-safe 2D Perlin noise in 0..1 (the texture generators run off the main thread).
        static float Noise(float x, float y)
        {
            int xi = (int)System.Math.Floor(x), yi = (int)System.Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            xi &= 255; yi &= 255;
            float u = Fade(xf), v = Fade(yf);
            int aa = perm[perm[xi] + yi], ab = perm[perm[xi] + yi + 1], ba = perm[perm[xi + 1] + yi], bb = perm[perm[xi + 1] + yi + 1];
            float x1 = Mathf.Lerp(Grad(aa, xf, yf), Grad(ba, xf - 1f, yf), u);
            float x2 = Mathf.Lerp(Grad(ab, xf, yf - 1f), Grad(bb, xf - 1f, yf - 1f), u);
            return Mathf.Clamp01(Mathf.Lerp(x1, x2, v) * 0.5f + 0.5f);
        }

        static float Fbm(float x, float y, int oct)
        {
            float s = 0f, a = 0.5f, n = 0f;
            for (int i = 0; i < oct; i++) { s += a * Noise(x + i * 17.3f, y - i * 9.1f); n += a; a *= 0.5f; x *= 2.07f; y *= 2.07f; }
            return s / n;
        }

        /// Dust on the visor (1280×720): a faint haze, thousands of grains of every size (mostly fine, a few coarse
        /// ones, elongated, darker core), small clumps, short trails where grains slid down. Denser at the bottom.
        static Color[] DustTexture()
        {
            const int W = 1280, H = 720;
            var px = new Color[W * H];
            var haze = new Color(0.62f, 0.45f, 0.32f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float bottom = Mathf.Lerp(1f, 0.25f, y / (float)H);
                    float n = Fbm(x * 0.006f, y * 0.006f, 4);
                    px[y * W + x] = new Color(haze.r, haze.g, haze.b, Mathf.Clamp01((n - 0.35f) * 0.35f) * bottom);
                }
            var rng = new System.Random(11);
            float R() => (float)rng.NextDouble();
            void Grain(float cx, float cy, float r)
            {
                float ang = R() * Mathf.PI, el = 1f + R() * 0.8f;
                float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
                float a = 0.45f + R() * 0.5f;
                Color col = Color.Lerp(new Color(0.42f, 0.27f, 0.17f), new Color(0.88f, 0.68f, 0.5f), R());
                int ri = Mathf.CeilToInt(r * el) + 1;
                for (int dy = -ri; dy <= ri; dy++)
                    for (int dx = -ri; dx <= ri; dx++)
                    {
                        float u = (dx * ca + dy * sa) / el, v = -dx * sa + dy * ca;
                        float d = Mathf.Sqrt(u * u + v * v) / r;
                        if (d > 1.2f) continue;
                        float k = Mathf.Clamp01(1.2f - d) * a;
                        Color c = Color.Lerp(col * 0.55f, col, Mathf.Clamp01(d * 1.3f));     // darker core
                        c.a = 1f;
                        Over(px, W, H, ((int)cx + dx + W) % W, (int)cy + dy, c, k);
                    }
            }
            for (int i = 0; i < 9000; i++)
                Grain(R() * W, Mathf.Pow(R(), 1.5f) * H, 0.5f + Mathf.Pow(R(), 6f) * 4.5f);
            for (int c = 0; c < 45; c++)
            {
                float cx = R() * W, cy = Mathf.Pow(R(), 1.8f) * H;
                for (int i = 0; i < 35; i++) Grain(cx + (R() - 0.5f) * 30f, cy + (R() - 0.5f) * 18f, 0.6f + R() * 1.8f);
            }
            for (int i = 0; i < 70; i++)
            {
                float x = R() * W, y = Mathf.Pow(R(), 1.3f) * H, len = 12f + R() * 70f, w = 0.6f + R() * 1.2f;
                Color c = new Color(0.6f, 0.43f, 0.3f, 1f);
                for (float t = 0f; t < len; t += 0.5f)
                {
                    float a = 0.16f * (1f - t / len);
                    for (int dx = -1; dx <= 1; dx++) Over(px, W, H, ((int)(x + dx * w * 0.5f) + W) % W, (int)(y - t), c, a * (dx == 0 ? 1f : 0.4f));
                }
                Grain(x, y, 1.4f + R() * 1.5f);
            }
            return px;
        }

        /// Fogged glass (1280×720), seen from inside the helmet: a fine mist only round the edges of the visor (the
        /// middle stays clear), made of countless micro-droplets that catch a little light; here and there a bigger
        /// drop - clearer than the mist around it, a soft highlight on top, a faint shade below, no outline - and a
        /// few runs where a drop slid down and wiped a clean line through the mist.
        static Color[] CondensationTexture()
        {
            const int W = 1280, H = 720;
            var px = new Color[W * H];
            var mistA = new float[W * H];
            var rng = new System.Random(7);
            float R() => (float)rng.NextDouble();
            float EdgeAt(float x, float y)
            {
                float u = x / (W - 1f) * 2f - 1f, v = y / (H - 1f) * 2f - 1f;
                return Mathf.Sqrt(u * u * 0.8f + v * v * 1.15f);
            }
            // mist: only towards the rim, broken up by noise into soft patches
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float e = EdgeAt(x, y);
                    float n = Fbm(x * 0.0035f, y * 0.0035f, 5);
                    float m = Mathf.SmoothStep(0.62f, 1.2f, e + (n - 0.5f) * 0.45f);
                    mistA[y * W + x] = m * (0.55f + 0.45f * Fbm(x * 0.02f + 11f, y * 0.02f, 3)) * 0.38f;
                }
            // runs: a drop slides down and wipes a thin clean line
            for (int i = 0; i < 12; i++)
            {
                float x = R() * W, y = H * (0.55f + R() * 0.45f), len = 40f + R() * 160f, w = 1.5f + R() * 1.5f;
                if (EdgeAt(x, y) < 0.75f) continue;
                for (float t = 0f; t < len; t += 1f)
                {
                    float xx = x + Mathf.Sin(t * 0.04f + i) * 2.5f;
                    for (int dx = -(int)Mathf.Ceil(w); dx <= (int)Mathf.Ceil(w); dx++)
                    {
                        int X = (int)xx + dx, Y = (int)(y - t);
                        if (X < 0 || X >= W || Y < 0 || Y >= H) continue;
                        mistA[Y * W + X] *= Mathf.Lerp(0.15f, 1f, Mathf.Abs(dx) / (w + 1f));
                    }
                }
            }
            for (int i = 0; i < W * H; i++) px[i] = new Color(0.94f, 0.96f, 0.98f, mistA[i]);

            // micro-droplets: tiny bright points inside the mist (the sparkle of real condensation)
            for (int i = 0; i < 60000; i++)
            {
                int X = (int)(R() * W), Y = (int)(R() * H);
                float m = mistA[Y * W + X];
                if (m < 0.05f) continue;
                Over(px, W, H, X, Y, Color.white, Mathf.Min(0.5f, m * (0.6f + R() * 0.8f)));
            }
            // bigger drops, mostly in the misty rim: clearer inside, soft light on top, faint shade below
            for (int i = 0; i < 420; i++)
            {
                float cx = R() * W, cy = R() * H;
                if (EdgeAt(cx, cy) < 0.7f + R() * 0.2f) continue;
                float r = 1.6f + Mathf.Pow(R(), 3f) * 5.5f, ry = r * (1f + R() * 0.3f);
                int ri = Mathf.CeilToInt(ry) + 2;
                for (int dy = -ri; dy <= ri; dy++)
                    for (int dx = -ri; dx <= ri; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx / (r * r) + dy * dy / (ry * ry));
                        if (d > 1.25f) continue;
                        int X = (int)cx + dx, Y = (int)cy + dy;
                        if (X < 0 || Y < 0 || X >= W || Y >= H) continue;
                        int idx = Y * W + X;
                        if (d < 1f) px[idx].a *= Mathf.Lerp(0.25f, 1f, d * d);        // the drop gathers the mist: clearer
                        float up = Mathf.Clamp01(dy / ry * 0.5f + 0.5f);                 // 1 at the top of the drop
                        float rimK = Mathf.Exp(-Mathf.Pow((d - 0.9f) * 6f, 2f));
                        Over(px, W, H, X, Y, Color.white, rimK * up * 0.32f);
                        Over(px, W, H, X, Y, new Color(0.5f, 0.55f, 0.6f), rimK * (1f - up) * 0.1f);
                        float hl = Mathf.Clamp01(1f - Mathf.Sqrt((dx + r * 0.3f) * (dx + r * 0.3f) + (dy - ry * 0.45f) * (dy - ry * 0.45f)) / (r * 0.28f + 0.5f));
                        Over(px, W, H, X, Y, Color.white, hl * 0.55f);
                    }
            }
            return px;
        }

        /// A burst soap bubble (1024×576): a faint iridescent film (soft interference colours), the ring of the bubble
        /// and a few straight drops running down. Everything is computed per pixel with soft (anti-aliased) edges.
        static Color[] SoapTexture()
        {
            const int W = 1024, H = 576;
            var px = new Color[W * H];
            Vector2 c0 = new Vector2(W * 0.55f, H * 0.56f);
            float ringR = W * 0.19f;
            var rng = new System.Random(3);
            const int Drips = 9;
            var dx0 = new float[Drips]; var dy0 = new float[Drips]; var dlen = new float[Drips]; var dw = new float[Drips];
            for (int i = 0; i < Drips; i++)
            {
                dx0[i] = c0.x + ((float)rng.NextDouble() - 0.5f) * W * 0.36f;
                dy0[i] = c0.y - ringR * 0.5f - (float)rng.NextDouble() * 30f;
                dlen[i] = 50f + (float)rng.NextDouble() * 150f;
                dw[i] = 1.2f + (float)rng.NextDouble() * 1.3f;
            }
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float wx = x * 0.003f, wy = y * 0.003f;
                    float warp = Fbm(wx * 1.3f + 3f, wy * 1.3f, 3) * 1.6f;
                    float n = Fbm(wx + warp, wy - warp * 0.6f, 3);
                    float ex = x - c0.x, ey = (y - c0.y) * 1.25f;
                    float r = Mathf.Sqrt(ex * ex + ey * ey);
                    float dist = r / (W * 0.4f);
                    // film: thin, soft bands of colour, fading out from where the bubble hit
                    float film = Mathf.SmoothStep(1f, 0.3f, dist + (n - 0.5f) * 0.35f);
                    float bands = 0.5f + 0.5f * Mathf.Sin(n * 18f + dist * 4f);
                    Color iri = Color.HSVToRGB(Mathf.Repeat(n * 2f + dist * 0.6f, 1f), 0.4f, 1f);
                    float a = film * (0.05f + 0.12f * bands * bands);
                    // the bubble's ring: a smooth line, with soft gaps
                    float gap = Mathf.SmoothStep(0.35f, 0.55f, Noise(Mathf.Atan2(ey, ex) * 1.6f + 10f, 0.5f));
                    float ring = Mathf.Clamp01(1.6f - Mathf.Abs(r - ringR)) * gap;
                    a = Mathf.Max(a, ring * 0.28f);
                    Color col = Color.Lerp(iri, Color.HSVToRGB(Mathf.Repeat(Mathf.Atan2(ey, ex) / 6.283f * 2f, 1f), 0.35f, 1f), ring);
                    // straight drops running down from the splash (soft vertical lines ending in a bead)
                    for (int i = 0; i < Drips; i++)
                    {
                        float t = dy0[i] - y;
                        if (t < -6f || t > dlen[i] + 6f) continue;
                        float across = Mathf.Abs(x - dx0[i]);
                        float line = t >= 0f && t <= dlen[i] ? Mathf.Clamp01(dw[i] + 0.5f - across) * 0.16f * (1f - t / dlen[i] * 0.6f) : 0f;
                        float bead = Mathf.Clamp01(3.5f - Mathf.Sqrt(across * across + (t - dlen[i]) * (t - dlen[i]))) * 0.35f;
                        float da = Mathf.Max(line, bead);
                        if (da > a) { a = da; col = new Color(0.92f, 0.97f, 1f); }
                    }
                    px[y * W + x] = new Color(col.r, col.g, col.b, a);
                }
            return px;
        }

        static Texture2D SoftDisc(bool ringOnly)
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float a = ringOnly ? Mathf.Exp(-Mathf.Pow((d - 0.85f) * 9f, 2f)) + Mathf.Clamp01(1f - d) * 0.15f : Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f);
                    px[y * N + x] = new Color(1f, 1f, 1f, a);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
