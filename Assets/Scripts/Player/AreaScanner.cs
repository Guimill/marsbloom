using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// The area scanner (UN): like a whistle that calls over a whole area. Aim at the ground and hold the left
    /// button: the edge of the zone shows on the ground (up to 7.5 m, more with each scanner level). Release: a wave
    /// runs out over the ground from the centre, a crest and two echoes, rising and falling with every bump and
    /// hollow of the terrain, and every buried find it passes over gets a flag planted on it. Then hold [E] at the
    /// flag to dig it out.
    public class AreaScanner : MonoBehaviour
    {
        public static AreaScanner I;
        public string Hint { get; private set; } = "";

        Transform device;
        float charge, cooldown, hum;
        Vector3 aim, aimNormal = Vector3.up;

        public static float MaxRadius => 7.5f + 2.5f * Game.I.Level("scanner");     // base equipment: 7,5 m, +2,5 m per upgrade
        static readonly Color ScanCyan = new Color(0.35f, 0.95f, 1f);

        // the wave: a band draped over the terrain, rebuilt every frame (Seg around, Rows across)
        const int Seg = 128, Rows = 24;
        GameObject waveGo;
        MeshRenderer waveR;
        Mesh waveMesh;
        Vector3[] wv;
        Color[] wc;
        MaterialPropertyBlock mpb;

        void Awake() => I = this;

        /// Builds the hand-held device under the view model and the wave mesh.
        public void Init(Transform viewRoot)
        {
            device = new GameObject("AreaScanner").transform;
            device.SetParent(viewRoot, false);
            device.localPosition = new Vector3(0.27f, -0.27f, 0.52f);
            device.localRotation = Quaternion.Euler(-12f, -6f, 0f);
            Toy.ScannerTool(device);            // sculpted like the other tools
            Art.NoShadows(device.gameObject);
            Art.SetLayer(device.gameObject, 2);
            device.gameObject.SetActive(false);   // only in hand when selected (never during the cinematics)

            waveGo = new GameObject("ScanWave");
            waveMesh = new Mesh { name = "ScanWave" };
            waveMesh.MarkDynamic();
            wv = new Vector3[Seg * Rows];
            wc = new Color[Seg * Rows];
            var tris = new int[Seg * (Rows - 1) * 6];
            int k = 0;
            for (int i = 0; i < Seg; i++)
            {
                int i2 = (i + 1) % Seg;
                for (int j = 0; j < Rows - 1; j++)
                {
                    int a = j * Seg + i, b = j * Seg + i2, c = (j + 1) * Seg + i, d = (j + 1) * Seg + i2;
                    tris[k++] = a; tris[k++] = c; tris[k++] = b;
                    tris[k++] = b; tris[k++] = c; tris[k++] = d;
                }
            }
            waveMesh.vertices = wv;
            waveMesh.colors = wc;
            waveMesh.triangles = tris;
            waveGo.AddComponent<MeshFilter>().sharedMesh = waveMesh;
            waveR = waveGo.AddComponent<MeshRenderer>();
            var mat = Resources.Load<Material>("Fx/ScanWave");
            waveR.sharedMaterial = mat ? mat : Art.A.glowMaterial;
            waveR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            waveR.receiveShadows = false;
            mpb = new MaterialPropertyBlock();
            waveGo.SetActive(false);
        }

        /// Ground height under (x, z): the terrain's relief.
        static float GroundY(float x, float z, float near) => World.I ? World.I.Builder.Ground(x, z).y : near;

        /// Drapes the band from radius `inner` to `outer` round c over the ground; `profile` gives each row's glow
        /// (0..1 across the band, 0 = inner edge) and `lift` how high the crests rise off the ground.
        void Drape(Vector3 c, float inner, float outer, System.Func<float, float> profile, float bright, float lift)
        {
            waveGo.SetActive(true);
            for (int j = 0; j < Rows; j++)
            {
                float t = j / (Rows - 1f);
                float rr = Mathf.Lerp(inner, outer, t);
                float a = profile(t);
                for (int i = 0; i < Seg; i++)
                {
                    float ang = i * Mathf.PI * 2f / Seg;
                    float x = c.x + Mathf.Cos(ang) * rr, z = c.z + Mathf.Sin(ang) * rr;
                    wv[j * Seg + i] = new Vector3(x, GroundY(x, z, c.y) + 0.06f + lift * a, z);
                    wc[j * Seg + i] = new Color(1f, 1f, 1f, a * bright);
                }
            }
            waveMesh.vertices = wv;
            waveMesh.colors = wc;
            waveMesh.RecalculateBounds();
            mpb.SetColor("_Color", ScanCyan);
            waveR.SetPropertyBlock(mpb);
        }

        public void Hide() { if (device) device.gameObject.SetActive(false); }

        /// Called every frame by the tool belt.
        public void Tick(bool selected, Camera cam)
        {
            if (!device) return;
            device.gameObject.SetActive(selected && !UI.Cinematic);
            if (!selected || UI.Blocking || !cam)
            {
                if (!pulsing) waveGo.SetActive(false);
                charge = 0f;
                return;
            }
            float dt = Time.deltaTime;
            cooldown -= dt;
            bool hasAim = Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                          && hit.normal.y > 0.4f;
            if (Input.GetMouseButton(0) && cooldown <= 0f && (hasAim || charge > 0f))
            {
                if (hasAim) { aim = hit.point; aimNormal = hit.normal; }
                charge = Mathf.Min(1f, charge + dt / 1.3f);
                float r = Mathf.Lerp(1.5f, MaxRadius, Mathf.SmoothStep(0f, 1f, charge));
                // the zone's edge: a thin glowing line on the ground, breathing, a faint shimmer inside
                float beat = 0.6f + 0.4f * Mathf.Sin(Time.time * 10f);
                Drape(aim, 0f, r, t => Mathf.Exp(-Mathf.Pow((t - 0.97f) / 0.03f, 2f)) + 0.06f * Mathf.Pow(t, 3f), (0.8f + 0.8f * charge) * beat, 0f);
                hum -= dt;
                if (hum <= 0f) { hum = 0.18f; Sfx.Play(Sfx.Beep, 0.08f + 0.12f * charge, 0.05f + charge * 0.4f); }
                Hint = (L.En ? $"Scan area: {r:0.0} m — release to scan" : $"Zone de scan : {r:0.0} m — relâche pour scanner");
            }
            else if (charge > 0f)
            {
                float r = Mathf.Lerp(1.5f, MaxRadius, Mathf.SmoothStep(0f, 1f, charge));
                charge = 0f;
                cooldown = 0.8f;
                StartCoroutine(Pulse(aim, r));
            }
            else
            {
                if (!pulsing) waveGo.SetActive(false);
                Hint = hasAim ? (L.En ? $"Area scanner — aim at the ground, hold left click to widen the area (max {MaxRadius:0.0} m), release to scan" : $"Scanner de zone — vise le sol, maintiens le clic gauche pour élargir la zone (max {MaxRadius:0.0} m), relâche pour scanner")
                              : (L.En ? "Area scanner — aim at the ground" : "Scanner de zone — vise le sol");
            }
        }

        bool pulsing;

        IEnumerator Pulse(Vector3 c, float r)
        {
            pulsing = true;
            Sfx.Play(Sfx.Whoosh, 0.5f, 0.2f);
            // the wave runs out from the centre: a crest and two echoes behind it, riding over the ground; each find
            // is flagged as the crest reaches it
            const float run = 1.1f, train = 2.6f;
            int found = 0;
            var pending = new System.Collections.Generic.List<DigSite>();
            foreach (var s in DigSite.All)
            {
                if (s.IsDone || s.Flagged || !s.Hidden) continue;
                Vector3 d = s.transform.position - c; d.y = 0f;
                if (d.magnitude <= r) pending.Add(s);
            }
            for (float t = 0f; t < run + 0.35f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / run);
                float front = Mathf.Lerp(0.3f, r, 1f - (1f - k) * (1f - k));          // fast at first, easing out at the edge
                float fade = 1f - Mathf.InverseLerp(run, run + 0.35f, t);
                Drape(c, Mathf.Max(0f, front - train), front, u =>
                {
                    float w = 0f;
                    for (int e = 0; e < 3; e++)
                        w += Mathf.Exp(-Mathf.Pow((u - (0.93f - e * 0.33f)) / 0.07f, 2f)) * (1f - e * 0.35f);
                    return w;
                }, 2.2f * fade, 0.3f * fade);
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    var s = pending[i];
                    if (!s) { pending.RemoveAt(i); continue; }
                    Vector3 d = s.transform.position - c; d.y = 0f;
                    if (d.magnitude <= front) { s.Flag(); found++; pending.RemoveAt(i); Sfx.Play(Sfx.Found, 0.5f, 0.1f); }
                }
                yield return null;
            }
            foreach (var s in pending) if (s) { s.Flag(); found++; }
            Game.I.Notify(found > 0 ? (L.En ? $"Scan: {found} find(s) marked with a flag" : $"Scan : {found} trouvaille(s) marquée(s) d'un drapeau") : (L.En ? "Scan: nothing buried here" : "Scan : rien d'enfoui ici"), found > 0 ? UI.Gold : UI.Dim);
            if (found == 0) Sfx.Play(Sfx.Click, 0.4f, 0f);
            waveGo.SetActive(false);
            pulsing = false;
        }
    }
}
