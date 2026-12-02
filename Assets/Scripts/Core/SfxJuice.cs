using UnityEngine;

namespace MarsBloom
{
    /// The juicy layer of the procedural sound (all synthesized, no audio files): a bubble "blop" pitched by the
    /// bubble's size, keyboard clacks at the terminal, the cable's slide, its "ka-chunk" into a socket and its pop out,
    /// an alarm (storm coming, suit running dry), a charging hum and its "full" chime, PIP's motor whine and his
    /// chirping voice. The background music is in Music.cs.
    public static partial class Sfx
    {
        public static AudioClip Blop, CableTake, CablePlug, CableUnplug, Alarm, ChargeLoop, ChargeDone, ServoLoop, PipMotorLoop, PipTracksLoop;
        public static AudioClip[] Keys, Chirps, Grit, Steps;
        public static AudioClip RocketLoop, DirtLoop, BarrelLoop, HatchLoop, HatchClunk, StepLand, SandLoop;
        /// The effects' share of the mix (the music and the ambience keep theirs): one knob for the balance.
        public static float Bus = 0.7f;
        public static AudioClip GasLoop, Pebble, SquelchIn, SquelchOut;
        public static AudioClip[] Static, Garble;
        static float radioTimer = 45f;
        static AudioSource dustSrc, gasSrc;
        static float gritTimer;

        // pitched one-shots need sources of their own (the shared one has a single pitch)
        static AudioSource[] pool;
        static int poolNext;
        static AudioSource chargeSrc;
        static float chargeWant, chargePitch = 1f;

        static void InitJuice(GameObject host)
        {
            pool = new AudioSource[24];
            for (int i = 0; i < pool.Length; i++)
            {
                var a = host.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 0f; a.priority = 96;
                pool[i] = a;
            }
            RocketLoop = Rumble(2f, 0.07f, 0.95f);
            DirtLoop = DirtClip();
            BarrelLoop = BarrelClip();
            HatchLoop = HatchLoopClip();
            HatchClunk = HatchClunkClip();
            Steps = new AudioClip[5];
            var srng = new System.Random(19);
            for (int i = 0; i < Steps.Length; i++) Steps[i] = StepClip(srng, false);
            StepLand = StepClip(srng, true);
            SandLoop = SandClip();
            Blop = BlopClip();
            Keys = new[] { KeysClip(101), KeysClip(202), KeysClip(303) };
            CableTake = CableTakeClip();
            CablePlug = CablePlugClip();
            CableUnplug = CableUnplugClip();
            Alarm = AlarmClip();
            ChargeLoop = ChargeLoopClip();
            ChargeDone = Arp(new[] { 783.99f, 1046.5f, 1567.98f }, 0.07f, 0.2f);
            ServoLoop = ServoClip();
            PipMotorLoop = PipMotorClip();
            PipTracksLoop = PipTracksClip();
            GasLoop = GasLoopClip();
            Grit = new AudioClip[6];
            var grng = new System.Random(91);
            for (int i = 0; i < Grit.Length; i++) Grit[i] = GritClip(grng);
            Pebble = PebbleClip();
            SquelchIn = SquelchClip(true);
            SquelchOut = SquelchClip(false);
            Static = new[] { StaticClip(61, 0.5f), StaticClip(62, 0.9f), StaticClip(63, 1.4f) };
            Garble = new[] { GarbleClip(71, 2.2f), GarbleClip(72, 3f), GarbleClip(73, 1.6f) };
            dustSrc = host.AddComponent<AudioSource>();
            dustSrc.clip = WindLoop; dustSrc.loop = true; dustSrc.playOnAwake = false; dustSrc.spatialBlend = 0f; dustSrc.volume = 0f; dustSrc.pitch = 0.8f;
            dustSrc.Play();
            gasSrc = host.AddComponent<AudioSource>();
            gasSrc.clip = GasLoop; gasSrc.loop = true; gasSrc.playOnAwake = false; gasSrc.spatialBlend = 0f; gasSrc.volume = 0f;
            gasSrc.Play();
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
            a.PlayOneShot(c, vol * Bus);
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
                chargeSrc.volume = Mathf.MoveTowards(chargeSrc.volume, 0.14f * chargeWant, dt * 1.2f);
                chargeSrc.pitch = Mathf.MoveTowards(chargeSrc.pitch, chargePitch, dt * 0.5f);
            }
            chargeWant = 0f;
            Music.Tick(hostGo);
            Weather(dt);
        }

        /// What the air sounds like where the commander stands: inside the dust wall round the base (or a dust storm) a
        /// howling wind and grains of dust and little pebbles ticking on the helmet, the faster the thicker it is;
        /// inside a gas cloud a thick bubbling hiss. Muffled in the lander's cabin.
        static void Weather(float dt)
        {
            var cam = Camera.main;
            bool cabin = ShipInterior.I && ShipInterior.I.Inside;
            bool live = cam && Game.I && !UI.Title && !UI.Cinematic;
            float murk = live ? DustFog.Murk : 0f;
            float storm = live && EventDirector.I ? EventDirector.I.Storm : 0f;
            float gas = 0f;
            if (live && !cabin) gas = Mathf.Clamp01(GasCloud.FogAt(cam.transform.position, out _, out _) * 1.3f);
            float muffle = cabin ? 0.12f : 1f;
            if (dustSrc)
            {
                dustSrc.volume = Mathf.MoveTowards(dustSrc.volume, murk * 0.55f * muffle, dt * 0.8f);
                dustSrc.pitch = Mathf.MoveTowards(dustSrc.pitch, 0.75f + 0.25f * murk, dt * 0.3f);
            }
            if (gasSrc) gasSrc.volume = Mathf.MoveTowards(gasSrc.volume, gas * 0.4f, dt * 0.8f);
            // the radio in the dust: crackles of interference now and then
            float interference = Mathf.Max(murk, storm) * (cabin ? 0.3f : 1f);
            if (interference > 0.1f && Random.value < dt * 0.12f * interference)
                Play(Static[Random.Range(0, Static.Length)], 0.12f + 0.15f * interference, 0.08f);
            // far from the base, now and then, a garbled transmission from nobody knows where (alone out there)
            if (live && !cabin && World.I)
            {
                radioTimer -= dt;
                float far = Vector3.Distance(cam.transform.position, World.I.Builder.ShipPos);
                if (radioTimer <= 0f)
                {
                    radioTimer = Random.Range(70f, 150f);
                    if (far > 150f && !UI.Blocking)
                    {
                        Play(SquelchIn, 0.15f, 0.05f);
                        Play(Garble[Random.Range(0, Garble.Length)], 0.16f, 0.05f);
                    }
                }
            }
            // the grains on the visor: a patter that thickens with the dust, now and then a pebble
            float grit = cabin ? 0f : Mathf.Max(murk, storm);
            if (grit > 0.05f)
            {
                gritTimer -= dt;
                while (gritTimer <= 0f)
                {
                    gritTimer += Random.Range(0.4f, 1.6f) / (2f + 26f * grit);
                    if (Random.value < 0.06f * grit) PlayPitched(Pebble, Random.Range(0.25f, 0.5f) * grit, Random.Range(0.85f, 1.2f));
                    else PlayPitched(Grit[Random.Range(0, Grit.Length)], Random.Range(0.04f, 0.16f) * (0.4f + 0.6f * grit), Random.Range(0.85f, 1.3f));
                }
            }
        }

        // ------------------------------------------------------------------ the clips

        /// Inside a gas cloud (loops): a thick, dark hiss, bubbling here and there, a slow heavy throb.
        static AudioClip GasLoopClip()
        {
            const float dur = 4f;
            int n = (int)(dur * SR), fade = SR / 4;
            var d = new float[n];
            var rng = new System.Random(31);
            float y = 0f, y2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                y += ((float)rng.NextDouble() * 2f - 1f - y) * 0.18f;
                y2 += (y - y2) * 0.35f;
                float throb = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 0.75f * t);
                d[i] = y2 * 0.9f * throb;
            }
            // the bubbling: little low blips rising in pitch
            for (int b = 0; b < 26; b++)
            {
                int s0 = rng.Next(n);
                float f0 = 110f + (float)rng.NextDouble() * 160f, amp = 0.15f + (float)rng.NextDouble() * 0.2f;
                float ph = 0f;
                for (int i = 0; i < (int)(0.09f * SR); i++)
                {
                    float t = i / (float)SR;
                    ph += 2f * Mathf.PI * f0 * (1f + 3f * t) / SR;
                    d[(s0 + i) % n] += Mathf.Sin(ph) * Mathf.Exp(-t * 35f) * Mathf.Min(1f, t / 0.004f) * amp;
                }
            }
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[i] = d[i] * k + d[n - fade + i] * (1f - k); }
            var trimmed = new float[n - fade];
            System.Array.Copy(d, trimmed, n - fade);
            for (int i = 0; i < trimmed.Length; i++) trimmed[i] = Mathf.Clamp(trimmed[i] * 0.6f, -1f, 1f);
            return Make(trimmed);
        }

        /// One footstep on the regolith (or a landing, heavier): a soft thud of the boot, then the crunch of grit
        /// under the sole.
        public static void Step(bool landing, float vol = 1f)
        {
            if (Steps == null) return;
            if (landing) PlayPitched(StepLand, 0.3f * vol, Random.Range(0.9f, 1.05f));
            else PlayPitched(Steps[Random.Range(0, Steps.Length)], Random.Range(0.18f, 0.26f) * vol, Random.Range(0.9f, 1.12f));
        }

        /// Walking on sand (loops, 2 s = four steps at the pitch of a stroll): each step a soft "shff" of grains
        /// shifting under the sole, a little crunch at its start, no thump.
        static AudioClip SandClip()
        {
            const float dur = 2f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(47);
            float a = 0f, b = 0f;
            var noise = new float[n];
            for (int i = 0; i < n; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                a += (w - a) * 0.55f;
                b += (w - b) * 0.12f;
                noise[i] = a - b;                                              // the hiss of sand, no low thud
            }
            for (int k = 0; k < 4; k++)
            {
                int s0 = (int)((k * 0.5f + 0.02f * (float)rng.NextDouble()) * SR);
                float amp = 0.8f + 0.3f * (float)rng.NextDouble();
                for (int i = 0; i < (int)(0.42f * SR) && s0 + i < n; i++)
                {
                    float t = i / (float)SR;
                    float env = Mathf.Min(1f, t / 0.035f) * Mathf.Exp(-t * 7.5f);
                    float grain = rng.NextDouble() < 0.004 * Mathf.Exp(-t * 10f) ? ((float)rng.NextDouble() * 2f - 1f) * 0.8f : 0f;
                    d[s0 + i] += (noise[s0 + i] * env + grain) * amp;
                }
            }
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i] * 0.55f, -1f, 1f);
            return Make(d);
        }

        static AudioClip StepClip(System.Random rng, bool landing)
        {
            float dur = landing ? 0.32f : 0.2f;
            int n = (int)(dur * SR);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.08f;                                     // the dull thump of the boot
                lp2 += (w - lp2) * 0.45f;                                   // the grit crunching
                float thud = lp * Mathf.Exp(-t * (landing ? 22f : 38f)) * (landing ? 3.2f : 2.2f);
                float grains = (lp2 - lp) * Mathf.Exp(-(t - 0.012f) * (landing ? 18f : 30f)) * (t > 0.008f ? 1f : 0f);
                float crackle = rng.NextDouble() < 0.012 ? ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 20f) : 0f;
                d[i] = Mathf.Clamp(thud + grains * 0.9f + crackle * 0.5f, -1f, 1f) * 0.6f;
            }
            return Make(d);
        }

        /// Wheels on dirt (loops): a low gritty rumble with little stones popping under the tracks.
        static AudioClip DirtClip()
        {
            const float dur = 2f;
            int n = (int)(dur * SR), fade = SR / 5;
            var d = new float[n];
            var rng = new System.Random(23);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.05f;
                lp2 += (w - lp2) * 0.3f;
                float pop = rng.NextDouble() < 0.0025 ? ((float)rng.NextDouble() * 2f - 1f) * 1.2f : 0f;
                d[i] = lp * 2.4f + (lp2 - lp) * 0.35f + pop;
            }
            for (int i = 0; i < n; i++) if (d[i] != 0f && i > 0 && System.Math.Abs(d[i] - d[i - 1]) > 1f) d[i] *= 0.8f;
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; d[i] = d[i] * k + d[n - fade + i] * (1f - k); }
            var trimmed = new float[n - fade];
            for (int i = 0; i < trimmed.Length; i++) trimmed[i] = Mathf.Clamp(d[i] * 0.45f, -1f, 1f);
            return Make(trimmed);
        }

        /// The gatling's barrels turning (loops): a mechanical whir, the bearing's hum, a tick as each barrel passes
        /// the top (pitch it with the spin).
        static AudioClip BarrelClip()
        {
            const float dur = 1f;                                           // 8 ticks, 160 and 320 Hz: whole cycles
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(29);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float whir = Mathf.Sin(2f * Mathf.PI * 160f * t) * 0.3f + ((t * 320f) % 1f - 0.5f) * 0.18f;
                float tickT = (t * 8f) % 1f / 8f;
                float tick = Mathf.Sin(2f * Mathf.PI * 2400f * tickT) * Mathf.Exp(-tickT * 260f) * 0.5f
                           + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-tickT * 900f) * 0.3f;
                float air = ((float)rng.NextDouble() * 2f - 1f) * 0.05f;
                d[i] = (whir + tick + air) * 0.4f;
            }
            return Make(d);
        }

        /// The hatch moving (loops): the hydraulic rams' whine over a low motor drone, a little rattle.
        static AudioClip HatchLoopClip()
        {
            const float dur = 1f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(33);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                lp += (((float)rng.NextDouble() * 2f - 1f) - lp) * 0.06f;
                float whine = Mathf.Sin(2f * Mathf.PI * 440f * t + 0.6f * Mathf.Sin(2f * Mathf.PI * 6f * t)) * 0.12f;
                float drone = Mathf.Sin(2f * Mathf.PI * 70f * t) * 0.35f + Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.15f;
                float rattle = lp * 1.2f * (0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 11f * t));
                d[i] = (whine + drone + rattle) * 0.45f;
            }
            return Make(d);
        }

        /// The hatch shutting home: a heavy metal clunk, the latches snapping, a long pressure hiss.
        static AudioClip HatchClunkClip()
        {
            float dur = 1.4f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(37);
            float lp = 0f, hp = 0f;
            float[] parts = { 180f, 410f, 760f, 1290f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.04f;
                hp += (w - hp) * 0.5f;
                float clunk = 0f;
                for (int k = 0; k < parts.Length; k++) clunk += Mathf.Sin(2f * Mathf.PI * parts[k] * t) * Mathf.Exp(-t * (14f + 10f * k)) / (1f + k);
                clunk += lp * 4f * Mathf.Exp(-t * 18f);
                float t2 = t - 0.16f, t3 = t - 0.22f;
                float latch = (t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 2100f * t2) * Mathf.Exp(-t2 * 120f) : 0f)
                            + (t3 > 0f ? Mathf.Sin(2f * Mathf.PI * 1900f * t3) * Mathf.Exp(-t3 * 130f) : 0f);
                float t4 = t - 0.3f;
                float hiss = t4 > 0f ? (w - hp) * Mathf.Min(1f, t4 / 0.05f) * Mathf.Exp(-t4 * 2.2f) * 0.5f : 0f;
                d[i] = Mathf.Clamp((clunk * 0.7f + latch * 0.35f + hiss) * 0.7f, -1f, 1f);
            }
            return Make(d);
        }

        /// A band-pass filter (RBJ biquad) run over a buffer in place.
        static void BandPass(float[] x, float f, float q)
        {
            float w = 2f * Mathf.PI * f / SR, alpha = Mathf.Sin(w) / (2f * q), cw = Mathf.Cos(w);
            float b0 = alpha, b2 = -alpha, a0 = 1f + alpha, a1 = -2f * cw, a2 = 1f - alpha;
            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            for (int i = 0; i < x.Length; i++)
            {
                float y = (b0 * x[i] + b2 * x2 - a1 * y1 - a2 * y2) / a0;
                x2 = x1; x1 = x[i]; y2 = y1; y1 = y;
                x[i] = y;
            }
        }

        /// The radio keying in ("kshh-k") or out ("k-shh"): a burst of band-limited static cut by a click.
        static AudioClip SquelchClip(bool opening)
        {
            float dur = 0.16f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(opening ? 41 : 42);
            for (int i = 0; i < n; i++) d[i] = (float)rng.NextDouble() * 2f - 1f;
            BandPass(d, 1900f, 0.8f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, x = t / dur;
                float env = opening ? Mathf.Min(1f, x / 0.05f) * (x < 0.78f ? 1f : 0f) : (x > 0.12f ? Mathf.Exp(-(x - 0.12f) * 9f) : 0f);
                float click = opening ? (x >= 0.78f && x < 0.8f ? 1f : 0f) : (x < 0.02f ? 1f : 0f);
                float sign = rng.NextDouble() < 0.5 ? 1f : -1f;
                d[i] = Mathf.Clamp(d[i] * 2.2f * env + click * 0.5f * sign, -1f, 1f) * 0.45f;
            }
            return Make(d);
        }

        /// Radio interference: crackling static, fluttering, with sharp pops in it.
        static AudioClip StaticClip(int seed, float dur)
        {
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(seed);
            for (int i = 0; i < n; i++) d[i] = (float)rng.NextDouble() * 2f - 1f;
            BandPass(d, 2200f, 0.6f);
            float hold = 0f; int holdN = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, x = t / dur;
                float flutter = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (7f + 5f * Mathf.Sin(t * 3f)) * t);
                if (holdN-- <= 0) { hold = d[i]; holdN = 2; }                           // a little bit-crushed
                float pop = rng.NextDouble() < 0.0009 ? ((float)rng.NextDouble() * 2f - 1f) * 3f : 0f;
                float env = Mathf.Min(1f, x / 0.04f) * Mathf.Min(1f, (1f - x) / 0.15f);
                d[i] = Mathf.Clamp((hold * 2f * flutter + pop) * env * 0.35f, -1f, 1f);
            }
            return Make(d);
        }

        /// A garbled voice through the static: a buzzing throat (a pulse train wobbling round 130 Hz) shaped into
        /// syllables by two formants, squeezed into the radio's narrow band, chopped by drop-outs, under hiss.
        static AudioClip GarbleClip(int seed, float dur)
        {
            int n = (int)(dur * SR);
            var voice = new float[n];
            var rng = new System.Random(seed);
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f0 = 130f * (1f + 0.12f * Mathf.Sin(2f * Mathf.PI * 0.7f * t) + 0.05f * Mathf.Sin(2f * Mathf.PI * 3.1f * t));
                ph += f0 / SR;
                voice[i] = ph % 1f < 0.12f ? 1f : -0.14f;                                    // glottal-ish pulses
            }
            // syllables: 4-6 a second, each with its own vowel (two formants)
            var outv = new float[n];
            float[,] vowels = { { 730f, 1090f }, { 270f, 2290f }, { 530f, 1840f }, { 570f, 840f }, { 300f, 870f }, { 660f, 1720f } };
            int pos = 0;
            while (pos < n)
            {
                int len = (int)(SR * (0.15f + 0.12f * (float)rng.NextDouble()));
                int v = rng.Next(6);
                var a = new float[Mathf.Min(len, n - pos)];
                var b = new float[a.Length];
                System.Array.Copy(voice, pos, a, 0, a.Length);
                System.Array.Copy(voice, pos, b, 0, b.Length);
                BandPass(a, vowels[v, 0], 5f);
                BandPass(b, vowels[v, 1], 6f);
                bool gap = rng.NextDouble() < 0.18;
                for (int i = 0; i < a.Length; i++)
                {
                    float x = i / (float)a.Length;
                    float env = gap ? 0f : Mathf.Sin(x * Mathf.PI);
                    outv[pos + i] = (a[i] + b[i] * 0.7f) * env;
                }
                pos += len;
            }
            BandPass(outv, 1400f, 0.5f);                                                     // the radio's narrow band
            var hiss = new float[n];
            for (int i = 0; i < n; i++) hiss[i] = (float)rng.NextDouble() * 2f - 1f;
            BandPass(hiss, 2500f, 0.7f);
            var d = new float[n];
            float drop = 1f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, x = t / dur;
                if (i % 800 == 0) drop = rng.NextDouble() < 0.12 ? 0.15f : 1f;               // drop-outs
                float env = Mathf.Min(1f, x / 0.05f) * Mathf.Min(1f, (1f - x) / 0.1f);
                d[i] = Mathf.Clamp((outv[i] * 1.6f * drop + hiss[i] * 0.55f) * env * 0.45f, -1f, 1f);
            }
            return Make(d);
        }

        /// A grain of dust on the visor: a tiny dry snap (a click of bright noise, a glint of glass ringing for a few
        /// milliseconds) - no tone to it, or it would plop like a pebble in water.
        static AudioClip GritClip(System.Random rng)
        {
            float dur = 0.022f, f = 6000f + (float)rng.NextDouble() * 4000f;
            int n = (int)(dur * SR);
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.3f;
                float hp = w - lp;                                         // only the bright part of the noise
                d[i] = hp * Mathf.Exp(-t * 1800f) * 0.9f + Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 700f) * 0.25f;
            }
            return Make(d);
        }

        /// A little pebble on the helmet: a mini crack - a sharp snap of bright noise, a tiny bounce right after,
        /// and the visor's hard shell ringing high for a few hundredths of a second.
        static AudioClip PebbleClip()
        {
            float dur = 0.08f;
            int n = (int)(dur * SR);
            var d = new float[n];
            var rng = new System.Random(57);
            float[] ring = { 4300f, 6150f, 8400f, 11200f };
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.25f;
                float hp = w - lp;
                float snap = hp * (Mathf.Exp(-t * 450f) + (t > 0.006f ? 0.45f * Mathf.Exp(-(t - 0.006f) * 900f) : 0f));
                float shell = 0f;
                for (int k = 0; k < ring.Length; k++) shell += Mathf.Sin(2f * Mathf.PI * ring[k] * t + k) * Mathf.Exp(-t * (180f + 90f * k)) / (1f + k * 0.5f);
                d[i] = Mathf.Clamp(snap * 0.95f + shell * 0.22f, -1f, 1f);
            }
            return Make(d);
        }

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
        /// PIP's electric motor (loops, pitched with his speed): a soft round hum and its octave, a faint gear
        /// whine breathing slowly over it. No saw, nothing shrill.
        static AudioClip PipMotorClip()
        {
            const float dur = 1f;                               // 110, 220, 660, 3 and 6 Hz: whole cycles, a seamless loop
            int n = (int)(dur * SR);
            var d = new float[n];
            const float Tau = 2f * Mathf.PI;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float hum = Mathf.Sin(Tau * 110f * t) * 0.5f + Mathf.Sin(Tau * 220f * t) * 0.16f;
                float gear = Mathf.Sin(Tau * 660f * t + 0.6f * Mathf.Sin(Tau * 3f * t)) * 0.05f;
                d[i] = (hum + gear) * (0.9f + 0.1f * Mathf.Sin(Tau * 6f * t)) * 0.32f;
            }
            return Make(d);
        }

        /// PIP's tracks on the ground (loops, pitched with his speed): the links clacking softly round the wheels
        /// (twelve a second, each a little rounded knock, never twice the same) over a low crunch of gravel with
        /// grains cracking in it. The noise runs on past the end and melts into the start: no seam.
        static AudioClip PipTracksClip()
        {
            const float dur = 1f;
            int n = (int)(dur * SR), run = SR / 4;
            var raw = new float[n + run];
            var rng = new System.Random(57);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < raw.Length; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.04f;
                lp2 += (w - lp2) * 0.18f;
                raw[i] = lp * 2.2f + (lp2 - lp) * 0.25f;
            }
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                d[i] = raw[i];
                if (i < run) { float a = i / (float)run * Mathf.PI * 0.5f; d[i] = raw[i] * Mathf.Sin(a) + raw[n + i] * Mathf.Cos(a); }
            }
            const float Tau = 2f * Mathf.PI;
            // the links: a soft knock (a damped low tone and a short wooden click)
            for (int k = 0; k < 12; k++)
            {
                int s0 = (int)(k / 12f * n) + rng.Next(0, SR / 400);
                float amp = 0.22f + (float)rng.NextDouble() * 0.12f, f = 900f + (float)rng.NextDouble() * 500f;
                int len = SR / 25;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)SR;
                    float knock = Mathf.Sin(Tau * 190f * t) * Mathf.Exp(-t * 70f) * 0.7f + Mathf.Sin(Tau * f * t) * Mathf.Exp(-t * 220f) * 0.5f;
                    d[(s0 + i) % n] += knock * amp * Mathf.Min(1f, t / 0.0015f);
                }
            }
            // grains cracking under the tracks: tiny bursts, not clicks
            for (int g = 0; g < 26; g++)
            {
                int s0 = rng.Next(0, n), len = SR / 200;
                float amp = 0.08f + (float)rng.NextDouble() * 0.1f;
                for (int i = 0; i < len; i++)
                {
                    float x = i / (float)len;
                    d[(s0 + i) % n] += ((float)rng.NextDouble() * 2f - 1f) * amp * x * (1f - x) * 4f;
                }
            }
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i] * 0.5f, -1f, 1f);
            return Make(d);
        }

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
