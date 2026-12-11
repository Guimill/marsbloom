using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MarsBloom
{
    /// Optional 3D models that replace the procedural placeholders.
    /// Fill it with "Mars Bloom > Models > Auto-assign" (naming convention) or by hand.
    /// Any empty slot falls back to the built-in primitive model, so models can be added one by one.
    [CreateAssetMenu(menuName = "Mars Bloom/Model Library")]
    public class ModelLibrary : ScriptableObject
    {
        [Serializable]
        public class Slot
        {
            public string key;                 // e.g. "machine_reactor", "treasure_skull", "ship_lander"
            public GameObject model;
            [Tooltip("Euler rotation applied before fitting (fix models exported sideways).")]
            public Vector3 rotation;
            [Tooltip("Multiplier on the default fitted size.")]
            public float sizeMultiplier = 1f;
        }

        public List<Slot> slots = new List<Slot>();

        [Header("Scatter sets (random picks)")]
        public List<GameObject> rocks = new List<GameObject>();
        public List<GameObject> plants = new List<GameObject>();
        public List<GameObject> trees = new List<GameObject>();
        public List<GameObject> petrified = new List<GameObject>();
        public List<GameObject> campProps = new List<GameObject>();
        public List<GameObject> wrecks = new List<GameObject>();
        public List<GameObject> crystals = new List<GameObject>();

        public Slot Find(string key) => slots.Find(s => s.key == key && s.model);

        public static ModelLibrary Current => Art.A ? Art.A.models : null;

        /// Default fitted size per slot (metres): height for "Height" fits, largest side for "Max" fits.
        public static readonly Dictionary<string, (float size, bool byHeight)> Defaults = new Dictionary<string, (float, bool)>
        {
            { "machine_algae", (1.4f, true) },
            { "machine_bacteria", (1.3f, true) },
            { "machine_electrolyser", (2f, true) },
            { "machine_nitrate_drill", (3f, true) },
            { "machine_converter", (4.5f, true) },
            { "machine_tree", (5f, true) },
            { "machine_reactor", (5.5f, true) },
            { "ship_lander", (12f, true) },
            { "ship_droppod", (2.6f, true) },
            { "ship_terminal", (1.7f, true) },
            { "tool_bubblewand", (0.75f, false) },     // bubble launcher, first stage: the v1 wand
            { "tool_bubblepistol", (0.35f, false) },   // then the two-shot pistol (bubble_up level 1)
            { "tool_bubblegun1", (0.9f, false) },      // then the machine gun: 4 barrels (bubble_up level 2+)
            { "tool_bubblegun2", (0.95f, false) },     // 6 barrels (bubble_up level 3+)
            { "tool_bubblegun3", (1f, false) },        // 8 barrels, bigger tanks (bubble_up level 5+)
            { "tool_bubblebazooka", (1f, false) },     // the bubble bazooka
            { "tool_seedgun", (0.45f, false) },
            { "tool_drone", (0.9f, false) },
            { "machine_ghg_factory", (3.6f, true) },
            { "machine_mirror", (3.6f, true) },
            { "machine_permafrost", (2.8f, true) },
            { "machine_humidifier", (2.6f, true) },
            { "tool_icepick", (0.45f, false) },
            { "tool_laser", (0.45f, false) },
            { "tool_vacuum", (0.5f, false) },
            { "fx_meteor", (2.5f, false) },
            { "machine_ammonia", (3.4f, true) },
            { "npc_rover", (0.95f, true) },       // PIP, the mission rover
            { "machine_steam", (3f, true) },      // UN steam engine (first mission reward)
        };

        public static IEnumerable<string> AllKeys()
        {
            foreach (var k in Defaults.Keys) yield return k;
            foreach (var t in GameDB.Treasures) yield return "treasure_" + t.id;
        }

        public static (float size, bool byHeight) DefaultFor(string key) =>
            Defaults.TryGetValue(key, out var d) ? d : key.StartsWith("treasure_") ? (0.7f, false) : (1f, false);

        /// Instantiates the model for `key` fitted to its default size, or returns null if the slot is empty.
        public static Transform Spawn(string key, Transform parent)
        {
            if (Toy.Replaces(key)) return null;    // PIP art direction: hand-built model (World/Toy.cs)
            var lib = Current;
            var slot = lib ? lib.Find(key) : null;
            if (slot == null) return null;
            var (size, byHeight) = DefaultFor(key);
            return ModelFit.Spawn(slot.model, parent, size * Mathf.Max(0.01f, slot.sizeMultiplier), byHeight, Quaternion.Euler(slot.rotation));
        }

        public static GameObject Pick(List<GameObject> set, System.Random rng)
        {
            if (set == null || set.Count == 0) return null;
            var g = set[rng.Next(set.Count)];
            return g;
        }
    }

    /// Instantiates an arbitrary model and normalises it: uniform scale to a target size,
    /// bottom-centre on the parent's origin, optional distance culling.
    public static class ModelFit
    {
        public static Transform Spawn(GameObject prefab, Transform parent, float size, bool byHeight, Quaternion rotation,
            float cullScreenHeight = 0f, bool shadows = true, bool oneVariant = false)
        {
            var holder = new GameObject(prefab.name).transform;
            holder.SetParent(parent, false);
            var inst = UnityEngine.Object.Instantiate(prefab, holder);
            RockLods.Apply(prefab.name, inst.transform);          // the scanned rocks' LOD meshes (before any child is dropped)
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = rotation;
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>()) UnityEngine.Object.Destroy(c);
            foreach (var cam in inst.GetComponentsInChildren<Camera>()) UnityEngine.Object.Destroy(cam.gameObject);
            foreach (var l in inst.GetComponentsInChildren<Light>()) UnityEngine.Object.Destroy(l);
            if (oneVariant) KeepOneVariant(inst.transform);

            var b = LocalBounds(holder, inst.transform);
            float dim = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            float s = dim > 1e-4f ? size / dim : 1f;
            inst.transform.localScale = Vector3.one * s;
            inst.transform.localPosition = -new Vector3(b.center.x, b.min.y, b.center.z) * s;

            if (!shadows)
                foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;

            if (cullScreenHeight > 0f)
            {
                var lod = holder.gameObject.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(cullScreenHeight, inst.GetComponentsInChildren<Renderer>()) });
                lod.RecalculateBounds();
            }
            return holder;
        }

        /// Scanned asset packs (Poly Haven) put several variants of a plant or rock side by side in one file, and
        /// some keep every level of detail on top of each other. Keeps the most detailed level and one variant
        /// picked at random, moved to the origin.
        public static void KeepOneVariant(Transform root)
        {
            var t = root;
            while (t.childCount == 1 && !t.GetComponent<Renderer>()) t = t.GetChild(0);   // glTF scene wrapper
            var kids = new List<Transform>();
            foreach (Transform c in t) if (c.GetComponentInChildren<Renderer>(true)) kids.Add(c);
            if (kids.Count < 2) return;
            bool lods = kids.Exists(c => c.name.Contains("_LOD"));
            var keep = lods ? kids.FindAll(c => c.name.EndsWith("_LOD0")) : new List<Transform>(kids);
            if (keep.Count == 0) keep.Add(kids[0]);
            var chosen = keep[UnityEngine.Random.Range(0, keep.Count)];
            foreach (var c in kids) if (c != chosen) UnityEngine.Object.DestroyImmediate(c.gameObject);
            chosen.localPosition = new Vector3(0f, chosen.localPosition.y, 0f);
        }

        /// Renderer bounds of `content` expressed in `space` local coordinates.
        public static Bounds LocalBounds(Transform space, Transform content)
        {
            var rs = content.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            bool init = false;
            var result = new Bounds();
            foreach (var r in rs)
            {
                if (r is ParticleSystemRenderer) continue;
                var mf = r.GetComponent<MeshFilter>();
                Bounds lb = mf && mf.sharedMesh ? mf.sharedMesh.bounds : (r is SkinnedMeshRenderer smr ? smr.localBounds : new Bounds());
                var m = space.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Vector3 c = lb.center, e = lb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(c + Vector3.Scale(e, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                    if (!init) { result = new Bounds(p, Vector3.zero); init = true; }
                    else result.Encapsulate(p);
                }
            }
            return result;
        }

        /// Static prop collision. Used to be a shrunken bounding box (you could walk into rocks and props);
        /// now exact: see AddTightColliders. `shrink` only applies to the box fallback.
        public static Collider AddBoxCollider(Transform holder, float shrink = 0.9f) => AddTightColliders(holder, Mathf.Max(shrink, 0.9f));

        /// Exact collision for a static model: a (non-convex) mesh collider on every mesh part, built from the
        /// visual mesh itself; a box fitted to the part when its mesh can't be read. Existing colliders are kept.
        public static Collider AddTightColliders(Transform holder, float boxShrink = 0.95f)
        {
            Collider first = null;
            foreach (var mf in holder.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (!m || m.vertexCount < 3 || mf.GetComponent<ParticleSystem>()) continue;
                var existing = mf.GetComponent<Collider>();
                if (existing) { if (!first) first = existing; continue; }
                Collider c;
                if (m.isReadable)
                {
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = m;
                    c = mc;
                }
                else
                {
                    var bc = mf.gameObject.AddComponent<BoxCollider>();
                    bc.center = m.bounds.center;
                    bc.size = m.bounds.size * boxShrink;
                    c = bc;
                }
                if (!first) first = c;
            }
            if (!first)
            {
                var b = LocalBounds(holder, holder);
                var col = holder.gameObject.AddComponent<BoxCollider>();
                col.center = b.center;
                col.size = b.size * boxShrink;
                first = col;
            }
            return first;
        }
    }
}
