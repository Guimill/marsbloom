using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// Mars Bloom > Debug > Exporter les sons : writes every sound the game synthesizes into Captures/sons as WAV files,
/// with a page to listen to them (Captures/sons/index.html). The loops are written three times back to back, exactly
/// as the game plays them, so a seam (a click or a cut at each turn) can be heard; the music as its four layers and
/// the full mix, three times; the suit's breathing as it runs at rest.
public static class SoundExport
{
    static readonly HashSet<string> Loops = new HashSet<string>
    {
        "WindLoop", "JetLoop", "SuckLoop", "RocketLoop", "DirtLoop", "BarrelLoop", "HatchLoop", "SandLoop", "GasLoop", "ChargeLoop", "ServoLoop",
    };

    [MenuItem("Mars Bloom/Debug/Exporter les sons")]
    static void Export()
    {
        string dir = Path.GetFullPath("Captures/sons");
        Directory.CreateDirectory(dir);
        var rows = new List<(string file, string group, float secs)>();
        var host = new GameObject("SfxExportHost") { hideFlags = HideFlags.HideAndDontSave };
        try
        {
            EditorUtility.DisplayProgressBar("Mars Bloom", "Synthèse des sons…", 0.1f);
            MarsBloom.Sfx.Init(host);
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
            foreach (var f in typeof(MarsBloom.Sfx).GetFields(flags))
            {
                if (f.FieldType == typeof(AudioClip))
                {
                    var c = f.GetValue(null) as AudioClip;
                    if (!c) continue;
                    bool loop = Loops.Contains(f.Name);
                    string name = (loop ? "boucle_" : "son_") + f.Name;
                    Write(dir, name, Data(c), c.frequency, loop ? 3 : 1);
                    rows.Add((name, loop ? "Boucles (×3, comme en jeu)" : "Sons ponctuels", c.length * (loop ? 3 : 1)));
                }
                else if (f.FieldType == typeof(AudioClip[]))
                {
                    var arr = f.GetValue(null) as AudioClip[];
                    if (arr == null) continue;
                    for (int k = 0; k < arr.Length; k++)
                    {
                        if (!arr[k]) continue;
                        string name = $"son_{f.Name}_{k}";
                        Write(dir, name, Data(arr[k]), arr[k].frequency, 1);
                        rows.Add((name, "Sons ponctuels (variantes)", arr[k].length));
                    }
                }
            }

            EditorUtility.DisplayProgressBar("Mars Bloom", "Musique…", 0.5f);
            var stems = MarsBloom.Music.Stems();
            var mix = new float[stems[0].Length];
            for (int l = 0; l < stems.Length; l++)
            {
                string name = "musique_couche_" + MarsBloom.Music.LayerName[l];
                Write(dir, name, stems[l], MarsBloom.Music.Rate, 3);
                rows.Add((name, "Musique (×3, comme en jeu)", MarsBloom.Music.Length * 3f));
                for (int i = 0; i < mix.Length; i++) mix[i] += stems[l][i] * (l == 1 ? 1.7f : 0.2f) * 0.5f;   // (the start of a game: DANGER loud)
            }
            Write(dir, "musique_mix_debut_de_partie", mix, MarsBloom.Music.Rate, 3);
            rows.Add(("musique_mix_debut_de_partie", "Musique (×3, comme en jeu)", MarsBloom.Music.Length * 3f));

            // the breathing at rest, as HelmetView plays it: a 4.5 s cycle, in at the start, out at 45 %
            var inh = Data(MarsBloom.Sfx.Inhale);
            var exh = Data(MarsBloom.Sfx.Exhale);
            int sr = MarsBloom.Sfx.Inhale.frequency;
            const float cycle = 4.5f;
            int total = (int)(cycle * 6 * sr) + sr * 3;
            var br = new float[total];
            for (int c = 0; c < 6; c++)
            {
                int a = (int)(c * cycle * sr), b = (int)((c + 0.45f) * cycle * sr);
                for (int i = 0; i < inh.Length && a + i < total; i++) br[a + i] += inh[i] * 0.035f * 4f;
                for (int i = 0; i < exh.Length && b + i < total; i++) br[b + i] += exh[i] * 0.05f * 4f;
            }
            Write(dir, "respiration_au_repos", br, sr, 1);
            rows.Add(("respiration_au_repos", "Combinaison", total / (float)sr));

            WritePage(dir, rows);
            Debug.Log($"[MarsBloom] {rows.Count} sons exportés dans {dir} — ouvre index.html");
            EditorUtility.RevealInFinder(Path.Combine(dir, "index.html"));
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Object.DestroyImmediate(host);
        }
    }

    static float[] Data(AudioClip c)
    {
        var d = new float[c.samples * c.channels];
        c.GetData(d, 0);
        return d;
    }

    /// 16-bit mono WAV, the clip `repeat` times back to back (no gap: as an AudioSource with loop = true plays it).
    static void Write(string dir, string name, float[] data, int rate, int repeat)
    {
        int n = data.Length * repeat;
        using (var w = new BinaryWriter(File.Create(Path.Combine(dir, name + ".wav"))))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2);
            w.Write(Encoding.ASCII.GetBytes("WAVE")); w.Write(Encoding.ASCII.GetBytes("fmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            for (int r = 0; r < repeat; r++)
                foreach (float v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }
    }

    static void WritePage(string dir, List<(string file, string group, float secs)> rows)
    {
        var sb = new StringBuilder();
        sb.Append("<!doctype html><html lang=\"fr\"><head><meta charset=\"utf-8\"><title>Sons de Mars Bloom</title>");
        sb.Append("<style>body{font:15px system-ui,sans-serif;background:#141214;color:#eee;margin:24px;max-width:900px}");
        sb.Append("h2{color:#f0a060;margin-top:28px}.r{display:flex;align-items:center;gap:14px;padding:6px 0;border-bottom:1px solid #2a2629}");
        sb.Append(".n{width:300px;font-family:monospace}.d{width:60px;color:#999}audio{flex:1}</style></head><body>");
        sb.Append("<h1>Sons de Mars Bloom</h1><p>Les boucles et la musique sont enchaînées 3 fois, exactement comme le jeu les joue : ");
        sb.Append("écoute les raccords (à la fin de chaque tour) pour trouver le petit son qui coupe.</p>");
        string group = null;
        foreach (var (file, g, secs) in rows)
        {
            if (g != group) { sb.Append("<h2>").Append(g).Append("</h2>"); group = g; }
            sb.Append("<div class=\"r\"><span class=\"n\">").Append(file).Append("</span><span class=\"d\">")
              .Append(secs.ToString("0.0")).Append(" s</span><audio controls preload=\"none\" src=\"").Append(file).Append(".wav\"></audio></div>");
        }
        sb.Append("</body></html>");
        File.WriteAllText(Path.Combine(dir, "index.html"), sb.ToString(), new UTF8Encoding(false));
    }
}
