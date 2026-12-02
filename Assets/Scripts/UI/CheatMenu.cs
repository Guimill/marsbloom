using UnityEngine;

namespace MarsBloom
{
    /// Developer / sandbox cheats. Toggle with F1.
    public class CheatMenu : MonoBehaviour
    {
        bool open;
        Rect win = new Rect(470, 30, 470, 900);
        Vector2 scroll;
        GUIStyle title, label;
        Texture2D bg;

        void Update()
        {
            if (Demo.On) return;                 // (no cheats in the public demo)
            if (Input.GetKeyDown(KeyCode.F1) && !UI.Cinematic && !UI.Title)
            {
                open = !open;
                UI.CheatOpen = open;
                UI.UpdateCursor();
            }
        }

        void OnGUI()
        {
            if (!open) return;
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
                label = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
            }
            if (!bg) { bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.06f, 0.05f, 0.07f, 0.96f)); bg.Apply(); }
            GUI.DrawTexture(win, bg);
            win = GUI.Window(4242, win, Draw, "TRICHE  —  F1 pour fermer");
        }

        bool B(string text) => GUILayout.Button(text, GUILayout.Height(26));

        float Slider(string name, float v, float min, float max, string unit)
        {
            GUILayout.Label($"{name} : <b>{v:0.##}</b> {unit}", label);
            return GUILayout.HorizontalSlider(v, min, max);
        }

        void Draw(int id)
        {
            var g = Game.I;
            var d = g.Data;
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("ARGENT & RESSOURCES", title);
            GUILayout.Label($"{d.credits} crédits  ·  {d.subsidies} subventions  ·  {d.water:0} L eau  ·  {d.hydrogen:0.0} kg H₂", label);
            GUILayout.BeginHorizontal();
            if (B("+1 000 crédits")) d.credits += 1000;
            if (B("+10 000 crédits")) d.credits += 10000;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (B("+1 000 subventions")) d.subsidies += 1000;
            if (B("+10 000 subventions")) d.subsidies += 10000;
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (B("+200 L d'eau")) d.water += 200;
            if (B("+50 kg H₂")) d.hydrogen += 50;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("ATMOSPHÈRE (pressions partielles)", title);
            d.o2 = Slider("O₂", d.o2, 0.1f, 2500f, $"Pa  ({g.Pct(d.o2):0.##} %)");
            d.n2 = Slider("N₂", d.n2, 1f, 6000f, $"Pa  ({g.Pct(d.n2):0.##} %)");
            d.co2 = Slider("CO₂", d.co2, 1f, 3000f, $"Pa  ({g.Pct(d.co2):0.##} %)");
            d.h2o = Slider("Vapeur d'eau", d.h2o, 0f, 800f, $"Pa  (humidité {g.Humidity:0} %)");
            d.nukeHeat = Slider("Réchauffement", d.nukeHeat, -20f, 120f, $"°C  (T = {g.TemperatureC:0.0} °C)");
            GUILayout.Label($"Pression {g.PressureKPa:0.000} kPa  ·  Terraformation {g.TerraformIndex * 100f:0} %", label);
            GUILayout.BeginHorizontal();
            if (B("Mars d'origine")) { d.co2 = 579f; d.o2 = 0.8f; d.n2 = 16.5f; d.ar = 11.6f; d.h2o = 0.2f; d.nukeHeat = 0f; }
            if (B("Mi-parcours")) { d.co2 = 450f; d.o2 = 130f; d.n2 = 600f; d.h2o = 40f; d.nukeHeat = 30f; }
            if (B("Terre (victoire)")) { d.co2 = 150f; d.o2 = 420f; d.n2 = 1400f; d.h2o = 160f; d.nukeHeat = 40f; }
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("ÉVÉNEMENTS", title);
            var ed = EventDirector.I;
            GUILayout.BeginHorizontal();
            if (B("Tempête")) ed.ForceStorm();
            if (B("Météorites")) ed.ForceMeteors();
            if (B("Signal ancien")) ed.ForceSignal();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (B("Nuage de CO")) ed.ForceCloud();
            if (B("+6 h")) d.dayTime = Mathf.Repeat(d.dayTime + 0.25f, 1f);
            if (B("Midi")) d.dayTime = 0.5f;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);
            GUILayout.Label("DÉBLOCAGES", title);
            if (B("Découvrir tous les trésors (+1 de chaque)"))
                foreach (var t in GameDB.Treasures) { SaveData.Add(d.inventory, t.id, 1); if (!d.discovered.Contains(t.id)) d.discovered.Add(t.id); }
            if (B("Toutes les améliorations au maximum"))
                foreach (var it in GameDB.Items)
                    if (it.kind == ItemKind.ToolUpgrade || it.kind == ItemKind.ShipUpgrade)
                        SaveData.Add(d.levels, it.id, it.maxLevel - g.Level(it.id));
            if (B("+2 commandes payées de chaque machine"))
                foreach (var it in GameDB.Items)
                    if (it.kind == ItemKind.Placeable && !it.hidden) SaveData.Add(d.stock, it.id, 2);
            if (B("Téléporter au vaisseau")) Object.FindAnyObjectByType<PlayerMotor>().Teleport(World.I.Builder.SpawnPos, 0f);

            GUILayout.Space(8);
            GUILayout.Label("CINÉMATIQUES", title);
            if (B("Lancer une comète d'ammoniac")) { open = false; UI.CheatOpen = false; UI.UpdateCursor(); CometSequence.Launch(); }
            if (B("Jouer la fin du jeu")) { open = false; UI.CheatOpen = false; EndingSequence.Begin(); }

            GUILayout.EndScrollView();
            if (GUI.changed) g.RaiseChanged();
            GUI.DragWindow(new Rect(0, 0, 10000, 24));
        }
    }
}
