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
            var e = Routine(null);
            while (e.MoveNext()) { }
            Thumbs.Prewarm();          // the 3D pictures of the tool bar, the catalogue and the ship's hold
        }

        /// The same, in slices of about 50 ms, telling `step` how far it got (0..1) and what it is sculpting.
        public static System.Collections.IEnumerator Routine(System.Action<float, string> step)
        {
            float t0 = Time.realtimeSinceStartup;
            var holder = new GameObject("Preload").transform;
            holder.position = new Vector3(0f, -4000f, 0f);
            holder.gameObject.SetActive(false);
            int n = 0;
            string tools = L.T("Sculpture des outils", "Sculpting the tools"), machines = L.T("Sculpture des machines", "Sculpting the machines"),
                   finds = L.T("Moulage des trésors", "Casting the treasures"), caps = L.T("Capsules de livraison", "Delivery capsules");
            var jobs = new List<(string what, System.Action run)>();
            foreach (var key in Tools)
            {
                string k = key;
                jobs.Add((tools, () =>
                {
                    var t = new GameObject(k).transform;
                    t.SetParent(holder, false);
                    if (Toy.Tool(k, t, out _)) n++;
                }));
            }
            jobs.Add((tools, () =>
            {
                var d = new GameObject("drone").transform;
                d.SetParent(holder, false);
                Toy.Drone(d, new List<Transform>());
            }));
            foreach (var def in GameDB.Items)
            {
                if (def.kind != ItemKind.Placeable) continue;
                var df = def;
                jobs.Add((machines, () => { Machine.BuildModel(df, holder, out _, out _); n++; }));
                if (def.id == "tree")                                // the bubble trees' other two shapes
                    for (int v = 1; v < 3; v++)
                    {
                        int vv = v;
                        jobs.Add((machines, () => { Toy.VariantSeed = vv; Machine.BuildModel(df, holder, out _, out _); Toy.VariantSeed = 0; n++; }));
                    }
            }
            foreach (var tr in GameDB.Treasures)
            {
                var t = tr;
                jobs.Add((finds, () => { ArtifactModel.Build(t, holder); n++; }));
            }
            for (int v = 0; v < Toy.Capsules.Length; v++)
            {
                int vv = v;
                jobs.Add((caps, () => { Toy.Capsule(vv, holder); n++; }));
            }

            float last = Time.realtimeSinceStartup;
            for (int i = 0; i < jobs.Count; i++)
            {
                jobs[i].run();
                if (Time.realtimeSinceStartup - last > 0.05f && i + 1 < jobs.Count)
                {
                    step?.Invoke((i + 1f) / (jobs.Count + 1f), jobs[i + 1].what);
                    yield return null;
                    last = Time.realtimeSinceStartup;
                }
            }
            step?.Invoke(jobs.Count / (jobs.Count + 1f), L.T("Finitions des sculptures", "Finishing the sculptures"));
            yield return null;
            Sdf.FinishPending();       // the big sculptures computed meanwhile in the background (trees, turbine)
            foreach (var def in GameDB.Items)
                if (def.kind == ItemKind.Placeable && !def.hidden) CapsuleDrop.SizeFor(def);
            Object.Destroy(holder.gameObject);
            step?.Invoke(1f, null);
            Debug.Log($"[MarsBloom] {n} modèles préchargés en {Time.realtimeSinceStartup - t0:0.0} s");
        }
    }
}
