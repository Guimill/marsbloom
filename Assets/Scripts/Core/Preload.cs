using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Builds every coded model once at launch, out of sight, then throws the copies away: the sculpted meshes
    /// stay in the model cache, so nothing is built later in the game (no pause after the landing cinematic,
    /// none when an upgrade, a machine or a find appears).
    public static class Preload
    {
        static readonly string[] Tools =
        {
            "tool_bubblewand", "tool_bubblepistol", "tool_bubblegun1", "tool_bubblegun2", "tool_bubblegun3", "tool_bubblebazooka", "tool_icepick", "tool_laser1", "tool_laser2", "tool_laser3", "tool_laser4", "tool_laser5",
            "tool_vacuum", "tool_vacuum1", "tool_vacuum2", "tool_vacuum3", "tool_seedgun",
        };

        public static void All()
        {
            float t0 = Time.realtimeSinceStartup;
            var holder = new GameObject("Preload").transform;
            holder.position = new Vector3(0f, -4000f, 0f);
            holder.gameObject.SetActive(false);
            int n = 0;
            foreach (var key in Tools)
            {
                var t = new GameObject(key).transform;
                t.SetParent(holder, false);
                if (Toy.Tool(key, t, out _)) n++;
            }
            var d = new GameObject("drone").transform;
            d.SetParent(holder, false);
            Toy.Drone(d, new List<Transform>());
            foreach (var def in GameDB.Items)
            {
                if (def.kind != ItemKind.Placeable) continue;
                Machine.BuildModel(def, holder, out _, out _);
                n++;
                if (def.id == "tree")                                // the bubble trees' other two shapes
                    for (int v = 1; v < 3; v++) { Toy.VariantSeed = v; Machine.BuildModel(def, holder, out _, out _); Toy.VariantSeed = 0; n++; }
            }
            foreach (var tr in GameDB.Treasures)
            {
                ArtifactModel.Build(tr, holder);
                n++;
            }
            for (int v = 0; v < Toy.Capsules.Length; v++) { Toy.Capsule(v, holder); n++; }
            Sdf.FinishPending();       // the big sculptures computed meanwhile in the background (trees, turbine)
            foreach (var def in GameDB.Items)
                if (def.kind == ItemKind.Placeable && !def.hidden) CapsuleDrop.SizeFor(def);
            Object.Destroy(holder.gameObject);
            Thumbs.Prewarm();          // the 3D pictures of the tool bar, the catalogue and the ship's hold
            Debug.Log($"[MarsBloom] {n} modèles préchargés en {Time.realtimeSinceStartup - t0:0.0} s");
        }
    }
}
