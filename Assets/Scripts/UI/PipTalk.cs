using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// Talking to PIP ([E] facing him, once he runs): his radio console opens with what one can ask him - what's
    /// next, order equipment (his antenna), stay here / follow me, a top-up of propellant from his reserve, a joke.
    /// Clicked, or picked with the number keys; [Échap] or "Nothing, thanks" closes it. Every answer is his.
    public class PipTalk : MonoBehaviour
    {
        static PipTalk I;
        public static bool IsOpen => I;

        Rover pip;
        readonly List<Action> actions = new List<Action>();
        static readonly Color Teal = new Color(0.35f, 0.88f, 0.95f), Green = new Color(0.55f, 1f, 0.7f), Body = new Color(0.04f, 0.15f, 0.17f, 0.94f);

        public static void Open(Rover pip)
        {
            if (I || !pip || UI.Blocking) return;
            var go = new GameObject("PipTalk");
            I = go.AddComponent<PipTalk>();
            I.pip = pip;
            I.Build();
            UI.MenuOpen = true;
            UI.UpdateCursor();
            Sfx.Play(Sfx.Chatter, 0.3f, 0.2f);
        }

        public static void Close()
        {
            if (!I) return;
            Destroy(I.gameObject);
            I = null;
            UI.MenuOpen = false;
            UI.UpdateCursor();
        }

        static readonly string[] Greetings =
        {
            "Oui, commandant ? Je t'écoute de toutes mes antennes.|Yes, commander? I'm listening with all my antennas.",
            "Bip ! Tu m'as appelé ? Personne ne m'appelle jamais. Enfin si, toi.|Beep! You called? Nobody ever calls me. Well, you do.",
            "Canal ouvert. Parle, je note. Je note tout. C'est un peu mon problème.|Channel open. Talk, I'm taking notes. I take notes on everything. It's a bit of a problem.",
            "Présent ! Toujours présent. C'est contractuel.|Present! Always present. It's in the contract.",
        };

        void Build()
        {
            var d = Game.I.Data;
            var canvas = HUD.CreateCanvas("PipTalk", 30);
            canvas.transform.SetParent(transform, false);
            var panel = UI.Panel(canvas.transform, "Console", Body);
            panel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(720f, 0f));
            var fit = panel.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            UI.VList(panel.transform, 6f, new RectOffset(0, 0, 0, 16));
            panel.gameObject.AddComponent<Outline>().effectColor = new Color(Teal.r, Teal.g, Teal.b, 0.6f);

            // the radio header, as on his console
            var head = UI.Panel(panel.transform, "Header", Teal);
            head.sprite = null;
            UI.Size(head, -1, 28);
            var ht = UI.Label(head.transform, L.T("PIP-01 — LIAISON RADIO — CANAL 07", "PIP-01 — RADIO LINK — CHANNEL 07"), 14, new Color(0.03f, 0.12f, 0.14f), TextAnchor.MiddleLeft, FontStyle.Bold, false);
            ht.font = Codex.Mono;
            ht.rectTransform.Stretch(14, 0, 14, 0);

            string g = Greetings[UnityEngine.Random.Range(0, Greetings.Length)];
            string[] gp = g.Split('|');
            Line(panel.transform, "PIP> " + (L.En ? gp[1] : gp[0]), 16, Green, 48);
            string state = pip.IsDocked ? L.T("EN RECHARGE", "CHARGING") : pip.Homing ? L.T("RENTRE AU VAISSEAU", "HEADING HOME")
                         : d.pipStay ? L.T("ATTEND ICI", "WAITING HERE") : L.T("TE SUIT", "FOLLOWING");
            Line(panel.transform, L.T($"RÉSERVE D'ERGOLS {pip.Reserve:0.0} / {Rover.ReserveMax:0} KG   ·   MODE : {state}",
                                      $"PROPELLANT RESERVE {pip.Reserve:0.0} / {Rover.ReserveMax:0} KG   ·   MODE: {state}"), 13, new Color(1f, 1f, 1f, 0.55f), 22);

            var motor = ToolBelt.I ? ToolBelt.I.GetComponent<PlayerMotor>() : null;
            bool canLend = pip.Reserve > 0.05f && motor && motor.MaxFuel - motor.Fuel > 0.05f;
            Option(panel.transform, L.T("Quelle est la suite ?", "What's next?"), () => pip.NextStep(), true);
            Option(panel.transform, L.T("Commande du matériel (antenne).", "Order equipment (antenna)."), () => pip.OrderGear(), true);
            if (!pip.IsDocked)
                Option(panel.transform, d.pipStay || pip.Homing ? L.T("Suis-moi.", "Follow me.") : L.T("Reste ici.", "Stay here."),
                       d.pipStay || pip.Homing ? (Action)(() => pip.FollowMe()) : () => pip.StayHere(), true);
            Option(panel.transform, L.T($"Dépanne-moi en ergols.  ({pip.Reserve:0.0} kg)", $"Help me out with propellant.  ({pip.Reserve:0.0} kg)"), () => pip.LendFuel(), canLend || pip.Reserve < 0.05f);
            Option(panel.transform, L.T("Raconte-moi une blague.", "Tell me a joke."), () => pip.TellJoke(), true);
            Option(panel.transform, L.T("Rien, merci.", "Nothing, thanks."), null, true);
        }

        Text Line(Transform parent, string s, int size, Color c, float h)
        {
            var t = UI.Label(parent, s, size, c, TextAnchor.MiddleLeft);
            t.font = Codex.Mono;
            UI.Size(t, -1, h);
            var le = t.GetComponent<LayoutElement>();
            t.rectTransform.offsetMin = new Vector2(18f, 0f);
            var wrap = UI.Rect("Pad", parent);
            t.transform.SetParent(wrap, false);
            t.rectTransform.Stretch(18, 0, 18, 0);
            UI.Size(wrap, -1, h);
            return t;
        }

        void Option(Transform parent, string label, Action act, bool enabled)
        {
            int n = actions.Count + 1;
            actions.Add(enabled ? act ?? (() => { }) : null);
            var b = UI.Button(parent, $"  {n}   {label}", new Color(0.06f, 0.22f, 0.24f, 0.95f), () => Pick(n - 1), 17, enabled);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft;
            t.font = Codex.Mono;
            t.color = enabled ? Green : new Color(1f, 1f, 1f, 0.35f);
            var r = (RectTransform)b.transform;
            UI.Size(b, -1, 40);
            var wrap = UI.Rect("Row", parent);
            b.transform.SetParent(wrap, false);
            r.Stretch(16, 0, 16, 0);
            UI.Size(wrap, -1, 40);
        }

        void Pick(int i)
        {
            if (i < 0 || i >= actions.Count || actions[i] == null) return;
            var act = actions[i];
            Close();
            act();
        }

        void Update()
        {
            if (!pip) { Close(); return; }
            // walked away (or something else took the screen): the line is cut
            if (ToolBelt.I && (pip.transform.position - ToolBelt.I.transform.position).sqrMagnitude > 8f * 8f) { Close(); return; }
            for (int i = 0; i < actions.Count && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { Pick(i); return; }
        }
    }
}
