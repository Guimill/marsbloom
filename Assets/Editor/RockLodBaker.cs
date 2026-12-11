using System.IO;
using UnityEditor;
using UnityEngine;

namespace MarsBloom
{
    /// The scanned rocks (Poly Haven, 40 000 to 110 000 triangles each) with Unity's mesh LODs: every heavy rock mesh
    /// is copied, given up to eight levels of detail (MeshLodUtility, down to a few hundred triangles) and saved in
    /// Resources/RockLods, where ModelFit picks it up in place of the original (RockLods). A stone far off or small
    /// on screen then costs a few hundred triangles instead of a hundred thousand, which is what lets the map be
    /// strewn with them (geyser cones, stones bedded round the boulders, outcrops).
    public static class RockLodBaker
    {
        const string Folder = "Assets/Resources/RockLods";

        [MenuItem("Mars Bloom/Models/Bake rock LODs")]
        public static void Bake()
        {
            var lib = AssetDatabase.LoadAssetAtPath<ModelLibrary>(MarsModels.LibraryPath);
            if (!lib) { Debug.LogWarning("[MarsBloom] no model library"); return; }
            Directory.CreateDirectory(Folder);
            int n = 0;
            foreach (var prefab in lib.rocks)
            {
                if (!prefab) continue;
                var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    var src = filters[i].sharedMesh;
                    if (!src || src.triangles.Length / 3 < RockLods.MinTriangles) continue;
                    var m = Object.Instantiate(src);
                    m.name = RockLods.Key(prefab.name, i);
                    MeshLodUtility.GenerateMeshLods(m, 8);
                    string path = $"{Folder}/{m.name}.asset";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(m, path);
                    n++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[MarsBloom] {n} rock meshes baked with LODs in {Folder}");
        }
    }
}
