using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The HUD's event card, projected on the visor with the rest of the HUD: a success, a discovery, a night's
    /// sleep... A picture of what it is about (the game's own 3D renders: the flag, the tool, the machine, the find,
    /// redrawn as a flat 1950s cartoon print by RetroPrint) in a frame of the event's colour, the event's tag, a title and a line under it, and a thin bar
    /// counting its time down. It fades in, stays a few seconds, fades out; the next one waits its turn.
    public class HudCard : MonoBehaviour
    {
        static HudCard I;
        struct Card { public string tag, title, sub; public Color color; public Texture pic; }
        readonly Queue<Card> queue = new Queue<Card>();

        CanvasGroup group;
        RectTransform panel, picBox, timer;
        RawImage pic;
        Outline picEdge, panelEdge;
        Text tagText, titleText, subText;
        Image tagBar;
        float age = -1f;
        const float Hold = 4.6f, FadeIn = 0.25f, FadeOut = 0.45f;

        /// Shows a card (queued behind the one on screen; at most five waiting).
        public static void Show(string tag, string title, string sub, Color color, Texture pic = null)
        {
            if (!Game.I) return;
            if (!I) I = new GameObject("HudCard").AddComponent<HudCard>();
            if (I.queue.Count >= 5) return;
            I.queue.Enqueue(new Card { tag = tag, title = title, sub = sub, color = color, pic = pic });
        }

        void Build()
        {
            var canvas = HUD.CreateCanvas("Fanfare", 2);          // (put on the visor by HelmetView, like the HUD)
            canvas.transform.SetParent(transform, false);
            Destroy(canvas.GetComponent<GraphicRaycaster>());
            var bg = UI.Panel(canvas.transform, "Card", new Color(0.03f, 0.03f, 0.045f, 0.84f));
            bg.raycastTarget = false;
            panel = bg.rectTransform;
            panel.Place(new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(660f, 176f));
            panelEdge = bg.gameObject.AddComponent<Outline>();
            panelEdge.effectDistance = new Vector2(1.5f, -1.5f);
            group = bg.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            Codex.Brackets(bg.transform, 18f);

            // the picture, behind scan lines, in its frame
            var box = UI.Panel(bg.transform, "PicBox", new Color(0f, 0f, 0f, 0.55f));
            box.sprite = null;
            box.raycastTarget = false;
            picBox = box.rectTransform;
            picBox.Place(new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(148f, 148f));
            picEdge = box.gameObject.AddComponent<Outline>();
            picEdge.effectDistance = new Vector2(2f, -2f);
            pic = UI.Rect("Pic", picBox).gameObject.AddComponent<RawImage>();
            pic.raycastTarget = false;
            pic.rectTransform.Stretch(4f, 4f, 4f, 4f);
            // (no scan lines: the picture is a printed 1950s cartoon card, RetroPrint)

            // the words
            tagBar = UI.Panel(bg.transform, "TagBar", Color.white);
            tagBar.sprite = null;
            tagBar.raycastTarget = false;
            tagText = UI.Label(bg.transform, "", 14, Color.white, TextAnchor.UpperLeft, FontStyle.Bold, false);
            tagText.font = Codex.Mono;
            titleText = UI.Label(bg.transform, "", 30, UI.Text, TextAnchor.UpperLeft, FontStyle.Bold);
            subText = UI.Label(bg.transform, "", 17, new Color(1f, 1f, 1f, 0.82f), TextAnchor.UpperLeft);
            var tb = UI.Panel(bg.transform, "Timer", Color.white);
            tb.sprite = null;
            tb.raycastTarget = false;
            timer = tb.rectTransform;
        }

        static Texture2D scanTex;
        static Texture2D ScanTexture()
        {
            if (scanTex) return scanTex;
            scanTex = new Texture2D(1, 3, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            scanTex.SetPixels(new[] { new Color(0f, 0f, 0f, 0.28f), Color.clear, Color.clear });
            scanTex.Apply();
            return scanTex;
        }

        void Load(Card c)
        {
            if (!panel) Build();
            bool hasPic = c.pic;
            picBox.gameObject.SetActive(hasPic);
            pic.texture = RetroPrint.Of(c.pic);
            float x = hasPic ? 180f : 26f, w = 660f - x - 22f;
            var edge = new Color(c.color.r, c.color.g, c.color.b, 0.8f);
            picEdge.effectColor = edge;
            panelEdge.effectColor = new Color(c.color.r, c.color.g, c.color.b, 0.45f);
            tagBar.color = c.color;
            tagBar.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, -22f), new Vector2(4f, 16f));
            tagText.text = c.tag.ToUpperInvariant();
            tagText.color = c.color;
            tagText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x + 12f, -20f), new Vector2(w - 12f, 20f));
            titleText.text = c.title;
            titleText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, -46f), new Vector2(w, 40f));
            subText.text = UI.NoKeys(c.sub ?? "");
            subText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(x, -90f), new Vector2(w, 64f));
            timer.GetComponent<Image>().color = new Color(c.color.r, c.color.g, c.color.b, 0.7f);
            timer.Place(new Vector2(0f, 0f), new Vector2(x, 12f), new Vector2(w, 3f));
            age = 0f;
            Sfx.Play(Sfx.Beep, 0.25f, 0.05f);
        }

        void Update()
        {
            if (UI.Cinematic || UI.Title) { if (group) group.alpha = 0f; return; }       // waits for the play to resume
            if (age < 0f)
            {
                if (queue.Count == 0) return;
                Load(queue.Dequeue());
            }
            age += Time.unscaledDeltaTime;
            float total = FadeIn + Hold + FadeOut;
            float a = age < FadeIn ? age / FadeIn : age > FadeIn + Hold ? 1f - (age - FadeIn - Hold) / FadeOut : 1f;
            group.alpha = Mathf.Clamp01(a) * (UI.MenuOpen ? 0f : 1f);
            float pop = age < FadeIn ? Mathf.Lerp(1.05f, 1f, age / FadeIn) : 1f;
            panel.localScale = new Vector3(pop, pop, 1f);
            float w = ((RectTransform)timer.parent).rect.width - timer.anchoredPosition.x - 22f;
            timer.sizeDelta = new Vector2(Mathf.Max(0f, w * (1f - Mathf.Clamp01((age - FadeIn) / Hold))), 3f);
            if (age >= total) age = -1f;
        }

        // ------------------------------------------------------------------ the pictures

        /// The picture for a completed mission step (null when it has none).
        public static Texture StepPic(int index)
        {
            switch (index)
            {
                case 0: return Thumbs.FlagPlanted(Suits.Worn) ?? Thumbs.ForSlot(ToolBelt.FlagTool);
                case 1: return Thumbs.ForSlot(ToolBelt.Mining);
                case 2: return Thumbs.Machine(GameDB.Item("fuel_tank"));
                case 3: case 4: return Thumbs.Machine(GameDB.Item("steam"));
                case Objectives.BubbleStep: return Thumbs.ForSlot(ToolBelt.BubbleToy);
                case Objectives.BubbleStep + 1: return Thumbs.ForSlot(ToolBelt.ScanTool);
                case 9: return Thumbs.Machine(GameDB.Item("algae"));
                default: { var a = Achievements.ForStep(index); return a != null ? Thumbs.Achievement(a.id) : null; }
            }
        }
    }
}
