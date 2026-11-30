using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Foreshadowing: the Martians are watching. Footprint trails, silhouettes at night, sabotaged machines
    /// after storms, tremors under the ice - more and more often as the planet warms up.
    public class MartianSigns : MonoBehaviour
    {
        public Transform player;

        class Trail { public GameObject go; public List<Vector3> pts; public float born; public bool noticed; }
        readonly List<Trail> trails = new List<Trail>();
        readonly List<(AlienTrooper a, float born)> watchers = new List<(AlienTrooper, float)>();
        float trailTimer = 200f, watchTimer = 120f, tremorTimer = 400f, lookTime;
        bool stormWas;
        static Mesh printMesh;
        static Material printMat;

        float Index => Game.I.TerraformIndex;
        SaveData D => Game.I.Data;

        void Update()
        {
            if (UI.Title || UI.Cinematic || !player || EndingSequence.Running) return;
            float dt = Time.deltaTime;
            Footprints(dt);
            Silhouettes(dt);
            Sabotage();
            Tremors(dt);
        }

        // ------------------------------------------------------- footprints

        void Footprints(float dt)
        {
            for (int i = trails.Count - 1; i >= 0; i--)
            {
                var t = trails[i];
                if (Time.time - t.born > 420f) { Destroy(t.go); trails.RemoveAt(i); continue; }
                if (t.noticed) continue;
                foreach (var p in t.pts)
                    if ((p - player.position).sqrMagnitude < 36f)
                    {
                        t.noticed = true;
                        if (!Clues.Unlock("footprints")) Game.I.Notify("Encore des empreintes à trois doigts…", new Color(0.45f, 1f, 0.75f));
                        break;
                    }
            }
            if (D.playTime < 240f) return;
            trailTimer -= dt;
            if (trailTimer > 0f) return;
            trailTimer = Mathf.Lerp(380f, 160f, Index) * Random.Range(0.8f, 1.2f);
            // somewhere ahead of the player, walking towards the sanctuary
            Vector3 fwd = player.forward; fwd.y = 0f;
            Vector3 start = player.position + Quaternion.Euler(0f, Random.Range(-60f, 60f), 0f) * fwd.normalized * Random.Range(35f, 70f);
            SpawnTrail(start, Random.Range(16f, 30f));
        }

        public void SpawnTrail(Vector3 start, float length)
        {
            var w = World.I.Builder;
            var sanct = Places.Find("sanctuary");
            Vector3 dir = sanct != null ? sanct.pos - start : Random.onUnitSphere;
            dir.y = 0f;
            dir = Quaternion.Euler(0f, Random.Range(-25f, 25f), 0f) * dir.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            EnsureMesh();

            var combine = new List<CombineInstance>();
            var pts = new List<Vector3>();
            var root = new GameObject("MartianTrail");
            Vector3 origin = w.Ground(start.x, start.z);
            root.transform.position = origin;
            int steps = Mathf.RoundToInt(length / 0.5f);
            for (int i = 0; i < steps; i++)
            {
                Vector3 c = start + dir * (i * 0.5f) + side * ((i % 2 == 0 ? 1f : -1f) * 0.13f);
                c.x = Mathf.Clamp(c.x, 30f, WorldBuilder.Size - 30f); c.z = Mathf.Clamp(c.z, 30f, WorldBuilder.Size - 30f);
                Vector3 g = w.Ground(c.x, c.z);
                Vector3 n = w.Normal(c.x, c.z);
                var rot = Quaternion.FromToRotation(Vector3.up, n) * Quaternion.LookRotation(dir) * Quaternion.Euler(0f, Random.Range(-8f, 8f), 0f);
                var m = Matrix4x4.TRS(g - origin + n * 0.01f, rot, Vector3.one);
                combine.Add(new CombineInstance { mesh = printMesh, transform = m });
                pts.Add(g);
            }
            var mesh = new Mesh { name = "Trail", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(combine.ToArray(), true, true);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = root.AddComponent<MeshRenderer>();
            r.sharedMaterial = printMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trails.Add(new Trail { go = root, pts = pts, born = Time.time });
            while (trails.Count > 4) { Destroy(trails[0].go); trails.RemoveAt(0); }
        }

        static void EnsureMesh()
        {
            if (printMesh) return;
            printMat = Art.Lit(new Color(0.2f, 0.1f, 0.07f), 0.05f);
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphere = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);
            // a three-toed print: pad + three splayed toes, flattened into the dust
            var parts = new List<CombineInstance>
            {
                new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.11f, 0.012f, 0.14f)) },
            };
            for (int k = -1; k <= 1; k++)
            {
                var q = Quaternion.Euler(0f, k * 28f, 0f);
                parts.Add(new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(q * new Vector3(0f, 0f, 0.13f), q, new Vector3(0.045f, 0.012f, 0.11f)) });
            }
            printMesh = new Mesh { name = "Footprint" };
            printMesh.CombineMeshes(parts.ToArray(), true, true);
        }

        // ------------------------------------------------------ silhouettes

        void Silhouettes(float dt)
        {
            float day = EventDirector.I ? EventDirector.I.Daylight : 1f;
            Camera cam = Settings.GameCamera;
            for (int i = watchers.Count - 1; i >= 0; i--)
            {
                var (a, born) = watchers[i];
                if (!a) { watchers.RemoveAt(i); continue; }
                float dist = Vector3.Distance(a.transform.position, player.position);
                bool seen = cam && Vector3.Angle(cam.transform.forward, a.transform.position + Vector3.up - cam.transform.position) < 9f;
                if (seen) lookTime += dt;
                bool vanish = dist < 45f || Time.time - born > 45f || day > 0.5f || lookTime > 1.3f;
                if (!vanish) continue;
                if (lookTime > 1.3f) Clues.Unlock(watchers.Count >= 3 ? "watchers" : "silhouette");
                Juice.Dust(a.transform.position + Vector3.up * 0.5f, Vector3.up, new Color(0.7f, 0.5f, 0.4f, 0.6f), 10, 1.2f, 1.5f);
                Destroy(a.gameObject);
                watchers.RemoveAt(i);
            }
            if (watchers.Count == 0) lookTime = 0f;
            if (watchers.Count > 0 || day > 0.35f || D.playTime < 600f) return;
            watchTimer -= dt;
            if (watchTimer > 0f) return;
            watchTimer = Mathf.Lerp(260f, 110f, Index) * Random.Range(0.8f, 1.2f);

            var w = World.I.Builder;
            Vector3 fwd = player.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 best = Vector3.zero; float bestH = float.MinValue;
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = player.position + Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * fwd * Random.Range(90f, 140f);
                p.x = Mathf.Clamp(p.x, 40f, WorldBuilder.Size - 40f); p.z = Mathf.Clamp(p.z, 40f, WorldBuilder.Size - 40f);
                var g = w.Ground(p.x, p.z);
                if (g.y > bestH) { bestH = g.y; best = g; }
            }
            int count = Index > 0.5f ? 3 : 1;
            Vector3 right = Vector3.Cross(Vector3.up, (best - player.position).normalized);
            for (int k = 0; k < count; k++)
            {
                Vector3 p = best + right * (k - (count - 1) * 0.5f) * 2.2f;
                var a = AlienTrooper.Spawn(null, w.Ground(p.x, p.z), player.position + Vector3.up * 1.6f, 1f, false);
                // two small glowing eyes, the only thing you really see in the dark
                var eye = Art.Emissive(new Color(1f, 0.9f, 0.5f), new Color(4f, 3f, 1f));
                for (int s = -1; s <= 1; s += 2)
                    Art.Prim(PrimitiveType.Sphere, "Eye", a.transform, eye, new Vector3(s * 0.11f, 0.98f, 0.28f), Vector3.one * 0.06f);
                watchers.Add((a, Time.time));
            }
        }

        // -------------------------------------------------------- sabotage

        void Sabotage()
        {
            float storm = EventDirector.I ? EventDirector.I.Storm : 0f;
            bool stormNow = storm > 0.4f;
            if (stormWas && storm < 0.05f)
            {
                stormWas = false;
                if (D.playTime > 900f && Random.value < 0.35f + 0.5f * Index)
                {
                    var ms = FindObjectsByType<Machine>(FindObjectsSortMode.None);
                    var pool = new List<Machine>();
                    foreach (var m in ms) if (m.def.id != "sprout" && m.def.id != "tree") pool.Add(m);
                    if (pool.Count > 0)
                    {
                        var m = pool[Random.Range(0, pool.Count)];
                        m.record.dust = 1f;
                        if (!Clues.Unlock("sabotage"))
                            Game.I.Notify($"{m.def.name} a été sabotée pendant la tempête. Des griffures, encore.", UI.Red);
                        SpawnTrail(m.transform.position + Random.insideUnitSphere.normalized * 6f, 22f);
                    }
                }
            }
            else if (stormNow) stormWas = true;
        }

        // --------------------------------------------------------- tremors

        void Tremors(float dt)
        {
            if (Index < 0.45f) return;
            tremorTimer -= dt;
            if (tremorTimer > 0f) return;
            tremorTimer = Mathf.Lerp(600f, 240f, Index) * Random.Range(0.8f, 1.2f);
            Juice.Shake(0.18f, 2.8f);
            Sfx.Play(Sfx.Boom, 0.25f, 0.2f);
            Sfx.Play(Sfx.Thud, 0.5f, 0.1f);
            if (!Clues.Unlock("tremor")) Game.I.Notify("Le sol tremble. Quelque chose remue sous la glace.", new Color(0.45f, 1f, 0.75f));
        }
    }
}
