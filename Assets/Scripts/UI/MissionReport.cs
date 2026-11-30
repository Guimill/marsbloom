using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// The end-of-mission report, after the credits: how long it took, what was found, built and breathed,
    /// then two choices: carry on in free play (the save keeps going, nothing is lost) or back to the title.
    public static class MissionReport
    {
        /// Builds the report on `root`; `done(true)` = free play, `done(false)` = title screen.
        public static GameObject Show(Transform root, Action<bool> done)
        {
            var g = Game.I;
            var d = g.Data;
            var bg = UI.Panel(root, "MissionReport", new Color(0.02f, 0.02f, 0.025f, 0.97f));
            bg.sprite = null;
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;

            var title = UI.Label(bg.transform, "BILAN DE MISSION", 54, UI.Orange, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(1200f, 70f));
            var sub = UI.Label(bg.transform, $"Programme Mars Bloom · ONU · 2087  —  commandant {Death.Current}", 22, UI.Dim, TextAnchor.MiddleCenter);
            sub.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(1200f, 34f));

            int h = Mathf.FloorToInt(d.playTime / 3600f), m = Mathf.FloorToInt(d.playTime / 60f) % 60;
            int trees = 0, machines = 0;
            foreach (var pm in d.machines)
            {
                if (pm.id == "tree") trees++;
                else if (pm.id != "sprout") { var def = GameDB.Item(pm.id); if (def != null && !def.network) machines++; }
            }
            int scans = 0; foreach (var p in d.places) if (p.StartsWith("scan:")) scans++;

            var mission = new List<(string, string)>
            {
                ("Durée de la mission", h > 0 ? $"{h} h {m:00} min" : $"{m} min"),
                ("Sols passés sur Mars", $"{d.sol}"),
                ("Commandants envoyés", d.commander > 1 ? $"{d.commander}  ({d.commander - 1} tombé{(d.commander > 2 ? "s" : "")} au sol)" : "1  (aucune perte)"),
                ("Étapes accomplies", $"{Mathf.Min(d.objective, Objectives.Steps.Count)} / {Objectives.Steps.Count}"),
                ("Contrats remplis", $"{d.contractsDone}"),
            };
            var finds = new List<(string, string)>
            {
                ("Trésors découverts", $"{d.discovered.Count} / {GameDB.Treasures.Count}"),
                ("Dons au musée", $"{d.donated.Count}"),
                ("Obélisques déchiffrés", $"{scans} / 4"),
                ("Indices martiens", $"{d.clues.Count}"),
                ("Glace extraite", $"{d.waterMined:0} L"),
            };
            var built = new List<(string, string)>
            {
                ("Machines installées", $"{machines}"),
                ("Arbres plantés", $"{trees}"),
                ("Nuages de gaz aspirés", $"{d.cloudsCleared}"),
                ("Comètes et astéroïdes", $"{g.Level("comet") + g.Level("ammonia_asteroid")}"),
                ("Calottes polaires fondues", $"{g.Level("nuke_north") + g.Level("nuke_south")} / 2"),
            };
            var air = new List<(string, string)>
            {
                ("Oxygène", $"{g.Pct(d.o2):0.0} %"),
                ("Azote", $"{g.Pct(d.n2):0.0} %"),
                ("Pression", $"{g.PressureKPa:0.0} kPa"),
                ("Température moyenne", $"{g.TemperatureC:0} °C"),
                ("Humidité", $"{g.Humidity:0} %"),
            };
            Column(bg.transform, "LA MISSION", mission, -1.5f);
            Column(bg.transform, "LES DÉCOUVERTES", finds, -0.5f);
            Column(bg.transform, "LA TERRAFORMATION", built, 0.5f);
            Column(bg.transform, "L'AIR DE MARS", air, 1.5f);

            var quote = UI.Label(bg.transform, "<i>« Mars est respirable… pour nous. »</i>", 26, UI.Gold, TextAnchor.MiddleCenter);
            quote.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(1200f, 40f));

            var free = UI.Button(bg.transform, "CONTINUER EN JEU LIBRE", UI.Orange * 0.75f, () => done(true), 24);
            ((RectTransform)free.transform).Place(new Vector2(0.5f, 0f), new Vector2(-230f, 120f), new Vector2(420f, 64f));
            var menu = UI.Button(bg.transform, "MENU PRINCIPAL", new Color(0.25f, 0.25f, 0.27f), () => done(false), 24);
            ((RectTransform)menu.transform).Place(new Vector2(0.5f, 0f), new Vector2(230f, 120f), new Vector2(420f, 64f));
            var note = UI.Label(bg.transform, "Ta partie est sauvegardée. En jeu libre, tu peux continuer à verdir Mars, finir le musée et explorer.", 18, UI.Dim, TextAnchor.MiddleCenter);
            note.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1200f, 30f));
            return bg.gameObject;
        }

        /// One column of label / value lines; `slot` is its position from the centre (in column widths).
        static void Column(Transform root, string head, List<(string label, string value)> rows, float slot)
        {
            const float W = 400f;
            var col = UI.Panel(root, head, UI.CardBg).MissionFrame();
            col.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(slot * (W + 24f), 40f), new Vector2(W, 420f));
            var t = UI.Label(col.transform, head, 22, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            t.font = Codex.Mono;
            t.rectTransform.Stretch(24f, 24f, 22f, 360f);
            float y = -80f;
            foreach (var (label, value) in rows)
            {
                var l = UI.Label(col.transform, label, 19, UI.Dim, TextAnchor.UpperLeft);
                l.rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, y), new Vector2(W - 48f, 26f));
                var v = UI.Label(col.transform, value, 27, UI.Text, TextAnchor.UpperLeft, FontStyle.Bold);
                v.rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, y - 24f), new Vector2(W - 48f, 34f));
                y -= 66f;
            }
        }
    }
}
