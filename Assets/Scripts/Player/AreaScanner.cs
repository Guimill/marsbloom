using System.Collections;
using UnityEngine;

namespace MarsBloom
{
    /// The area scanner (UN): like a whistle that calls over a whole area. Aim at the ground and hold the left
    /// button: a ring spreads on the ground (up to 7.5 m, more with each scanner level). Release: a pulse sweeps
    /// the area and every buried find inside gets a flag planted on it. Then hold [E] at the flag to dig it out.
    public class AreaScanner : MonoBehaviour
    {
        public static AreaScanner I;
        public string Hint { get; private set; } = "";

        Transform device, ring, disc;
        Renderer ringR, discR;
        MaterialPropertyBlock mpb;
        float charge, cooldown, hum;
        Vector3 aim, aimNormal = Vector3.up;

        public static float MaxRadius => 7.5f + 2.5f * Game.I.Level("scanner");     // base equipment: 7,5 m, +2,5 m per upgrade
        static readonly Color ScanCyan = new Color(0.35f, 0.95f, 1f);

        void Awake() => I = this;

        /// Builds the hand-held device under the view model and the ground ring.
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

            ring = Art.MeshObject("ScanRing", null, Art.Torus, Art.A.glowMaterial, Vector3.zero, Vector3.one).transform;
            disc = Art.Prim(PrimitiveType.Cylinder, "ScanDisc", null, Art.A.glowMaterial, Vector3.zero, Vector3.one).transform;
            Object.Destroy(disc.GetComponent<Collider>());
            Art.NoShadows(ring.gameObject);
            Art.NoShadows(disc.gameObject);
            ringR = ring.GetComponent<Renderer>();
            discR = disc.GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
            ring.gameObject.SetActive(false);
            disc.gameObject.SetActive(false);
        }

        void SetRing(Vector3 c, Vector3 n, float r, float glow)
        {
            ring.gameObject.SetActive(true);
            disc.gameObject.SetActive(true);
            var q = Quaternion.FromToRotation(Vector3.up, n);
            ring.SetPositionAndRotation(c + n * 0.15f, q);
            ring.localScale = new Vector3(r * 2f, 0.25f, r * 2f);
            disc.SetPositionAndRotation(c + n * 0.08f, q);
            disc.localScale = new Vector3(r * 2f, 0.01f, r * 2f);
            mpb.SetColor("_Color", ScanCyan * (1.2f + glow));
            ringR.SetPropertyBlock(mpb);
            mpb.SetColor("_Color", ScanCyan * (0.12f + glow * 0.2f));
            discR.SetPropertyBlock(mpb);
        }

        public void Hide() { if (device) device.gameObject.SetActive(false); }

        /// Called every frame by the tool belt.
        public void Tick(bool selected, Camera cam)
        {
            if (!device) return;
            device.gameObject.SetActive(selected && !UI.Cinematic);
            if (!selected || UI.Blocking || !cam)
            {
                if (!pulsing) { ring.gameObject.SetActive(false); disc.gameObject.SetActive(false); }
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
                SetRing(aim, aimNormal, r, 0.6f * Mathf.Sin(Time.time * 10f) * 0.5f + 0.5f * charge);
                hum -= dt;
                if (hum <= 0f) { hum = 0.18f; Sfx.Play(Sfx.Beep, 0.08f + 0.12f * charge, 0.05f + charge * 0.4f); }
                Hint = $"Zone de scan : {r:0.0} m — relâche pour scanner";
            }
            else if (charge > 0f)
            {
                float r = Mathf.Lerp(1.5f, MaxRadius, Mathf.SmoothStep(0f, 1f, charge));
                charge = 0f;
                cooldown = 0.8f;
                StartCoroutine(Pulse(aim, aimNormal, r));
            }
            else
            {
                if (!pulsing) { ring.gameObject.SetActive(false); disc.gameObject.SetActive(false); }
                Hint = hasAim ? $"Scanner de zone — vise le sol, maintiens le clic gauche pour élargir la zone (max {MaxRadius:0.0} m), relâche pour scanner"
                              : "Scanner de zone — vise le sol";
            }
        }

        bool pulsing;

        IEnumerator Pulse(Vector3 c, Vector3 n, float r)
        {
            pulsing = true;
            int found = 0;
            foreach (var s in DigSite.All)
            {
                if (s.IsDone || s.Flagged || !s.Hidden) continue;
                Vector3 d = s.transform.position - c; d.y = 0f;
                if (d.magnitude <= r) { s.Flag(); found++; }
            }
            Sfx.Play(Sfx.Whoosh, 0.5f, 0.2f);
            Sfx.Play(found > 0 ? Sfx.Found : Sfx.Click, found > 0 ? 0.7f : 0.4f, 0f);
            Game.I.Notify(found > 0 ? $"Scan : {found} trouvaille(s) marquée(s) d'un drapeau" : "Scan : rien d'enfoui ici", found > 0 ? UI.Gold : UI.Dim);
            // the pulse: a bright ring sweeping out past the edge, then fading
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                SetRing(c, n, r * (0.2f + 0.9f * k), 3f * (1f - k));
                yield return null;
            }
            ring.gameObject.SetActive(false);
            disc.gameObject.SetActive(false);
            pulsing = false;
        }
    }
}
