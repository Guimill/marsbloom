using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MarsBloom
{
    /// Little studio photos of the 3D models, for the UI (tool bar, catalogue, ship inventory).
    /// The model is built far below the map on a layer of its own, lit by a key and a fill light, and shot
    /// twice by a private camera, on black then on white: the difference between the two gives the exact
    /// transparency (soap films and glass included), then the image is shrunk 2:1 (smooth edges).
    /// Each picture is made once and kept.
    public static class Thumbs
    {
        const int Layer = 30;
        const int Size = 256, Shot = Size * 2;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> masks = new Dictionary<string, Texture2D>();
        static Camera cam;
        static Light key, fill;
        static RenderTexture rt;
        static Texture2D readback;
        static Color32[] onBlack;

        /// Side view (barrel to the right) for the hand tools.
        static readonly Vector3 ToolView = new Vector3(1f, 0.32f, -0.42f);
        static readonly Vector3 ObjectView = new Vector3(0.55f, 0.5f, -1f);
        /// How big each tool sits in its picture (1 = its bounding sphere fills it).
        static float ToolZoom(string key) => key == "tool_icepick" ? 1.28f : 1f;

        /// The v1 wand is seen from the front (its ring face on); the other tools from the side.
        static Vector3 ToolDir(string key) => key == ToolBelt.WandV1Key ? new Vector3(0.4f, 0.15f, -1f) : ToolView;

        public static Texture2D Tool(string toolKey) => Get("tool:" + toolKey, ToolDir(toolKey), ToolZoom(toolKey), root =>
        {
            if (toolKey == "tool_scanner") Toy.ScannerTool(root);
            else Toy.Tool(toolKey, root, out _);
        });

        public static Texture2D Machine(ItemDef d) => d == null ? null : Get("machine:" + d.id, ObjectView, 1f,
            root => MarsBloom.Machine.BuildModel(d, root, out _, out _));

        public static Texture2D Treasure(TreasureDef t) => t == null ? null : Get("treasure:" + t.id, ObjectView, 1f,
            root => ArtifactModel.Build(t, root));

        /// An astronaut in a suit, standing, seen from the front three-quarters.
        public static Texture2D Suit(SuitSpec s) => s == null ? null : Get("suit:" + s.id, new Vector3(0.55f, 0.18f, -1f), 1f,
            root => Toy.Astronaut(s, root, false));

        /// The first flag planted: the astronaut in the worn suit beside the UN flag, one glove on the pole, the
        /// other on the hip, helmet raised towards the cloth (the card of the first mission step).
        public static Texture2D FlagPlanted(SuitSpec s) => s == null ? null : Get("flag_planted:" + s.id, new Vector3(0.5f, 0.22f, -1f), 1.05f, root =>
        {
            var rig = Toy.Astronaut(s, root, false);
            var t = rig.root;
            var pole = new GameObject("Flag").transform;
            pole.SetParent(root, false);
            pole.localPosition = new Vector3(-0.47f, 0f, -0.1f);                // where the glove closes (palm ≈ -0.46, 1.5, -0.11)
            UNFlag.Build(pole);
            // the joints of the rig (Toy.Astronaut): the parts are siblings, each placed at its own pivot
            Vector3 shL = new Vector3(-0.25f, 1.42f, 0f), elL = new Vector3(-0.3f, 1.14f, 0.02f), wrL = new Vector3(-0.32f, 0.88f, -0.02f);
            Vector3 M(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            void Pose(string upper, string fore, Vector3 sh, Vector3 el, Vector3 wr, Vector3 elbowTo, Vector3 wristTo)
            {
                var u = t.Find(upper); var f = t.Find(fore);
                if (!u || !f) return;
                u.localRotation = Quaternion.FromToRotation(el - sh, elbowTo - sh);
                var elbow = sh + u.localRotation * (el - sh);
                f.localPosition = elbow;
                f.localRotation = Quaternion.FromToRotation(wr - el, wristTo - elbow);
            }
            // the glove round the pole at shoulder height
            Pose("UpperArmL", "ForearmL", shL, elL, wrL, new Vector3(-0.43f, 1.2f, -0.06f), new Vector3(-0.45f, 1.42f, -0.1f));
            // the other on the hip
            Pose("UpperArmR", "ForearmR", M(shL), M(elL), M(wrL), new Vector3(0.4f, 1.16f, 0.05f), new Vector3(0.21f, 0.99f, -0.03f));
            var head = t.Find("Helmet");
            if (head) head.localRotation = Quaternion.Euler(14f, -12f, 0f);
        });

        /// The prospecting drone, for the shop.
        public static Texture2D Drone() => Get("drone", ObjectView, 1f, root => Toy.Drone(root, new System.Collections.Generic.List<Transform>()));

        /// A closed delivery capsule (with its heat shield), for the order panel.
        public static Texture2D Capsule(int v) => Get("capsule:" + v, ObjectView, 1f, root => Toy.Capsule(v, root));

        /// The same picture as a flat white shape (alpha only), to show an undiscovered piece as a silhouette.
        public static Texture2D Silhouette(TreasureDef t)
        {
            if (t == null) return null;
            if (masks.TryGetValue("treasure:" + t.id, out var m) && m) return m;
            Treasure(t);         // the mask is made with the picture
            return masks.TryGetValue("treasure:" + t.id, out m) ? m : null;
        }

        /// The tool card picture of a tool bar slot (null for anything that is not a hand tool).
        public static Texture2D ForSlot(string slot)
        {
            switch (slot)
            {
                case ToolBelt.BubbleToy: return Tool(ToolBelt.WandKeyForLevel());
                case ToolBelt.BubbleBazooka: return Tool("tool_bubblebazooka");
                case ToolBelt.Mining: return Tool(ToolBelt.LaserLevel > 0 ? ToolBelt.LaserKey(ToolBelt.LaserLevel) : "tool_icepick");
                case ToolBelt.Vacuum: return Tool(ToolBelt.VacuumKey(Game.I ? Game.I.Level("vacuum_up") : 0));
                case ToolBelt.ScanTool: return Tool("tool_scanner");
                case ToolBelt.SeedGun: return Tool("tool_seedgun");
                case ToolBelt.FlagTool: return Get("tool:unflag", ObjectView, 1f, root => UNFlag.Build(root));
                default: return null;
            }
        }

        /// Shoots every picture the menus will need (at launch, with the model cache already warm).
        public static void Prewarm() { var e = PrewarmRoutine(null); while (e.MoveNext()) { } }

        /// The same, in slices of about 50 ms (the loading screen moves between them), telling `progress` (0..1).
        public static System.Collections.IEnumerator PrewarmRoutine(Action<float> progress)
        {
            float t0 = Time.realtimeSinceStartup;
            var jobs = new List<Action>();
            foreach (var k in new[] { "tool_bubblewand", "tool_bubblepistol", "tool_bubblegun1", "tool_bubblegun2", "tool_bubblegun3", "tool_bubblebazooka", "tool_icepick", "tool_vacuum", "tool_vacuum1", "tool_vacuum2",
                                      "tool_vacuum3", "tool_seedgun", "tool_scanner" })
            {
                string kk = k;
                jobs.Add(() => Tool(kk));
            }
            foreach (var d in GameDB.Items)
                if (d.kind == ItemKind.Placeable && !d.hidden) { var dd = d; jobs.Add(() => Machine(dd)); }
            foreach (var t in GameDB.Treasures) { var tt = t; jobs.Add(() => Treasure(tt)); }
            for (int v = 0; v < Toy.Capsules.Length; v++) { int vv = v; jobs.Add(() => Capsule(vv)); }
            foreach (var s in Suits.All) { var ss = s; jobs.Add(() => Suit(ss)); }
            int i = 0;
            while (i < jobs.Count)
            {
                float start = Time.realtimeSinceStartup;
                Batch(() =>
                {
                    while (i < jobs.Count)
                    {
                        jobs[i++]();
                        if (Time.realtimeSinceStartup - start > 0.05f) break;
                    }
                });
                progress?.Invoke(i / (float)jobs.Count);
                if (i < jobs.Count) yield return null;
            }
            Debug.Log($"[MarsBloom] {cache.Count} vignettes 3D en {Time.realtimeSinceStartup - t0:0.00} s");
        }

        // ------------------------------------------------------------ studio

        static int batchDepth;
        static readonly List<Light> sceneLights = new List<Light>();
        static bool savedFog;
        static SphericalHarmonicsL2 savedAmbient;
        static Light savedSun;

        /// Runs several shots under one studio setup (the scene's directional lights off, flat ambient, no fog).
        static void Batch(Action shots)
        {
            if (batchDepth++ == 0) Studio(true);
            try { shots(); }
            finally { if (--batchDepth == 0) Studio(false); }
        }

        static void Studio(bool on)
        {
            Setup();
            if (on)
            {
                sceneLights.Clear();
                foreach (var l in UnityEngine.Object.FindObjectsByType<Light>())
                    if (l.enabled && l != key && l != fill && l.type == LightType.Directional) { sceneLights.Add(l); l.enabled = false; }
                savedFog = RenderSettings.fog;
                savedAmbient = RenderSettings.ambientProbe;
                savedSun = RenderSettings.sun;
                RenderSettings.fog = false;
                var sh = new SphericalHarmonicsL2();
                sh.AddAmbientLight(new Color(0.42f, 0.42f, 0.45f));
                RenderSettings.ambientProbe = sh;
                RenderSettings.sun = key;
                key.enabled = fill.enabled = true;
            }
            else
            {
                key.enabled = fill.enabled = false;
                foreach (var l in sceneLights) if (l) l.enabled = true;
                sceneLights.Clear();
                RenderSettings.fog = savedFog;
                RenderSettings.ambientProbe = savedAmbient;
                RenderSettings.sun = savedSun;
            }
        }

        static void Setup()
        {
            if (cam) return;
            var go = new GameObject("ThumbStudio");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.transform.position = new Vector3(0f, -8000f, 0f);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(1f, 0f, 1f, 0f);
            cam.cullingMask = 1 << Layer;
            cam.fieldOfView = 20f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 100f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.antialiasing = AntialiasingMode.None;
            data.requiresDepthTexture = false;
            data.requiresColorTexture = false;

            key = new GameObject("ThumbKey").AddComponent<Light>();
            key.transform.SetParent(go.transform, false);
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.95f, 0.88f);
            key.intensity = 1.5f;
            key.shadows = LightShadows.None;
            key.cullingMask = 1 << Layer;
            key.enabled = false;
            fill = new GameObject("ThumbFill").AddComponent<Light>();
            fill.transform.SetParent(go.transform, false);
            fill.type = LightType.Directional;
            fill.color = new Color(0.65f, 0.8f, 1f);
            fill.intensity = 0.55f;
            fill.shadows = LightShadows.None;
            fill.cullingMask = 1 << Layer;
            fill.enabled = false;

            rt = new RenderTexture(Shot, Shot, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "ThumbShot", antiAliasing = 1 };
            rt.Create();
            readback = new Texture2D(Shot, Shot, TextureFormat.RGBA32, false, false);
        }

        static Texture2D Get(string id, Vector3 view, float zoom, Action<Transform> build)
        {
            if (cache.TryGetValue(id, out var tex) && tex) return tex;
            tex = null;
            Batch(() => tex = Shoot(id, view, zoom, build));
            cache[id] = tex;
            return tex;
        }

        static Texture2D Shoot(string id, Vector3 view, float zoom, Action<Transform> build)
        {
            var root = new GameObject("Thumb_" + id).transform;
            root.position = cam.transform.position + new Vector3(0f, 0f, 30f);
            try
            {
                build(root);
                foreach (var p in root.GetComponentsInChildren<ParticleSystem>(true)) p.gameObject.SetActive(false);
                foreach (var l in root.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var c in root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                // effects reaching far out of the model (the orbital mirror's 200 m sunbeam) would shrink it to a dot
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (IsFx(r)) r.gameObject.SetActive(false);
                Art.SetLayer(root.gameObject, Layer);

                // frame the model: its bounding sphere fills the picture
                bool any = false;
                var b = new Bounds(root.position, Vector3.zero);
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
                if (!any) return null;
                float radius = Mathf.Max(0.01f, b.extents.magnitude);
                Vector3 dir = view.normalized;
                float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.86f / zoom;
                cam.transform.position = b.center + dir * dist;
                cam.transform.rotation = Quaternion.LookRotation(-dir, Vector3.up);
                cam.nearClipPlane = Mathf.Max(0.005f, dist - radius * 1.5f);
                cam.farClipPlane = dist + radius * 1.5f;
                key.transform.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(-40f, Vector3.up) * -dir + Vector3.down * 0.9f);
                fill.transform.rotation = Quaternion.LookRotation(Quaternion.AngleAxis(120f, Vector3.up) * -dir + Vector3.down * 0.2f);

                onBlack = Capture(Color.black);
                var onWhite = Capture(Color.white);
                return Shrink(onBlack, onWhite, id);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[MarsBloom] vignette {id} : {e.Message}");
                return null;
            }
            finally
            {
                root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.gameObject);
            }
        }

        /// Parts that are light effects rather than the object (left out of pictures and size measures).
        public static bool IsFx(Renderer r) => r is ParticleSystemRenderer || r.name == "OrbitalBeam";

        static Color32[] Capture(Color background)
        {
            cam.backgroundColor = new Color(background.r, background.g, background.b, 0f);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            readback.ReadPixels(new Rect(0, 0, Shot, Shot), 0, 0, false);
            readback.Apply(false);
            RenderTexture.active = prev;
            return readback.GetPixels32();
        }

        /// Difference matting: on black a pixel is a*C, on white a*C + (1-a), so a = 1 - (white - black) and the
        /// colour is black / a. The 2x2 box filter averages premultiplied colours (no dark or light fringe).
        static Texture2D Shrink(Color32[] blk, Color32[] wht, string id)
        {
            var d = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float r = 0f, g = 0f, b = 0f, a = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        int i = (y * 2 + (k >> 1)) * Shot + x * 2 + (k & 1);
                        Color32 cb = blk[i], cw = wht[i];
                        float diff = ((cw.r - cb.r) + (cw.g - cb.g) + (cw.b - cb.b)) / (3f * 255f);
                        float al = Mathf.Clamp01(1f - diff);
                        if (al < 0.02f) continue;
                        r += cb.r; g += cb.g; b += cb.b;       // premultiplied already (shot on black)
                        a += al;
                    }
                    if (a <= 0f) { d[y * Size + x] = new Color32(0, 0, 0, 0); continue; }
                    d[y * Size + x] = new Color32((byte)Mathf.Clamp(r / a, 0f, 255f), (byte)Mathf.Clamp(g / a, 0f, 255f), (byte)Mathf.Clamp(b / a, 0f, 255f),
                        (byte)Mathf.Clamp(a / 4f * 255f, 0f, 255f));
                }
            if (id.StartsWith("treasure:"))
            {
                var w = new Color32[d.Length];
                for (int i = 0; i < d.Length; i++) w[i] = new Color32(255, 255, 255, d[i].a);
                masks[id] = Make(w, "Silhouette_" + id);
            }
            return Make(d, "Thumb_" + id);
        }

        static Texture2D Make(Color32[] px, string name)
        {
            var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
