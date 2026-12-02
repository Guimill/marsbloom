using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The loading screen, while the game builds its world and sculpts its models at launch (GameBootstrap runs the
    /// work in short slices, the heavy maths on the processor's other cores, and reports here between them):
    /// MARS BLOOM over a dark Martian glow with soap bubbles drifting up across it (in front of the title), the suit's
    /// own gauge recharging (the same segments, the same cyan sweep), and PIP's radio console where his messages
    /// scroll by, typed one letter at a time. Everything moves on unscaled time (the game is frozen behind it); at
    /// the end it fades out over the title screen.
    public class LoadingScreen : MonoBehaviour
    {
        public static LoadingScreen I;
        const int Segs = 20;                  // as the suit's gauge
        const int BubbleCount = 16;
        const int FeedLines = 5;

        Canvas canvas;
        CanvasGroup group;
        Camera blackCam;
        Image[] segs;
        Text pct, status, stepText;
        RectTransform[] bubbles;
        Vector2[] bubbleSpeed;
        float[] bubblePhase, bubbleX;
        float shown, target;

        // PIP's console
        Text[] feed;
        readonly List<string> lines = new List<string>();
        string typing = "";
        float typed, nextLine;
        int jokeIndex;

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
            BuildGauge(root);
            BuildConsole(root);

            jokeIndex = Random.Range(0, JokesFr.Length);
            NextLine();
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
            var rnd = new System.Random(11);
            for (int i = 0; i < BubbleCount; i++)
            {
                var b = new GameObject("Bubble").AddComponent<RawImage>();
                b.transform.SetParent(root, false);
                b.texture = bubbleTex;
                b.raycastTarget = false;
                float size = Mathf.Lerp(26f, 130f, Mathf.Pow((float)rnd.NextDouble(), 2f));
                b.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 0.85f, (float)rnd.NextDouble()));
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

        /// PIP's radio console (as in the game): a cyan header, a dark teal body where his lines scroll up.
        void BuildConsole(Transform root)
        {
            var box = UI.Panel(root, "PipConsole", new Color(0.03f, 0.2f, 0.24f, 0.82f));
            box.sprite = null;
            box.raycastTarget = false;
            box.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(940f, 150f));
            var header = UI.Panel(box.transform, "Header", new Color(0.36f, 0.82f, 0.9f, 0.95f));
            header.sprite = null;
            header.rectTransform.Place(new Vector2(0f, 1f), Vector2.zero, new Vector2(940f, 22f));
            var ht = UI.Label(header.transform, L.T(" PIP-01 ─ LIAISON RADIO ─ CANAL 07 ─ PENDANT LE CHARGEMENT", " PIP-01 ─ RADIO LINK ─ CHANNEL 07 ─ WHILE LOADING"), 13, new Color(0.03f, 0.15f, 0.18f), TextAnchor.MiddleLeft, FontStyle.Bold);
            ht.font = Codex.Mono;
            ht.rectTransform.Stretch(6f, 0f, 6f, 0f);
            feed = new Text[FeedLines];
            for (int i = 0; i < FeedLines; i++)
            {
                var l = UI.Label(box.transform, "", 15, new Color(0.62f, 1f, 0.78f), TextAnchor.UpperLeft);
                l.font = Codex.Mono;
                l.horizontalOverflow = HorizontalWrapMode.Overflow;
                l.rectTransform.Place(new Vector2(0f, 1f), new Vector2(12f, -28f - i * 24f), new Vector2(916f, 22f));
                feed[i] = l;
            }
        }

        // ------------------------------------------------------------------ animation

        void NextLine()
        {
            var jokes = L.En ? JokesEn : JokesFr;
            if (typing.Length > 0) lines.Add(typing);
            while (lines.Count > FeedLines - 1) lines.RemoveAt(0);
            typing = "PIP> " + jokes[jokeIndex % jokes.Length];
            jokeIndex++;
            typed = 0f;
            nextLine = 3.6f;
        }

        void Update() => Animate(Mathf.Min(Time.unscaledDeltaTime, 0.1f));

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

            // PIP types his line, then the next one pushes it up
            typed += dt * 42f;
            nextLine -= dt;
            if (nextLine <= 0f && typed >= typing.Length) NextLine();
            for (int i = 0; i < FeedLines; i++)
            {
                if (i < lines.Count)
                {
                    feed[i].text = lines[i];
                    feed[i].color = new Color(0.62f, 1f, 0.78f, 0.35f + 0.5f * (i + 1f) / FeedLines);
                }
                else if (i == lines.Count)
                {
                    int n = Mathf.Min(typing.Length, Mathf.FloorToInt(typed));
                    bool caret = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.45f;
                    feed[i].text = typing.Substring(0, n) + (caret ? "█" : " ");
                    feed[i].color = new Color(0.75f, 1f, 0.85f, 1f);
                }
                else feed[i].text = "";
            }

            // the bubbles rise, sway and wrap round
            for (int i = 0; i < bubbles.Length; i++)
            {
                var r = bubbles[i];
                var p = r.anchoredPosition;
                bubblePhase[i] += dt;
                bubbleX[i] += bubbleSpeed[i].x * dt * 0.3f;
                p.y += bubbleSpeed[i].y * dt;
                p.x = Mathf.Sin(bubblePhase[i] * 0.7f) * 22f + bubbleX[i];
                if (p.y > 1250f) { p.y = -150f; bubbleX[i] = 0f; }
                r.anchoredPosition = p;
                r.localRotation = Quaternion.Euler(0f, 0f, bubblePhase[i] * 8f);
            }
        }

        // ------------------------------------------------------------------ textures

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
