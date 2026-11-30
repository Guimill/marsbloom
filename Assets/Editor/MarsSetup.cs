using System.IO;
using MarsBloom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// Generates every asset the game needs (textures, URP materials, terrain layers,
/// HDRI import settings, render pipeline assignment) and the main scene.
public static class MarsSetup
{
    const string Art = "Assets/Art";
    const string ScenePath = "Assets/Scenes/Mars.unity";

    [MenuItem("Mars Bloom/Rebuild Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(Art + "/Textures");
        Directory.CreateDirectory(Art + "/Materials");
        Directory.CreateDirectory("Assets/Scenes");

        // ---- render pipeline
        var rp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        GraphicsSettings.defaultRenderPipeline = rp;
        int q = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = rp;
        }
        QualitySettings.SetQualityLevel(q, false);
        PlayerSettings.colorSpace = ColorSpace.Linear;

        // ---- HDRI
        const string hdriPath = Art + "/HDRI/MarsSky.hdr";
        var ti = (TextureImporter)AssetImporter.GetAtPath(hdriPath);
        ti.textureShape = TextureImporterShape.Texture2D;
        ti.mipmapEnabled = false;
        ti.wrapModeU = TextureWrapMode.Repeat;
        ti.wrapModeV = TextureWrapMode.Clamp;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.SaveAndReimport();
        var hdri = AssetDatabase.LoadAssetAtPath<Texture2D>(hdriPath);

        // ---- textures
        var dustTex = Tex("Dust", 512, (x, y) => Grade(new Color(0.74f, 0.42f, 0.26f), Noise(x, y, 512, 6f, 5), Noise(x, y, 512, 64f, 2), 0.35f, 0.25f));
        var rockTex = Tex("Rock", 512, (x, y) =>
        {
            float cracks = Mathf.Abs(Noise(x, y, 512, 10f, 4) * 2f - 1f);
            return Grade(new Color(0.42f, 0.22f, 0.15f), Noise(x, y, 512, 4f, 5), cracks, 0.45f, 0.5f);
        });
        var greenTex = Tex("Green", 512, (x, y) => Grade(new Color(0.32f, 0.48f, 0.2f), Noise(x, y, 512, 8f, 4), Noise(x, y, 512, 80f, 2), 0.4f, 0.35f));
        var dotTex = Tex("SoftDot", 64, (x, y) =>
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f;
            float a = Mathf.Clamp01(1f - d);
            return new Color(1f, 1f, 1f, a * a);
        }, true);

        // ---- terrain layers (scanned CC0 Poly Haven textures when present, generated noise otherwise)
        var dustL = Layer("Dust", PH("red_sand", "diff") ?? dustTex, PH("red_sand", "nor_gl"), 5f, 0.1f);
        var rockL = Layer("Rock", PH("rock_boulder_dry", "diff") ?? rockTex, PH("rock_boulder_dry", "nor_gl"), 8f, 0.2f);
        var greenL = Layer("Green", PH("sparse_grass", "diff") ?? greenTex, PH("sparse_grass", "nor_gl"), 4f, 0.15f);

        // ---- materials
        var lit = Mat("Lit", "Universal Render Pipeline/Lit", m => m.SetFloat("_Smoothness", 0.25f));
        var litE = Mat("LitEmissive", "Universal Render Pipeline/Lit", m =>
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.white);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });
        var water = Mat("Water", "Universal Render Pipeline/Lit", m =>
        {
            m.SetColor("_BaseColor", new Color(0.05f, 0.2f, 0.28f));
            m.SetFloat("_Smoothness", 0.96f);
            m.SetFloat("_Metallic", 0.1f);
        });
        var ice = Mat("Ice", "Universal Render Pipeline/Lit", m =>
        {
            m.SetColor("_BaseColor", new Color(0.78f, 0.88f, 0.96f));
            m.SetFloat("_Smoothness", 0.85f);
        });
        var sky = Mat("MarsSky", "MarsBloom/HDRISky", m => m.SetTexture("_MainTex", hdri));
        var bubble = Mat("Bubble", "MarsBloom/Bubble", null);
        var glow = Mat("Glow", "MarsBloom/Glow", null);
        var particle = Mat("Particle", "Universal Render Pipeline/Particles/Unlit", m =>
        {
            m.SetTexture("_BaseMap", dotTex);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        });
        var terrain = Mat("Terrain", "Universal Render Pipeline/Terrain/Lit", null);
        var worldText = Mat("WorldText", "MarsBloom/WorldText", null);

        // Painted metal panels (ship hull, machines) and grated floor: scanned CC0 PBR textures.
        var panelAlbedo = Grayscale(PH("metal_plate", "diff"), "PanelGray");
        var panelMat = Mat("Panel", "Universal Render Pipeline/Lit", m =>
        {
            if (panelAlbedo) m.SetTexture("_BaseMap", panelAlbedo);
            var n = PH("metal_plate", "nor_gl");
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.35f); }
            m.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
        });
        var floorMat = Mat("Floor", "Universal Render Pipeline/Lit", m =>
        {
            var d = PH("metal_grate_rusty", "diff");
            var n = PH("metal_grate_rusty", "nor_gl");
            if (d) m.SetTexture("_BaseMap", d);
            if (n) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            m.SetColor("_BaseColor", new Color(0.75f, 0.75f, 0.78f));
            m.SetFloat("_Smoothness", 0.45f);
            m.SetFloat("_Metallic", 0.7f);
            m.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
        });

        ConfigureRenderer(rp);

        // ---- scene
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = sky;
        var boot = new GameObject("Game").AddComponent<GameBootstrap>();
        boot.litMaterial = lit;
        boot.litEmissiveMaterial = litE;
        boot.skyMaterial = sky;
        boot.bubbleMaterial = bubble;
        boot.glowMaterial = glow;
        boot.particleMaterial = particle;
        boot.terrainMaterial = terrain;
        boot.waterMaterial = water;
        boot.iceMaterial = ice;
        boot.worldTextMaterial = worldText;
        boot.panelMaterial = panelMat;
        boot.floorMaterial = floorMat;
        boot.dustLayer = dustL;
        boot.rockLayer = rockL;
        boot.greenLayer = greenL;
        boot.uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        boot.models = MarsModels.AutoAssign();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("[MarsBloom] Scene built: " + ScenePath);
    }

    // ------------------------------------------------------------ helpers

    static Material Mat(string name, string shader, System.Action<Material> setup)
    {
        string path = $"{Art}/Materials/{name}.mat";
        var s = Shader.Find(shader);
        if (!s) { Debug.LogError("[MarsBloom] Shader not found: " + shader); s = Shader.Find("Universal Render Pipeline/Lit"); }
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
        m.shader = s;
        setup?.Invoke(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Higher-quality rendering: 4K main light shadows, 4 cascades, SSAO renderer feature.
    static void ConfigureRenderer(RenderPipelineAsset rp)
    {
        if (!rp) return;
        var so = new SerializedObject(rp);
        var res = so.FindProperty("m_MainLightShadowmapResolution");
        if (res != null) res.intValue = 4096;
        var add = so.FindProperty("m_AdditionalLightsShadowmapResolution");
        if (add != null) add.intValue = 2048;
        var addOn = so.FindProperty("m_AdditionalLightShadowsSupported");
        if (addOn != null) addOn.boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();

        var data = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.ScriptableRendererData>("Assets/Settings/PC_Renderer.asset");
        if (!data) return;
        var ssaoType = System.Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
        if (ssaoType == null) { Debug.LogWarning("[MarsBloom] SSAO feature type not found"); return; }
        if (data.rendererFeatures.Exists(f => f && f.GetType() == ssaoType)) return;
        var feature = (UnityEngine.Rendering.Universal.ScriptableRendererFeature)ScriptableObject.CreateInstance(ssaoType);
        feature.name = "SSAO";
        AssetDatabase.AddObjectToAsset(feature, data);
        data.rendererFeatures.Add(feature);
        var dso = new SerializedObject(data);
        var map = dso.FindProperty("m_RendererFeatureMap");
        if (map != null)
        {
            map.arraySize++;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long id);
            map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorUtility.SetDirty(data);
        Debug.Log("[MarsBloom] SSAO renderer feature added");
    }

    /// Desaturated copy of a texture so a material colour can tint it (white hull from painted metal).
    static Texture2D Grayscale(Texture2D src, string name)
    {
        if (!src) return null;
        string path = $"{Art}/Textures/{name}.png";
        if (File.Exists(path)) return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        string srcPath = AssetDatabase.GetAssetPath(src);
        var ti = (TextureImporter)AssetImporter.GetAtPath(srcPath);
        bool wasReadable = ti.isReadable;
        if (!wasReadable) { ti.isReadable = true; ti.SaveAndReimport(); }
        var px = src.GetPixels();
        float mean = 0f;
        for (int i = 0; i < px.Length; i++) mean += px[i].grayscale;
        mean /= px.Length;
        float k = 0.82f / Mathf.Max(0.05f, mean);
        for (int i = 0; i < px.Length; i++)
        {
            float g = Mathf.Clamp01(Mathf.Lerp(0.86f, px[i].grayscale * k, 0.18f));
            px[i] = new Color(g, g, g, 1f);
        }
        var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, true);
        t.SetPixels(px);
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        if (!wasReadable) { ti.isReadable = false; ti.SaveAndReimport(); }
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// Finds a downloaded Poly Haven texture map (e.g. "diff", "nor_gl") and fixes its import settings.
    static Texture2D PH(string asset, string map)
    {
        string dir = $"{Art}/ThirdParty/PolyHaven/Textures/{asset}";
        if (!AssetDatabase.IsValidFolder(dir)) return null;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileNameWithoutExtension(p).Contains("_" + map + "_")) continue;
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            bool normal = map.StartsWith("nor");
            if (normal && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static TerrainLayer Layer(string name, Texture2D tex, Texture2D normal, float tile, float smooth)
    {
        string path = $"{Art}/Materials/{name}.terrainlayer";
        var l = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (!l) { l = new TerrainLayer(); AssetDatabase.CreateAsset(l, path); }
        l.diffuseTexture = tex;
        l.normalMapTexture = normal;
        l.normalScale = 1f;
        l.tileSize = new Vector2(tile, tile);
        l.smoothness = smooth;
        l.metallic = 0f;
        EditorUtility.SetDirty(l);
        return l;
    }

    static Texture2D Tex(string name, int size, System.Func<int, int, Color> f, bool alpha = false)
    {
        string path = $"{Art}/Textures/{name}.png";
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                px[y * size + x] = f(x, y);
        t.SetPixels(px);
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.alphaIsTransparency = alpha;
        ti.wrapMode = alpha ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// Tileable fractal noise via 4-corner blending.
    static float Noise(int x, int y, int size, float freq, int oct)
    {
        float Raw(float px, float py)
        {
            float a = 0.5f, f = freq / size, s = 0f, n = 0f;
            for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(px * f + 11.3f * i, py * f + 7.1f * i); n += a; a *= 0.5f; f *= 2f; }
            return s / n;
        }
        float w = size, fx = x / w, fy = y / w;
        return Raw(x, y) * (1 - fx) * (1 - fy) + Raw(x - w, y) * fx * (1 - fy) + Raw(x, y - w) * (1 - fx) * fy + Raw(x - w, y - w) * fx * fy;
    }

    static Color Grade(Color baseC, float broad, float fine, float broadAmt, float fineAmt)
    {
        float k = 1f + (broad - 0.5f) * 2f * broadAmt + (fine - 0.5f) * 2f * fineAmt;
        return new Color(Mathf.Clamp01(baseC.r * k), Mathf.Clamp01(baseC.g * k), Mathf.Clamp01(baseC.b * k), 1f);
    }
}
