using UnityEngine;

namespace MarsBloom
{
    /// A soap film blown into a bubble, simulated with Position Based Dynamics (Müller, Heidelberger, Hennix and
    /// Ratcliff 2007), the proven method behind Bender's PositionBasedDynamics library, PhysX cloth, NVIDIA Flex and
    /// Obi. Particles on the film; distance constraints along its mesh (a soap film only grows as fast as soap flows
    /// into it, so its rest lengths follow the shape being blown); and the volume ("overpressure") constraint of the
    /// PBD paper's balloon: the air inside. The bag hangs from a ring by its open edge (pinned particles); the wind
    /// pushes and sways it; to let go, the edge closes into a neck and the bubble, free, wobbles back into a sphere.
    ///
    /// Topology: rows of particles from the ring (row 0, the edge) to the tip, then the pole; the volume is measured
    /// against a point `o` (the ring's centre, or the closed neck), so the open edge needs no cap. Rendered with an
    /// outer and an inner skin (the bubble shader draws one side): the film shows from both sides of the ring.
    public class SoapMembrane
    {
        public const int Cols = 24, Rows = 11;
        public const int Count = Rows * Cols + 1;
        public const int Pole = Rows * Cols;

        // shared topology
        static int[] tris, edgeA, edgeB;
        static float[] edgeK;
        static int[] renderTris;

        public readonly Vector3[] x = new Vector3[Count], v = new Vector3[Count];
        readonly Vector3[] p = new Vector3[Count], grad = new Vector3[Count], skin = new Vector3[Count * 2], pin = new Vector3[Cols];
        readonly float[] w = new float[Count];
        float[] rest;
        Vector3 pinCentre;
        public bool Pinned { get; private set; } = true;
        public readonly Mesh mesh;

        public SoapMembrane()
        {
            Topology();
            rest = new float[edgeA.Length];
            for (int i = 0; i < Count; i++) w[i] = i < Cols ? 0f : 1f;
            mesh = new Mesh { name = "SoapMembrane" };
            mesh.MarkDynamic();
            mesh.vertices = skin;
            mesh.triangles = renderTris;
        }

        static void Topology()
        {
            if (tris != null) return;
            var t = new System.Collections.Generic.List<int>();
            for (int k = 0; k < Rows - 1; k++)
                for (int m = 0; m < Cols; m++)
                {
                    int a = k * Cols + m, b = k * Cols + (m + 1) % Cols, c = (k + 1) * Cols + (m + 1) % Cols, d = (k + 1) * Cols + m;
                    t.Add(a); t.Add(b); t.Add(c);          // outward (same winding as SoapFilm.Dome)
                    t.Add(a); t.Add(c); t.Add(d);
                }
            for (int m = 0; m < Cols; m++)
            {
                t.Add((Rows - 1) * Cols + m); t.Add((Rows - 1) * Cols + (m + 1) % Cols); t.Add(Pole);
            }
            tris = t.ToArray();
            // the skins: outer as is, inner reversed
            renderTris = new int[tris.Length * 2];
            for (int i = 0; i < tris.Length; i += 3)
            {
                renderTris[i] = tris[i]; renderTris[i + 1] = tris[i + 1]; renderTris[i + 2] = tris[i + 2];
                renderTris[tris.Length + i] = tris[i] + Count; renderTris[tris.Length + i + 1] = tris[i + 2] + Count; renderTris[tris.Length + i + 2] = tris[i + 1] + Count;
            }
            // distance constraints: along the rows and the meridians (stiff), the diagonals (shear), and every other
            // particle (a little bending, so the film stays smooth instead of crumpling)
            var ea = new System.Collections.Generic.List<int>();
            var eb = new System.Collections.Generic.List<int>();
            var ek = new System.Collections.Generic.List<float>();
            void E(int i, int j, float k) { ea.Add(i); eb.Add(j); ek.Add(k); }
            for (int k = 0; k < Rows; k++)
                for (int m = 0; m < Cols; m++)
                {
                    int i = k * Cols + m;
                    E(i, k * Cols + (m + 1) % Cols, 0.9f);
                    E(i, k * Cols + (m + 2) % Cols, 0.15f);
                    if (k + 1 < Rows)
                    {
                        E(i, (k + 1) * Cols + m, 0.9f);
                        E(i, (k + 1) * Cols + (m + 1) % Cols, 0.5f);
                    }
                    else E(i, Pole, 0.9f);
                    if (k + 2 < Rows) E(i, (k + 2) * Cols + m, 0.15f);
                    else if (k + 1 < Rows) E(i, Pole, 0.15f);
                }
            edgeA = ea.ToArray(); edgeB = eb.ToArray(); edgeK = ek.ToArray();
        }

        // ------------------------------------------------------------------ shapes (local: ring in XY, bulging to +Z)

        /// The film blown out of a ring of radius R into a spherical cap of height H (a flat film for a small H, a
        /// bubble on a neck past H = R), its rows evenly spread from the ring to the tip.
        public static void CapShape(float R, float H, Vector3[] o)
        {
            H = Mathf.Max(H, 0.004f * R);
            float rs = (R * R + H * H) / (2f * H), zc = H - rs, phiB = Mathf.Atan2(R, -zc);
            for (int k = 0; k < Rows; k++)
            {
                float phi = phiB * (1f - k / (float)Rows), sr = rs * Mathf.Sin(phi), z = zc + rs * Mathf.Cos(phi);
                for (int m = 0; m < Cols; m++)
                {
                    float a = m * Mathf.PI * 2f / Cols;
                    o[k * Cols + m] = new Vector3(sr * Mathf.Cos(a), sr * Mathf.Sin(a), z);
                }
            }
            o[Pole] = new Vector3(0f, 0f, H);
        }

        /// A closed sphere of radius r with this topology (the edge row closed into a small neck at the back).
        public static void SphereShape(float r, Vector3[] o)
        {
            const float neck = 0.14f;
            for (int k = 0; k < Rows; k++)
            {
                float phi = (Mathf.PI - neck) * (1f - k / (float)Rows), sr = r * Mathf.Sin(phi), z = r * Mathf.Cos(phi);
                for (int m = 0; m < Cols; m++)
                {
                    float a = m * Mathf.PI * 2f / Cols;
                    o[k * Cols + m] = new Vector3(sr * Mathf.Cos(a), sr * Mathf.Sin(a), z);
                }
            }
            o[Pole] = new Vector3(0f, 0f, r);
        }

        /// Volume of a spherical cap of height H on a base of radius R.
        public static float CapVolume(float R, float H) => Mathf.PI * H * (3f * R * R + H * H) / 6f;

        /// The cap height that holds volume V on a base of radius R (Cardano on H^3 + 3R^2 H - 6V/pi = 0).
        public static float CapHeight(float R, float V)
        {
            double q = 3.0 * V / Mathf.PI, d = System.Math.Sqrt(q * q + System.Math.Pow(R, 6));
            return (float)(Cbrt(q + d) + Cbrt(q - d));
        }

        static double Cbrt(double a) => a < 0 ? -System.Math.Pow(-a, 1.0 / 3.0) : System.Math.Pow(a, 1.0 / 3.0);

        /// Places the particles on a local shape (at rest), in the frame (centre, ex, ey, ez).
        public void Place(Vector3[] local, Vector3 centre, Vector3 ex, Vector3 ey, Vector3 ez)
        {
            for (int i = 0; i < Count; i++)
            {
                x[i] = centre + ex * local[i].x + ey * local[i].y + ez * local[i].z;
                v[i] = Vector3.zero;
            }
        }

        /// Rest lengths from a local shape, or blended between two.
        public void SetRest(Vector3[] a, Vector3[] b = null, float t = 0f)
        {
            for (int e = 0; e < edgeA.Length; e++)
            {
                float la = (a[edgeA[e]] - a[edgeB[e]]).magnitude;
                rest[e] = b == null ? la : Mathf.Lerp(la, (b[edgeA[e]] - b[edgeB[e]]).magnitude, t);
            }
        }

        /// The ring holding the open edge: a circle of radius r round `centre` in the plane (ex, ey).
        public void SetPins(Vector3 centre, Vector3 ex, Vector3 ey, float r)
        {
            pinCentre = centre;
            for (int m = 0; m < Cols; m++)
            {
                float a = m * Mathf.PI * 2f / Cols;
                pin[m] = centre + (ex * Mathf.Cos(a) + ey * Mathf.Sin(a)) * r;
            }
        }

        /// The edge lets go (the neck has closed): every particle is free.
        public void Release()
        {
            Pinned = false;
            for (int i = 0; i < Count; i++) w[i] = 1f;
        }

        public Vector3 Centroid()
        {
            Vector3 c = Vector3.zero;
            for (int i = 0; i < Count; i++) c += x[i];
            return c / Count;
        }

        public Vector3 MeanVelocity()
        {
            Vector3 c = Vector3.zero;
            for (int i = 0; i < Count; i++) c += v[i];
            return c / Count;
        }

        /// How far the film reaches from c (its biggest distance).
        public float Radius(Vector3 c)
        {
            float r = 0f;
            for (int i = 0; i < Count; i++) r = Mathf.Max(r, (x[i] - c).sqrMagnitude);
            return Mathf.Sqrt(r);
        }

        public float LowestY()
        {
            float y = float.MaxValue;
            for (int i = 0; i < Count; i++) y = Mathf.Min(y, x[i].y);
            return y;
        }

        Vector3 Neck()
        {
            Vector3 c = Vector3.zero;
            for (int m = 0; m < Cols; m++) c += p[m];
            return c / Cols;
        }

        // ------------------------------------------------------------------ the solver

        /// One step: external forces (the air drags the film towards the wind's speed; lift: + up, - sag), predicted
        /// positions, `iterations` rounds of constraint projection (the distances, then the volume), new velocities.
        public void Step(float dt, Vector3 wind, float windK, float lift, float damping, float volume, int iterations)
        {
            if (dt <= 0f) return;
            float keep = Mathf.Max(0f, 1f - damping * dt);
            for (int i = 0; i < Count; i++)
            {
                if (w[i] == 0f) continue;
                v[i] += (windK * (wind - v[i]) + Vector3.up * lift) * dt;
                v[i] *= keep;
                p[i] = x[i] + v[i] * dt;
            }
            if (Pinned) for (int m = 0; m < Cols; m++) p[m] = pin[m];
            for (int it = 0; it < iterations; it++)
            {
                for (int e = 0; e < edgeA.Length; e++)
                {
                    int a = edgeA[e], b = edgeB[e];
                    float ws = w[a] + w[b];
                    if (ws <= 0f) continue;
                    Vector3 d = p[a] - p[b];
                    float len = d.magnitude;
                    if (len < 1e-6f) continue;
                    float c = (len - rest[e]) / (len * ws) * edgeK[e];
                    p[a] -= d * (c * w[a]);
                    p[b] += d * (c * w[b]);
                }
                SolveVolume(volume, Pinned ? pinCentre : Neck());
            }
            float inv = 1f / dt;
            for (int i = 0; i < Count; i++)
            {
                v[i] = (p[i] - x[i]) * inv;        // (the pinned edge too: at the release it keeps the ring's motion)
                x[i] = p[i];
            }
        }

        /// The air inside: C = V - V0, V measured from `o` (closes the open edge), projected along its gradient.
        void SolveVolume(float target, Vector3 o)
        {
            float vol = 0f;
            for (int i = 0; i < Count; i++) grad[i] = Vector3.zero;
            for (int t = 0; t < tris.Length; t += 3)
            {
                int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
                Vector3 a = p[ia] - o, b = p[ib] - o, c = p[ic] - o;
                vol += Vector3.Dot(Vector3.Cross(a, b), c);
                grad[ia] += Vector3.Cross(b, c);
                grad[ib] += Vector3.Cross(c, a);
                grad[ic] += Vector3.Cross(a, b);
            }
            vol /= 6f;
            float denom = 0f;
            for (int i = 0; i < Count; i++) if (w[i] > 0f) denom += w[i] * grad[i].sqrMagnitude;
            if (denom < 1e-9f) return;
            float s = 6f * (vol - target) / denom;
            for (int i = 0; i < Count; i++) if (w[i] > 0f) p[i] -= grad[i] * (s * w[i]);
        }

        /// The two skins follow the particles.
        public void UpdateMesh()
        {
            for (int i = 0; i < Count; i++) { skin[i] = x[i]; skin[i + Count] = x[i]; }
            mesh.vertices = skin;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }
    }
}
