using UnityEngine;

namespace MarsBloom
{
    /// The vacuum's suction vortex: gas and dust spiral along a narrowing funnel into the nozzle,
    /// with a few twisting wind ribbons. Positions are recomputed every frame from each particle's
    /// progress along the funnel, so the whole whirl stays glued to the nozzle as the camera moves.
    public class VacuumVortex : MonoBehaviour
    {
        struct Mote { public float t, ang, speed, size, radius; public Color color; }

        const int Max = 900;
        readonly Mote[] motes = new Mote[Max];
        int count;
        ParticleSystem ps;
        ParticleSystem.Particle[] buf = new ParticleSystem.Particle[Max];
        LineRenderer[] ribbons, rings;
        float spawnAcc, power, spin, ringPhase;
        readonly Gradient ribbonGrad = new Gradient();
        readonly GradientColorKey[] ribbonCols = new GradientColorKey[2];
        readonly GradientAlphaKey[] ribbonAlphas = new GradientAlphaKey[3];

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

            v.ribbons = new LineRenderer[7];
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
            // the turbines' pulses of air: rings drawn into the nozzle, faster and more of them with each turbine
            v.rings = new LineRenderer[4];
            for (int i = 0; i < v.rings.Length; i++)
            {
                var lr = new GameObject("Pulse").AddComponent<LineRenderer>();
                lr.transform.SetParent(go.transform, false);
                lr.sharedMaterial = RingMaterial();
                lr.positionCount = 48;
                lr.loop = true;
                lr.useWorldSpace = true;
                lr.numCornerVertices = 2;
                lr.alignment = LineAlignment.View;
                lr.textureMode = LineTextureMode.Stretch;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.enabled = false;
                v.rings[i] = lr;
            }
            return v;
        }

        static Material ribbonMat, ringMat;

        /// The same soft band without the fades at its ends (for the closed rings).
        static Material RingMaterial()
        {
            if (ringMat) return ringMat;
            const int W = 8, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = (y + 0.5f) / H * 2f - 1f;
                    px[y * W + x] = new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - v * v), 1.6f));
                }
            tex.SetPixels(px);
            tex.Apply(true);
            ringMat = new Material(Art.A.particleMaterial) { name = "VacuumPulse" };
            if (ringMat.HasProperty("_BaseMap")) ringMat.SetTexture("_BaseMap", tex);
            if (ringMat.HasProperty("_MainTex")) ringMat.SetTexture("_MainTex", tex);
            return ringMat;
        }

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
        /// `tier` = the turbine (0 = the first vacuum, 1-3 = turbines I-III): more motes, drawn in faster and whirling
        /// harder, more wind ribbons, and from turbine I on, pulses of air rings rushing into the nozzle.
        public void Tick(bool active, Vector3 nozzle, Vector3 from, float mouthRadius, Color gas, bool hasTarget, int tier = 0)
        {
            float dt = Time.deltaTime;
            tier = Mathf.Clamp(tier, 0, 3);
            float boost = 1f + 0.7f * tier;
            power = Mathf.MoveTowards(power, active ? 1f : 0f, dt * (active ? 3f : 2f));
            spin += dt * (8f + 6f * power) * (1f + 0.35f * tier);

            Vector3 axis = nozzle - from;
            float len = axis.magnitude;
            if (len < 0.01f) return;
            Vector3 fwd = axis / len;
            Vector3 u = Vector3.Cross(fwd, Mathf.Abs(fwd.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 w = Vector3.Cross(fwd, u);

            // spawn motes at the wide mouth of the funnel
            if (active)
            {
                spawnAcc += dt * (hasTarget ? 300f : 200f) * boost;
                while (spawnAcc >= 1f && count < Max)
                {
                    spawnAcc -= 1f;
                    bool dust = !hasTarget || Random.value < 0.25f;
                    motes[count++] = new Mote
                    {
                        t = Random.Range(0f, 0.15f),
                        ang = Random.Range(0f, Mathf.PI * 2f),
                        speed = Random.Range(0.55f, 0.9f) * (hasTarget ? 12f : 5f) * (1f + 0.4f * tier) / Mathf.Max(1f, len),
                        size = dust ? Random.Range(0.03f, 0.08f) * (1f + 0.25f * tier) : Random.Range(0.15f, 0.45f) * Mathf.Clamp(mouthRadius * 0.5f, 0.5f, 2f),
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
                m.ang += dt * (5f + 26f * m.t * m.t) * (1f + 0.3f * tier);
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

            // twisting wind ribbons: 3 on the first vacuum, up to 7 on turbine III, wider
            int shown = Mathf.Min(ribbons.Length, 3 + tier + (tier >= 3 ? 1 : 0));
            for (int k = 0; k < ribbons.Length; k++)
            {
                var lr = ribbons[k];
                lr.enabled = power > 0.02f && k < shown;
                if (!lr.enabled) continue;
                lr.widthMultiplier = 0.75f + 0.25f * tier;
                int pc = lr.positionCount;
                for (int j = 0; j < pc; j++)
                {
                    float t = j / (float)(pc - 1);           // 0 = nozzle, 1 = mouth
                    float a = spin * (1.2f + 0.15f * k) + k * 1.2566f + t * (5f + 1.2f * k);
                    float r = mouthRadius * 0.95f * Mathf.Pow(t, 1.15f) + 0.03f;
                    lr.SetPosition(j, Vector3.Lerp(nozzle, from, t * power) + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * r);
                }
                float alpha = (0.3f + 0.06f * tier) * power;
                ribbonCols[0] = new GradientColorKey(new Color(0.95f, 0.97f, 1f), 0f);
                ribbonCols[1] = new GradientColorKey(hasTarget ? gas : new Color(0.9f, 0.75f, 0.6f), 1f);
                ribbonAlphas[0] = new GradientAlphaKey(alpha, 0f);
                ribbonAlphas[1] = new GradientAlphaKey(alpha * 0.8f, 0.6f);
                ribbonAlphas[2] = new GradientAlphaKey(0f, 1f);
                ribbonGrad.SetKeys(ribbonCols, ribbonAlphas);
                lr.colorGradient = ribbonGrad;
            }

            // pulses of air (turbines only): rings drawn from the funnel's mouth into the nozzle, speeding up and
            // shrinking as they go, 1 / 2 / 4 at a time
            int nr = tier <= 0 ? 0 : tier == 1 ? 1 : tier == 2 ? 2 : 4;
            ringPhase += dt * (0.7f + 0.3f * tier) * (0.3f + 0.7f * power);
            for (int k = 0; k < rings.Length; k++)
            {
                var lr = rings[k];
                lr.enabled = power > 0.05f && k < nr;
                if (!lr.enabled) continue;
                float t = Mathf.Repeat(ringPhase + k / (float)nr, 1f);       // 0 = the mouth, 1 = the nozzle
                float tt = t * t;
                Vector3 c = Vector3.Lerp(Vector3.Lerp(nozzle, from, power), nozzle, tt);
                float r = mouthRadius * 1.05f * Mathf.Pow(1f - tt, 1.2f) + 0.04f;
                int pc = lr.positionCount;
                for (int j = 0; j < pc; j++)
                {
                    float a = j * Mathf.PI * 2f / pc + spin * 0.5f;
                    float wob = 1f + 0.05f * Mathf.Sin(a * 3f + spin * 2f);
                    lr.SetPosition(j, c + (u * Mathf.Cos(a) + w * Mathf.Sin(a)) * r * wob);
                }
                lr.widthMultiplier = (0.05f + 0.025f * tier) * Mathf.Lerp(1.4f, 0.5f, tt);
                var rc = hasTarget ? Color.Lerp(new Color(0.95f, 0.97f, 1f), gas, 0.5f) : new Color(0.95f, 0.9f, 0.85f);
                rc.a = (0.16f + 0.05f * tier) * power * Mathf.Sin(Mathf.PI * t);
                lr.startColor = lr.endColor = rc;
            }
        }
    }
}
