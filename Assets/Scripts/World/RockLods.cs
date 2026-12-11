using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// The scanned rocks' meshes with levels of detail (baked by "Mars Bloom > Models > Bake rock LODs" into
    /// Resources/RockLods): a spawned rock gets them in place of its full-detail meshes, so far or small stones cost a
    /// few hundred triangles. A rock without a baked version keeps its own mesh.
    public static class RockLods
    {
        public const int MinTriangles = 5000;
        static Dictionary<string, Mesh> map;

        /// The name a rock's i-th mesh is baked under.
        public static string Key(string prefabName, int index) => prefabName + "__lod" + index;

        /// Swaps the meshes of a freshly instantiated rock (`inst`, made from `prefabName`) for their LOD versions.
        public static void Apply(string prefabName, Transform inst)
        {
            if (map == null)
            {
                map = new Dictionary<string, Mesh>();
                foreach (var m in Resources.LoadAll<Mesh>("RockLods")) map[m.name] = m;
            }
            if (map.Count == 0) return;
            var filters = inst.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
                if (map.TryGetValue(Key(prefabName, i), out var lod)) filters[i].sharedMesh = lod;
        }
    }
}
