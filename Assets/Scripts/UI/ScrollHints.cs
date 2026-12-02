using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Shows that a list scrolls: when there is more below (or above) than the view shows, a soft shade along that
    /// edge with a bobbing chevron (and "scroll" under the bottom one), and a slim bar along the right edge whose
    /// thumb says where one is in the list. Nothing at all when everything fits. Added to every scroll view.
    public class ScrollHints : MonoBehaviour
    {
        ScrollRect sr;
        RectTransform view, root, thumb;
        CanvasGroup top, bottom, bar;
        Text upArrow, downArrow;
        float upK, downK, barK;
        static Texture2D shade;

        public static void Add(ScrollRect sr) => Add(sr, UI.Orange);

        public static void Add(ScrollRect sr, Color accent)
        {
            if (!sr || sr.GetComponent<ScrollHints>()) return;
            var h = sr.gameObject.AddComponent<ScrollHints>();
            h.sr = sr;
            h.Build(accent);
        }

        static Texture2D Shade()
        {
            if (shade) return shade;
            shade = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 32; y++)
            {
                float k = y / 31f;                                  // 0 at the edge (bottom of the texture), 1 inside
                shade.SetPixel(0, y, new Color(0.02f, 0.02f, 0.025f, 0.85f * (1f - k) * (1f - k)));
            }
            shade.Apply();
            return shade;
        }

        void Build(Color accent)
        {
            view = sr.viewport ? sr.viewport : (RectTransform)sr.transform;
            root = UI.Rect("ScrollHints", view);
            root.Stretch();
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            top = Edge("More above", true, accent, out upArrow);
            bottom = Edge("More below", false, accent, out downArrow);

            // the bar along the right edge: a faint track, the thumb in the accent colour
            var track = UI.Rect("ScrollBar", root);
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = new Vector2(1f, 1f);
            track.pivot = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(-5f, 6f);
            track.offsetMax = new Vector2(-1f, -6f);
            var tImg = track.gameObject.AddComponent<Image>();
            tImg.color = new Color(1f, 1f, 1f, 0.08f);
            tImg.raycastTarget = false;
            bar = track.gameObject.AddComponent<CanvasGroup>();
            bar.blocksRaycasts = false;
            thumb = UI.Rect("Thumb", track);
            thumb.anchorMin = new Vector2(0f, 1f);
            thumb.anchorMax = new Vector2(1f, 1f);
            thumb.pivot = new Vector2(0.5f, 1f);
            var th = thumb.gameObject.AddComponent<Image>();
            th.color = new Color(accent.r, accent.g, accent.b, 0.8f);
            th.raycastTarget = false;
            top.alpha = bottom.alpha = bar.alpha = 0f;
        }

        CanvasGroup Edge(string name, bool atTop, Color accent, out Text arrow)
        {
            var r = UI.Rect(name, root);
            r.anchorMin = new Vector2(0f, atTop ? 1f : 0f);
            r.anchorMax = new Vector2(1f, atTop ? 1f : 0f);
            r.pivot = new Vector2(0.5f, atTop ? 1f : 0f);
            r.sizeDelta = new Vector2(0f, 54f);
            r.anchoredPosition = Vector2.zero;
            var img = r.gameObject.AddComponent<RawImage>();
            img.texture = Shade();
            img.uvRect = atTop ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);   // dark at the edge
            img.raycastTarget = false;
            var g = r.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            g.interactable = false;
            arrow = UI.Label(r, atTop ? "▲" : "▼  " + L.T("défiler", "scroll") + "  ▼", atTop ? 16 : 13, accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            arrow.font = Codex.Mono;
            arrow.rectTransform.anchorMin = new Vector2(0f, atTop ? 1f : 0f);
            arrow.rectTransform.anchorMax = new Vector2(1f, atTop ? 1f : 0f);
            arrow.rectTransform.pivot = new Vector2(0.5f, atTop ? 1f : 0f);
            arrow.rectTransform.sizeDelta = new Vector2(0f, 22f);
            arrow.rectTransform.anchoredPosition = new Vector2(0f, atTop ? -4f : 4f);
            return g;
        }

        void LateUpdate()
        {
            if (!sr || !sr.content || !root) return;
            if (root.GetSiblingIndex() != view.childCount - 1) root.SetAsLastSibling();   // always over the list
            float viewH = view.rect.height, contentH = sr.content.rect.height;
            bool over = contentH > viewH + 4f;
            float pos = over ? sr.verticalNormalizedPosition : 1f;          // 1 = at the top
            float dt = Time.unscaledDeltaTime;
            upK = Mathf.MoveTowards(upK, over && pos < 0.995f ? 1f : 0f, dt * 5f);
            downK = Mathf.MoveTowards(downK, over && pos > 0.005f ? 1f : 0f, dt * 5f);
            barK = Mathf.MoveTowards(barK, over ? 1f : 0f, dt * 5f);
            top.alpha = upK;
            bottom.alpha = downK;
            bar.alpha = barK;
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 2.5f;
            upArrow.rectTransform.anchoredPosition = new Vector2(0f, -4f + bob);
            downArrow.rectTransform.anchoredPosition = new Vector2(0f, 4f - bob);
            if (!over) return;
            float trackH = ((RectTransform)thumb.parent).rect.height;
            float size = Mathf.Max(24f, trackH * viewH / contentH);
            thumb.sizeDelta = new Vector2(0f, size);
            thumb.anchoredPosition = new Vector2(0f, -(1f - Mathf.Clamp01(pos)) * (trackH - size));
        }
    }
}
