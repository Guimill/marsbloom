using UnityEngine;

namespace MarsBloom
{
    /// The juicy layer of the procedural sound (all synthesized, no audio files): a bubble "blop" pitched by the
    /// bubble's size, keyboard clacks at the terminal, the cable's slide, its "ka-chunk" into a socket and its pop out,
    /// an alarm (storm coming, suit running dry), a charging hum and its "full" chime, PIP's motor whine and his
    /// chirping voice. The background music is in Music.cs.
    public static partial class Sfx
    {
        public static AudioClip Blop, CableTake, CablePlug, CableUnplug, Alarm, ChargeLoop, ChargeDone, ServoLoop;
        public static AudioClip[] Keys, Chirps;

        // pitched one-shots need sources of their own (the shared one has a single pitch)
        static AudioSource[] pool;
        static int poolNext;
        static AudioSource chargeSrc;
        static float chargeWant, chargePitch = 1f;

        static void InitJuice(GameObject host)
        {
            pool = new AudioSource[10];
            for (int i = 0; i < pool.Length; i++)
            {
                var a = host.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 0f;
                pool[i] = a;
            }
            Blop = BlopClip();
            Keys = new[] { KeysClip(101), KeysClip(202), KeysClip(303) };
            CableTake = CableTakeClip();
            CablePlug = CablePlugClip();
            CableUnplug = CableUnplugClip();
            Alarm = AlarmClip();
            ChargeLoop = ChargeLoopClip();
            ChargeDone = Arp(new[] { 783.99f, 1046.5f, 1567.98f }, 0.07f, 0.2f);
            ServoLoop = ServoClip();
            Chirps = new AudioClip[8];
            var rng = new System.Random(77);
            for (int i = 0; i < Chirps.Length; i++) Chirps[i] = ChirpClip(rng);

            chargeSrc = host.AddComponent<AudioSource>();
            chargeSrc.clip = ChargeLoop; chargeSrc.loop = true; chargeSrc.playOnAwake = false; chargeSrc.spatialBlend = 0f; chargeSrc.volume = 0f;
            chargeSrc.Play();
            Music.Begin();
            if (!host.GetComponent<SfxRunner>()) host.AddComponent<SfxRunner>();
        }

        /// A one-shot at its own pitch (round-robin over a small pool).
        public static void PlayPitched(AudioClip c, float vol, float pitch)
        {
            if (pool == null || !c) return;
            var a = pool[poolNext];
            poolNext = (poolNext + 1) % pool.Length;
            a.pitch = pitch;
            a.PlayOneShot(c, vol);
        }

        /// A bubble bursting: the smaller, the higher and brighter its blop; a giant one goes "bloomp", deep.
        public static void BubblePop(float radius, float vol)
        {
            float pitch = Mathf.Clamp(1.5f / Mathf.Sqrt(Mathf.Max(0.12f, radius)), 0.38f, 2.3f) * Random.Range(0.94f, 1.06f);
            PlayPitched(Blop, vol * Mathf.Lerp(0.8f, 1.15f, Mathf.InverseLerp(0.2f, 3f, radius)), pitch);
        }

        public static void PlayKeys(float vol = 0.5f) => Play(Keys[Random.Range(0, Keys.Length)], vol, 0.04f);
        public static void PlayChirp(float vol = 0.2f) => PlayPitched(Chirps[Random.Range(0, Chirps.Length)], vol, Random.Range(0.92f, 1.15f));

        /// Something is charging this frame (0..1 strength, 0..1 how full): the hum is heard, rising as it fills.
        public static void Charging(float strength, float fill)
        {
            chargeWant = Mathf.Max(chargeWant, strength);
            chargePitch = Mathf.Lerp(0.85f, 1.35f, Mathf.Clamp01(fill));
        }

        /// Called every frame by SfxRunner: the charging hum and the music (Music.cs).
        public static void Tick()
        {
            float dt = Time.unscaledDeltaTime;
            if (chargeSrc)
            {
                chargeSrc.volume = Mathf.MoveTowards(chargeSrc.volume, 0.22f * chargeWant, dt * 1.2f);
                chargeSrc.pitch = Mathf.MoveTowards(chargeSrc.pitch, chargePitch, dt * 0.5f);
            }
            chargeWant = 0f;
            Music.Tick(hostGo);
        }

        // ------------------------------------------------------------------ the clips

        /// "Blop": a rounded tone dropping fast, a soft attack and a touch of wet click.
        static AudioClip BlopClip()
        {
            float dur = 0.16f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(8);
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f = 260f + 520f * Mathf.Exp(-t * 38f);
                ph += 2f * Mathf.PI * f / SR;
                float env = (1f - Mathf.Exp(-t * 900f)) * Mathf.Exp(-t * 26f);
                float click = t < 0.004f ? ((float)rng.NextDouble() * 2f - 1f) * (1f - t / 0.004f) * 0.35f : 0f;
                d[i] = (Mathf.Sin(ph) + 0.18f * Mathf.Sin(2f * ph)) * env * 0.55f + click;
            }
            return Make(d);
        }

        /// A burst of typing: seven to ten key clacks (a bright tick on a hollow plastic body), one deeper space bar.
        static AudioClip KeysClip(int seed)
        {
            var rng = new System.Random(seed);
            float dur = 0.85f;
            int n = (int)(dur * SR);
            var d = new float[n];
            float t0 = 0.01f;
            int count = 7 + rng.Next(4), space = rng.Next(3, count);
            for (int k = 0; k < count && t0 < dur - 0.08f; k++)
            {
                bool bar = k == space;
                float body = bar ? 900f : 1700f + (float)rng.NextDouble() * 1100f;
                float amp = (bar ? 0.9f : 0.55f) + (float)rng.NextDouble() * 0.35f;
                int start = (int)(t0 * SR);
                for (int i = 0; i < (int)(0.05f * SR) && start + i < n; i++)
                {
                    float t = i / (float)SR;
                    float tick = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 900f);
                    float hollow = Mathf.Sin(2f * Mathf.PI * body * t) * Mathf.Exp(-t * 140f) * 0.6f;
                    float bottom = Mathf.Sin(2f * Mathf.PI * (bar ? 180f : 320f) * t) * Mathf.Exp(-t * 90f) * 0.35f;
                    d[start + i] += (tick * 0.5f + hollow + bottom) * amp * 0.45f;
                }
                t0 += 0.045f + (float)rng.NextDouble() * 0.075f;
            }
            return Make(d);
        }

        /// Taking a cable: a rubbery slide out of its coil, then a light click as it settles in the hand.
        static AudioClip CableTakeClip()
        {
            float dur = 0.32f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(21);
            float y = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, x = t / dur;
                y += ((float)rng.NextDouble() * 2f - 1f - y) * 0.12f;
                float slide = y * Mathf.Sin(Mathf.Min(1f, x / 0.75f) * Mathf.PI) * 1.4f;
                float tc = t - 0.25f;
                float click = tc > 0f ? (Mathf.Sin(2f * Mathf.PI * 2600f * tc) * 0.6f + Mathf.Sin(2f * Mathf.PI * 3900f * tc) * 0.3f) * Mathf.Exp(-tc * 120f) : 0f;
                d[i] = (slide * 0.35f + click * 0.4f);
            }
            return Make(d);
        }

        /// Plugging a cable in: "ka-chunk" - a metal clack, a low thump of the plug seating, the latch snapping.
        static AudioClip CablePlugClip()
        {
            float dur = 0.4f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(22);
            float[] parts = { 1620f, 2890f, 4410f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float s = 0f;
                for (int k = 0; k < parts.Length; k++) s += Mathf.Sin(2f * Mathf.PI * parts[k] * t) * Mathf.Exp(-t * (45f + 20f * k)) / (1f + k);
                float thumpF = 70f + 60f * Mathf.Exp(-t * 30f);
                float thump = Mathf.Sin(2f * Mathf.PI * thumpF * t) * Mathf.Exp(-t * 22f) * (1f - Mathf.Exp(-t * 400f));
                float tl = t - 0.085f;
                float latch = tl > 0f ? (Mathf.Sin(2f * Mathf.PI * 3400f * tl) * Mathf.Exp(-tl * 160f) + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-tl * 700f) * 0.5f) : 0f;
                float click = t < 0.005f ? ((float)rng.NextDouble() * 2f - 1f) * (1f - t / 0.005f) : 0f;
                d[i] = Mathf.Clamp((s * 0.45f + thump * 0.7f + latch * 0.35f + click * 0.4f) * 0.7f, -1f, 1f);
            }
            return Make(d);
        }

        /// Pulling a cable out: a suction pop rising, a small click.
        static AudioClip CableUnplugClip()
        {
            float dur = 0.2f;
            int n = (int)(dur * SR);
            var d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f = 180f + 900f * (1f - Mathf.Exp(-t * 40f));
                ph += 2f * Mathf.PI * f / SR;
                float env = (1f - Mathf.Exp(-t * 600f)) * Mathf.Exp(-t * 30f);
                float tc = t - 0.05f;
                float click = tc > 0f ? Mathf.Sin(2f * Mathf.PI * 3100f * tc) * Mathf.Exp(-tc * 200f) : 0f;
                d[i] = Mathf.Sin(ph) * env * 0.45f + click * 0.3f;
            }
            return Make(d);
        }

        /// The alarm: "bee-boo, bee-boo", soft-edged two-tone.
        static AudioClip AlarmClip()
        {
            float dur = 1.05f;
            int n = (int)(dur * SR);
            var d = new float[n];
            float[] f = { 880f, 660f, 880f, 660f };
            for (int b = 0; b < 4; b++)
            {
                int start = (int)(b * 0.25f * SR), len = (int)(0.2f * SR);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = i / (float)SR;
                    float ph = 2f * Mathf.PI * f[b] * t;
                    float s = Mathf.Sin(ph) + 0.33f * Mathf.Sin(3f * ph) + 0.12f * Mathf.Sin(5f * ph);
                    float env = Mathf.Min(1f, t / 0.01f) * Mathf.Min(1f, (0.2f - t) / 0.03f);
                    d[start + i] += s * env * 0.22f;
                }
            }
            return Make(d);
        }

        /// The charging hum (loops): mains hum and its harmonics, a slow tremolo, a faint high shimmer.
        static AudioClip ChargeLoopClip()
        {
            const float dur = 2f;
            int n = (int)(dur * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float hum = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 220f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.15f;
                float trem = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 6f * t);
                float shimmer = Mathf.Sin(2f * Mathf.PI * 1760f * t) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 1.5f * t)) * 0.06f;
                d[i] = (hum * trem + shimmer) * 0.4f;
            }
            return Make(d);
        }

        /// PIP's motor (loops): a small electric servo whine over a low gear growl.
        static AudioClip ServoClip()
        {
            const float dur = 1.5f;      // 96 Hz and 760 Hz both fit a whole number of cycles: a seamless loop
            int n = (int)(dur * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float saw = (t * 96f % 1f) * 2f - 1f;
                float growl = saw * 0.25f + Mathf.Sin(2f * Mathf.PI * 96f * t) * 0.3f;
                float whine = Mathf.Sin(2f * Mathf.PI * 760f * t + 0.8f * Mathf.Sin(2f * Mathf.PI * 4f * t)) * 0.18f;
                d[i] = (growl + whine) * 0.35f;
            }
            return Make(d);
        }

        /// One of PIP's syllables: a quick sine glide between two random notes, with a little warble.
        static AudioClip ChirpClip(System.Random rng)
        {
            float dur = 0.06f + (float)rng.NextDouble() * 0.08f;
            float f0 = 700f + (float)rng.NextDouble() * 1500f, f1 = 700f + (float)rng.NextDouble() * 1500f;
            int n = (int)(dur * SR);
            var d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = i / (float)n, t = i / (float)SR;
                float f = Mathf.Lerp(f0, f1, x * x * (3f - 2f * x)) * (1f + 0.04f * Mathf.Sin(2f * Mathf.PI * 32f * t));
                ph += 2f * Mathf.PI * f / SR;
                float env = Mathf.Min(1f, x / 0.12f) * Mathf.Min(1f, (1f - x) / 0.25f);
                d[i] = (Mathf.Sin(ph) + 0.25f * Mathf.Sign(Mathf.Sin(ph)) * 0.4f) * env * 0.4f;
            }
            return Make(d);
        }
    }
}
