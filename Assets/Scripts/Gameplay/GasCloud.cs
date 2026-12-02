using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Drifting pocket of carbon monoxide (eats O2) or CO2 (adds CO2). Suck it up with the vacuum.
    public class GasCloud : MonoBehaviour
    {
        public static readonly List<GasCloud> All = new List<GasCloud>();
        public bool monoxide;
        public float radius;
        public float amount = 1f;     // 1 = full, 0 = cleared
        ParticleSystem ps;
        Vector3 drift;

        public string Name => monoxide ? (L.En ? "Carbon monoxide cloud" : "Nuage de monoxyde de carbone") : (L.En ? "CO₂ pocket" : "Poche de CO₂");

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// Height of the cloud's middle above the ground, and how flat it is (a heavy gas: a bank hugging the ground).
        const float Lift = 0.14f, Flat = 0.42f;

        public static GasCloud Spawn(Vector3 pos, bool monoxide)
        {
            var go = new GameObject(monoxide ? "CO_Cloud" : "CO2_Cloud");
            go.transform.position = pos;
            var c = go.AddComponent<GasCloud>();
            c.monoxide = monoxide;
            c.radius = Random.Range(26f, 40f);
            c.drift = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(0.5f, 1.1f);
            Color col = monoxide ? new Color(0.55f, 0.65f, 0.45f, 0.7f) : new Color(0.36f, 0.34f, 0.36f, 0.75f);
            c.ps = Art.Particles("Gas", go.transform, Vector3.zero, col, 170f, c.radius * 0.42f, 0.4f, 9f, 0f);
            var sh = c.ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = c.radius * 0.8f; sh.scale = new Vector3(1f, Flat, 1f);
            var main = c.ps.main; main.maxParticles = 1800; main.startSpeed = 0.25f;
            c.ps.Simulate(8f, true, true);
            c.ps.Play();
            return c;
        }

        /// How thick the gas is at p (0..1), its colour, and whether it is monoxide (the densest cloud there).
        public static float FogAt(Vector3 p, out Color tint, out bool monoxide)
        {
            float best = 0f;
            tint = Color.grey;
            monoxide = false;
            foreach (var c in All)
            {
                if (!c) continue;
                float r = c.radius * c.transform.localScale.x;
                Vector3 d = p - c.transform.position;
                d.y /= Flat;
                float k = Mathf.Clamp01((1f - d.magnitude / r) / 0.35f) * c.amount;
                if (k <= best) continue;
                best = k;
                monoxide = c.monoxide;
                tint = c.monoxide ? new Color(0.5f, 0.56f, 0.4f) : new Color(0.42f, 0.41f, 0.43f);
            }
            return best;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var b = World.I.Builder;
            Vector3 p = transform.position + (drift + (EventDirector.I ? EventDirector.I.StormWind * 0.3f : Vector3.zero)) * dt;
            p.x = Mathf.Clamp(p.x, 60f, WorldBuilder.Size - 60f);
            p.z = Mathf.Clamp(p.z, 60f, WorldBuilder.Size - 60f);
            p.y = b.Terrain.SampleHeight(p) + radius * Lift;
            transform.position = p;

            // Pollution while it lingers.
            var d = Game.I.Data;
            if (monoxide) d.o2 = Mathf.Max(0.5f, d.o2 - 0.01f * amount * dt);
            else d.co2 += 0.04f * amount * dt;

            transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, amount);
            var em = ps.emission;
            em.rateOverTime = 170f * amount;
        }

        /// Called by the vacuum every frame it is aimed at this cloud.
        bool cleared;

        /// `at`: where the vacuum's beam goes through the cloud (the gas is drawn from there).
        public void Suck(float rate, Vector3 nozzle, Vector3 at)
        {
            if (cleared) return;
            amount -= rate * Time.deltaTime;
            float pull = 9f + rate * 80f;
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = at + Random.insideUnitSphere * 1.5f,
                velocity = (nozzle - at).normalized * pull,
                startLifetime = Mathf.Clamp(Vector3.Distance(nozzle, at) / pull, 0.3f, 1.2f),
                startSize = 1.2f,
            }, Mathf.Clamp(Mathf.RoundToInt(rate * 45f), 1, 6));
            if (amount > 0f) return;
            cleared = true;

            var g = Game.I;
            float scale = 1f + g.TerraformIndex * 4f;
            int subs = Mathf.RoundToInt(35f * scale), credits = Mathf.RoundToInt(20f * scale);
            g.Data.subsidies += subs;
            g.Data.credits += credits;
            g.Data.cloudsCleared++;
            // the captured carbon is stored, the oxygen bound in CO is released
            if (monoxide) g.Apply(MachineEffect.AddO2, 1.5f);
            g.ShowBanner(Name + (L.En ? " vacuumed!" : " aspiré !"), (L.En ? $"Air cleaned up  ·  +{subs} grants  ·  +{credits} credits" : $"Air assaini  ·  +{subs} subventions  ·  +{credits} crédits"), UI.Green);
            g.Progress(ContractType.ClearCloud, 1f);
            Sfx.Play(Sfx.Fanfare, 0.6f);
            g.RaiseChanged();
            Destroy(gameObject);
        }
    }
}
