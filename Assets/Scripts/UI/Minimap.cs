using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Round minimap in the bottom-right corner, heading-up: relief map, the lander, PIP, machines, discovered
    /// places, beacons, ice / nitrate blocks nearby, and the current objective (pinned to the rim when out of range).
    public class Minimap : MonoBehaviour
    {
        public Transform player;

        const float Diameter = 236f;
        const float PxPerMeter = 1.15f;           // ~205 m across
        GameObject root;
        RectTransform rotor, map, arrowRect, northRect;
        Text northLabel;
        readonly List<Text> pool = new List<Text>();
        int used;

        static Sprite circle;

        /// The language changed: the minimap rebuilt in the new one.
        public void Relocalize()
        {
            if (root) UI.Retire(root.transform.root.gameObject);
            pool.Clear();
            used = 0;
            Start();
        }

        void Start()
        {
            var canvas = HUD.CreateCanvas("Minimap", 1);
            root = UI.Rect("Minimap", canvas.transform).gameObject;
            var rr = (RectTransform)root.transform;
            rr.Place(new Vector2(1f, 0f), new Vector2(-56f, 62f), new Vector2(Diameter + 16f, Diameter + 16f));

            // bronze ring + orange accent
            var ring = root.AddComponent<Image>();
            ring.sprite = Circle();
            ring.color = UI.Bronze * 0.9f;
            var inner = UI.Rect("Inner", rr);
            inner.anchorMin = inner.anchorMax = new Vector2(0.5f, 0.5f);
            inner.sizeDelta = new Vector2(Diameter, Diameter);
            var mask = inner.gameObject.AddComponent<Image>();
            mask.sprite = Circle();
            mask.color = new Color(0.08f, 0.05f, 0.04f, 1f);
            inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            rotor = UI.Rect("Rotor", inner);
            rotor.anchorMin = rotor.anchorMax = new Vector2(0.5f, 0.5f);
            rotor.sizeDelta = Vector2.zero;
            var img = UI.Rect("Map", rotor).gameObject.AddComponent<RawImage>();
            img.texture = Journal.MapTexture;
            img.color = new Color(1f, 1f, 1f, 0.92f);
            map = img.rectTransform;
            map.anchorMin = map.anchorMax = new Vector2(0.5f, 0.5f);
            map.pivot = Vector2.zero;
            map.sizeDelta = Vector2.one * WorldBuilder.Size * PxPerMeter;

            // subtle range rings
            for (int k = 1; k <= 2; k++)
            {
                var rg = UI.Rect("Range", inner).gameObject.AddComponent<Image>();
                rg.sprite = Ring();
                rg.color = new Color(1f, 1f, 1f, 0.12f);
                rg.raycastTarget = false;
                rg.rectTransform.anchorMin = rg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rg.rectTransform.sizeDelta = Vector2.one * Diameter * k / 3f;
            }

            var arrow = UI.Label(inner, "▲", 24, UI.White, TextAnchor.MiddleCenter, FontStyle.Bold);
            arrowRect = arrow.rectTransform;
            arrowRect.anchorMin = arrowRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRect.sizeDelta = new Vector2(30f, 30f);
            arrow.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.6f);

            northLabel = UI.Label(rr, "N", 18, UI.Orange, TextAnchor.MiddleCenter, FontStyle.Bold);
            northRect = northLabel.rectTransform;
            northRect.anchorMin = northRect.anchorMax = new Vector2(0.5f, 0.5f);
            northRect.sizeDelta = new Vector2(26f, 26f);
            northLabel.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            var tag = UI.Label(rr, "[M] carte", 13, UI.Dim, TextAnchor.UpperCenter);
            tag.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, -4f), new Vector2(200f, 18f));
            tag.rectTransform.pivot = new Vector2(0.5f, 1f);
        }

        void LateUpdate()
        {
            bool show = player && !UI.MenuOpen && !UI.Title && !UI.Cinematic;
            root.SetActive(show);
            if (!show) return;
            var cam = Settings.GameCamera ? Settings.GameCamera.transform : player;
            float heading = cam.eulerAngles.y;
            rotor.localEulerAngles = new Vector3(0f, 0f, heading);
            Vector2 me = new Vector2(player.position.x, player.position.z) * PxPerMeter;
            map.anchoredPosition = -me;
            float rim = Diameter * 0.5f + 1f;
            float a = heading * Mathf.Deg2Rad;
            northRect.anchoredPosition = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * rim;

            used = 0;
            var d = Game.I.Data;
            float range = Diameter * 0.5f / PxPerMeter;
            // the bare minimum: only the lander (an arrow on the rim when it is out of range). Everything else is
            // found by looking around, with the scanner, or on the journal's map.
            if (World.I) Mark(World.I.Builder.ShipPos, "⌂", UI.White, 22, true, range);
            // and the current objective, when it has a place: a gold star (an arrow on the rim when it is out of range)
            var goal = Objectives.CurrentTarget;
            if (goal.HasValue) Mark(goal.Value, "★", UI.Gold, 22, true, range);
            for (int i = used; i < pool.Count; i++) if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
            arrowRect.SetAsLastSibling();
        }

        /// Places an icon in the rotor; when `pin` the icon sticks to the rim if out of range, otherwise it is hidden.
        void Mark(Vector3 world, string glyph, Color c, int size, bool pin, float range)
        {
            Vector2 rel = new Vector2(world.x - player.position.x, world.z - player.position.z);
            float dist = rel.magnitude;
            bool outside = dist > range;
            if (outside)
            {
                if (!pin) return;
                rel = rel / dist * range * 0.93f;
            }
            var t = Get();
            t.text = outside ? "▲" : glyph;           // out of range: a small arrow on the rim, pointing at it
            t.color = c;
            t.fontSize = outside ? 13 : size;
            var rt = t.rectTransform;
            rt.anchoredPosition = rel * PxPerMeter;
            rt.localEulerAngles = outside
                ? new Vector3(0f, 0f, Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg - 90f)
                : new Vector3(0f, 0f, -rotor.localEulerAngles.z);   // keep glyphs upright
        }

        Text Get()
        {
            if (used >= pool.Count)
            {
                var t = UI.Label(rotor, "", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.raycastTarget = false;
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                t.rectTransform.sizeDelta = new Vector2(28f, 28f);
                t.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.7f);
                pool.Add(t);
            }
            var r = pool[used++];
            if (!r.gameObject.activeSelf) r.gameObject.SetActive(true);
            return r;
        }

        static Sprite Circle()
        {
            if (circle) return circle;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    byte al = (byte)(Mathf.Clamp01(n / 2f - 1f - r) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, al);
                }
            tex.SetPixels32(px);
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return circle;
        }

        static Sprite ring;
        static Sprite Ring()
        {
            if (ring) return ring;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    float k = Mathf.Clamp01(1.5f - Mathf.Abs(r - (n / 2f - 3f)));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(k * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            ring = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return ring;
        }
    }
}
