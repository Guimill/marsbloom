using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Debug panel (key U): set terraforming progress gas by gas from 0 to 100 %, unlock everything,
    /// and jump straight to the ending.
    public class DebugMenu : MonoBehaviour
    {
        // Each slider interpolates between the original Mars and a breathable "victory" Mars.
        const float O2a = 0.8f, O2b = 420f, N2a = 16.5f, N2b = 1400f, CO2a = 579f, CO2b = 150f, H2Oa = 0.2f, H2Ob = 130f, HeatB = 45f;

        GameObject root;
        RectTransform content;
        Text status;

        void Start()
        {
            var canvas = HUD.CreateCanvas("DebugMenu", 25);
            root = canvas.gameObject;
            var box = UI.Panel(root.transform, "Box", new Color(0.06f, 0.05f, 0.07f, 0.95f));
            box.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(760f, 1060f));
            content = box.rectTransform;
            UI.VList(box.transform, 6, new RectOffset(32, 32, 18, 18));
            root.SetActive(false);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.U) && !UI.Title && !UI.Cinematic && !UI.Paused && !UI.MenuOpen) Toggle(!UI.DebugOpen);
            else if (UI.DebugOpen && Input.GetKeyDown(KeyCode.Escape)) Toggle(false);
            if (UI.DebugOpen && status) status.text = Status();
        }

        void Toggle(bool on)
        {
            UI.DebugOpen = on;
            root.SetActive(on);
            if (on) Rebuild();
            UI.UpdateCursor();
        }

        static float Inv(float a, float b, float v) => Mathf.Clamp01((v - a) / (b - a));
        static Game G => Game.I;
        static SaveData D => Game.I.Data;

        float PO2 => Inv(O2a, O2b, D.o2);
        float PN2 => Inv(N2a, N2b, D.n2);
        float PHeat => Inv(0f, HeatB, D.nukeHeat);
        float PHum => Inv(H2Oa, H2Ob, D.h2o);

        static void SetCo2() => D.co2 = Mathf.Lerp(CO2a, CO2b, Mathf.Max(Inv(O2a, O2b, D.o2), Inv(N2a, N2b, D.n2)));

        static void SetAll(float p)
        {
            D.o2 = Mathf.Lerp(O2a, O2b, p);
            D.n2 = Mathf.Lerp(N2a, N2b, p);
            D.h2o = Mathf.Lerp(H2Oa, H2Ob, p);
            D.nukeHeat = Mathf.Lerp(0f, HeatB, p);
            SetCo2();
            G.RaiseChanged();
        }

        void Rebuild()
        {
            foreach (Transform c in content) Destroy(c.gameObject);
            var t = UI.Label(content, "DEBUG  <size=18><color=#ffffff80>[U] fermer</color></size>", 34, UI.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UI.Size(t, -1, 50);
            status = UI.Label(content, Status(), 18, UI.Text, TextAnchor.UpperLeft);
            UI.Size(status, -1, 74);

            Section("Terraformation (0 % = Mars d'origine · 100 % = respirable)");
            float avg = (PO2 + PN2 + PHeat + PHum) / 4f;
            Slider("Tout", avg, SetAll);
            Slider("Oxygène O₂", PO2, p => { D.o2 = Mathf.Lerp(O2a, O2b, p); SetCo2(); });
            Slider("Azote N₂", PN2, p => { D.n2 = Mathf.Lerp(N2a, N2b, p); SetCo2(); });
            Slider("Température", PHeat, p => D.nukeHeat = Mathf.Lerp(0f, HeatB, p));
            Slider("Humidité", PHum, p => D.h2o = Mathf.Lerp(H2Oa, H2Ob, p));
            var row = Row();
            Btn(row, "Tout à 0 %", UI.Red * 0.55f, () => { SetAll(0f); Rebuild(); });
            Btn(row, "Tout à 50 %", UI.Blue * 0.5f, () => { SetAll(0.5f); Rebuild(); });
            Btn(row, "Tout à 100 %", UI.Green * 0.45f, () => { SetAll(1f); Rebuild(); });

            Section("Ressources et déblocages");
            row = Row();
            Btn(row, "+10 000 crédits", UI.Orange * 0.6f, () => { D.credits += 10000; G.RaiseChanged(); });
            Btn(row, "+10 000 subventions", UI.Blue * 0.55f, () => { D.subsidies += 10000; G.RaiseChanged(); });
            row = Row();
            Btn(row, "Eau + H₂ pleins", UI.Blue * 0.45f, () => { D.water += 500f; D.hydrogen += 100f; G.RaiseChanged(); });
            Btn(row, "Tout débloquer", UI.Gold * 0.5f, () =>
            {
                foreach (var it in GameDB.Items)
                {
                    if (it.kind == ItemKind.ToolUpgrade || it.kind == ItemKind.ShipUpgrade) SaveData.Add(D.levels, it.id, it.maxLevel - G.Level(it.id));
                    if (it.kind == ItemKind.Placeable && !it.hidden) SaveData.Add(D.stock, it.id, 2);
                }
                foreach (var tr in GameDB.Treasures) { SaveData.Add(D.inventory, tr.id, 1); if (!D.discovered.Contains(tr.id)) D.discovered.Add(tr.id); }
                G.RaiseChanged();
            });

            Section("Événements et fin");
            row = Row();
            Btn(row, "Comète d'ammoniac", UI.Blue * 0.55f, () => { Toggle(false); CometSequence.Launch(); });
            Btn(row, "Midi", new Color(0.3f, 0.26f, 0.27f), () => D.dayTime = 0.45f);
            Btn(row, "Minuit", new Color(0.2f, 0.2f, 0.3f), () => D.dayTime = 0.95f);
            row = Row();
            Btn(row, "Révéler les lieux", UI.Gold * 0.45f, () => { foreach (var p in Places.All) if (!D.places.Contains(p.id)) D.places.Add(p.id); G.RaiseChanged(); });
            Btn(row, "Toutes les anomalies", new Color(0.2f, 0.5f, 0.4f), () => { foreach (var c in Clues.All) if (!D.clues.Contains(c.id)) D.clues.Add(c.id); G.RaiseChanged(); });
            Btn(row, Toy.UseGenerated ? "Artefacts : 3D SF3D → codés" : "Artefacts : codés → 3D SF3D", UI.Orange * 0.5f, () =>
            {
                Toy.UseGenerated = !Toy.UseGenerated;
                // every tool, machine and fossil is rebuilt: save and reload straight into the game
                G.Save();
                TitleScreen.AutoStart = true;
                Time.timeScale = 1f;
                UI.DebugOpen = UI.MenuOpen = UI.Paused = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
            });
            Btn(row, "Objectif suivant", UI.Gold * 0.4f, () => { D.objective = Mathf.Min(D.objective + 1, Objectives.Steps.Count); G.RaiseChanged(); });
            row = Row();
            Btn(row, "Empreintes ici", new Color(0.35f, 0.2f, 0.15f), () =>
            {
                var ms = FindAnyObjectByType<MartianSigns>();
                var pl = ms ? ms.player : null;
                if (pl) ms.SpawnTrail(pl.position + pl.forward * 6f, 24f);
            });
            Btn(row, "Aller au Sanctuaire", new Color(0.2f, 0.45f, 0.35f), () =>
            {
                var p = Places.Find("sanctuary");
                var motor = FindAnyObjectByType<PlayerMotor>();
                if (p != null && motor) { var t = p.pos + (World.I.Builder.ShipPos - p.pos).normalized * 22f; motor.Teleport(World.I.Builder.Ground(t.x, t.z) + Vector3.up, 0f); }
                Toggle(false);
            });
            row = Row();
            Btn(row, "ALLER À LA FIN", UI.Green * 0.55f, () =>
            {
                SetAll(1f);
                D.won = true;              // skip the victory banner, go straight to the cinematic
                D.endingSeen = false;
                Toggle(false);
                EndingSequence.Begin();
            });
        }

        string Status()
        {
            var g = G;
            return $"O₂ {g.Pct(D.o2):0.0} % / {GameDB.WinO2:0} %    N₂ {g.Pct(D.n2):0.0} % / {GameDB.WinN2:0} %\n" +
                   $"Température {g.TemperatureC:0.0} °C / {GameDB.WinTemp:0} °C    Humidité {g.Humidity:0} % / {GameDB.WinHumidity:0} %\n" +
                   $"Terraformation {g.TerraformIndex * 100f:0} %    {(D.won ? UI.Col("GAGNÉ", UI.Green) : "en cours")}";
        }

        void Section(string s)
        {
            var l = UI.Label(content, s, 20, UI.Orange, TextAnchor.LowerLeft, FontStyle.Bold);
            UI.Size(l, -1, 40);
        }

        void Slider(string label, float value, System.Action<float> set)
        {
            OptionsPanel.SliderRow(content, label, 0f, 1f, value, v => $"{v * 100f:0} %", v => { set(v); G.RaiseChanged(); }, false);
        }

        Transform Row()
        {
            var r = UI.Rect("Row", content);
            UI.Size(r, -1, 50);
            var h = UI.HList(r, 10f, TextAnchor.MiddleLeft);
            h.childForceExpandWidth = true;
            return r;
        }

        static void Btn(Transform row, string label, Color c, System.Action a) => UI.Size(UI.Button(row, label, c, a, 19), 200, 48).flexibleWidth = 1f;
    }
}
