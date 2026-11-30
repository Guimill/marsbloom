using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using MarsBloom;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Model pipeline:
///   1. Drop models (.glb / .gltf / .fbx / .obj / prefabs) into Assets/Art/Models.
///   2. Name them after a slot key (see Docs/PROMPTS_3D.md), e.g. machine_reactor.glb, treasure_skull.glb.
///      Or put them in Assets/Art/Models/{Rocks,Plants,Trees,Petrified,Camp}/ for random scatter sets.
///   3. Mars Bloom > Models > Auto-assign. Empty slots keep the procedural placeholder.
public static class MarsModels
{
    public const string LibraryPath = "Assets/Art/ModelLibrary.asset";
    const string UserModels = "Assets/Art/Models";
    const string PolyHaven = "Assets/Art/ThirdParty/PolyHaven/Models";
    const string Kenney = "Assets/Art/ThirdParty/Kenney/SpaceKit";

    /// Bundled CC0 models used for a slot when the user has not provided one.
    static readonly Dictionary<string, string> Fallbacks = new Dictionary<string, string>
    {
        { "tool_drone", Kenney + "/Misc/craft_racer.glb" },
        { "fx_meteor", Kenney + "/Misc/meteor_detailed.glb" },
    };

    [MenuItem("Mars Bloom/Models/Auto-assign")]
    public static void AutoAssignMenu()
    {
        var lib = AutoAssign();
        AssignToScene(lib);
        Report();
    }

    public static ModelLibrary AutoAssign()
    {
        foreach (var d in new[] { UserModels, UserModels + "/Rocks", UserModels + "/Plants", UserModels + "/Trees", UserModels + "/Petrified", UserModels + "/Camp", UserModels + "/Wrecks", UserModels + "/Crystals" })
            Directory.CreateDirectory(d);
        AssetDatabase.Refresh();

        var lib = AssetDatabase.LoadAssetAtPath<ModelLibrary>(LibraryPath);
        if (!lib)
        {
            lib = ScriptableObject.CreateInstance<ModelLibrary>();
            AssetDatabase.CreateAsset(lib, LibraryPath);
        }

        // Ensure one slot per known key.
        foreach (var key in ModelLibrary.AllKeys())
            if (!lib.slots.Exists(s => s.key == key)) lib.slots.Add(new ModelLibrary.Slot { key = key });
        lib.slots.Sort((a, b) => string.CompareOrdinal(a.key, b.key));

        // Named models -> slots (user folder only; never overwrite a manual assignment with nothing).
        var byName = new Dictionary<string, GameObject>();
        foreach (var go in Models(UserModels, false))
            byName[go.name.ToLowerInvariant()] = go;
        foreach (var s in lib.slots)
        {
            if (byName.TryGetValue(s.key, out var m)) s.model = m;
            else if (!s.model && Fallbacks.TryGetValue(s.key, out var fb)) s.model = AssetDatabase.LoadAssetAtPath<GameObject>(fb);
        }

        // Scatter sets: user folders first, then the bundled CC0 Poly Haven assets.
        lib.rocks = Models(UserModels + "/Rocks").Concat(Models(PolyHaven + "/Rocks")).ToList();
        lib.plants = Models(UserModels + "/Plants").Concat(Models(PolyHaven + "/Plants")).ToList();
        lib.trees = Models(UserModels + "/Trees").Concat(Models(PolyHaven + "/Trees")).ToList();
        lib.petrified = Models(UserModels + "/Petrified").Concat(Models(PolyHaven + "/Props").Where(g => g.name.Contains("trunk"))).ToList();
        lib.campProps = Models(UserModels + "/Camp").Concat(Models(PolyHaven + "/Props").Where(g => !g.name.Contains("trunk")))
            .Concat(Models(Kenney + "/Camp")).ToList();
        lib.wrecks = Models(UserModels + "/Wrecks").Concat(Models(Kenney + "/Wrecks")).ToList();
        lib.crystals = Models(UserModels + "/Crystals").Concat(Models(Kenney + "/Crystals")).ToList();

        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        return lib;
    }

    /// Max triangles per model in each scatter set (instanced many times, so keep them light).
    static readonly Dictionary<string, int> Budget = new Dictionary<string, int>
    {
        { "/Rocks", 120000 }, { "/Plants", 60000 }, { "/Trees", 200000 }, { "/Camp", 100000 },
        { "/Props", 100000 }, { "/Petrified", 60000 }, { "/Wrecks", 150000 }, { "/Crystals", 60000 },
    };

    static IEnumerable<GameObject> Models(string folder, bool recursive = true)
    {
        int budget = int.MaxValue;
        foreach (var kv in Budget) if (folder.EndsWith(kv.Key)) budget = kv.Value;
        foreach (var go in ModelsRaw(folder, recursive))
        {
            int t = Tris(go);
            if (t <= budget) yield return go;
            else Debug.LogWarning($"[MarsBloom] {go.name} skipped: {t:N0} triangles > budget {budget:N0} for {folder}. Decimate it or raise the budget.");
        }
    }

    static IEnumerable<GameObject> ModelsRaw(string folder, bool recursive)
    {
        if (!AssetDatabase.IsValidFolder(folder)) yield break;
        foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!recursive && Path.GetDirectoryName(path).Replace('\\', '/') != folder) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go && go.GetComponentInChildren<Renderer>(true)) yield return go;
        }
    }

    public static void AssignToScene(ModelLibrary lib)
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.path.EndsWith("Mars.unity")) scene = EditorSceneManager.OpenScene("Assets/Scenes/Mars.unity");
        var boot = Object.FindAnyObjectByType<GameBootstrap>();
        if (!boot) return;
        boot.models = lib;
        EditorUtility.SetDirty(boot);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Mars Bloom/Models/Report")]
    public static void Report()
    {
        var lib = AssetDatabase.LoadAssetAtPath<ModelLibrary>(LibraryPath);
        if (!lib) { Debug.Log("[MarsBloom] No model library yet."); return; }
        var sb = new StringBuilder("[MarsBloom] Model library report\n");
        int filled = lib.slots.Count(s => s.model);
        sb.AppendLine($"Slots: {filled}/{lib.slots.Count} filled");
        foreach (var s in lib.slots.Where(s => s.model)) sb.AppendLine($"  {s.key,-26} {s.model.name} ({Tris(s.model):N0} tris)");
        void Set(string n, List<GameObject> l)
        {
            sb.AppendLine($"{n}: {l.Count}");
            foreach (var g in l) sb.AppendLine($"  {g.name,-34} {Tris(g):N0} tris");
        }
        Set("Rocks", lib.rocks);
        Set("Plants", lib.plants);
        Set("Trees", lib.trees);
        Set("Petrified", lib.petrified);
        Set("Camp props", lib.campProps);
        Set("Wrecks", lib.wrecks);
        Set("Crystals", lib.crystals);
        sb.AppendLine("Empty slots: " + string.Join(", ", lib.slots.Where(s => !s.model).Select(s => s.key)));
        Debug.Log(sb.ToString());
    }

    static int Tris(GameObject go)
    {
        int t = 0;
        void Count(Mesh m)
        {
            if (!m) return;
            for (int i = 0; i < m.subMeshCount; i++) t += (int)(m.GetIndexCount(i) / 3);
        }
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) Count(mf.sharedMesh);
        foreach (var sm in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Count(sm.sharedMesh);
        return t;
    }
}

/// Keeps the model library in step with the model folders: when models are added, removed or moved under
/// Assets/Art/Models or the Poly Haven folder, Auto-assign runs once after the import (no menu to remember).
class MarsModelsWatcher : AssetPostprocessor
{
    static bool queued;

    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (queued) return;
        bool Touches(string[] paths)
        {
            foreach (var p in paths)
                if ((p.StartsWith("Assets/Art/Models/") || p.StartsWith("Assets/Art/ThirdParty/PolyHaven/Models/")) && !p.EndsWith(".meta"))
                    return true;
            return false;
        }
        if (!Touches(imported) && !Touches(deleted) && !Touches(moved) && !Touches(movedFrom)) return;
        queued = true;
        EditorApplication.delayCall += () =>
        {
            queued = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var lib = MarsModels.AutoAssign();
            foreach (var slot in lib.slots) if (!slot.model) slot.model = null;      // clear references to deleted files
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MarsBloom] Bibliothèque de modèles mise à jour : {lib.rocks.Count} rochers, {lib.plants.Count} plantes, {lib.trees.Count} arbres.");
        };
    }
}
