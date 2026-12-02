using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The loading screen, while the game builds its world and sculpts its models at launch (GameBootstrap runs the
    /// work in slices and reports here between them): MARS BLOOM over a dark Martian glow, soap bubbles rising slowly
    /// in their rainbow colours, a segmented orange bar with the percentage and the step under way, and a tip or a
    /// line from PIP that changes every few seconds. Everything moves on unscaled time (the game is frozen behind
    /// it); at the end it fades out over the title screen.
    public class LoadingScreen : MonoBehaviour
    {
        public static LoadingScreen I;
        const int Segs = 40;
        const int BubbleCount = 14;

        Canvas canvas;
        CanvasGroup group;
        Camera blackCam;
        Image[] segs;
        Text pct, stepText, tipText;
        RectTransform[] bubbles;
        Vector2[] bubbleSpeed;
        float[] bubblePhase;
        float shown, target, tipTimer;
        int tipIndex;

        static readonly string[] TipsFr =
        {
            "Les bulles bleues portent de l'oxygène, les violettes de l'azote.",
            "La glace bleu-gris, c'est de l'eau. L'eau, ce sont des ergols. Les ergols, c'est la vie.",
            "Une machine ne tourne que branchée au réseau d'ergols.",
            "Le musée paie double le premier exemplaire de chaque trésor.",
            "Ferme le sas avant la nuit : ta combinaison te dira merci.",
            "PIP compte les bulles. Il en est à deux. Il est très fier.",
            "Mémo de l'ONU : merci de patienter pendant le chargement de la planète. La planète, elle, patiente depuis 4 milliards d'années.",
            "Chaque caillou de Mars est sculpté à la main. Enfin, au code. C'est presque pareil.",
            "Le scanner de zone plante un drapeau sur chaque trouvaille : il ne reste qu'à fouiller.",
            "Une tempête approche ? Le vaisseau, sas fermé, est le seul abri sûr.",
        };
        static readonly string[] TipsEn =
        {
            "Blue bubbles carry oxygen, purple ones carry nitrogen.",
            "Blue-grey ice is water. Water is propellant. Propellant is life.",
            "A machine only runs when it's plugged into the propellant network.",
            "The museum pays double for the first of each treasure.",
            "Shut the hatch before nightfall: your suit will thank you.",
            "PIP is counting the bubbles. He's up to two. He's very proud.",
            "UN memo: please wait while the planet loads. The planet itself has been waiting for 4 billion years.",
            "Every pebble on Mars is hand-sculpted. Well, code-sculpted. Close enough.",
            "The area scanner plants a flag on every find: then you just dig.",
            "A storm coming? The lander, hatch shut, is the only safe shelter.",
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

        /// Fills the bar, then fades out and goes away.
        public void Finish()
        {
            Set(1f, L.T("Prêt", "Ready"));
            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime) yield return null;     // the full bar, a moment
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

            // the backdrop: night-dark with a low red glow rising from the bottom, like the horizon at dusk
            var bg = new GameObject("Backdrop").AddComponent<RawImage>();
            bg.transform.SetParent(root, false);
            bg.texture = GlowTexture();
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;

            // the bubbles, behind the text
            var bubbleTex = BubbleTexture();
            bubbles = new RectTransform[BubbleCount];
            bubbleSpeed = new Vector2[BubbleCount];
            bubblePhase = new float[BubbleCount];
            var rnd = new System.Random(11);
            for (int i = 0; i < BubbleCount; i++)
            {
                var b = new GameObject("Bubble").AddComponent<RawImage>();
                b.transform.SetParent(root, false);
                b.texture = bubbleTex;
                b.raycastTarget = false;
                float size = Mathf.Lerp(26f, 120f, Mathf.Pow((float)rnd.NextDouble(), 2f));
                b.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 0.75f, (float)rnd.NextDouble()));
                var r = b.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2((float)rnd.NextDouble(), 0f);
                r.sizeDelta = Vector2.one * size;
                r.anchoredPosition = new Vector2(0f, Mathf.Lerp(-150f, 1150f, (float)rnd.NextDouble()));
                bubbles[i] = r;
                bubbleSpeed[i] = new Vector2(Mathf.Lerp(-6f, 6f, (float)rnd.NextDouble()), Mathf.Lerp(22f, 55f, (float)rnd.NextDouble()) * (1.4f - size / 140f));
                bubblePhase[i] = (float)rnd.NextDouble() * 6.28f;
            }

            var title = UI.Label(root, "MARS BLOOM", 120, UI.Orange, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1400f, 150f));
            var tsh = title.gameObject.GetComponent<Shadow>();
            if (!tsh) tsh = title.gameObject.AddComponent<Shadow>();
            tsh.effectDistance = new Vector2(4f, -4f);
            tsh.effectColor = new Color(0.25f, 0.05f, 0f, 0.8f);
            var sub = UI.Label(root, L.T("Organisation des Nations Ultra-pétillantes  ·  Arcadia Planitia", "Ultra-fizzy Nations  ·  Arcadia Planitia"), 24, UI.Dim, TextAnchor.MiddleCenter, FontStyle.Italic);
            sub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(1400f, 36f));

            // the bar: segments like the suit's gauge, the percentage on its right, the step under it
            var bar = UI.Rect("Segments", root);
            const float segW = 22f, segGap = 5f;
            float barW = Segs * segW + (Segs - 1) * segGap;
            bar.Place(new Vector2(0.5f, 0f), new Vector2(-40f, 190f), new Vector2(barW, 18f));
            segs = new Image[Segs];
            for (int i = 0; i < Segs; i++)
            {
                var s = UI.Panel(bar, "Seg", Color.white);
                s.sprite = null;
                s.raycastTarget = false;
                s.rectTransform.Place(new Vector2(0f, 1f), new Vector2(i * (segW + segGap), 0f), new Vector2(segW, 18f));
                segs[i] = s;
            }
            pct = UI.Label(root, "0 %", 26, UI.Orange, TextAnchor.MiddleLeft, FontStyle.Bold);
            pct.font = Codex.Mono;
            pct.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(barW * 0.5f + 10f, 181f), new Vector2(120f, 36f));
            stepText = UI.Label(root, "", 18, new Color(1f, 0.78f, 0.55f), TextAnchor.MiddleCenter, FontStyle.Bold);
            stepText.font = Codex.Mono;
            stepText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(1400f, 28f));

            tipText = UI.Label(root, "", 21, UI.Text, TextAnchor.MiddleCenter, FontStyle.Italic);
            tipText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1500f, 60f));
            tipIndex = Random.Range(0, TipsFr.Length);
            ShowTip();
            Set(0f, L.T("Préparation de la mission", "Preparing the mission"));
            Animate(0f);
        }

        void ShowTip()
        {
            var tips = L.En ? TipsEn : TipsFr;
            tipText.text = tips[tipIndex % tips.Length];
            tipIndex++;
            tipTimer = 6f;
        }

        void Update() => Animate(Mathf.Min(Time.unscaledDeltaTime, 0.1f));

        void Animate(float dt)
        {
            // the bar catches up smoothly with the real progress
            shown = Mathf.MoveTowards(shown, target, dt * Mathf.Max(0.6f, (target - shown) * 6f));
            int lit = Mathf.RoundToInt(shown * Segs);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < Segs; i++)
                segs[i].color = i < lit ? UI.Orange : i == lit ? new Color(1f, 0.55f, 0.2f, 0.25f + 0.35f * pulse) : new Color(1f, 1f, 1f, 0.08f);
            pct.text = $"{shown * 100f:0} %";

            tipTimer -= dt;
            if (tipTimer <= 0f) ShowTip();

            // the bubbles rise, sway and wrap round
            for (int i = 0; i < bubbles.Length; i++)
            {
                var r = bubbles[i];
                var p = r.anchoredPosition;
                bubblePhase[i] += dt;
                p.y += bubbleSpeed[i].y * dt;
                p.x = Mathf.Sin(bubblePhase[i] * 0.7f) * 18f + bubbleSpeed[i].x * bubblePhase[i] * 0.2f;
                if (p.y > 1250f) { p.y = -150f; bubblePhase[i] = 0f; }
                r.anchoredPosition = p;
                r.localRotation = Quaternion.Euler(0f, 0f, bubblePhase[i] * 8f);
            }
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
