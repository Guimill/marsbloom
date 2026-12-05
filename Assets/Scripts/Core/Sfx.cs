using UnityEngine;

namespace MarsBloom
{
    /// Procedural sound synth — no audio assets needed.
    public static partial class Sfx
    {
        const int SR = 44100;
        static AudioSource src;
        public static AudioClip Pop, Beep, Dig, Found, Coin, Buy, Fanfare, Boom, Thud, Click, Whoosh, Sonar, WindLoop, Clink, Crack, Zap, Swish;
        public static AudioClip JetLoop, SuckLoop, Hiss, Inhale, Exhale, Charge, Chatter;
        static GameObject hostGo;

        static bool voicesSet;

        public static void Init(GameObject host)
        {
            // the default 32 real voices were too few (music layers, loops, patter of grains): the oldest sounds were
            // cut mid-way. Once, before any sound plays.
            if (!voicesSet)
            {
                voicesSet = true;
                var cfg = AudioSettings.GetConfiguration();
                if (cfg.numRealVoices < 96) { cfg.numRealVoices = 96; cfg.numVirtualVoices = Mathf.Max(cfg.numVirtualVoices, 512); AudioSettings.Reset(cfg); }
            }
            hostGo = host;
            src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;

            Pop = Sweep(0.06f, 900f, 1800f, 0.25f, 0);
            Beep = Sweep(0.07f, 1320f, 1320f, 0.2f, 0);
            Dig = Noise(0.12f, 0.35f, 0.25f);
            Found = Arp(new[] { 659.25f, 783.99f, 987.77f, 1318.5f }, 0.08f, 0.25f);
            Coin = Arp(new[] { 987.77f, 1318.5f }, 0.07f, 0.22f);
            Buy = Arp(new[] { 523.25f, 783.99f, 1046.5f }, 0.06f, 0.22f);
            Fanfare = Arp(new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f, 1318.5f }, 0.11f, 0.25f);
            Boom = Noise(4.5f, 0.9f, 0.02f);
            Thud = Noise(0.6f, 0.8f, 0.05f);
            Click = Sweep(0.03f, 1500f, 1200f, 0.15f, 1);
            Whoosh = Noise(1.2f, 0.35f, 0.08f, true);
            Sonar = Sweep(0.9f, 380f, 1500f, 0.35f, 0);
            WindLoop = Wind(4f);
            Clink = Metal(0.45f, new[] { 1870f, 2790f, 4130f, 5420f }, 0.32f);
            Crack = Noise(0.16f, 0.55f, 0.7f);
            Zap = Buzz(0.22f, 95f, 0.22f);
            Swish = Noise(0.22f, 0.25f, 0.18f, true);
            JetLoop = Rumble(2f, 0.12f, 0.5f);
            SuckLoop = Rumble(2f, 0.35f, 0.35f);
            Hiss = Noise(1.6f, 0.4f, 0.9f);
            // long enough to overlap: the breath out runs on into the next breath in (at rest the cycle is 4.5 s,
            // the breath out starts at 45 %): no silence between them, no edge - the old ones stopped dead and left a gap
            Inhale = Breath(2.6f, true);
            Exhale = Breath(3.2f, false);
            Charge = Sweep(1.8f, 180f, 1400f, 0.12f, 1);
            Chatter = Bleeps(1.6f);
            InitJuice(host);
        }

        /// A looping source on the listener (volume driven by the caller).
        /// It lives ON THE GAME CAMERA: never move or destroy its GameObject, only the component
        /// (for a sound placed in the world, use Loop3D).
        public static AudioSource Loop(AudioClip c)
        {
            if (!hostGo) return null;
            var a = hostGo.AddComponent<AudioSource>();
            a.clip = c; a.loop = true; a.playOnAwake = false; a.spatialBlend = 0f; a.volume = 0f;
            a.Play();
            return a;
        }

        /// A looping sound placed in the world, on its own object under `parent` (follows it, heard from afar,
        /// louder up close). Destroying its GameObject is safe.
        public static AudioSource Loop3D(AudioClip c, Transform parent, float volume = 1f, float maxDistance = 450f)
        {
            if (!c) return null;
            var go = new GameObject("SfxLoop3D");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<AudioSource>();
            a.clip = c; a.loop = true; a.playOnAwake = false; a.volume = volume;
            a.spatialBlend = 0.75f; a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 25f; a.maxDistance = maxDistance; a.dopplerLevel = 0f;
            a.Play();
            return a;
        }

        /// Seamless filtered-noise loop: smooth = low-pass amount (low = deep rumble), with a slight flutter.
        static AudioClip Rumble(float dur, float smooth, float vol)
        {
            int n = (int)(dur * SR), fade = SR / 5;
            var d = new float[n];
            var rng = new System.Random(11);
            float y = 0f, y2 = 0f;
            for (int i = 0; i < n; i++)
            {
                y += ((float)rng.NextDouble() * 2f - 1f - y) * smooth;
                y2 += (y - y2) * 0.5f;
                float flutter = 0.85f + 0.15f * Mathf.Sin(i / (float)SR * 2f * Mathf.PI * 9f);
                d[i] = Mathf.Clamp(y2 * vol * flutter / Mathf.Sqrt(smooth) * 0.7f, -1f, 1f);
            }
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[i] = d[i] * k + d[n - fade + i] * (1f - k); }
            var trimmed = new float[n - fade];
            System.Array.Copy(d, trimmed, n - fade);
            return Make(trimmed);
        }

        /// Breathing: band-limited noise swelling in (inhale, brighter) or out (exhale, softer and longer tail).
        static AudioClip Breath(float dur, bool inhale)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(inhale ? 21 : 22);
            float y = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = i / (float)n;
                float w = (float)rng.NextDouble() * 2f - 1f;
                y += (w - y) * (inhale ? 0.5f : 0.3f);
                lp += (y - lp) * 0.25f;
                float band = y - lp;
                // soft at both ends: a breath in swells and fades; a breath out comes quickly and dies away slowly
                float env = inhale ? Mathf.SmoothStep(0f, 1f, x / 0.4f) * Mathf.SmoothStep(0f, 1f, (1f - x) / 0.35f)
                                   : Mathf.SmoothStep(0f, 1f, x / 0.18f) * Mathf.Pow(1f - x, 1.4f) * 1.25f;
                d[i] = Mathf.Clamp(band * env * 0.55f, -1f, 1f);
            }
            return Make(d);
        }

        /// Alien chatter: quick warbling square bleeps at random pitches.
        static AudioClip Bleeps(float dur)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(4);
            int i = 0;
            while (i < n)
            {
                int len = (int)(SR * (0.05f + 0.08f * (float)rng.NextDouble()));
                float f = 500f + 900f * (float)rng.NextDouble();
                float ph = 0f;
                for (int k = 0; k < len && i + k < n; k++)
                {
                    float x = k / (float)len;
                    ph += 2f * Mathf.PI * f * (1f + 0.25f * Mathf.Sin(x * 30f)) / SR;
                    d[i + k] = Mathf.Sign(Mathf.Sin(ph)) * 0.12f * Mathf.Sin(x * Mathf.PI);
                }
                i += len + (int)(SR * 0.03f * (float)rng.NextDouble());
            }
            return Make(d);
        }

        /// Seamless looping wind: filtered noise with slow gusts, cross-faded at the loop point.
        static AudioClip Wind(float dur)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(7);
            float y = 0f, y2 = 0f;
            for (int i = 0; i < n; i++)
            {
                y += ((float)rng.NextDouble() * 2f - 1f - y) * 0.04f;
                y2 += (y - y2) * 0.3f;
                float gust = 0.6f + 0.4f * Mathf.Sin(i / (float)n * Mathf.PI * 2f * 3f);
                d[i] = y2 * 3.5f * gust;
            }
            int fade = SR / 4;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                d[i] = d[i] * k + d[n - fade + i] * (1f - k);
            }
            var c = AudioClip.Create("wind", n - fade, 1, SR, false);
            var trimmed = new float[n - fade];
            System.Array.Copy(d, trimmed, n - fade);
            c.SetData(trimmed, 0);
            return c;
        }

        public static void Play(AudioClip c, float vol = 1f, float pitchJitter = 0.05f)
        {
            if (!c) return;
            // on a pooled source of its own: changing the shared source's pitch bent (and clicked) every sound still playing
            if (pool != null) { PlayPitched(c, vol, 1f + Random.Range(-pitchJitter, pitchJitter)); return; }
            if (!src) return;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.PlayOneShot(c, vol);
        }

        static AudioClip Make(float[] d)
        {
            var c = AudioClip.Create("sfx", d.Length, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        static AudioClip Sweep(float dur, float f0, float f1, float vol, int wave)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = i / (float)n;
                ph += 2f * Mathf.PI * f0 * Mathf.Pow(f1 / f0, x) / SR;
                float s = wave == 0 ? Mathf.Sin(ph) : Mathf.Sign(Mathf.Sin(ph)) * 0.5f;
                d[i] = s * Mathf.Min(1f, i / 100f) * Mathf.Pow(1f - x, 2f) * vol;
            }
            return Make(d);
        }

        static AudioClip Noise(float dur, float vol, float smooth, bool swell = false)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(n);
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = i / (float)n;
                y += ((float)rng.NextDouble() * 2f - 1f - y) * smooth;
                float env = swell ? Mathf.Sin(x * Mathf.PI) : Mathf.Pow(1f - x, 2.5f);
                d[i] = Mathf.Clamp(y * env * vol * (1f / Mathf.Sqrt(smooth)) * 0.6f, -1f, 1f);
            }
            return Make(d);
        }

        /// Struck metal: inharmonic partials with a fast decay plus a short noise transient.
        static AudioClip Metal(float dur, float[] partials, float vol)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float s = 0f;
                for (int k = 0; k < partials.Length; k++)
                    s += Mathf.Sin(2f * Mathf.PI * partials[k] * t) * Mathf.Exp(-t * (9f + k * 6f)) / (1f + k * 0.6f);
                float click = t < 0.012f ? ((float)rng.NextDouble() * 2f - 1f) * (1f - t / 0.012f) : 0f;
                d[i] = Mathf.Clamp((s * 0.5f + click) * vol, -1f, 1f);
            }
            return Make(d);
        }

        /// Electric buzz: detuned saws with a noisy edge, swelling in and out (loops when replayed back to back).
        static AudioClip Buzz(float dur, float f, float vol)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(5);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, x = i / (float)n;
                float saw = (t * f % 1f) * 2f - 1f + ((t * f * 1.503f) % 1f) - 0.5f;
                float env = Mathf.Sin(x * Mathf.PI);
                d[i] = Mathf.Clamp((saw * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.25f) * env * vol, -1f, 1f);
            }
            return Make(d);
        }

        static AudioClip Arp(float[] notes, float step, float vol)
        {
            int per = (int)(step * SR), tail = per * 4;
            var d = new float[per * notes.Length + tail];
            for (int k = 0; k < notes.Length; k++)
                for (int i = 0; i < per + tail && k * per + i < d.Length; i++)
                {
                    float t = i / (float)SR;
                    float ph = 2f * Mathf.PI * notes[k] * t;
                    d[k * per + i] += (Mathf.Sin(ph) + 0.3f * Mathf.Sin(2f * ph)) * Mathf.Min(1f, i / 120f) * Mathf.Exp(-t * 8f) * vol;
                }
            return Make(d);
        }
    }
}
