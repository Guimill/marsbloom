using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Keeps a text inside its box: when it doesn't fit (too many lines, or too wide), the font shrinks step by step
    /// (down to 55 % of its size), rich-text <size=N> parts included. Texts whose height is driven by a layout
    /// (they grow with their content) are left alone. Added to every label by UI.Label.
    [RequireComponent(typeof(Text))]
    public class FitText : MonoBehaviour
    {
        static readonly TextGenerator gen = new TextGenerator();
        static readonly Regex SizeTag = new Regex(@"<size=(\d+)>");

        Text t;
        RectTransform rt;
        int baseSize, applied;
        string source, shown;
        Vector2 lastBox;

        void Awake()
        {
            t = GetComponent<Text>();
            rt = (RectTransform)transform;
        }

        void LateUpdate()
        {
            // the text or the size were changed from outside: that becomes the reference again
            bool external = t.text != shown || t.fontSize != applied;
            if (!external && rt.rect.size == lastBox) return;
            if (t.text != shown) source = t.text;
            if (t.fontSize != applied) baseSize = t.fontSize;
            lastBox = rt.rect.size;
            Fit();
        }

        void Fit()
        {
            int size = baseSize;
            string text = source;
            Vector2 box = rt.rect.size;
            if (box.x > 2f && box.y > 2f && !string.IsNullOrEmpty(source) && !LayoutDriven())
            {
                int min = Mathf.Max(9, Mathf.RoundToInt(baseSize * 0.55f));
                while (size > min && TooBig(Scaled(size), size, box)) size--;
                text = Scaled(size);
            }
            applied = size;
            shown = text;
            t.fontSize = size;
            t.text = text;
        }

        string Scaled(int size)
        {
            if (size == baseSize || source.IndexOf("<size=", System.StringComparison.Ordinal) < 0) return source;
            float k = size / (float)baseSize;
            return SizeTag.Replace(source, m => $"<size={Mathf.Max(8, Mathf.RoundToInt(int.Parse(m.Groups[1].Value) * k))}>");
        }

        bool TooBig(string text, int size, Vector2 box)
        {
            var st = t.GetGenerationSettings(new Vector2(box.x, 0f));
            st.fontSize = size;
            st.resizeTextForBestFit = false;
            st.verticalOverflow = VerticalWrapMode.Overflow;
            float ppu = t.pixelsPerUnit > 0f ? t.pixelsPerUnit : 1f;
            if (gen.GetPreferredHeight(text, st) / ppu > box.y + 0.5f) return true;
            if (t.horizontalOverflow == HorizontalWrapMode.Overflow)
            {
                st.horizontalOverflow = HorizontalWrapMode.Overflow;
                return gen.GetPreferredWidth(text, st) / ppu > box.x + 0.5f;
            }
            return false;
        }

        /// A text inside a layout that sets its height from its content (no fixed height) grows instead.
        bool LayoutDriven()
        {
            var parent = transform.parent ? transform.parent.GetComponent<HorizontalOrVerticalLayoutGroup>() : null;
            if (parent == null || !parent.childControlHeight) return GetComponent<ContentSizeFitter>() != null;
            var le = GetComponent<LayoutElement>();
            return !(le && le.preferredHeight > 0f);
        }
    }
}
