using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The loading screen, while the game builds its world and sculpts its models at launch (GameBootstrap runs the
    /// work in short slices, the heavy maths on the processor's other cores, and reports here between them):
    /// MARS BLOOM over a dark Martian glow with soap bubbles drifting up across it (in front of the title), the suit's
    /// own gauge recharging (the same segments, the same cyan sweep), and under it one line at a time, one of PIP's
    /// silly remarks, cross-fading to the next every few seconds. Everything moves on unscaled time (the game is frozen
    /// behind it); at the end it fades out over the title screen.
    /// The bubbles can be burst with a click while it loads: a soft pop, a ring of droplets, and PIP keeps count
    /// (a new bubble rises from below a moment later).
    public class LoadingScreen : MonoBehaviour
    {
        public static LoadingScreen I;
        const int Segs = 20;                  // as the suit's gauge
        const int BubbleCount = 16;

        Canvas canvas;
        CanvasGroup group;
        Camera blackCam;
        Image[] segs;
        Text pct, status, stepText;
        RectTransform[] bubbles;
        Vector2[] bubbleSpeed;
        float[] bubblePhase, bubbleX;
        float shown, target;

        // bursting them: each bubble's pop (-1 intact, else seconds since it burst), its alpha, the droplets, the sound
        float[] popAge, bubbleAlpha;
        RawImage[] bubbleImg;
        const int DropCount = 64;
        RectTransform[] drops;
        Image[] dropImg;
        Vector2[] dropVel;
        float[] dropLife;
        int nextDrop, pops;
        AudioSource popSrc;
        AudioListener listener;
        AudioClip popClip;

        // PIP's remarks, one line at a time
        Text jokeText;
        float jokeTimer, jokeFade;
        int jokeIndex;
        const float JokeTime = 5.5f, FadeTime = 0.45f;

        static readonly string[] JokesFr =
        {
            "Calibrage des bulles… 3 bulles calibrées. La 4ᵉ refuse de coopérer.",
            "Gonflage de l'atmosphère. Merci de ne pas respirer pendant l'opération. Enfin si, respirez.",
            "Je compte les grains de sable. 1… 2… J'ai perdu le fil. 1…",
            "Chargement des rochers. Ils sont lourds. C'est pour ça que c'est long.",
            "Je repeins Mars en rouge. Deuxième couche. La première était trop rouge.",
            "Recherche d'eau en cours… J'ai trouvé un verre. Vide. Je continue.",
            "Mise à jour de ma personnalité : +12 % de charme. Échec : j'étais déjà au maximum.",
            "Le vaisseau demande s'il peut atterrir. Je lui ai dit d'attendre la fin de la barre.",
            "Installation des cratères. Certains sont profonds. Ne regardez pas dedans. Bon, un peu.",
            "Je range les cailloux par taille. Bernard est le plus petit. Il le vit mal.",
            "Test des freins du rover… Le rover n'a pas de freins. Je note.",
            "Synchronisation avec l'ONU… L'ONU est en pause café. J'attends avec élégance.",
            "Chauffage de la combinaison. Réglage choisi : « tiède mais digne ».",
            "Vérification : Mars est bien ronde. Ouf.",
            "Dépliage des panneaux solaires… dans le bon sens, cette fois.",
            "Chargement de mes blagues. Celle-ci n'est pas encore chargée.",
            "Un astronaute m'a demandé combien de temps ça dure. J'ai répondu « oui ».",
            "Polissage des bulles. Une bulle mal polie, c'est une bulle impolie.",
            "Je souffle sur la poussière. Elle revient. On a une relation compliquée.",
            "Les fossiles sont en place. Ils n'ont pas bougé depuis 3 milliards d'années. Des pros.",
            "Allumage du soleil… Ah non, celui-là s'allume tout seul. Parfait.",
            "Gravité martienne réglée à 38 %. Je garde le reste pour plus tard.",
            "Lavage du vaisseau. Il était propre. Je l'ai sali pour pouvoir le laver.",
            "Comptage des commandants disponibles : un. C'est toi. Aucune pression.",
            "Préparation du café… Erreur : aucune tasse sur Mars. Panique contrôlée.",
            "Je m'entraîne à faire « bip ». Bip. Bip ? Bip. Parfait.",
            "La barre de chargement, c'est moi qui la pousse. Elle est lourde.",
            "Je donne un nom à chaque bulle. Bulle. Bulle 2. Bulle le retour.",
            "Ajustement de l'horizon : il était penché. Ou c'était moi.",
            "Le conservateur du musée demande si c'est bientôt fini. Je lui ai envoyé une barre.",
        };
        static readonly string[] JokesEn =
        {
            "Calibrating bubbles… 3 bubbles calibrated. The 4th refuses to cooperate.",
            "Inflating the atmosphere. Please don't breathe during the operation. Actually, do breathe.",
            "Counting grains of sand. 1… 2… Lost count. 1…",
            "Loading the rocks. They're heavy. That's why it takes a while.",
            "Repainting Mars red. Second coat. The first one was too red.",
            "Searching for water… Found a glass. Empty. Still looking.",
            "Personality update: +12 % charm. Failed: already at maximum.",
            "The lander asks if it can land now. I told it to wait for the bar.",
            "Installing craters. Some are deep. Don't look inside. Fine, a little.",
            "Sorting pebbles by size. Bernard is the smallest. He's taking it badly.",
            "Testing the rover's brakes… The rover has no brakes. Noted.",
            "Syncing with the UN… The UN is on a coffee break. Waiting elegantly.",
            "Warming up the suit. Setting chosen: \"lukewarm but dignified\".",
            "Checking: Mars is indeed round. Phew.",
            "Unfolding the solar panels… the right way round, this time.",
            "Loading my jokes. This one isn't loaded yet.",
            "An astronaut asked me how long this takes. I said \"yes\".",
            "Polishing bubbles. An unpolished bubble is an impolite bubble.",
            "Blowing the dust away. It comes back. We have a complicated relationship.",
            "The fossils are in place. They haven't moved in 3 billion years. True pros.",
            "Switching on the sun… Oh no, that one switches itself on. Perfect.",
            "Martian gravity set to 38 %. Saving the rest for later.",
            "Washing the lander. It was clean. I got it dirty so I could wash it.",
            "Counting available commanders: one. It's you. No pressure.",
            "Making coffee… Error: no mugs on Mars. Controlled panic.",
            "Practising my \"beep\". Beep. Beep? Beep. Perfect.",
            "I'm pushing the loading bar myself. It's heavy.",
            "Naming every bubble. Bubble. Bubble 2. Bubble Returns.",
            "Adjusting the horizon: it was tilted. Or I was.",
            "The museum curator asks if it's nearly done. I sent him a progress bar.",
        };

        /// The game camera is about to get its own listener: only one may hear at a time.
        public void DropListener()
        {
            if (listener) DestroyImmediate(listener);
            listener = null;
        }

        public static LoadingScreen Show()
        {
            if (I) return I;
            var go = new GameObject("LoadingScreen");
            I = go.AddComponent<LoadingScreen>();
            I.Build();
            return I;
        }

        /// Progress (0..1) and the step under way.
        public void Set(float progress, string step)
        {
            target = Mathf.Max(target, Mathf.Clamp01(progress));
            if (step != null) stepText.text = step.ToUpperInvariant() + "…";
        }

        /// Fills the gauge, then fades out and goes away.
        public void Finish()
        {
            Set(1f, L.T("Prêt", "Ready"));
            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) yield return null;     // the full gauge, a moment
            if (blackCam) Destroy(blackCam.gameObject);
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.6f;
                yield return null;
            }
            I = null;
            Destroy(canvas.gameObject);
            Destroy(gameObject);
        }

        // ------------------------------------------------------------------ building

        void Build()
        {
            // a camera that only clears to black (nothing else renders yet), under the game's own
            blackCam = new GameObject("LoadingCamera").AddComponent<Camera>();
            blackCam.transform.SetParent(transform, false);
            blackCam.clearFlags = CameraClearFlags.SolidColor;
            blackCam.backgroundColor = Color.black;
            blackCam.cullingMask = 0;
            blackCam.depth = -100f;
            listener = blackCam.gameObject.AddComponent<AudioListener>();     // (the game camera has none yet: DropListener before it gets one)
            popSrc = gameObject.AddComponent<AudioSource>();
            popSrc.playOnAwake = false;
            popSrc.spatialBlend = 0f;
            popClip = PopClip();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            canvas = HUD.CreateCanvas("LoadingCanvas", 1000);
            group = canvas.gameObject.AddComponent<CanvasGroup>();
            var root = canvas.transform;

            var bg = new GameObject("Backdrop").AddComponent<RawImage>();
            bg.transform.SetParent(root, false);
            bg.texture = GlowTexture();
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;

            var title = UI.Label(root, "MARS BLOOM", 120, UI.Orange, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1400f, 150f));
            var tsh = title.gameObject.GetComponent<Shadow>();
            if (!tsh) tsh = title.gameObject.AddComponent<Shadow>();
            tsh.effectDistance = new Vector2(4f, -4f);
            tsh.effectColor = new Color(0.25f, 0.05f, 0f, 0.8f);
            var sub = UI.Label(root, L.T("Organisation des Nations Ultra-pétillantes  ·  Arcadia Planitia", "Ultra-fizzy Nations  ·  Arcadia Planitia"), 24, UI.Dim, TextAnchor.MiddleCenter, FontStyle.Italic);
            sub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(1400f, 36f));

            BuildBubbles(root);          // after the title: they drift across it, in front
            BuildDrops(root);
            BuildGauge(root);
            jokeText = UI.Label(root, "", 22, UI.Text, TextAnchor.MiddleCenter, FontStyle.Italic);
            jokeText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1500f, 64f));

            jokeIndex = Random.Range(0, JokesFr.Length);
            NextJoke();
            Set(0f, L.T("Préparation de la mission", "Preparing the mission"));
            Animate(0f);
        }

        void BuildBubbles(Transform root)
        {
            var bubbleTex = BubbleTexture();
            bubbles = new RectTransform[BubbleCount];
            bubbleSpeed = new Vector2[BubbleCount];
            bubblePhase = new float[BubbleCount];
            bubbleX = new float[BubbleCount];
            popAge = new float[BubbleCount];
            bubbleAlpha = new float[BubbleCount];
            bubbleImg = new RawImage[BubbleCount];
            var rnd = new System.Random(11);
            for (int i = 0; i < BubbleCount; i++)
            {
                var b = new GameObject("Bubble").AddComponent<RawImage>();
                b.transform.SetParent(root, false);
                b.texture = bubbleTex;
                b.raycastTarget = false;
                float size = Mathf.Lerp(26f, 130f, Mathf.Pow((float)rnd.NextDouble(), 2f));
                bubbleAlpha[i] = Mathf.Lerp(0.45f, 0.85f, (float)rnd.NextDouble());
                b.color = new Color(1f, 1f, 1f, bubbleAlpha[i]);
                bubbleImg[i] = b;
                popAge[i] = -1f;
                var r = b.rectTransform;
                // a few start right under the title, so some always cross it
                float ax = i < 4 ? Mathf.Lerp(0.3f, 0.7f, (float)rnd.NextDouble()) : (float)rnd.NextDouble();
                r.anchorMin = r.anchorMax = new Vector2(ax, 0f);
                r.sizeDelta = Vector2.one * size;
                r.anchoredPosition = new Vector2(0f, Mathf.Lerp(-150f, 1150f, (float)rnd.NextDouble()));
                bubbles[i] = r;
                bubbleSpeed[i] = new Vector2(Mathf.Lerp(-8f, 8f, (float)rnd.NextDouble()), Mathf.Lerp(26f, 60f, (float)rnd.NextDouble()) * (1.4f - size / 150f));
                bubblePhase[i] = (float)rnd.NextDouble() * 6.28f;
                bubbleX[i] = 0f;
            }
        }

        /// The droplets a burst bubble throws out (a pool, reused round and round).
        void BuildDrops(Transform root)
        {
            var dot = DotTexture();
            drops = new RectTransform[DropCount];
            dropImg = new Image[DropCount];
            dropVel = new Vector2[DropCount];
            dropLife = new float[DropCount];
            var sprite = Sprite.Create(dot, new Rect(0f, 0f, dot.width, dot.height), new Vector2(0.5f, 0.5f));
            for (int i = 0; i < DropCount; i++)
            {
                var im = new GameObject("Drop").AddComponent<Image>();
                im.transform.SetParent(root, false);
                im.sprite = sprite;
                im.raycastTarget = false;
                im.enabled = false;
                drops[i] = im.rectTransform;
                dropImg[i] = im;
            }
        }

        /// The suit's ergols gauge, as on the HUD: dark panel with an amber outline and corner brackets, a mono heading,
        /// the big percentage, the status in cyan, 20 tall segments with the cyan recharge sweep, and the step under way.
        void BuildGauge(Transform root)
        {
            var panel = UI.Panel(root, "Gauge", new Color(0.05f, 0.05f, 0.06f, 0.78f));
            panel.sprite = null;
            panel.raycastTarget = false;
            panel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(404f, 116f));
            panel.rectTransform.localScale = Vector3.one * 1.35f;
            var edge = panel.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(1f, 0.55f, 0.2f, 0.35f);
            edge.effectDistance = new Vector2(1f, -1f);
            Codex.Brackets(panel.transform, 16f);
            var t = panel.transform;
            var head = UI.Label(t, L.T("CHARGEMENT · MARS BLOOM", "LOADING · MARS BLOOM"), 13, new Color(1f, 0.7f, 0.4f), TextAnchor.UpperLeft, FontStyle.Bold);
            head.font = Codex.Mono;
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(230f, 18f));
            status = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperRight, FontStyle.Bold);
            status.font = Codex.Mono;
            status.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, -8f), new Vector2(160f, 18f));
            pct = UI.Label(t, "0%", 40, UI.Orange, TextAnchor.UpperLeft, FontStyle.Bold);
            pct.rectTransform.Place(new Vector2(0f, 1f), new Vector2(12f, -26f), new Vector2(110f, 50f));
            var unit = UI.Label(t, L.T("MISSION", "MISSION"), 12, Codex.Faint, TextAnchor.UpperLeft, FontStyle.Bold);
            unit.font = Codex.Mono;
            unit.rectTransform.Place(new Vector2(0f, 1f), new Vector2(15f, -74f), new Vector2(110f, 16f));
            var bar = UI.Rect("Segments", t);
            bar.Place(new Vector2(0f, 1f), new Vector2(128f, -32f), new Vector2(262f, 34f));
            segs = new Image[Segs];
            for (int i = 0; i < Segs; i++)
            {
                var s = UI.Panel(bar, "Seg", Color.white);
                s.sprite = null;
                s.raycastTarget = false;
                s.rectTransform.Place(new Vector2(0f, 1f), new Vector2(i * 13.1f, 0f), new Vector2(10f, 34f));
                segs[i] = s;
            }
            for (int k = 0; k <= 4; k++)       // ticks under the bar: 0, 25, 50, 75, 100 %
            {
                var tick = UI.Panel(t, "Tick", new Color(1f, 1f, 1f, 0.35f));
                tick.sprite = null;
                tick.rectTransform.Place(new Vector2(0f, 1f), new Vector2(128f + k * (Segs * 13.1f - 3.1f) / 4f, -70f), new Vector2(2f, 6f));
            }
            stepText = UI.Label(t, "", 12, UI.Text, TextAnchor.UpperLeft);
            stepText.font = Codex.Mono;
            stepText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(128f, -82f), new Vector2(270f, 30f));
        }

        // ------------------------------------------------------------------ animation

        void NextJoke()
        {
            var jokes = L.En ? JokesEn : JokesFr;
            jokeText.text = jokes[jokeIndex % jokes.Length];
            jokeIndex++;
            jokeTimer = JokeTime;
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (Input.GetMouseButtonDown(0) && group.alpha > 0.5f) TryPop(Input.mousePosition);
            Animate(dt);
        }

        // ------------------------------------------------------------------ bursting the bubbles

        static readonly string[] PopLinesFr =
        {
            "Hé ! Celle-là, je venais de la polir.",
            "Cinq bulles éclatées. Je tiens le compte. Pour l'ONU. Pour la science.",
            "Quinze ! Tu sais qu'il en faut pour l'atmosphère, de ces bulles ?",
            "Trente bulles. Le chargement avance moins vite que toi.",
            "Cinquante. Je n'ai plus de noms pour elles. Bulle 51, tu es prévenue.",
        };
        static readonly string[] PopLinesEn =
        {
            "Hey! I'd just polished that one.",
            "Five bubbles burst. I'm keeping count. For the UN. For science.",
            "Fifteen! You know we need those bubbles for the atmosphere?",
            "Thirty bubbles. The loading is slower than you.",
            "Fifty. I've run out of names for them. Bubble 51, you've been warned.",
        };
        static readonly int[] PopMilestones = { 1, 5, 15, 30, 50 };

        void TryPop(Vector2 mouse)
        {
            // the topmost first (drawn last)
            for (int i = bubbles.Length - 1; i >= 0; i--)
            {
                if (popAge[i] >= 0f) continue;
                var r = bubbles[i];
                float radius = r.rect.width * 0.5f * r.lossyScale.x;
                if (((Vector2)r.position - mouse).sqrMagnitude > radius * radius) continue;
                Pop(i);
                return;
            }
        }

        void Pop(int i)
        {
            popAge[i] = 0f;
            var r = bubbles[i];
            float size = r.rect.width;
            // the droplets: a ring flung outwards, tinted like the film
            int n = Mathf.Clamp(Mathf.RoundToInt(size / 9f), 6, 14);
            float spin = Random.value * 6.28f;
            for (int k = 0; k < n; k++)
            {
                int d = nextDrop;
                nextDrop = (nextDrop + 1) % DropCount;
                float a = spin + k * 6.283f / n + Random.Range(-0.15f, 0.15f);
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                drops[d].SetParent(r.parent, false);
                drops[d].anchorMin = drops[d].anchorMax = r.anchorMin;
                drops[d].anchoredPosition = r.anchoredPosition + dir * size * 0.42f;
                float s = Random.Range(5f, 10f) * Mathf.Lerp(0.8f, 1.4f, size / 130f);
                drops[d].sizeDelta = new Vector2(s, s);
                dropVel[d] = dir * Random.Range(110f, 220f) * Mathf.Lerp(0.8f, 1.3f, size / 130f) + Vector2.up * 30f;
                dropLife[d] = Random.Range(0.35f, 0.6f);
                dropImg[d].color = Color.Lerp(Color.HSVToRGB(Mathf.Repeat(a / 6.283f, 1f), 0.35f, 1f), Color.white, 0.4f);
                dropImg[d].enabled = true;
                drops[d].SetAsLastSibling();
            }
            // the pop: higher for the small ones
            if (popSrc && popClip)
            {
                popSrc.pitch = Mathf.Lerp(1.5f, 0.8f, Mathf.InverseLerp(26f, 130f, size)) * Random.Range(0.94f, 1.06f);
                popSrc.PlayOneShot(popClip, 0.7f);
            }
            pops++;
            int m = System.Array.IndexOf(PopMilestones, pops);
            if (m >= 0)
            {
                var lines = L.En ? PopLinesEn : PopLinesFr;
                jokeText.text = lines[m];
                jokeTimer = JokeTime;
            }
        }

        void Animate(float dt)
        {
            // the gauge catches up smoothly with the real progress; the cyan sweep runs over what is still empty
            shown = Mathf.MoveTowards(shown, target, dt * Mathf.Max(0.5f, (target - shown) * 5f));
            int lit = Mathf.CeilToInt(shown * Segs - 0.001f);
            int sweep = Mathf.FloorToInt(Time.unscaledTime * 14f) % Segs;
            Color amber = new Color(1f, 0.62f, 0.22f), cyan = new Color(0.4f, 0.95f, 1f);
            for (int i = 0; i < Segs; i++)
                segs[i].color = i < lit ? amber : lit < Segs && i == lit + (sweep % Mathf.Max(1, Segs - lit)) ? cyan : new Color(1f, 1f, 1f, 0.07f);
            pct.text = $"{Mathf.RoundToInt(shown * 100f)}%";
            status.text = shown >= 0.999f ? UI.Col(L.T("PRÊT", "READY"), cyan) : UI.Col(L.T("CHARGEMENT  ▲", "LOADING  ▲"), cyan);

            // PIP's remark: shown a few seconds, then it fades out and the next one fades in
            jokeTimer -= dt;
            if (jokeTimer <= 0f) NextJoke();
            jokeFade = Mathf.Min(Mathf.Clamp01((JokeTime - jokeTimer) / FadeTime), Mathf.Clamp01(jokeTimer / FadeTime));
            var jc = UI.Text;
            jc.a *= jokeFade;
            jokeText.color = jc;

            // the bubbles rise, sway and wrap round
            for (int i = 0; i < bubbles.Length; i++)
            {
                var r = bubbles[i];
                var p = r.anchoredPosition;
                if (popAge[i] >= 0f)
                {
                    // burst: it swells a little and vanishes in a tenth of a second, then a new one rises from below
                    popAge[i] += dt;
                    float k = Mathf.Clamp01(popAge[i] / 0.1f);
                    r.localScale = Vector3.one * (1f + 0.3f * k);
                    bubbleImg[i].color = new Color(1f, 1f, 1f, bubbleAlpha[i] * (1f - k));
                    if (popAge[i] < 1.2f) continue;
                    popAge[i] = -1f;
                    r.localScale = Vector3.one;
                    bubbleImg[i].color = new Color(1f, 1f, 1f, bubbleAlpha[i]);
                    p.y = -150f;
                    bubbleX[i] = 0f;
                }
                bubblePhase[i] += dt;
                bubbleX[i] += bubbleSpeed[i].x * dt * 0.3f;
                p.y += bubbleSpeed[i].y * dt;
                p.x = Mathf.Sin(bubblePhase[i] * 0.7f) * 22f + bubbleX[i];
                if (p.y > 1250f) { p.y = -150f; bubbleX[i] = 0f; }
                r.anchoredPosition = p;
                r.localRotation = Quaternion.Euler(0f, 0f, bubblePhase[i] * 8f);
            }
            AnimateDrops(dt);
        }

        void AnimateDrops(float dt)
        {
            for (int d = 0; d < DropCount; d++)
            {
                if (!dropImg[d].enabled) continue;
                dropLife[d] -= dt;
                if (dropLife[d] <= 0f) { dropImg[d].enabled = false; continue; }
                dropVel[d] *= Mathf.Exp(-3.5f * dt);
                dropVel[d] += Vector2.down * 260f * dt;
                drops[d].anchoredPosition += dropVel[d] * dt;
                var c = dropImg[d].color;
                c.a = Mathf.Clamp01(dropLife[d] / 0.25f) * 0.9f;
                dropImg[d].color = c;
                drops[d].localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(dropLife[d] / 0.3f));
            }
        }

        // ------------------------------------------------------------------ textures

        /// A soft round droplet.
        static Texture2D DotTexture()
        {
            const int N = 16;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - r) * 3f));
                }
            tex.SetPixels(px);
            tex.Apply(false);
            return tex;
        }

        /// The pop of a soap bubble: a very short bright click of noise over a quick rising chirp.
        static AudioClip PopClip()
        {
            const int SR = 44100;
            int n = (int)(0.07f * SR);
            var data = new float[n];
            var rng = new System.Random(5);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float f = Mathf.Lerp(700f, 2300f, t / 0.07f);
                phase += f / SR * 6.2832f;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.55f;
                float click = lp * Mathf.Exp(-t * 260f);
                float chirp = Mathf.Sin(phase) * Mathf.Exp(-t * 70f) * Mathf.Clamp01(t * 2000f);
                data[i] = (click * 0.6f + chirp * 0.35f) * 0.8f;
            }
            var clip = AudioClip.Create("BubblePop", n, 1, SR, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// Dark night sky with a warm red glow low down (vertical gradient plus a soft vignette).
        static Texture2D GlowTexture()
        {
            const int W = 64, H = 64;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[W * H];
            var top = new Color(0.015f, 0.012f, 0.02f);
            var low = new Color(0.32f, 0.09f, 0.035f);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float v = y / (H - 1f), u = x / (W - 1f) - 0.5f;
                    float glow = Mathf.Pow(1f - v, 2.4f) * (1f - 0.9f * u * u);
                    px[y * W + x] = Color.Lerp(top, low, glow);
                }
            tex.SetPixels(px);
            tex.Apply(false);
            return tex;
        }

        /// A soap bubble: a thin bright rim whose colour drifts round it (the film's interference), a faint inside,
        /// a crescent of light and a glint.
        static Texture2D BubbleTexture()
        {
            const int N = 128;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    var film = Color.HSVToRGB(Mathf.Repeat(ang / 6.283f + r * 0.35f, 1f), 0.45f, 1f);
                    float rim = Mathf.Exp(-Mathf.Pow((r - 0.9f) / 0.05f, 2f));
                    float inside = r < 0.92f ? 0.06f + 0.1f * r * r : 0f;
                    float crescent = 0f;
                    if (ang > 1.9f && ang < 2.9f) crescent = Mathf.Exp(-Mathf.Pow((r - 0.72f) / 0.05f, 2f)) * Mathf.Sin((ang - 1.9f) / 1f * Mathf.PI);
                    float glint = Mathf.Exp(-((dx + 0.42f) * (dx + 0.42f) + (dy - 0.3f) * (dy - 0.3f)) / 0.004f);
                    float a = Mathf.Clamp01(rim * 0.9f + inside + crescent * 0.8f + glint);
                    var c = Color.Lerp(film, Color.white, Mathf.Clamp01(crescent + glint));
                    c.a = a;
                    px[y * N + x] = c;
                }
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }
    }
}
