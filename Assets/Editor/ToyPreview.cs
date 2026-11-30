using System.Collections.Generic;
using System.IO;
using MarsBloom;
using UnityEditor;
using UnityEngine;

/// Renders every hand-built (Toy) tool, machine and fossil from three angles into <project>/ToyPreview/*.png,
/// so the models can be reviewed outside the game.
/// Menu: Mars Bloom > Models > Aperçu des modèles codés. Also triggered by creating ToyPreview/request.txt
/// (optional content: ids to render, one per line).
[InitializeOnLoad]
public static class ToyPreview
{
    static readonly string Dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ToyPreview"));
    static double nextCheck;

    static ToyPreview()
    {
        EditorApplication.update += Watch;
    }

    static void Watch()
    {
        if (EditorApplication.timeSinceStartup < nextCheck || EditorApplication.isPlayingOrWillChangePlaymode) return;
        nextCheck = EditorApplication.timeSinceStartup + 2.0;
        string req = Path.Combine(Dir, "request.txt");
        if (!File.Exists(req)) return;
        // pick up script changes first (works even when the editor window is in the background);
        // the request stays on disk until the fresh code is compiled and loaded
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        string stamp = Path.Combine(Dir, "refreshed.txt");
        if (!File.Exists(stamp) || File.GetLastWriteTimeUtc(stamp) < File.GetLastWriteTimeUtc(req))
        {
            File.WriteAllText(stamp, System.DateTime.Now.ToString("HH:mm:ss"));
            AssetDatabase.Refresh();
            UnityEditor.Compilation.CompilationPipeline.RequestScriptCompilation();
            nextCheck = EditorApplication.timeSinceStartup + 5.0;
            return;
        }
        var only = new HashSet<string>();
        foreach (var l in File.ReadAllLines(req)) if (l.Trim().Length > 0) only.Add(l.Trim());
        File.Delete(req);
        Render(only);
    }

    [MenuItem("Mars Bloom/Models/Aperçu des modèles codés")]
    static void RenderAll() => Render(new HashSet<string>());

    static void Render(HashSet<string> only)
    {
        Directory.CreateDirectory(Dir);
        var boot = Object.FindAnyObjectByType<GameBootstrap>(FindObjectsInactive.Include);
        if (!boot) { File.WriteAllText(Path.Combine(Dir, "error.txt"), "GameBootstrap introuvable dans la scène ouverte"); return; }
        Art.A = boot;
        Toy.Preview = true;
        var log = new System.Text.StringBuilder();
        var stage = new GameObject("ToyPreviewStage") { hideFlags = HideFlags.DontSave };
        stage.transform.position = new Vector3(5000f, 5000f, 5000f);
        var camGo = new GameObject("Cam") { hideFlags = HideFlags.DontSave };
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.86f, 0.86f, 0.88f);
        cam.fieldOfView = 30f;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = 200f;
        var key = new GameObject("Key") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
        key.type = LightType.Directional; key.intensity = 1.3f; key.transform.rotation = Quaternion.Euler(40f, -40f, 0f);
        var fill = new GameObject("Fill") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
        fill.type = LightType.Directional; fill.intensity = 0.5f; fill.transform.rotation = Quaternion.Euler(20f, 150f, 0f);
        var rt = new RenderTexture(420, 420, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
        cam.targetTexture = rt;

        try
        {
            void Shoot(string name, System.Func<Transform, bool> build, Vector3[] views)
            {
                if (only.Count > 0 && !only.Contains(name)) return;
                var root = new GameObject(name).transform;
                root.SetParent(stage.transform, false);
                bool ok;
                try { ok = build(root); }
                catch (System.Exception e) { log.AppendLine($"{name}: {e.Message}"); ok = false; }
                if (!ok) { Object.DestroyImmediate(root.gameObject); log.AppendLine($"{name}: pas de version codée"); return; }
                foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true)) Object.DestroyImmediate(ps.gameObject);
                foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t && t.name == "OrbitalBeam") Object.DestroyImmediate(t.gameObject);
                var rs = root.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) { Object.DestroyImmediate(root.gameObject); return; }
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                float rad = b.extents.magnitude;
                float dist = rad / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.02f;
                var sheet = new Texture2D(rt.width * views.Length, rt.height, TextureFormat.RGB24, false);
                for (int i = 0; i < views.Length; i++)
                {
                    cam.transform.position = b.center + views[i].normalized * dist;
                    cam.transform.LookAt(b.center);
                    cam.Render();
                    RenderTexture.active = rt;
                    sheet.ReadPixels(new Rect(0, 0, rt.width, rt.height), i * rt.width, 0);
                }
                sheet.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(Dir, name + ".png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
                Object.DestroyImmediate(root.gameObject);
            }

            // machines face -Z, tools point +Z, fossils face +Z
            Vector3[] machineViews = { new Vector3(-0.8f, 0.5f, -1f), new Vector3(1f, 0.35f, -0.2f), new Vector3(0.6f, 0.6f, 1f) };
            Vector3[] toolViews = { new Vector3(1f, 0.25f, 0.1f), new Vector3(-0.5f, 0.4f, 1f), new Vector3(-1f, 0.6f, -0.6f) };
            Vector3[] fossilViews = { new Vector3(-0.5f, 0.45f, 1f), new Vector3(1f, 0.3f, 0f), new Vector3(0.3f, 1f, -0.4f) };

            string[] tools = { "tool_icepick", "tool_laser", "tool_vacuum", "tool_seedgun", "tool_bubblepistol", "tool_bubblegun1", "tool_bubblegun2", "tool_bubblegun3", "tool_bubblebazooka" };
            foreach (var k in tools) Shoot(k, t => Toy.Tool(k, t, out _), toolViews);
            Shoot("tool_drone", t => Toy.Drone(t, new List<Transform>()), toolViews);
            foreach (var def in GameDB.Items)
            {
                var d = def;
                Shoot("machine_" + d.id, t => Toy.Machine(d, t, out _, out _, out _, out _), machineViews);
            }
            foreach (var tr in GameDB.Treasures)
            {
                var td = tr;
                Shoot("treasure_" + td.id, t => Toy.Treasure(td.id, t, GameDB.RarityColor[(int)td.rarity]), fossilViews);
            }
            Vector3[] pipViews = { new Vector3(-0.6f, 0.35f, 1f), new Vector3(1f, 0.25f, 0f), new Vector3(0.5f, 0.6f, -1f) };
            Shoot("npc_pip_coded", t => { Rover.BuildProcedural(t, out _); return true; }, pipViews);

            // moving parts must never pass through the rest of the model
            if (only.Count == 0 || only.Contains("clearance")) CheckAllClearances(stage, log);
        }
        finally
        {
            Toy.Preview = false;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(stage);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(key.gameObject);
            Object.DestroyImmediate(fill.gameObject);
            File.WriteAllText(Path.Combine(Dir, "done.txt"), System.DateTime.Now.ToString("HH:mm:ss") + "\n" + log);
        }
    }

    // ------------------------------------------------------------------ clearance

    /// Spins every moving part (machine spinners, drone rotors, PIP's wheels, the rigged GLB rover's wheels)
    /// through a full turn and reports any penetration into the fixed parts.
    static void CheckAllClearances(GameObject stage, System.Text.StringBuilder log)
    {
        log.AppendLine("--- clearance (pièces mobiles) ---");
        bool sync = Physics.autoSyncTransforms;
        Physics.autoSyncTransforms = true;
        try
        {
            foreach (var def in GameDB.Items)
            {
                var root = new GameObject("clr_" + def.id).transform;
                root.SetParent(stage.transform, false);
                if (Toy.MachineRaw(def, root, out var spinner) && spinner)
                    CheckSpin(root, spinner, Vector3.up, "machine_" + def.id, log);
                Object.DestroyImmediate(root.gameObject);
            }
            {
                var root = new GameObject("clr_drone").transform;
                root.SetParent(stage.transform, false);
                var rotors = new List<Transform>();
                Toy.Drone(root, rotors);
                for (int i = 0; i < rotors.Count; i++) CheckSpin(root, rotors[i], Vector3.up, "drone rotor " + i, log);
                Object.DestroyImmediate(root.gameObject);
            }
            {
                var root = new GameObject("clr_pip").transform;
                root.SetParent(stage.transform, false);
                Rover.BuildProcedural(root, out _);
                int n = 0;
                foreach (var w in root.GetComponentsInChildren<Transform>())
                    if (w.name == "Wheel") CheckSpin(root, w, Vector3.right, "PIP codé roue " + n++, log);
                Object.DestroyImmediate(root.gameObject);
            }
            var glb = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/npc_rover.glb");
            if (glb)
            {
                var inst = (GameObject)Object.Instantiate(glb, stage.transform);
                foreach (var w in inst.GetComponentsInChildren<Transform>())
                    if (w.name == "WheelL" || w.name == "WheelR") CheckSpin(inst.transform, w, Vector3.right, "PIP 3D " + w.name, log);
                Object.DestroyImmediate(inst);
            }
        }
        catch (System.Exception e) { log.AppendLine("clearance: " + e); }
        finally { Physics.autoSyncTransforms = sync; }
    }

    /// True when `t` looks the same whatever the spin angle: centred on the axis and round about it.
    static bool SpinsInPlace(Transform t, Mesh mesh, Vector3 axisPoint, Vector3 axisDir)
    {
        Vector3 c = t.TransformPoint(mesh.bounds.center);
        Vector3 off = c - axisPoint;
        if ((off - Vector3.Dot(off, axisDir) * axisDir).magnitude > 0.01f) return false;
        Vector3 ls = t.lossyScale;
        bool uniform = Mathf.Abs(ls.x - ls.y) < 1e-3f && Mathf.Abs(ls.y - ls.z) < 1e-3f;
        if (mesh == Toy.SphereMesh && uniform) return true;
        bool roundMesh = mesh == Toy.SphereMesh || mesh == Toy.CylinderMesh || mesh == Toy.CapsuleMesh || mesh == Toy.ConeMesh || mesh == Art.Torus
                         || mesh.name.StartsWith("Hoop_") || mesh.name == "Lathe";
        return roundMesh && Mathf.Abs(Vector3.Dot(t.up, axisDir)) > 0.999f && Mathf.Abs(Mathf.Abs(ls.x) - Mathf.Abs(ls.z)) < 1e-3f;
    }

    /// Collision stand-ins for one visual part: convex hull, or a chain of capsules for a ring (its hull would fill the hole).
    static List<Collider> Hulls(MeshFilter mf, bool exactFixed)
    {
        var list = new List<Collider>();
        var mesh = mf.sharedMesh;
        var t = mf.transform;
        float centre = 0f, tube = 0f;
        if (mesh == Art.Torus) { centre = 0.5f; tube = 0.12f; }
        else if (mesh.name.StartsWith("Hoop_"))
        {
            centre = 1f;
            float.TryParse(mesh.name.Substring(5), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out tube);
        }
        if (mesh.name.StartsWith("Sweep_"))
        {
            // swept tube: capsules between the centres of its rings (its convex hull would fill any bend)
            var parts = mesh.name.Split('_');
            int sides = int.Parse(parts[1]), rings = int.Parse(parts[2]);
            var vs = mesh.vertices;
            var cs = new Vector3[rings]; var rs = new float[rings];
            for (int i = 0; i < rings; i++)
            {
                Vector3 c = Vector3.zero;
                for (int k = 0; k < sides; k++) c += vs[i * (sides + 1) + k];
                c /= sides;
                cs[i] = t.TransformPoint(c);
                rs[i] = (t.TransformPoint(vs[i * (sides + 1)]) - cs[i]).magnitude;
            }
            for (int i = 0; i < rings - 1; i++)
            {
                Vector3 d = cs[i + 1] - cs[i];
                float rad = Mathf.Min(rs[i], rs[i + 1]);
                if (d.magnitude < 1e-5f || rad < 1e-4f) continue;
                var go = new GameObject("tubeSeg") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(t.parent, true);
                go.transform.SetPositionAndRotation((cs[i] + cs[i + 1]) * 0.5f, Quaternion.FromToRotation(Vector3.up, d));
                var col = go.AddComponent<CapsuleCollider>();
                col.radius = rad; col.height = d.magnitude + 2f * rad; col.direction = 1;
                list.Add(col);
            }
            return list;
        }
        if (centre > 0f)
        {
            // rings: chains of capsules along the tube (a convex hull would fill the hole); a flat band gets several
            // concentric chains so its whole width is covered
            Vector3 ls = t.lossyScale;
            float sr = (Mathf.Abs(ls.x) + Mathf.Abs(ls.z)) * 0.5f, sa = Mathf.Abs(ls.y);
            float rr = tube * sr, ra = tube * sa;                       // radial / axial half-widths (world)
            float cap = Mathf.Min(rr, ra);
            int chains = rr > ra * 1.5f ? Mathf.CeilToInt((rr - cap) / cap) + 1 : 1;
            const int seg = 20;
            for (int c = 0; c < chains; c++)
            {
                float rad = chains == 1 ? centre : centre + ((c / (chains - 1f)) * 2f - 1f) * (rr - cap) / sr;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                    Vector3 p0 = t.TransformPoint(new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * rad);
                    Vector3 p1 = t.TransformPoint(new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * rad);
                    var go = new GameObject("ringSeg") { hideFlags = HideFlags.DontSave };
                    go.transform.SetParent(t.parent, true);
                    go.transform.SetPositionAndRotation((p0 + p1) * 0.5f, Quaternion.FromToRotation(Vector3.up, p1 - p0));
                    var col = go.AddComponent<CapsuleCollider>();
                    col.radius = cap; col.height = (p1 - p0).magnitude + 2f * cap; col.direction = 1;
                    list.Add(col);
                }
            }
            return list;
        }
        var mc = mf.gameObject.AddComponent<MeshCollider>();
        mc.sharedMesh = mesh;
        mc.convex = !exactFixed;
        list.Add(mc);
        return list;
    }

    static string Describe(Transform part, Transform root)
    {
        var mr = part.GetComponent<MeshRenderer>();
        Vector3 p = root.InverseTransformPoint(part.position);
        string mat = mr && mr.sharedMaterial ? mr.sharedMaterial.name : "?";
        return $"{part.name}/{mat}@({p.x:0.00},{p.y:0.00},{p.z:0.00})";
    }

    static void CheckSpin(Transform root, Transform spinner, Vector3 localAxis, string label, System.Text.StringBuilder log)
    {
        Vector3 axisDir = spinner.TransformDirection(localAxis).normalized, axisPoint = spinner.position;
        var moving = new List<(Collider c, Transform part)>();
        var fixedParts = new List<(Collider c, Transform part)>();
        foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (!mf.sharedMesh || !mf.GetComponent<MeshRenderer>()) continue;
            bool isMoving = mf.transform.IsChildOf(spinner);
            if (isMoving && SpinsInPlace(mf.transform, mf.sharedMesh, axisPoint, axisDir)) continue;      // hubs, shafts
            if (!isMoving && SpinsInPlace(mf.transform, mf.sharedMesh, axisPoint, axisDir)
                && mf.sharedMesh.bounds.extents.x * Mathf.Abs(mf.transform.lossyScale.x) < 0.1f) continue;  // axles / bearings
            bool generated = !(mf.sharedMesh == Toy.SphereMesh || mf.sharedMesh == Toy.CylinderMesh || mf.sharedMesh == Toy.CapsuleMesh
                               || mf.sharedMesh == Toy.ConeMesh || mf.sharedMesh == Art.Torus || mf.sharedMesh.name == "RoundedBox" || mf.sharedMesh.name.StartsWith("Hoop_")
                               || mf.sharedMesh.name == "Lathe" || mf.sharedMesh.name == "Slab" || mf.sharedMesh.name.StartsWith("Sweep_")
                               || mf.sharedMesh == Art.Crystal);
            foreach (var c in Hulls(mf, !isMoving && (generated || mf.sharedMesh.name == "Lathe"))) (isMoving ? moving : fixedParts).Add((c, mf.transform));   // turned parts can be hollow: exact
        }
        var baseRot = spinner.localRotation;
        var worst = new Dictionary<string, float>();
        for (int a = 0; a < 360; a += 10)
        {
            spinner.localRotation = baseRot * Quaternion.AngleAxis(a, localAxis);
            Physics.SyncTransforms();
            foreach (var m in moving)
                foreach (var f in fixedParts)
                {
                    if (!m.c.bounds.Intersects(f.c.bounds)) continue;
                    if (!Physics.ComputePenetration(m.c, m.c.transform.position, m.c.transform.rotation,
                            f.c, f.c.transform.position, f.c.transform.rotation, out _, out float d) || d < 0.01f) continue;
                    string k = Describe(m.part, root) + "  <->  " + Describe(f.part, root);
                    if (!worst.TryGetValue(k, out float w) || d > w) worst[k] = d;
                }
        }
        spinner.localRotation = baseRot;
        if (worst.Count == 0) { log.AppendLine($"{label}: OK"); return; }
        log.AppendLine($"{label}: {worst.Count} contact(s)");
        int shown = 0;
        foreach (var kv in worst)
        {
            if (shown++ >= 8) { log.AppendLine("   ..."); break; }
            log.AppendLine($"   {kv.Value * 100f:0.0} cm  {kv.Key}");
        }
    }
}
