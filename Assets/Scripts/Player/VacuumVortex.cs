using UnityEngine;

namespace MarsBloom
{
    /// The vacuum's suction vortex: gas and dust spiral along a narrowing funnel into the nozzle,
    /// with a few twisting wind ribbons. Positions are recomputed every frame from each particle's
    /// progress along the funnel, so the whole whirl stays glued to the nozzle as the camera moves.
    public class VacuumVortex : MonoBehaviour
    {
        struct Mote { public float t, ang, speed, size, radius; public Color color; }

        const int Max = 320;
        readonly Mote[] motes = new Mote[Max];
        int count;
        ParticleSystem ps;
        ParticleSystem.Particle[] buf = new ParticleSystem.Particle[Max];
        LineRenderer[] ribbons;
        float spawnAcc, power, spin;

        public static VacuumVortex Create()
        {
            var go = new GameObject("VacuumVortex");
            var v = go.AddComponent<VacuumVortex>();
            v.ps = Art.Particles("Motes", go.transform, Vector3.zero, Color.white, 0f, 0.1f, 0f, 1f, 0f);
            var main = v.ps.main;
            main.maxParticles = Max;
            main.startLifetime = 1000f;
            var col = v.ps.colorOverLifetime; col.enabled = false;
            var sz = v.ps.sizeOverLifetime; sz.enabled = false;
            Art.NoShadows(go);

            v.ribbons = new LineRenderer[5];
            for (int i = 0; i < v.ribbons.Length; i++)
            {
                var lr = new GameObject("Ribbon").AddComponent<LineRenderer>();
                lr.transform.SetParent(go.transform, false);
                lr.sharedMaterial = RibbonMaterial();
                // many points and rounded joins: the spiral stays a smooth band (with few points the segments were
                // long and folded into zigzags), soft edges across its width from the texture (UV across the band)
                lr.positionCount = 140;
                lr.useWorldSpace = true;
                lr.numCapVertices = 4;
                lr.numCornerVertices = 4;
                lr.alignment = LineAlignment.View;
                lr.textureMode = LineTextureMode.Stretch;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.03f), new Keyframe(0.5f, 0.16f), new Keyframe(1f, 0.42f));
                v.ribbons[i] = lr;
            }
            return v;
        }

        static Material ribbonMat;

        /// Particle material with a texture that is opaque along the middle of the band and fades to nothing at
        /// both edges (v across the band): no hard, stair-stepped edges.
        static Material RibbonMaterial()
        {
            if (ribbonMat) return ribbonMat;
            const int W = 64, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = (y + 0.5f) / H * 2f - 1f, u = (x + 0.5f) / W;
                    float across = Mathf.Pow(Mathf.Clamp01(1f - v * v), 1.6f);
                    float along = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u * 6f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - u) * 6f));
                    px[y * W + x] = new Color(1f, 1f, 1f, across * along);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            ribbonMat = new Material(Art.A.particleMaterial) { name = "VacuumRibbon" };
            if (ribbonMat.HasProperty("_BaseMap")) ribbonMat.SetTexture("_BaseMap", tex);
            if (ribbonMat.HasProperty("_MainTex")) ribbonMat.SetTexture("_MainTex", tex);
            return ribbonMat;
        }

        /// Call every frame. `from` = where the vortex starts (gas cloud or a point in front of the nozzle).
        public void Tick(bool active, Vector3 nozzle, Vector3 from, float mouthRadius, Color gas, bool hasTarget)
        {
            float dt = Time.deltaTime;
            power = Mathf.MoveTowards(power, active ? 1f : 0f, dt * (active ? 3f : 2f));
            spin += dt * (8f + 6f * power);

            Vector3 axis = nozzle - from;
            float len = axis.magnitude;
            if (len < 0.01f) return;
            Vector3 fwd = axis / len;
            Vector3 u = Vector3.Cross(fwd, Mathf.Abs(fwd.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 w = Vector3.Cross(fwd, u);

            // spawn motes at the wide mouth of the funnel
            if (active)
            {
                spawnAcc += dt * (hasTarget ? 300f : 200f);
                while (spawnAcc >= 1f && count < Max)
                {
                    spawnAcc -= 1f;
                    bool dust = !hasTarget || Random.value < 0.25f;
                    motes[count++] = new Mote
                    {
                        t = Random.Range(0f, 0.15f),
                        ang = Random.Range(0f, Mathf.PI * 2f),
                        speed = Random.Range(0.55f, 0.9f) * (hasTarget ? 12f : 5f) / Mathf.Max(1f, len),
                        size = dust ? Random.Range(0.03f, 0.08f) : Random.Range(0.15f, 0.45f) * Mathf.Clamp(mouthRadius * 0.5f, 0.5f, 2f),
                        radius = Random.Range(0.7f, 1.15f),
                        color = dust ? new Color(0.8f, 0.6f, 0.45f, 0.7f) : new Color(gas.r, gas.g, gas.b, Random.Range(0.35f, 0.6f)),
                    };
                }
            }
            else spawnAcc = 0f;

            int n = 0;
            for (int i = 0; i < count; i++)
            {
                var m = motes[i];
                // accelerate and whirl faster as they near the nozzle, like water down a drain
                m.t += m.speed * dt * (0.4f + 2.2f * m.t) * (active ? 1f : 1.6f);
                m.ang += dt * (5f + 26f * m.t * m.t);
                if (m.t >= 1f) continue;
                motes[n++] = m;
            }
            count = n;

            for (int i = 0; i < count; i++)
            {
                var m = motes[i];
                float r = mouthRadius * m.radius * Mathf.Pow(1f - m.t, 1.5f) + 0.02f;
                Vector3 p = Vector3.Lerp(from, nozzle, m.t) + (u * Mathf.Cos(m.ang) + w * Mathf.Sin(m.ang)) * r;
                ref var q = ref buf[i];
                q.position = p;
                q.startSize = m.size * Mathf.Lerp(1f, 0.35f, m.t);
                var c = m.color;
                c.a *= Mathf.Clamp01(m.t * 8f) * Mathf.Clamp01((1f - m.t) * 6f);
                q.startColor = c;
                q.remainingLifetime = 1000f;
                q.startLifetime = 1000f;
                q.rotation = m.ang * Mathf.Rad2Deg;
            }
            ps.SetParticles(buf, count);

            // twisting wind ribbons
            for (int k = 0; k < ribbons.Length; k++)
            {
                var lr = ribbons[k];
                lr.enabled = power > 0.02f;
                if (!lr.enabled) continue;
                int pc = lr.positionCount;
                for (int j = 0; j < pc; j++)
                {
                    float t = j / (float)(pc - 1);           // 0 = nozzle, 1 = mouth
                    float a = spin * (1.2f + 0.15f * k) + k * 1.2566f + t * (5f + 1.2f * k);
                    float r = mouthRadius * 0.95f * Mathf.Pow(t, 1.15f) + 0.03f;
                    lr.SetPosition(j, Vector3.Lerp(nozzle, from, t * power) + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * r);
                }
                float alpha = 0.38f * power;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(new Color(0.95f, 0.97f, 1f), 0f), new GradientColorKey(hasTarget ? gas : new Color(0.9f, 0.75f, 0.6f), 1f) },
                    new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha * 0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
                lr.colorGradient = g;
            }
        }
    }
}
