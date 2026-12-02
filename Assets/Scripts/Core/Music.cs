using UnityEngine;

namespace MarsBloom
{
    /// The background music, synthesized at launch (on a worker thread): always the same piece - 72 s of six slow
    /// chords in D minor colours that loop without a seam - played as four layers in step with each other, whose mix
    /// follows the terraforming slowly and loosely (it drifts a little on its own), never switching:
    ///   BASE    - the ethereal pad (pairs of detuned sines breathing in and out) and far glass bells. Always there.
    ///   DANGER  - a cold wind and a low uneasy drone (two close notes beating) with a faint dissonant shimmer: loud on
    ///             the dead planet, it thins away as the air thickens.
    ///   WARMTH  - the chords doubled an octave up, softly, and a slow harp arpeggio over them: they come in as the
    ///             planet starts to breathe.
    ///   LIFE    - a warm round bass on the roots, like a calm heartbeat, and a breathy flute singing long notes over
    ///             the chords: the living planet, worth staying on.
    /// The same piece throughout: survival at first, then a place to live.
    public static class Music
    {
        public const int Rate = 16000;
        public const float Length = 72f;
        public static float Volume = 0.24f;            // (the effects go through Sfx.Bus: this is the balance with them)
        public const int Layers = 4;
        public static readonly string[] LayerName = { "BASE", "DANGER", "WARMTH", "LIFE" };

        static System.Threading.Tasks.Task<float[][]> job;
        static AudioClip[] clips;
        static AudioSource[] srcs;
        static float shownK = -1f, fade;

        public static void Begin()
        {
            if (clips == null && job == null) job = System.Threading.Tasks.Task.Run(() => Stems());
            srcs = null;            // (a new scene: new sources on the new camera)
            fade = 0f;
        }

        /// How much of each layer for a terraforming index k (0..1).
        public static float LayerGain(int layer, float k)
        {
            switch (layer)
            {
                case 0: return 1f;
                case 1: return Mathf.Lerp(1.7f, 0.12f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.75f, k)));     // loud on the dead planet
                case 2: return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.6f, k));
                default: return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, k));
            }
        }

        public static void Tick(GameObject host)
        {
            float dt = Time.unscaledDeltaTime;
            if (clips == null && job != null && job.IsCompleted)
            {
                if (job.Status == System.Threading.Tasks.TaskStatus.RanToCompletion)
                {
                    var data = job.Result;
                    clips = new AudioClip[Layers];
                    for (int l = 0; l < Layers; l++)
                    {
                        clips[l] = AudioClip.Create("MarsMusic_" + LayerName[l], data[l].Length, 1, Rate, false);
                        clips[l].SetData(data[l], 0);
                    }
                }
                job = null;
            }
            if (clips == null || !host) return;
            if (srcs == null || !srcs[0])
            {
                // the four layers start on the same sample and stay locked together
                srcs = new AudioSource[Layers];
                double at = AudioSettings.dspTime + 0.2;
                for (int l = 0; l < Layers; l++)
                {
                    var a = host.AddComponent<AudioSource>();
                    a.clip = clips[l]; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
                    a.PlayScheduled(at);
                    srcs[l] = a;
                }
            }
            // the mix follows the terraforming slowly, with a little drift of its own
            float target = Game.I ? Game.I.TerraformIndex : 0f;
            target = Mathf.Clamp01(target + (Mathf.PerlinNoise(Time.unscaledTime * 0.01f, 3.7f) - 0.5f) * 0.08f);
            shownK = shownK < 0f ? target : Mathf.MoveTowards(shownK, target, dt * 0.004f);
            fade = Mathf.MoveTowards(fade, 1f, dt * 0.03f);                  // a slow fade in at launch
            for (int l = 0; l < Layers; l++) srcs[l].volume = Volume * fade * LayerGain(l, shownK);
        }

        // ------------------------------------------------------------------ the piece

        static readonly float[][] Chords =
        {
            new[] { 146.83f, 220f, 349.23f, 329.63f },          // Dm9
            new[] { 116.54f, 174.61f, 220f, 293.66f },          // Bbmaj7
            new[] { 98f, 146.83f, 233.08f, 220f },              // Gm9
            new[] { 87.31f, 130.81f, 164.81f, 220f },           // Fmaj7
            new[] { 110f, 164.81f, 196f, 261.63f },             // Am7
            new[] { 116.54f, 146.83f, 174.61f, 261.63f },       // Bb6/9
        };
        // the flute's notes over each chord (two per chord)
        static readonly float[][] Melody =
        {
            new[] { 440f, 523.25f }, new[] { 587.33f, 440f }, new[] { 466.16f, 392f },
            new[] { 523.25f, 440f }, new[] { 392f, 329.63f }, new[] { 349.23f, 293.66f },
        };

        /// The four layers, each Length seconds at Rate Hz, all normalised by the same gain (their balance is the mix).
        public static float[][] Stems()
        {
            int n = (int)(Length * Rate);
            var s = new float[Layers][];
            for (int l = 0; l < Layers; l++) s[l] = new float[n];
            float L = Length, twoPi = 2f * Mathf.PI;
            float Q(float f) => Mathf.Round(f * L) / L;                  // whole cycles over the loop: no seam
            int C = Chords.Length;
            float seg = L / C;
            var rng = new System.Random(4242);

            // chord envelope: each chord swells over its segment and melts into the next (raised cosine, wrapping)
            float ChordW(int c, float t)
            {
                float centre = (c + 0.5f) * seg;
                float d = Mathf.Repeat(t - centre + L * 0.5f, L) - L * 0.5f;
                return Mathf.Abs(d) >= seg * 1.1f ? 0f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * d / (seg * 1.1f));
            }
            // a struck note added into a layer (wrapping round the loop)
            // (it ends on a short fade, ~60 ms: a note cut off while it still sounds - the bass stopped at ~5 % - ticks)
            void Note(float[] dst, float start, float dur, float amp, System.Func<float, float> wave)
            {
                int s0 = (int)(start * Rate), len = (int)(dur * Rate);
                int rel = Mathf.Max(1, Mathf.Min(len / 4, Rate / 16));
                for (int i = 0; i < len; i++)
                {
                    float r = i < len - rel ? 1f : 0.5f + 0.5f * Mathf.Cos(Mathf.PI * (i - (len - rel)) / rel);
                    dst[(s0 + i) % n] += wave(i / (float)Rate) * amp * r;
                }
            }

            // ---- BASE: the pad
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int c = 0; c < C; c++)
                {
                    float w = ChordW(c, t);
                    if (w <= 0f) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        float f = Chords[c][k];
                        float br = 0.75f + 0.25f * Mathf.Sin(twoPi * Q(0.05f + 0.02f * k) * t + k);
                        v += (Mathf.Sin(twoPi * Q(f * 0.9985f) * t) + Mathf.Sin(twoPi * Q(f * 1.0015f) * t) + 0.12f * Mathf.Sin(twoPi * Q(f * 2f * 0.9985f) * t))
                             * w * br * (k == 0 ? 0.32f : 0.22f);
                    }
                }
                s[0][i] = v * 0.09f;
            }
            // ---- BASE: a soft wind chime now and then: three to five little tinkling notes, high and quiet, each a small
            // bell (its inharmonic partials die first), with a faint echo
            float[] chime = { 1174.66f, 1396.91f, 1567.98f, 1760f, 2093f, 2349.32f };
            for (float bt = 1.5f; bt < L - 1f; bt += 5f + (float)rng.NextDouble() * 5f)
            {
                int count = 3 + rng.Next(3);
                float tt = bt;
                for (int k = 0; k < count; k++)
                {
                    float f = chime[rng.Next(chime.Length)], amp = 0.014f + (float)rng.NextDouble() * 0.012f;
                    for (int e = 0; e < 2; e++)
                        Note(s[0], tt + e * 0.35f, 2.4f, amp * (e == 0 ? 1f : 0.3f), t =>
                            (Mathf.Sin(twoPi * f * t) + 0.35f * Mathf.Sin(twoPi * 2.756f * f * t) * Mathf.Exp(-t * 5f)
                             + 0.15f * Mathf.Sin(twoPi * 5.404f * f * t) * Mathf.Exp(-t * 12f)) * Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t / 0.002f));
                    tt += 0.08f + (float)rng.NextDouble() * 0.16f;
                }
            }

            // ---- DANGER: wind (its ends blended into each other), a low soft drone, and the theremin (below)
            {
                float y = 0f, gust = Q(1f / 18f), gust2 = Q(1f / 7.2f);
                // the wind is noise: it is drawn 2 s past the end, and that run-on melts into the start (equal power),
                // so the loop's last sample is followed by the very next one of the same gust. Everything else here
                // is periodic over the loop.
                int fadeN = Rate * 2;
                var wind = new float[n + fadeN];
                for (int i = 0; i < wind.Length; i++)
                {
                    y += ((float)rng.NextDouble() * 2f - 1f - y) * 0.03f;
                    wind[i] = y;
                }
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float wv = wind[i];
                    if (i < fadeN)
                    {
                        float a = i / (float)fadeN * Mathf.PI * 0.5f;
                        wv = wind[i] * Mathf.Sin(a) + wind[n + i] * Mathf.Cos(a);
                    }
                    float g = 0.45f + 0.35f * Mathf.Sin(twoPi * gust * t) + 0.2f * Mathf.Sin(twoPi * gust2 * t + 1.3f);
                    float drone = (Mathf.Sin(twoPi * Q(73.42f) * t) + Mathf.Sin(twoPi * Q(73.8f) * t)) * 0.5f
                                + Mathf.Sin(twoPi * Q(110f) * t) * 0.15f;
                    float swell = 0.6f + 0.4f * Mathf.Sin(twoPi * Q(1f / 36f) * t);
                    s[1][i] = wv * 0.11f * g + drone * 0.028f * swell;
                }
            }
            // ---- DANGER: the theremin - one long, round, wavering voice gliding from note to note over the chords
            {
                float[] line = { 293.66f, 220f, 233.08f, 261.63f, 196f, 220f };
                var freq = new double[n];
                double cycles = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    int c = Mathf.Min(C - 1, (int)(t / seg));
                    float into = t - c * seg;
                    float from = line[(c + C - 1) % C], to = line[c];
                    float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(into / 1.6f));                 // a slow glide
                    float f = from * Mathf.Pow(to / from, g);
                    float vib = 1f + 0.009f * Mathf.Sin(twoPi * Q(4.5f) * t) * Mathf.Clamp01((into - 1.2f) / 2f) * Mathf.Clamp01((seg - into) / 1.5f);
                    freq[i] = f * vib;
                    cycles += freq[i] / Rate;
                }
                double fix = System.Math.Round(cycles) / cycles;                                    // a whole number of cycles: no seam
                double ph = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    float into = t - Mathf.Min(C - 1, (int)(t / seg)) * seg;
                    float amp = 0.55f + 0.45f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(into / seg));        // each note swells and settles
                    ph += 2.0 * System.Math.PI * freq[i] * fix / Rate;
                    float p = (float)(ph % (2.0 * System.Math.PI));
                    s[1][i] += (Mathf.Sin(p) + 0.07f * Mathf.Sin(2f * p) + 0.02f * Mathf.Sin(3f * p)) * amp * 0.03f;
                }
            }

            // ---- WARMTH: the chords an octave up, and a slow harp arpeggio
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, v = 0f;
                for (int c = 0; c < C; c++)
                {
                    float w = ChordW(c, t);
                    if (w <= 0f) continue;
                    for (int k = 1; k < 4; k++)
                        v += Mathf.Sin(twoPi * Q(Chords[c][k] * 2f) * t) * w * (0.5f + 0.5f * Mathf.Sin(twoPi * Q(0.07f) * t + k)) * 0.16f;
                }
                s[2][i] = v * 0.09f;
            }
            int[] arp = { 0, 1, 2, 3, 2, 1, 3, 2 };
            for (int c = 0; c < C; c++)
                for (int p = 0; p < 16; p++)
                {
                    float f = Chords[c][arp[p % arp.Length]] * 2f * (arp[p % arp.Length] == 0 ? 2f : 1f);
                    float amp = 0.045f * (p % 4 == 0 ? 1.25f : 1f);
                    Note(s[2], c * seg + p * 0.75f, 2.6f, amp, t =>
                        (Mathf.Sin(twoPi * f * t) + 0.35f * Mathf.Sin(twoPi * 2f * f * t) * Mathf.Exp(-t * 4f)) * Mathf.Exp(-t * 2.4f) * Mathf.Min(1f, t / 0.003f));
                }

            // ---- LIFE: the warm bass heartbeat and the flute
            for (int c = 0; c < C; c++)
            {
                float root = Chords[c][0] * (Chords[c][0] > 120f ? 0.5f : 1f);
                for (int b = 0; b < 8; b++)
                    Note(s[3], c * seg + b * 1.5f, 1.4f, b % 2 == 0 ? 0.11f : 0.07f, t =>
                        (Mathf.Sin(twoPi * root * t) + 0.3f * Mathf.Sin(twoPi * 2f * root * t)) * Mathf.Min(1f, t / 0.02f) * Mathf.Exp(-t * 2.2f));
                for (int m = 0; m < 2; m++)
                {
                    float f = Melody[c][m], start = c * seg + 1f + m * 5.5f;
                    var nrng = new System.Random(c * 10 + m);
                    float ny = 0f;
                    Note(s[3], start, 5.2f, 0.06f, t =>
                    {
                        float env = Mathf.Min(1f, t / 0.6f) * Mathf.Min(1f, (5.2f - t) / 1.2f);
                        float vib = 1f + 0.006f * Mathf.Sin(twoPi * 5f * t) * Mathf.Min(1f, t / 1.5f);
                        ny += ((float)nrng.NextDouble() * 2f - 1f - ny) * 0.2f;
                        return (Mathf.Sin(twoPi * f * vib * t) + 0.18f * Mathf.Sin(twoPi * 2f * f * vib * t) + ny * 0.25f) * env;
                    });
                }
            }

            // one gain for all (their balance is the mix), from the loudest full mix (everything at once)
            float peak = 0.001f;
            for (int i = 0; i < n; i++)
            {
                float a = 0f;
                for (int l = 0; l < Layers; l++) a += s[l][i];
                peak = Mathf.Max(peak, Mathf.Abs(a));
            }
            float gain = 0.8f / peak;
            for (int l = 0; l < Layers; l++)
                for (int i = 0; i < n; i++) s[l][i] *= gain;
            return s;
        }
    }
}
