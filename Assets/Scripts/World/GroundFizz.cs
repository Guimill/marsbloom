using UnityEngine;

namespace MarsBloom
{
    /// The foamy ground breathes: where the terraforming's bubble foam has spread over the regolith (WorldBuilder's
    /// foam layer), little soap bubbles seep out of it now and then, a few at a time, and wobble up into the air. Only
    /// round the player (nobody sees the rest), more of them as the foam thickens. They carry no gas.
    public class GroundFizz : MonoBehaviour
    {
        const float Inner = 2.5f, Outer = 22f;
        const int MaxAlive = 28;
        float acc;
        int alive;
        float aliveReset;
        static readonly Color[] Films = { new Color(0.95f, 0.97f, 1f), new Color(0.9f, 0.86f, 1f), new Color(1f, 0.9f, 0.86f), new Color(0.86f, 0.95f, 1f) };

        public static void Ensure()
        {
            if (!FindAnyObjectByType<GroundFizz>()) new GameObject("GroundFizz").AddComponent<GroundFizz>();
        }

        void Update()
        {
            var w = World.I ? World.I.Builder : null;
            var cam = Camera.main;
            if (w == null || !cam || !Bubbles.I || UI.Title) return;
            float green = w.PaintedGreen;
            if (green < 0.02f) return;
            // a rough budget: the bubbles live ~5 s, so at most MaxAlive spawned over the last 5 s
            if ((aliveReset -= Time.deltaTime) <= 0f) { aliveReset = 5f; alive = 0; }
            acc += Time.deltaTime * Mathf.Lerp(1.5f, 9f, Mathf.InverseLerp(0.02f, 0.55f, green));
            int tries = 0;
            while (acc >= 1f && tries++ < 6)
            {
                acc -= 1f;
                if (alive >= MaxAlive) break;
                float a = Random.value * Mathf.PI * 2f, d = Mathf.Lerp(Inner, Outer, Mathf.Sqrt(Random.value));
                Vector3 c = cam.transform.position;
                Vector3 at = new Vector3(c.x + Mathf.Cos(a) * d, 0f, c.z + Mathf.Sin(a) * d);
                float foam = w.FoamAt(at);
                if (foam < 0.45f || Random.value > foam) continue;
                at.y = w.Terrain.SampleHeight(at) + w.Terrain.transform.position.y;
                // a little cluster: one to three bubbles from the same pore, one after the other
                int n = 1 + (Random.value < 0.4f ? Random.Range(1, 3) : 0);
                for (int i = 0; i < n; i++)
                {
                    var p = at + new Vector3(Random.Range(-0.08f, 0.08f), 0.06f + i * 0.05f, Random.Range(-0.08f, 0.08f));
                    var v = Vector3.up * Random.Range(0.35f, 0.9f) + Random.insideUnitSphere * 0.12f;
                    Bubbles.I.Spawn(p, v, Random.Range(0.08f, 0.24f), 0f, 0f, Films[Random.Range(0, Films.Length)]);
                    alive++;
                }
            }
        }
    }
}
