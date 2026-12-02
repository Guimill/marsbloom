using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Compass bar at the top of the screen: cardinal points + markers for the lander, discovered places,
    /// beacons, the current objective and any ancient signal.
    public class Compass : MonoBehaviour
    {
        public Transform player;
        GameObject bar;
        RectTransform strip;
        readonly List<Text> ticks = new List<Text>();
        readonly List<(Text icon, Text dist)> pool = new List<(Text, Text)>();
        const float Half = 250f, Span = 85f;     // narrow: it must not reach the side panels
        static string[] Cardinal => L.En ? new[] { "N", "NE", "E", "SE", "S", "SW", "W", "NW" } : new[] { "N", "NE", "E", "SE", "S", "SO", "O", "NO" };

        /// The language changed: the compass rebuilt (its cardinal letters in the new one).
        public void Relocalize()
        {
            if (bar) UI.Retire(bar.transform.root.gameObject);
            ticks.Clear();
            pool.Clear();
            Start();
        }

        void Start()
        {
            var canvas = HUD.CreateCanvas("Compass", 1);
            var bg = UI.Panel(canvas.transform, "Compass", new Color(0.05f, 0.04f, 0.05f, 0.55f));
            bg.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(Half * 2f + 20f, 46f));
            bar = bg.gameObject;
            bar.AddComponent<RectMask2D>();
            strip = UI.Rect("Strip", bg.transform);
            strip.Stretch();
            for (int i = 0; i < 24; i++)
            {
                bool major = i % 3 == 0;
                var t = UI.Label(strip, major ? Cardinal[i / 3] : "|", major ? (i % 6 == 0 ? 20 : 15) : 11,
                    major ? (i == 0 ? UI.Orange : UI.Text) : new Color(1f, 1f, 1f, 0.35f), TextAnchor.MiddleCenter, major ? FontStyle.Bold : FontStyle.Normal);
                t.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 30f));
                ticks.Add(t);
            }
            var center = UI.Panel(bg.transform, "Center", UI.Gold);
            center.rectTransform.Place(new Vector2(0.5f, 0f), Vector2.zero, new Vector2(2f, 8f));
        }

        (Text icon, Text dist) Marker(int i)
        {
            while (pool.Count <= i)
            {
                var icon = UI.Label(strip, "", 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                icon.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 26f));
                var dist = UI.Label(icon.transform, "", 12, Color.white, TextAnchor.MiddleCenter);
                dist.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, -12f), new Vector2(90f, 16f));
                pool.Add((icon, dist));
            }
            return pool[i];
        }

        void LateUpdate()
        {
            bool show = !UI.MenuOpen && !UI.Title && !UI.Cinematic && player;
            bar.SetActive(show);
            if (!show) return;
            var cam = Settings.GameCamera ? Settings.GameCamera.transform : player;
            float heading = cam.eulerAngles.y;
            for (int i = 0; i < ticks.Count; i++)
            {
                float d = Mathf.DeltaAngle(heading, i * 15f);
                ticks[i].enabled = Mathf.Abs(d) < Span;
                ticks[i].rectTransform.anchoredPosition = new Vector2(d / Span * Half, ticks[i].text == "|" ? 4f : 2f);
            }

            int n = 0;
            Vector3 me = player.position;
            void Add(Vector3 p, string icon, Color c, bool showDist)
            {
                Vector3 to = p - me;
                float ang = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                float d = Mathf.DeltaAngle(heading, ang);
                if (Mathf.Abs(d) > Span) return;
                var (it, dt) = Marker(n++);
                it.enabled = dt.enabled = true;
                it.text = icon; it.color = c;
                float m = new Vector2(to.x, to.z).magnitude;
                dt.text = showDist ? (m >= 1000f ? $"{m / 1000f:0.0} km" : $"{m:0} m") : "";
                dt.color = new Color(c.r, c.g, c.b, 0.85f);
                it.rectTransform.anchoredPosition = new Vector2(d / Span * Half, 6f);
            }

            foreach (var p in Places.All)
                if (p.Discovered) Add(p.pos, p.Icon, p.Color, p.kind == PlaceKind.Ship || Mathf.Abs(Mathf.DeltaAngle(heading, Mathf.Atan2(p.pos.x - me.x, p.pos.z - me.z) * Mathf.Rad2Deg)) < 20f);
            if (EventDirector.I && EventDirector.I.Signal) Add(EventDirector.I.Signal.transform.position, "✦", UI.Gold, true);
            var target = Objectives.CurrentTarget;
            if (target.HasValue) Add(target.Value, IsKnown(target.Value) ? "★" : "?", UI.Gold, true);
            for (int i = n; i < pool.Count; i++) pool[i].icon.enabled = pool[i].dist.enabled = false;
        }

        static bool IsKnown(Vector3 p)
        {
            foreach (var pl in Places.All) if ((pl.pos - p).sqrMagnitude < 1f) return pl.Discovered;
            return true;
        }
    }
}
