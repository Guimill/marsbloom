using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Bottom-right corner: a small planet Mars turning on itself each time the game saves, fading out
    /// after a moment (at most once every 15 s, the game saves often). The globe is drawn on the CPU into a
    /// small texture from the title screen's Mars map, only while it is visible.
    public class SaveIndicator : MonoBehaviour
    {
        const int N = 96;               // globe texture size (shown at 46 px)
        const float Spin = 0.9f;        // radians per second: one full turn in about 7 s

        CanvasGroup group;
        Texture2D globe;
        Color32[] map, frame;
        int mapW, mapH;
        float[] lat0, lon0, light, rim;   // per globe pixel, computed once
        float show, cooldown, turn;

        public static void Ensure()
        {
            if (!FindFirstObjectByType<SaveIndicator>()) new GameObject("SaveIndicator").AddComponent<SaveIndicator>();
        }

        void Start()
        {
            var canvas = HUD.CreateCanvas("SaveIndicator", 40);
            var root = UI.Rect("Save", canvas.transform);
            root.Place(new Vector2(1f, 0f), new Vector2(-28f, 24f), new Vector2(46f, 46f));
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            var img = root.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;

            var src = TitleScreen.MarsTexture();
            mapW = src.width; mapH = src.height;
            map = src.GetPixels32();
            Destroy(src);

            globe = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            frame = new Color32[N * N];
            Prepare();
            Draw();
            img.texture = globe;
            Game.Saved += OnSaved;
        }

        void OnDestroy()
        {
            Game.Saved -= OnSaved;
            if (globe) Destroy(globe);
        }

        void OnSaved()
        {
            if (cooldown > 0f || UI.Title) return;
            cooldown = 15f;
            show = 1.8f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            cooldown -= dt;
            show -= dt;
            if (!group) return;
            float target = show > 0f && !UI.Cinematic ? 1f : 0f;
            group.alpha = Mathf.MoveTowards(group.alpha, target, dt * (target > 0f ? 5f : 1.5f));
            if (group.alpha > 0f)
            {
                turn += dt * Spin;
                Draw();
            }
        }

        /// Latitude/longitude, sunlight and atmosphere rim of every pixel of the disc, for a globe tilted
        /// 25° (Mars's axial tilt) and lit from the upper left.
        void Prepare()
        {
            lat0 = new float[N * N]; lon0 = new float[N * N]; light = new float[N * N]; rim = new float[N * N];
            var sun = new Vector3(-0.6f, 0.45f, 0.66f).normalized;
            var tilt = Quaternion.Euler(0f, 0f, -25f);
            var untilt = Quaternion.Inverse(tilt);
            const float R = N * 0.43f;                   // disc radius, room left for the atmosphere halo
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int i = y * N + x;
                    float px = (x + 0.5f - N / 2f) / R, py = (y + 0.5f - N / 2f) / R;
                    float d2 = px * px + py * py;
                    float d = Mathf.Sqrt(d2);
                    if (d2 >= 1f)
                    {
                        lat0[i] = float.NaN;
                        rim[i] = Mathf.Pow(Mathf.Clamp01(1f - (d - 1f) / 0.13f), 2.2f);      // thin glow outside the limb
                        continue;
                    }
                    var n = new Vector3(px, py, Mathf.Sqrt(1f - d2));                         // view-space normal
                    var p = untilt * n;                                                      // planet-space point
                    lat0[i] = Mathf.Asin(Mathf.Clamp(p.y, -1f, 1f));
                    lon0[i] = Mathf.Atan2(p.z, p.x);
                    float l = Vector3.Dot(n, sun);
                    light[i] = 0.06f + 1.05f * Mathf.SmoothStep(-0.12f, 0.55f, l);         // soft terminator
                    rim[i] = Mathf.Pow(d, 6f) * 0.5f;                                        // haze at the edge of the disc
                }
        }

        void Draw()
        {
            var halo = new Color(1f, 0.55f, 0.32f);
            for (int i = 0; i < frame.Length; i++)
            {
                if (float.IsNaN(lat0[i]))
                {
                    byte a = (byte)(rim[i] * 0.55f * 255f);
                    frame[i] = new Color32((byte)(halo.r * 255f), (byte)(halo.g * 255f), (byte)(halo.b * 255f), a);
                    continue;
                }
                float u = (lon0[i] + turn) / (Mathf.PI * 2f);
                u -= Mathf.Floor(u);
                float v = Mathf.Clamp01((lat0[i] + Mathf.PI / 2f) / Mathf.PI);
                var c = Sample(u, v);
                float k = light[i];
                float h = rim[i];
                frame[i] = new Color32(
                    (byte)Mathf.Clamp(c.r * k + h * halo.r * 255f, 0f, 255f),
                    (byte)Mathf.Clamp(c.g * k + h * halo.g * 255f, 0f, 255f),
                    (byte)Mathf.Clamp(c.b * k + h * halo.b * 255f, 0f, 255f), 255);
            }
            globe.SetPixels32(frame);
            globe.Apply(false);
        }

        /// Bilinear lookup in the Mars map, wrapping in longitude.
        Color Sample(float u, float v)
        {
            float fx = u * mapW - 0.5f, fy = v * (mapH - 1);
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.Clamp((int)fy, 0, mapH - 2);
            float tx = fx - x0, ty = Mathf.Clamp01(fy - y0);
            int xa = ((x0 % mapW) + mapW) % mapW, xb = (xa + 1) % mapW;
            Color32 a = map[y0 * mapW + xa], b = map[y0 * mapW + xb], c = map[(y0 + 1) * mapW + xa], d = map[(y0 + 1) * mapW + xb];
            return new Color(
                Mathf.Lerp(Mathf.Lerp(a.r, b.r, tx), Mathf.Lerp(c.r, d.r, tx), ty),
                Mathf.Lerp(Mathf.Lerp(a.g, b.g, tx), Mathf.Lerp(c.g, d.g, tx), ty),
                Mathf.Lerp(Mathf.Lerp(a.b, b.b, tx), Mathf.Lerp(c.b, d.b, tx), ty));
        }
    }
}
