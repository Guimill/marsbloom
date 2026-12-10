using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Turns one of the game's 3D studio pictures (Thumbs) into a flat 2D illustration in a 1950s cartoon print style,
    /// for the HUD's event cards: the colours flattened into three cel-shaded tones (warmed, a little faded like old
    /// print inks), halftone dots in the shadows, a thick warm-black ink line round the shape and thinner ones where
    /// the tones change, a cream sticker border, all on a printed card with a sunburst behind. Pure CPU work on the
    /// 256 px picture, made once per picture and kept.
    public static class RetroPrint
    {
        const int N = 256;
        static readonly Dictionary<Texture, Texture2D> cache = new Dictionary<Texture, Texture2D>();

        static readonly Color Ink = new Color(0.14f, 0.1f, 0.09f);
        static readonly Color Paper = new Color(0.97f, 0.92f, 0.8f);
        static readonly Color RayA = new Color(0.95f, 0.86f, 0.66f), RayB = new Color(0.98f, 0.93f, 0.8f);

        /// The illustration for a picture (the picture itself if it cannot be read).
        public static Texture Of(Texture src)
        {
            if (!src) return src;
            if (cache.TryGetValue(src, out var done) && done) return done;
            if (src.width < 8) return src;
            Texture2D outTex;
            try { outTex = Make(Readable(src)); }
            catch (System.Exception e) { Debug.LogWarning("[MarsBloom] RetroPrint : " + e.Message); return src; }
            cache[src] = outTex;
            return outTex;
        }

        /// A CPU copy of any texture (the studio pictures are GPU-only): drawn into a render texture, read back.
        static Texture2D Readable(Texture src)
        {
            if (src is Texture2D t2 && t2.isReadable) return t2;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var prev = RenderTexture.active;
            try
            {
                Graphics.Blit(src, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, false);
                copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0, false);
                copy.Apply(false);
                return copy;
            }
            finally
            {
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        static Texture2D Make(Texture2D src)
        {
            // 1. the picture, a little smaller in the middle (room for the ink line and the sticker border), softened
            //    3x3 so the flat tones don't break up on texture noise
            var sp = src.GetPixels();
            int sw = src.width, sh = src.height;
            const float Scale = 0.8f;
            var col = new Color[N * N];
            var alpha = new float[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = ((x + 0.5f) / N - 0.5f) / Scale + 0.5f, v = ((y + 0.5f) / N - 0.5f) / Scale + 0.5f;
                    if (u < 0f || u >= 1f || v < 0f || v >= 1f) continue;
                    int cx = Mathf.Clamp((int)(u * sw), 1, sw - 2), cy = Mathf.Clamp((int)(v * sh), 1, sh - 2);
                    Color acc = Color.clear; float aw = 0f, a = 0f;
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            var p = sp[(cy + j) * sw + cx + i];
                            acc += p * p.a; aw += p.a; a += p.a;
                        }
                    a /= 9f;
                    alpha[y * N + x] = a;
                    col[y * N + x] = aw > 1e-4f ? acc / aw : Color.clear;
                }

            // 2. flat tones: hue kept, saturation a bit up then faded towards cream, value in three bands
            var tone = new int[N * N];
            var flat = new Color[N * N];
            for (int k = 0; k < N * N; k++)
            {
                if (alpha[k] < 0.5f) { tone[k] = -1; continue; }
                Color.RGBToHSV(col[k], out float h, out float s, out float v);
                int band = v < 0.3f ? 0 : v < 0.62f ? 1 : 2;
                tone[k] = band;
                float bv = band == 0 ? 0.36f : band == 1 ? 0.66f : 0.93f;
                float bs = Mathf.Clamp01(s * 1.15f) * (band == 2 ? 0.8f : 1f);
                Color c = Color.HSVToRGB(h, bs, bv);
                c = Color.Lerp(c, c * new Color(1f, 0.93f, 0.8f), 0.35f);           // warm, old inks
                c = Color.Lerp(c, Paper, 0.1f);
                flat[k] = c;
            }

            // 3. the silhouette, and how far each pixel is outside it (for the ink line and the border)
            var dist = new float[N * N];
            for (int k = 0; k < N * N; k++) dist[k] = tone[k] >= 0 ? 0f : 1e6f;
            Chamfer(dist);

            const float InkW = 3.2f, BorderW = 8.5f, EdgeW = 10.5f;
            var outPx = new Color[N * N];
            Vector2 centre = new Vector2(N * 0.5f, N * 0.42f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int k = y * N + x;
                    // the printed card: sunburst rays from below the middle, a soft vignette
                    Vector2 d = new Vector2(x, y) - centre;
                    float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 3f;
                    Color bg = Mathf.Repeat(ang, 30f) < 15f ? RayA : RayB;
                    bg = Color.Lerp(bg, bg * 0.88f, Mathf.Clamp01((d.magnitude - N * 0.45f) / (N * 0.3f)));
                    Color c;
                    float dd = dist[k];
                    if (tone[k] >= 0)
                    {
                        c = flat[k];
                        // halftone dots in the shadow tone (a 45° grid)
                        if (tone[k] == 0)
                        {
                            float gx = (x + y) * 0.7071f / 5f, gy = (x - y) * 0.7071f / 5f;
                            float fx = gx - Mathf.Round(gx), fy = gy - Mathf.Round(gy);
                            if (fx * fx + fy * fy < 0.09f) c = Color.Lerp(c, Ink, 0.55f);
                        }
                        // thin ink where the tone or the hue changes
                        if (Edge(tone, flat, x, y)) c = Color.Lerp(c, Ink, 0.85f);
                    }
                    else if (dd <= InkW) c = Ink;                                   // the outline
                    else if (dd <= BorderW) c = Paper;                              // the sticker border
                    else if (dd <= EdgeW) c = Color.Lerp(Ink, bg, 0.55f);           // its thin printed edge
                    else c = bg;
                    c.a = 1f;
                    outPx[k] = c;
                }
            // a thin frame line round the card
            for (int i = 0; i < N; i++)
                for (int w = 0; w < 3; w++)
                {
                    outPx[w * N + i] = outPx[(N - 1 - w) * N + i] = outPx[i * N + w] = outPx[i * N + N - 1 - w] = Ink;
                }

            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Retro_" + src.name, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(outPx);
            tex.Apply(false, true);
            return tex;
        }

        static bool Edge(int[] tone, Color[] flat, int x, int y)
        {
            if (x < 1 || y < 1 || x >= N - 1 || y >= N - 1) return false;
            int k = y * N + x;
            int[] nb = { k + 1, k + N };
            foreach (int n in nb)
            {
                if (tone[n] < 0) continue;
                if (tone[n] != tone[k] && Mathf.Abs(tone[n] - tone[k]) > 1) return true;
                Color a = flat[k], b = flat[n];
                float diff = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
                if (diff > 0.55f) return true;
            }
            return false;
        }

        /// Two-pass chamfer distance (3-4 weights / 3): distance in pixels to the nearest zero.
        static void Chamfer(float[] d)
        {
            const float A = 1f, B = 1.4142f;
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int k = y * N + x;
                    float v = d[k];
                    if (x > 0) v = Mathf.Min(v, d[k - 1] + A);
                    if (y > 0)
                    {
                        v = Mathf.Min(v, d[k - N] + A);
                        if (x > 0) v = Mathf.Min(v, d[k - N - 1] + B);
                        if (x < N - 1) v = Mathf.Min(v, d[k - N + 1] + B);
                    }
                    d[k] = v;
                }
            for (int y = N - 1; y >= 0; y--)
                for (int x = N - 1; x >= 0; x--)
                {
                    int k = y * N + x;
                    float v = d[k];
                    if (x < N - 1) v = Mathf.Min(v, d[k + 1] + A);
                    if (y < N - 1)
                    {
                        v = Mathf.Min(v, d[k + N] + A);
                        if (x < N - 1) v = Mathf.Min(v, d[k + N + 1] + B);
                        if (x > 0) v = Mathf.Min(v, d[k + N - 1] + B);
                    }
                    d[k] = v;
                }
        }
    }
}
