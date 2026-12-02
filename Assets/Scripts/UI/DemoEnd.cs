using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarsBloom
{
    /// The end of the Steam demo, once its last step (the ice crater) is done: what was achieved, what the full game
    /// holds, a word from PIP, and three choices: the store page (to add the game to a wishlist), keep exploring (the
    /// save goes on, the full game will pick it up), or back to the title. Shown once per save, when nothing else is
    /// on screen; the game waits behind it.
    public static class DemoEnd
    {
        static GameObject open;

        public static void ShowOnce()
        {
            var g = Game.I;
            if (!Demo.On || !g || g.Data.demoEndSeen || open) return;
            if (UI.Blocking || IntroSequence.Playing || Death.Running) return;      // (next frame, once the screen is clear)
            g.Data.demoEndSeen = true;
            g.Save();
            Show();
        }

        static void Show()
        {
            var g = Game.I;
            var d = g.Data;
            var canvas = HUD.CreateCanvas("DemoEnd", 40);
            open = canvas.gameObject;
            var bg = UI.Panel(canvas.transform, "DemoEnd", new Color(0.02f, 0.02f, 0.025f, 0.95f));
            bg.sprite = null;
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;

            var title = UI.Label(bg.transform, L.T("FIN DE LA DÉMO", "END OF THE DEMO"), 60, UI.Orange, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1200f, 76f));
            var sub = UI.Label(bg.transform, L.T("Mars Bloom · Organisation des Nations Ultra-pétillantes · rapport du Sol ", "Mars Bloom · Ultra-fizzy Nations · report of Sol ") + d.sol, 22, UI.Dim, TextAnchor.MiddleCenter);
            sub.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(1200f, 34f));

            // what was done
            int machines = 0;
            foreach (var pm in d.machines) { var def = GameDB.Item(pm.id); if (def != null && !def.network) machines++; }
            int min = Mathf.FloorToInt(d.playTime / 60f);
            string done = L.En
                ? $"<b>{min} min</b> on Mars   ·   <b>{d.discovered.Count}</b> treasures found   ·   <b>{machines}</b> machines installed   ·   <b>{d.waterMined:0} L</b> of ice mined\nOxygen <b>{g.Pct(d.o2):0.00} %</b>   ·   nitrogen <b>{g.Pct(d.n2):0.0} %</b>"
                : $"<b>{min} min</b> sur Mars   ·   <b>{d.discovered.Count}</b> trésors trouvés   ·   <b>{machines}</b> machines installées   ·   <b>{d.waterMined:0} L</b> de glace extraite\nOxygène <b>{g.Pct(d.o2):0.00} %</b>   ·   azote <b>{g.Pct(d.n2):0.0} %</b>";
            var doneT = UI.Label(bg.transform, done, 24, UI.Text, TextAnchor.MiddleCenter);
            doneT.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(1400f, 80f));

            // what the full game holds (nothing hidden: what the store page already says)
            var card = UI.Panel(bg.transform, "FullGame", UI.CardBg).MissionFrame();
            card.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1100f, 300f));
            var head = UI.Label(card.transform, L.T("DANS LE JEU COMPLET", "IN THE FULL GAME"), 22, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            head.font = Codex.Mono;
            head.rectTransform.Stretch(32f, 24f, 32f, 240f);
            string more = L.En
                ? "• 30 mission steps, until you can take off your helmet\n• The laser up to the Mk V plasma lance, the vacuum's three turbines, the 8-barrel bubble gun\n• Ammonia comets steered onto Mars, warheads on the polar caps, orbital bombs\n• The exploration rover, the jetpack, the bubble trees and a sky that finally turns blue"
                : "• 30 étapes de mission, jusqu'à pouvoir enlever son casque\n• Le laser jusqu'à la lance à plasma Mk V, les trois turbines de l'aspirateur, la mitrailleuse à bulles 8 canons\n• Des comètes d'ammoniac déviées sur Mars, des ogives sur les calottes polaires, des bombes orbitales\n• Le rover d'exploration, le jetpack, les arbres à bulles et un ciel qui finit par bleuir";
            var moreT = UI.Label(card.transform, more, 21, UI.Text, TextAnchor.UpperLeft);
            moreT.rectTransform.Stretch(32f, 72f, 32f, 24f);

            var pip = UI.Label(bg.transform, L.T("<i>PIP : « Fin de la démo. Je reste garé ici, je t'attends. Pas longtemps, hein ? Si, longtemps. Je suis un robot, j'ai tout mon temps. Mais pas toute ma patience. »</i>",
                                                  "<i>PIP: \"End of the demo. I'll stay parked right here and wait for you. Not for long, right? Fine, for long. I'm a robot, I have all the time in the world. Not all the patience, though.\"</i>"),
                20, UI.Gold, TextAnchor.MiddleCenter);
            pip.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(1300f, 60f));

            var wish = UI.Button(bg.transform, L.T("AJOUTER À MA LISTE DE SOUHAITS", "ADD TO MY WISHLIST"), UI.Orange * 0.8f, () => Application.OpenURL(Demo.StoreUrl), 24);
            ((RectTransform)wish.transform).Place(new Vector2(0.5f, 0f), new Vector2(-440f, 140f), new Vector2(420f, 66f));
            var keep = UI.Button(bg.transform, L.T("CONTINUER À EXPLORER", "KEEP EXPLORING"), new Color(0.25f, 0.25f, 0.27f), Close, 24);
            ((RectTransform)keep.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(420f, 66f));
            var menu = UI.Button(bg.transform, L.T("MENU PRINCIPAL", "MAIN MENU"), new Color(0.25f, 0.25f, 0.27f), ToTitle, 24);
            ((RectTransform)menu.transform).Place(new Vector2(0.5f, 0f), new Vector2(440f, 140f), new Vector2(420f, 66f));
            var note = UI.Label(bg.transform, L.T("Ta partie est sauvegardée : le jeu complet la reprendra exactement là où tu t'arrêtes.",
                                                  "Your game is saved: the full game will pick it up exactly where you stop."), 18, UI.Dim, TextAnchor.MiddleCenter);
            note.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1200f, 30f));

            Sfx.Play(Sfx.Fanfare, 0.5f);
            Time.timeScale = 0f;                 // the game waits behind the screen (the suit, the storms)
            UI.MenuOpen = true;
            UI.UpdateCursor();
        }

        static void Close()
        {
            if (open) Object.Destroy(open);
            open = null;
            Time.timeScale = 1f;
            UI.MenuOpen = false;
            UI.UpdateCursor();
        }

        static void ToTitle()
        {
            Game.I.Save();
            Close();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
