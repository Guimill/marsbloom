using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace MarsBloom
{
    /// In-game overlay: atmosphere readout, currencies, hotbar, scanner, prompts, notifications, banners.
    public class HUD : MonoBehaviour
    {
        public static Canvas CreateCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Settings.ReferenceResolution;     // options: interface size
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        Transform root;
        Text o2Text, n2Text, tempText, indexText, resourcesText;
        // the gas the bubbles just added: "+0.004 %" by the value and a light sweeping along the bar (like the
        // suit's recharge), so that blowing bubbles reads as filling the sky
        Text o2Gain, n2Gain;
        RectTransform o2Glint, n2Glint;
        float o2GainV, n2GainV, o2GainAt = -99f, n2GainAt = -99f, lastO2 = -1f, lastN2 = -1f;
        static float bubbledAt = -99f;
        /// A bubble let its gas go into the sky (the HUD shows what it added).
        public static void Bubbled() => bubbledAt = Time.time;
        RectTransform o2Fill, n2Fill, indexFill;
        Text creditsText, subsText;
        Text contractsText, statusText;
        Transform hotbar;
        CanvasGroup hotbarGroup;
        Text stowedText;
        float hotbarK = 1f, insideSince = -99f;
        bool wasInside;
        string hotbarSig;
        // the texts that change slowly are rebuilt ten times a second (not every frame: no garbage, the same look)
        float nextText;
        readonly StringBuilder textSb = new StringBuilder(256), sigSb = new StringBuilder(128);
        PlayerMotor motorCached;
        readonly List<(Image bg, Text key, Text count, RawImage pic, GameObject frame)> hotbarSlots = new List<(Image, Text, Text, RawImage, GameObject)>();
        Text prompt, scanner, hint, countdown;
        Image holdBack; RectTransform holdFill;
        // the cable actions' key caps, over the prompt (the one place keys are shown)
        RectTransform keysRow;
        readonly List<(string key, string label)> keyList = new List<(string, string)>();
        string keysSig = "";
        // the suit's ergols gauge (bottom left, like a power armour's core gauge)
        GameObject suitPanel;
        Image suitBg;
        Outline suitEdge;
        Text suitHead, suitStatus, suitPct, suitUnit, suitLine;
        Image[] suitSegs;
        const int SuitSegs = 20;
        // the mining tank (under the crosshair while aiming at ice, mining or emptying; it fades away after)
        CanvasGroup tankGroup;
        Outline tankEdge;
        Text tankHead, tankStatus, tankLitres, tankGainText, tankChain;
        Image[] tankSegs;
        const int TankSegs = 20;
        float tankLast = -1f, tankShown, tankFillAt = -99f, tankDrainAt = -99f, tankGain, tankGainAt = -99f;
        static readonly Color IceBlue = new Color(0.55f, 0.88f, 1f);
        // the propellant being made at the water station (same place, same build as the mining tank: water drains,
        // propellant fills, segment by segment)
        CanvasGroup ergGroup;
        Outline ergEdge;
        Text ergStatus, ergKg, ergWater, ergChain;
        Image[] ergSegs;
        float ergShown;
        static readonly Color ErgOrange = new Color(1f, 0.62f, 0.15f);
        Transform feed;
        readonly List<(Text t, float time)> feedItems = new List<(Text, float)>();
        CanvasGroup bannerGroup;
        Text bannerTitle, bannerSub;
        float bannerUntil;
        readonly Queue<(string, string, Color)> bannerQueue = new Queue<(string, string, Color)>();

        void Start()
        {
            BuildUI();
            Game.I.Notified += Push;
            Game.I.QuestNotified += (m, c) => { questMsg = m; questColor = c; questUntil = Time.time + 7f; };
            // nothing pops in the middle of the screen: banners become entries of the message log (right column)
            Game.I.Banner += (t, s, c) => Push($"<b>{t}</b>  {s}", c);
        }

        void BuildUI()
        {
            root = CreateCanvas("HUD", 0).transform;
            BuildAtmosphere();
            BuildCurrencies();
            BuildHotbar();
            BuildCenter();
            BuildFeed();
            BuildBanner();
            BuildContracts();
        }

        /// The language changed: the HUD rebuilt in the new one.
        public void Relocalize()
        {
            if (root) UI.Retire(root.gameObject);
            hotbarSlots.Clear();
            feedItems.Clear();
            hotbarSig = null;
            nextText = 0f;
            BuildUI();
        }

        string questMsg;
        Color questColor;
        float questUntil;

        void OnDestroy()
        {
            if (Game.I) Game.I.Notified -= Push;
        }

        // --------------------------------------------------------- builders

        /// Beside a gas value: the "+x %" just added, and a glint that sweeps its bar while it is being added.
        Text GainLabel(Text val, Color c, out RectTransform glint)
        {
            var row = val.transform.parent;
            var t = UI.Label(row, "", 16, c, TextAnchor.UpperLeft, FontStyle.Bold);
            t.rectTransform.Place(new Vector2(0f, 1f), new Vector2(140f, -2f), new Vector2(120f, 24f));
            var bar = row.Find("Bar");
            glint = null;
            if (bar)
            {
                var g = UI.Panel(bar, "Glint", new Color(c.r, c.g, c.b, 0f));
                g.sprite = null;
                g.raycastTarget = false;
                glint = g.rectTransform;
                glint.anchorMin = new Vector2(0f, 0f); glint.anchorMax = new Vector2(0f, 1f);
                glint.pivot = new Vector2(0.5f, 0.5f);
                glint.sizeDelta = new Vector2(46f, 2f);
            }
            return t;
        }

        void UpdateGain(float now, ref float last, ref float gain, ref float gainAt, Text label, RectTransform glint)
        {
            if (last < 0f) last = now;
            float delta = now - last;
            last = now;
            float t = Time.time;
            if (delta > 0f && t - bubbledAt < 0.3f)
            {
                if (t - gainAt > 2f) gain = 0f;
                gain += delta;
                gainAt = t;
            }
            float age = t - gainAt;
            float a = age < 2f ? 1f : Mathf.Clamp01(1f - (age - 2f) / 0.8f);
            if (label)
            {
                label.text = a > 0f ? $"▲ +{(gain < 0.001f ? gain.ToString("0.0000") : gain.ToString("0.000"))} %" : "";
                var c = label.color; label.color = new Color(c.r, c.g, c.b, a);
                label.rectTransform.anchoredPosition = new Vector2(140f, -2f + Mathf.Min(age, 2f) * 2f);
            }
            if (glint)
            {
                // the sweep: a bright band running along the bar, as long as gas keeps coming
                float w = ((RectTransform)glint.parent).rect.width;
                glint.anchoredPosition = new Vector2(Mathf.Repeat(t * 260f, w + 46f) - 23f, 0f);
                var gi = glint.GetComponent<Image>();
                var gc = gi.color; gi.color = new Color(gc.r, gc.g, gc.b, age < 0.5f ? 0.9f : Mathf.Clamp01(1f - (age - 0.5f) / 0.5f) * 0.9f);
            }
        }

        Text Row(Transform parent, string label, Color c, out RectTransform fill, bool bar = true)
        {
            var row = UI.Rect("Row", parent);
            UI.Size(row, -1, bar ? 46 : 28);
            var name = UI.Label(row, label, 20, UI.Dim);
            name.rectTransform.Place(new Vector2(0, 1), Vector2.zero, new Vector2(150, 26));
            var val = UI.Label(row, "", 22, c, TextAnchor.UpperRight, FontStyle.Bold);
            val.rectTransform.Place(new Vector2(1, 1), Vector2.zero, new Vector2(230, 26));
            fill = null;
            if (bar)
            {
                var back = UI.Bar(row, "Bar", new Color(1, 1, 1, 0.1f), c, out fill);
                back.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 4), new Vector2(380, 8));
            }
            return val;
        }

        void BuildAtmosphere()
        {
            // compact: the goals as bars, the climate on one line (the details are in the journal [J])
            var panel = UI.Panel(root, "Atmosphere", UI.PanelBg).MissionFrame();
            panel.rectTransform.Place(new Vector2(0, 1), new Vector2(52, -50), new Vector2(420, 190));
            UI.VList(panel.transform, 2, new RectOffset(20, 20, 12, 12));
            indexText = Row(panel.transform, (L.En ? "Terraforming" : "Terraformation"), UI.Gold, out indexFill);
            o2Text = Row(panel.transform, (L.En ? "Oxygen O₂" : "Oxygène O₂"), new Color(0.5f, 0.85f, 1f), out o2Fill);
            n2Text = Row(panel.transform, (L.En ? "Nitrogen N₂" : "Azote N₂"), new Color(0.85f, 0.75f, 1f), out n2Fill);
            o2Gain = GainLabel(o2Text, new Color(0.6f, 0.92f, 1f), out o2Glint);
            n2Gain = GainLabel(n2Text, new Color(0.9f, 0.8f, 1f), out n2Glint);
            lastO2 = lastN2 = -1f;
            tempText = UI.Label(panel.transform, "", 18, UI.Text, TextAnchor.MiddleLeft);
            UI.Size(tempText, -1, 26);
        }

        void BuildCurrencies()
        {
            var panel = UI.Panel(root, "Currencies", UI.PanelBg).MissionFrame();
            panel.rectTransform.Place(new Vector2(1, 1), new Vector2(-52, -50), new Vector2(380, 128));
            UI.VList(panel.transform, 0, new RectOffset(20, 20, 10, 10));
            creditsText = UI.Label(panel.transform, "", 24, UI.Orange, TextAnchor.MiddleRight, FontStyle.Bold);
            UI.Size(creditsText, -1, 34);
            subsText = UI.Label(panel.transform, "", 24, UI.Blue, TextAnchor.MiddleRight, FontStyle.Bold);
            UI.Size(subsText, -1, 34);
            resourcesText = UI.Label(panel.transform, "", 19, UI.Text, TextAnchor.MiddleRight, FontStyle.Bold);
            UI.Size(resourcesText, -1, 30);
        }

        void BuildContracts()
        {
            // mission orders: the current step of the mission (with its progress) and the next ones, in order.
            // The UN contracts live in the journal [J]; only their count is recalled here.
            var panel = UI.Panel(root, "Contracts", UI.PanelBg).MissionFrame();
            panel.rectTransform.Place(new Vector2(1, 1), new Vector2(-52, -190), new Vector2(380, 176));
            var title = UI.Label(panel.transform, (L.En ? "MISSION ORDERS" : "ORDRES DE MISSION"), 16, UI.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            title.rectTransform.Stretch(16, 0, 16, 8);
            contractsText = UI.Label(panel.transform, "", 15, UI.Text, TextAnchor.UpperLeft);
            contractsText.rectTransform.Stretch(16, 6, 16, 30);

            statusText = UI.Label(root, "", 22, UI.Text, TextAnchor.UpperCenter, FontStyle.Bold);
            statusText.rectTransform.Place(new Vector2(0, 1), new Vector2(56, -252), new Vector2(420, 26));
            statusText.alignment = TextAnchor.UpperLeft;
            statusText.fontSize = 17;
        }

        void BuildHotbar()
        {
            var r = UI.Rect("Hotbar", root);
            r.Place(new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1000, 112));
            UI.HList(r, 12, TextAnchor.LowerCenter);
            hotbar = r;
            hotbarGroup = r.gameObject.AddComponent<CanvasGroup>();
            hotbarGroup.blocksRaycasts = false;
            hotbarGroup.interactable = false;
            // inside the lander the tools stay stowed: the cards slide down and fade, and this says why
            stowedText = UI.Label(root, L.T("OUTILS RANGÉS  ·  PAS D'OUTILS DANS LE VAISSEAU", "TOOLS STOWED  ·  NO TOOLS INSIDE THE LANDER"),
                14, new Color(1f, 0.78f, 0.5f), TextAnchor.MiddleCenter, FontStyle.Bold);
            stowedText.font = Codex.Mono;
            stowedText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(700f, 22f));
            stowedText.color = new Color(1f, 0.78f, 0.5f, 0f);
        }

        void RebuildHotbar()
        {
            foreach (Transform c in hotbar) Destroy(c.gameObject);
            hotbarSlots.Clear();
            var slots = ToolBelt.I.Slots;
            // tool cards: the tool's 3D picture, the key number in the corner, nothing else
            for (int i = 0; i < slots.Count; i++)
            {
                var bg = UI.Panel(hotbar, "Slot", UI.PanelBg);
                bg.sprite = null;
                UI.Size(bg, 128, 104);
                var o = bg.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(1f, 0.55f, 0.2f, 0.22f);
                o.effectDistance = new Vector2(1f, -1f);
                var pic = DeployView.Pic(bg.transform, Thumbs.ForSlot(slots[i]), 6f);
                var frame = UI.Rect("Selected", bg.transform);
                frame.Stretch();
                Codex.Brackets(frame, 18f);
                var key = UI.Label(bg.transform, (i + 1).ToString(), 15, UI.Dim, TextAnchor.UpperLeft, FontStyle.Bold);
                key.font = Codex.Mono;
                key.rectTransform.Stretch(8, 4, 8, 4);
                var count = UI.Label(bg.transform, "", 14, UI.Text, TextAnchor.LowerRight, FontStyle.Bold);
                count.font = Codex.Mono;
                count.rectTransform.Stretch(8, 4, 8, 4);
                hotbarSlots.Add((bg, key, count, pic, frame.gameObject));
            }
        }

        void BuildCenter()
        {
            var cross = UI.Panel(root, "Crosshair", new Color(1, 1, 1, 0.8f));
            cross.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));
            cross.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            // tool hints and [E] prompts: one line at the bottom, just above the tool bar (nothing in the middle)
            prompt = UI.Label(root, "", 17, UI.Text, TextAnchor.LowerCenter, FontStyle.Bold);
            prompt.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 176), new Vector2(1100, 26));
            prompt.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.7f);

            keysRow = UI.Rect("CableKeys", root);
            keysRow.Place(new Vector2(0.5f, 0f), new Vector2(0f, 214f), new Vector2(900f, 34f));
            UI.HList(keysRow, 22f, TextAnchor.MiddleCenter);
            keysSig = "";

            holdBack = UI.Bar(root, "Hold", new Color(0, 0, 0, 0.5f), UI.Gold, out holdFill);
            holdBack.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 206), new Vector2(260, 8));

            scanner = UI.Label(root, "", 20, new Color(0.5f, 1f, 0.8f), TextAnchor.LowerLeft, FontStyle.Bold);
            scanner.rectTransform.Place(new Vector2(0, 0), new Vector2(58, 196), new Vector2(250, 40));

            BuildSuitGauge();
            BuildMiningTank();
            BuildErgolsGauge();

            hint = UI.Label(root, "", 16, UI.Dim, TextAnchor.LowerCenter);      // (the keys are listed in the pause menu)
            hint.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 2), new Vector2(1400, 22));

            countdown = UI.Label(root, "", 30, UI.Red, TextAnchor.UpperLeft, FontStyle.Bold);
            countdown.rectTransform.Place(new Vector2(0, 1), new Vector2(56, -310), new Vector2(420, 40));
        }

        /// Bottom left: the suit's ergols. A big percentage, a segmented bar, the autonomy left; red and blinking
        /// when low, a cyan sweep while refilling, the emergency oxygen countdown once empty.
        void BuildSuitGauge()
        {
            suitBg = UI.Panel(root, "SuitErgols", new Color(0.05f, 0.05f, 0.06f, 0.78f));
            suitBg.sprite = null;
            suitBg.raycastTarget = false;
            suitBg.rectTransform.Place(new Vector2(0f, 0f), new Vector2(52f, 34f), new Vector2(404f, 116f));
            suitEdge = suitBg.gameObject.AddComponent<Outline>();
            suitEdge.effectColor = new Color(1f, 0.55f, 0.2f, 0.35f);
            suitEdge.effectDistance = new Vector2(1f, -1f);
            Codex.Brackets(suitBg.transform, 16f);
            var t = suitBg.transform;
            suitHead = UI.Label(t, (L.En ? "PROPELLANT · LIFE SUPPORT" : "ERGOLS · SURVIE"), 13, new Color(1f, 0.7f, 0.4f), TextAnchor.UpperLeft, FontStyle.Bold);
            suitHead.font = Codex.Mono;
            suitHead.rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(230f, 18f));
            suitStatus = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperRight, FontStyle.Bold);
            suitStatus.font = Codex.Mono;
            suitStatus.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, -8f), new Vector2(160f, 18f));
            suitPct = UI.Label(t, "", 40, UI.Orange, TextAnchor.UpperLeft, FontStyle.Bold);
            suitPct.rectTransform.Place(new Vector2(0f, 1f), new Vector2(12f, -26f), new Vector2(110f, 50f));
            suitUnit = UI.Label(t, "", 12, Codex.Faint, TextAnchor.UpperLeft, FontStyle.Bold);
            suitUnit.font = Codex.Mono;
            suitUnit.rectTransform.Place(new Vector2(0f, 1f), new Vector2(15f, -74f), new Vector2(110f, 16f));
            // segmented bar
            var bar = UI.Rect("Segments", t);
            bar.Place(new Vector2(0f, 1f), new Vector2(128f, -32f), new Vector2(262f, 34f));
            suitSegs = new Image[SuitSegs];
            for (int i = 0; i < SuitSegs; i++)
            {
                var s = UI.Panel(bar, "Seg", Color.white);
                s.sprite = null;
                s.raycastTarget = false;
                s.rectTransform.Place(new Vector2(0f, 1f), new Vector2(i * 13.1f, 0f), new Vector2(10f, 34f));
                suitSegs[i] = s;
            }
            for (int k = 0; k <= 4; k++)       // ticks under the bar: 0, 25, 50, 75, 100 %
            {
                var tick = UI.Panel(t, "Tick", new Color(1f, 1f, 1f, 0.35f));
                tick.sprite = null;
                tick.rectTransform.Place(new Vector2(0f, 1f), new Vector2(128f + k * (SuitSegs * 13.1f - 3.1f) / 4f, -70f), new Vector2(2f, 6f));
            }
            suitLine = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperLeft);
            suitLine.font = Codex.Mono;
            suitLine.rectTransform.Place(new Vector2(0f, 1f), new Vector2(128f, -80f), new Vector2(268f, 30f));
            suitPanel = suitBg.gameObject;
            suitPanel.SetActive(false);
        }

        /// The cable actions of what is aimed at (and the cable in hand), as key caps: a little light key with its
        /// letter, and what it does. Rebuilt only when the list changes.
        void UpdateCableKeys(ToolBelt belt)
        {
            keyList.Clear();
            if (!LunarRover.Driving)
            {
                if (belt.Target is ICableKeys ck) ck.CableKeys(keyList);
                if (FuelNetwork.Carrying >= 0 && !keyList.Exists(k => k.key == "R")) keyList.Add(("R", L.T("lâcher le câble", "drop the cable")));
            }
            var sb = sigSb.Clear();
            foreach (var (k, l) in keyList) sb.Append(k).Append(':').Append(l).Append('|');
            string sig = sb.ToString();
            if (sig == keysSig) return;
            keysSig = sig;
            for (int i = keysRow.childCount - 1; i >= 0; i--) Destroy(keysRow.GetChild(i).gameObject);
            foreach (var (k, l) in keyList)
            {
                var item = UI.Rect("Key", keysRow);
                UI.HList(item, 8f, TextAnchor.MiddleCenter);
                // the key cap: a dark rim under a light top, the letter in the middle
                var cap = UI.Panel(item, "Cap", new Color(0.32f, 0.3f, 0.28f, 0.95f));
                cap.raycastTarget = false;
                UI.Size(cap, 32f, 32f);
                var top = UI.Panel(cap.transform, "Top", new Color(0.95f, 0.93f, 0.88f));
                top.raycastTarget = false;
                top.rectTransform.Stretch(2f, 4f, 2f, 1f);
                var letter = UI.Label(top.transform, k, 18, new Color(0.16f, 0.14f, 0.13f), TextAnchor.MiddleCenter, FontStyle.Bold, false);
                letter.font = Codex.Mono;
                letter.rectTransform.Stretch();
                var lab = UI.Label(item, l, 17, new Color(1f, 0.86f, 0.62f), TextAnchor.MiddleLeft, FontStyle.Bold);
                UI.Size(lab, Mathf.Max(60f, l.Length * 9f + 10f), 32f);
            }
        }

        /// Under the crosshair: the suit's mining tank, so that mining reads as what it is - the ice melts into the
        /// tank, the tank goes to the lander's hopper, the station makes propellant of it. Its litres, a segmented
        /// bar, the litres just gained, and that chain with the current link lit. Only there while it matters.
        void BuildMiningTank()
        {
            var bg = UI.Panel(root, "MiningTank", new Color(0.03f, 0.06f, 0.08f, 0.74f));
            bg.sprite = null;
            bg.raycastTarget = false;
            bg.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(440f, 108f));
            tankEdge = bg.gameObject.AddComponent<Outline>();
            tankEdge.effectColor = new Color(IceBlue.r, IceBlue.g, IceBlue.b, 0.4f);
            tankEdge.effectDistance = new Vector2(1f, -1f);
            Codex.Brackets(bg.transform, 14f);
            tankGroup = bg.gameObject.AddComponent<CanvasGroup>();
            tankGroup.alpha = 0f;
            tankGroup.blocksRaycasts = false;
            tankGroup.interactable = false;
            var t = bg.transform;
            tankHead = UI.Label(t, L.T("CUVE DE MINAGE", "MINING TANK"), 13, IceBlue, TextAnchor.UpperLeft, FontStyle.Bold);
            tankHead.font = Codex.Mono;
            tankHead.rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(220f, 18f));
            tankStatus = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperRight, FontStyle.Bold);
            tankStatus.font = Codex.Mono;
            tankStatus.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, -8f), new Vector2(200f, 18f));
            tankLitres = UI.Label(t, "", 32, IceBlue, TextAnchor.UpperLeft, FontStyle.Bold);
            tankLitres.rectTransform.Place(new Vector2(0f, 1f), new Vector2(12f, -26f), new Vector2(136f, 42f));
            tankGainText = UI.Label(t, "", 14, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            tankGainText.font = Codex.Mono;
            tankGainText.rectTransform.Place(new Vector2(0f, 1f), new Vector2(15f, -70f), new Vector2(130f, 18f));
            var bar = UI.Rect("Segments", t);
            bar.Place(new Vector2(0f, 1f), new Vector2(152f, -32f), new Vector2(274f, 26f));
            tankSegs = new Image[TankSegs];
            for (int i = 0; i < TankSegs; i++)
            {
                var s = UI.Panel(bar, "Seg", Color.white);
                s.sprite = null;
                s.raycastTarget = false;
                s.rectTransform.Place(new Vector2(0f, 1f), new Vector2(i * 13.7f, 0f), new Vector2(10.5f, 26f));
                tankSegs[i] = s;
            }
            tankChain = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperLeft);
            tankChain.rectTransform.Place(new Vector2(0f, 1f), new Vector2(152f, -62f), new Vector2(278f, 40f));
        }

        void UpdateMiningTank(Game g, SaveData d)
        {
            float now = Time.time, dt = Time.deltaTime, c = d.carried, cap = g.CarryCapacity;
            if (tankLast < 0f) tankLast = c;
            float delta = c - tankLast;
            tankLast = c;
            if (delta > 0.0001f)
            {
                if (now - tankGainAt > 1.5f) tankGain = 0f;
                tankGain += delta;
                tankGainAt = tankFillAt = now;
            }
            else if (delta < -0.0001f) tankDrainAt = now;
            bool filling = now - tankFillAt < 0.6f, draining = now - tankDrainAt < 0.6f, full = c > 0f && g.CarryRoom <= 0.01f;
            bool aiming = now - ToolBelt.AimIceAt < 0.3f;
            bool show = PlayerMotor.SuitOnline && (aiming || now - tankFillAt < 4f || now - tankDrainAt < 3f);
            var ws = WaterStation.I;
            if (ws && (ws.Busy || now - ws.DoneAt < 2.5f)) show = false;            // the propellant gauge has the spot
            tankShown = Mathf.MoveTowards(tankShown, show ? 1f : 0f, dt * (show ? 6f : 1.2f));
            tankGroup.alpha = tankShown;
            if (tankShown <= 0f) return;

            bool blink = Mathf.Repeat(now, 0.6f) < 0.35f;
            Color orange = new Color(1f, 0.62f, 0.22f), faint = new Color(1f, 1f, 1f, 0.07f);
            float k = cap > 0f ? Mathf.Clamp01(c / cap) : 0f;
            int lit = Mathf.CeilToInt(k * TankSegs - 0.001f);
            int sweep = Mathf.FloorToInt(now * 14f);
            for (int i = 0; i < TankSegs; i++)
            {
                Color col;
                if (i < lit)
                {
                    col = full ? (blink ? orange : new Color(orange.r, orange.g, orange.b, 0.55f)) : IceBlue;
                    if (filling && i == lit - 1) col = Color.white;                                  // the litre arriving
                    if (draining && lit > 0 && i == lit - 1 - sweep % lit) col = new Color(1f, 0.8f, 0.5f);   // running out
                }
                else col = faint;
                tankSegs[i].color = col;
            }
            tankEdge.effectColor = full ? new Color(1f, 0.55f, 0.2f, blink ? 0.9f : 0.35f) : new Color(IceBlue.r, IceBlue.g, IceBlue.b, filling ? 0.8f : 0.4f);

            tankLitres.text = $"{c:0}<size=15><color=#ffffff88> / {cap:0} L</color></size>";
            tankLitres.color = full ? orange : IceBlue;
            tankGainText.text = now - tankGainAt < 1.5f ? $"+{tankGain:0.0} L" : "";
            tankStatus.text = draining ? UI.Col(L.T("VIDANGE  ▲", "EMPTYING  ▲"), new Color(1f, 0.8f, 0.5f))
                : full ? UI.Col(L.T("PLEINE !", "FULL!"), blink ? orange : UI.Text)
                : filling ? UI.Col(L.T("REMPLISSAGE  ▼", "FILLING  ▼"), IceBlue)
                : "";

            // the chain, its current link lit, and in a few words what to do
            int stage = draining ? 3 : full ? 2 : 1;
            string[] links = { L.T("GLACE", "ICE"), L.T("CUVE", "TANK"), L.T("TRÉMIE", "HOPPER"), L.T("ERGOLS", "PROPELLANT") };
            var sb = textSb.Clear();
            for (int i = 0; i < links.Length; i++)
            {
                if (i > 0) sb.Append("<color=#ffffff55>  ›  </color>");
                if (i == stage) sb.Append("<b>").Append(UI.Col(links[i], stage == 2 ? (blink ? orange : UI.Text) : stage == 3 ? new Color(1f, 0.8f, 0.5f) : IceBlue)).Append("</b>");
                else sb.Append("<color=#ffffff77>").Append(links[i]).Append("</color>");
            }
            sb.Append('\n').Append(draining ? L.T("<color=#ffffffaa>la station en fera des ergols</color>", "<color=#ffffffaa>the station turns it into propellant</color>")
                : full ? UI.Col(L.T("vide-la à la trémie du vaisseau", "empty it at the lander's hopper"), orange)
                : L.T("<color=#ffffffaa>la glace fondue remplit ta cuve</color>", "<color=#ffffffaa>the melted ice fills your tank</color>"));
            tankChain.text = sb.ToString();
        }

        /// Under the crosshair while the water station works: the batch's water draining on the left, the propellant
        /// filling on the right, in segments like the mining tank, and the chain EAU > ELECTROLYSE > ERGOLS with
        /// what it is for. It stays a moment after, showing what was made, then fades.
        void BuildErgolsGauge()
        {
            var bg = UI.Panel(root, "ErgolsGauge", new Color(0.08f, 0.05f, 0.02f, 0.78f));
            bg.sprite = null;
            bg.raycastTarget = false;
            bg.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(440f, 108f));
            ergEdge = bg.gameObject.AddComponent<Outline>();
            ergEdge.effectColor = new Color(ErgOrange.r, ErgOrange.g, ErgOrange.b, 0.5f);
            ergEdge.effectDistance = new Vector2(1f, -1f);
            Codex.Brackets(bg.transform, 14f);
            ergGroup = bg.gameObject.AddComponent<CanvasGroup>();
            ergGroup.alpha = 0f;
            ergGroup.blocksRaycasts = false;
            ergGroup.interactable = false;
            var t = bg.transform;
            var head = UI.Label(t, L.T("FABRICATION D'ERGOLS", "MAKING PROPELLANT"), 13, ErgOrange, TextAnchor.UpperLeft, FontStyle.Bold);
            head.font = Codex.Mono;
            head.rectTransform.Place(new Vector2(0f, 1f), new Vector2(14f, -8f), new Vector2(240f, 18f));
            ergStatus = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperRight, FontStyle.Bold);
            ergStatus.font = Codex.Mono;
            ergStatus.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, -8f), new Vector2(180f, 18f));
            ergKg = UI.Label(t, "", 32, ErgOrange, TextAnchor.UpperLeft, FontStyle.Bold);
            ergKg.rectTransform.Place(new Vector2(0f, 1f), new Vector2(12f, -26f), new Vector2(140f, 42f));
            ergWater = UI.Label(t, "", 14, IceBlue, TextAnchor.UpperLeft, FontStyle.Bold);
            ergWater.font = Codex.Mono;
            ergWater.rectTransform.Place(new Vector2(0f, 1f), new Vector2(15f, -70f), new Vector2(136f, 18f));
            var bar = UI.Rect("Segments", t);
            bar.Place(new Vector2(0f, 1f), new Vector2(152f, -32f), new Vector2(274f, 26f));
            ergSegs = new Image[TankSegs];
            for (int i = 0; i < TankSegs; i++)
            {
                var s = UI.Panel(bar, "Seg", Color.white);
                s.sprite = null;
                s.raycastTarget = false;
                s.rectTransform.Place(new Vector2(0f, 1f), new Vector2(i * 13.7f, 0f), new Vector2(10.5f, 26f));
                ergSegs[i] = s;
            }
            ergChain = UI.Label(t, "", 13, UI.Text, TextAnchor.UpperLeft);
            ergChain.rectTransform.Place(new Vector2(0f, 1f), new Vector2(152f, -62f), new Vector2(278f, 40f));
        }

        void UpdateErgolsGauge()
        {
            var ws = WaterStation.I;
            float now = Time.time;
            bool show = ws && ws.BusyErgols && PlayerMotor.SuitOnline && (ws.Busy || now - ws.DoneAt < 2.5f);
            ergShown = Mathf.MoveTowards(ergShown, show ? 1f : 0f, Time.deltaTime * (show ? 6f : 1.5f));
            ergGroup.alpha = ergShown;
            if (ergShown <= 0f || !ws) return;
            bool busy = ws.Busy, blink = Mathf.Repeat(now, 0.5f) < 0.3f;
            float k = busy ? ws.BatchProgress : 1f;
            // the segments: propellant (orange) climbing from the left, the water still to turn (blue) on the right
            int lit = Mathf.FloorToInt(k * TankSegs + 0.0001f);
            for (int i = 0; i < TankSegs; i++)
            {
                Color col = i < lit ? ErgOrange : new Color(IceBlue.r, IceBlue.g, IceBlue.b, 0.35f);
                if (busy && i == lit) col = blink ? Color.white : ErgOrange;                       // the segment being made
                if (!busy) col = blink && now - ws.DoneAt < 1.2f ? Color.white : ErgOrange;         // done: a flash
                ergSegs[i].color = col;
            }
            ergEdge.effectColor = new Color(ErgOrange.r, ErgOrange.g, ErgOrange.b, busy ? (blink ? 0.9f : 0.5f) : 0.6f);
            ergKg.text = $"+{ws.BatchMade:0.00}<size=15><color=#ffffff88> kg</color></size>";
            float water = ws.BatchWater * (1f - k);
            ergWater.text = busy ? L.T($"eau  {water:0} L  ▼", $"water  {water:0} L  ▼") : L.T("eau  0 L", "water  0 L");
            ergStatus.text = busy ? UI.Col(L.T($"ÉLECTROLYSE  {k * 100f:0} %", $"ELECTROLYSIS  {k * 100f:0} %"), ErgOrange)
                                  : UI.Col(L.T("TERMINÉ !", "DONE!"), new Color(0.6f, 1f, 0.6f));
            int stage = busy ? 1 : 2;
            string[] links = { L.T("EAU", "WATER"), L.T("ÉLECTROLYSE", "ELECTROLYSIS"), L.T("ERGOLS", "PROPELLANT") };
            var sb = textSb.Clear();
            for (int i = 0; i < links.Length; i++)
            {
                if (i > 0) sb.Append("<color=#ffffff55>  ›  </color>");
                if (i == stage) sb.Append("<b>").Append(UI.Col(links[i], ErgOrange)).Append("</b>");
                else sb.Append("<color=#ffffff77>").Append(links[i]).Append("</color>");
            }
            sb.Append('\n').Append(busy ? L.T("<color=#ffffffaa>l'hydrogène part au vaisseau, l'oxygène dans l'air</color>",
                                               "<color=#ffffffaa>hydrogen to the lander, oxygen into the air</color>")
                                         : UI.Col(L.T("ton air et le carburant des machines", "your air and the machines' fuel"), new Color(1f, 0.85f, 0.6f)));
            ergChain.text = sb.ToString();
        }

        /// In a narrow window (4:3, portrait) the tool cards reach the suit gauge: the gauge (and the scanner
        /// line above it) then sits above the cards instead of under them.
        void AvoidHotbar()
        {
            float canvasW = ((RectTransform)root).rect.width;
            float cardsW = LayoutUtility.GetPreferredWidth((RectTransform)hotbar);
            bool clash = canvasW * 0.5f - cardsW * 0.5f < 52f + 404f + 16f;
            float y = clash ? 40f + 112f + 14f : 34f;
            var p = suitBg.rectTransform.anchoredPosition;
            if (!Mathf.Approximately(p.y, y))
            {
                suitBg.rectTransform.anchoredPosition = new Vector2(p.x, y);
                scanner.rectTransform.anchoredPosition = new Vector2(scanner.rectTransform.anchoredPosition.x, 196f + (y - 34f));
            }
        }

        void UpdateSuitGauge(PlayerMotor motor)
        {
            bool on = PlayerMotor.SuitOnline;
            if (suitPanel.activeSelf != on) suitPanel.SetActive(on);
            if (!on) return;
            AvoidHotbar();
            var d = Game.I.Data;
            float k = Mathf.Clamp01(motor.Fuel / motor.MaxFuel);
            float boot = Time.time - EventDirector.SuitOnlineAt;           // the first time: segments light up one by one
            bool booting = boot >= 0f && boot < 2.4f;
            bool suff = motor.Suffocating, low = k < 0.2f, blink = Mathf.Repeat(Time.time, 0.6f) < 0.35f;
            Color amber = new Color(1f, 0.62f, 0.22f), red = new Color(1f, 0.28f, 0.22f), cyan = new Color(0.4f, 0.95f, 1f);
            Color main = suff || low ? red : amber;

            int lit = Mathf.CeilToInt(k * SuitSegs - 0.001f);
            int sweep = Mathf.FloorToInt(Time.time * 14f) % SuitSegs;
            for (int i = 0; i < SuitSegs; i++)
            {
                Color c;
                if (booting) c = i < boot / 2f * SuitSegs ? amber : new Color(1f, 1f, 1f, 0.06f);
                else if (i < lit) c = (low && k < 0.1f && !blink) ? new Color(main.r, main.g, main.b, 0.35f) : main;
                else if (motor.Refuelling && i == lit + (sweep % Mathf.Max(1, SuitSegs - lit))) c = cyan;
                else c = suff && blink ? new Color(1f, 0.2f, 0.15f, 0.25f) : new Color(1f, 1f, 1f, 0.07f);
                suitSegs[i].color = c;
            }

            suitEdge.effectColor = suff ? new Color(1f, 0.25f, 0.2f, blink ? 0.9f : 0.3f) : new Color(1f, 0.55f, 0.2f, 0.35f);
            if (suff)
            {
                int s = Mathf.CeilToInt(motor.Reserve);
                suitPct.text = $"{s / 60}:{s % 60:00}";
                suitPct.color = blink ? red : new Color(1f, 0.6f, 0.5f);
                suitUnit.text = (L.En ? "EMERGENCY O₂" : "O₂ DE SECOURS");
                suitStatus.text = UI.Col((L.En ? "GET BACK TO THE LANDER!" : "RENTRE AU VAISSEAU !"), red);
            }
            else
            {
                suitPct.text = booting ? $"{Mathf.Min(100, Mathf.FloorToInt(boot / 2f * 100f))}%" : $"{Mathf.RoundToInt(k * 100f)}%";
                suitPct.color = main;
                suitUnit.text = (L.En ? "SUIT" : "COMBINAISON");
                float secs = motor.Fuel / (PlayerMotor.LifeRate * motor.Drain);
                bool cabinStorm = motor.StormExposed && ShipInterior.I && ShipInterior.I.Inside;
                suitStatus.text = booting ? UI.Col("INITIALISATION…", amber)
                    : cabinStorm ? UI.Col((L.En ? "SHUT THE HATCH!" : "FERME LE SAS !"), blink ? red : UI.Text)
                    : motor.Jetting ? UI.Col((L.En ? "JETPACK  -0.2 KG/S" : "JETPACK  -0,2 KG/S"), blink ? amber : UI.Text)
                    : motor.Refuelling ? UI.Col("RECHARGE  ▲", cyan)
                    : motor.Sealed ? UI.Col((L.En ? "CABIN SEALED" : "CABINE FERMÉE"), cyan)
                    : motor.Plugged ? UI.Col(d.hydrogen < 0.05f ? (L.En ? "RESERVES EMPTY" : "RÉSERVES VIDES") : (L.En ? "PLUGGED IN · FULL" : "BRANCHÉE · PLEINE"), d.hydrogen < 0.05f ? red : cyan)
                    : UI.Col($"AUTONOMIE {Mathf.FloorToInt(secs / 60f)}:{Mathf.FloorToInt(secs % 60f):00}", low ? red : UI.Text);
            }
            // what the suit is fighting, and how much faster it burns its ergols for it
            string hz = motor.AtBase ? "" : motor.HazardText;
            suitHead.text = booting || motor.AtBase ? (L.En ? "PROPELLANT · LIFE SUPPORT" : "ERGOLS · SURVIE")
                : UI.Col((L.En ? $"USE ×{motor.Drain:0.0}" : $"CONSO ×{motor.Drain:0.0}"), motor.Drain > 4f ? (blink ? red : new Color(1f, 0.6f, 0.5f)) : motor.Drain > 1.5f ? amber : UI.Text);
            // second line: what multiplies the consumption right now (or the base's reserve when nothing does)
            suitLine.text = (L.En ? $"{motor.Fuel:0.00} / {motor.MaxFuel:0.0} KG   <color=#ffffff80>LANDER {d.hydrogen:0.0}/{Game.I.ErgolCapacity:0}</color>\n" : $"{motor.Fuel:0.00} / {motor.MaxFuel:0.0} KG   <color=#ffffff80>VAISSEAU {d.hydrogen:0.0}/{Game.I.ErgolCapacity:0}</color>\n") +
                (hz != "" ? UI.Col(hz, new Color(1f, 0.65f, 0.45f)) : $"<color=#ffffff80>AIR {motor.AirC:0} °C</color>");
        }

        void BuildFeed()
        {
            var r = UI.Rect("Feed", root);
            // message log: right column, under the contracts (never in the middle of the view)
            r.Place(new Vector2(1f, 1f), new Vector2(-52f, -380f), new Vector2(380, 300));     // under the mission orders
            var v = UI.VList(r, 6);
            v.childAlignment = TextAnchor.UpperLeft;
            feed = r;
        }

        void BuildBanner()
        {
            var r = UI.Rect("Banner", root);
            r.Place(new Vector2(0.5f, 1), new Vector2(0, -138), new Vector2(760, 96));
            bannerGroup = r.gameObject.AddComponent<CanvasGroup>();
            bannerGroup.alpha = 0f;
            bannerTitle = UI.Label(r, "", 30, UI.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            bannerTitle.rectTransform.Place(new Vector2(0.5f, 1), Vector2.zero, new Vector2(760, 40));
            bannerSub = UI.Label(r, "", 19, UI.Text, TextAnchor.UpperCenter);
            bannerSub.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0, -42), new Vector2(760, 52));
        }

        public void Push(string msg, Color c)
        {
            msg = UI.NoKeys(msg);
            var t = UI.Label(feed, "› " + msg, 16, c);
            int lines = Mathf.Max(1, Mathf.CeilToInt(System.Text.RegularExpressions.Regex.Replace(msg, "<.*?>", "").Length / 42f));
            UI.Size(t, 380, 21 * lines + 2);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.6f);
            feedItems.Add((t, Time.time));
            while (feedItems.Count > 4) { Destroy(feedItems[0].t.gameObject); feedItems.RemoveAt(0); }
        }

        // ----------------------------------------------------------- update

        void Update()
        {
            var g = Game.I;
            var d = g.Data;
            root.gameObject.SetActive(!UI.MenuOpen && !UI.Title);
            for (int ci = 0; ci < root.childCount; ci++)
            {
                var c = root.GetChild(ci);
                if (c != bannerGroup.transform && c.gameObject.activeSelf == UI.Cinematic) c.gameObject.SetActive(!UI.Cinematic);
            }

            float o2 = g.Pct(d.o2), n2 = g.Pct(d.n2);
            UI.SetFill(o2Fill, o2 / GameDB.WinO2);
            UI.SetFill(n2Fill, n2 / GameDB.WinN2);
            UpdateGain(o2, ref lastO2, ref o2GainV, ref o2GainAt, o2Gain, o2Glint);
            UpdateGain(n2, ref lastN2, ref n2GainV, ref n2GainAt, n2Gain, n2Glint);
            UI.SetFill(indexFill, g.TerraformIndex);
            bool slow = Time.unscaledTime >= nextText;
            if (slow)
            {
            nextText = Time.unscaledTime + 0.1f;
            o2Text.text = $"{Fmt(o2)} %  <size=16><color=#ffffff88>/ {GameDB.WinO2:0} %</color></size>";
            n2Text.text = $"{Fmt(n2)} %  <size=16><color=#ffffff88>/ {GameDB.WinN2:0} %</color></size>";
            float temp = g.SurfaceTempC;
            tempText.text = UI.Col($"{temp:0} °C", temp >= 0f ? UI.Green : temp > -30f ? UI.Gold : UI.Blue) + (L.En ? $" <size=13><color=#ffffff70>avg. {g.TemperatureC:0}</color></size>" : $" <size=13><color=#ffffff70>moy. {g.TemperatureC:0}</color></size>") +
                (L.En ? $"   <color=#ffffff88>·</color>   humidity {g.Humidity:0.0} %   <color=#ffffff88>·</color>   {g.PressureKPa:0.00} kPa" : $"   <color=#ffffff88>·</color>   humidité {g.Humidity:0.0} %   <color=#ffffff88>·</color>   {g.PressureKPa:0.00} kPa");
            bool full = g.CarryRoom <= 0.01f;
            resourcesText.text = (L.En ? $"{UI.Col(d.water.ToString("0") + " L", new Color(0.55f, 0.85f, 1f))} of water   ·   {UI.Col(d.hydrogen.ToString("0.0") + " / " + g.ErgolCapacity.ToString("0") + " kg", g.ErgolsFull ? UI.Orange : new Color(1f, 0.8f, 0.5f))} of propellant" : $"{UI.Col(d.water.ToString("0") + " L", new Color(0.55f, 0.85f, 1f))} d'eau   ·   {UI.Col(d.hydrogen.ToString("0.0") + " / " + g.ErgolCapacity.ToString("0") + " kg", g.ErgolsFull ? UI.Orange : new Color(1f, 0.8f, 0.5f))} d'ergols")
                + (L.En ? $"   ·   tank {UI.Col($"{d.carried:0} / {g.CarryCapacity:0} L", full ? UI.Orange : new Color(0.55f, 0.85f, 1f))}" : $"   ·   cuve {UI.Col($"{d.carried:0} / {g.CarryCapacity:0} L", full ? UI.Orange : new Color(0.55f, 0.85f, 1f))}");
            indexText.text = $"{g.TerraformIndex * 100f:0.0} %";

            creditsText.text = (L.En ? $"{d.credits}  <size=16>MUSEUM CREDITS</size>" : $"{d.credits}  <size=16>CRÉDITS MUSÉE</size>");
            subsText.text = (L.En ? $"{d.subsidies}  <size=16>UN GRANTS</size>" : $"{d.subsidies}  <size=16>SUBVENTIONS ONU</size>");

            if (EventDirector.I) statusText.text = EventDirector.I.Status;
            var csb = textSb.Clear();
            var steps = Objectives.Steps;
            int cur = d.objective;
            int last = Demo.On ? Mathf.Min(steps.Count, Demo.Steps) : steps.Count;          // (the demo shows its own steps only)
            if (Demo.Over) csb.Append(L.T("<i>Démo terminée : la suite dans le jeu complet.</i>\n", "<i>Demo complete: the rest is in the full game.</i>\n"));
            else if (cur >= steps.Count) csb.Append((L.En ? "<i>All missions are accomplished.</i>\n" : "<i>Toutes les missions sont accomplies.</i>\n"));
            for (int i = cur; i < last && i < cur + 3; i++)
            {
                var st = steps[i];
                if (i == cur)
                {
                    string prog = st.progress != null ? $"  <color=#ffcc80>{st.progress(Game.I)}</color>" : "";
                    csb.Append($"<color=#ffd27a>► {i + 1}. {st.title}</color>{prog}\n");
                }
                else csb.Append($"<color=#ffffff66>   {i + 1}. {st.title}</color>\n");
            }
            if (cur >= Objectives.TutorialSteps)
                csb.Append(L.T($"<size=13><color=#c9a6ff>Succès : {Achievements.Unlocked} / {Achievements.All.Count} — carnet [Tab]</color></size>\n",
                               $"<size=13><color=#c9a6ff>Achievements: {Achievements.Unlocked} / {Achievements.All.Count} — logbook [Tab]</color></size>\n"));
            if (d.contracts.Count > 0) csb.Append((L.En ? $"<size=13><color=#7fc8ff>UN contracts: {d.contracts.Count} in progress — logbook [J]</color></size>" : $"<size=13><color=#7fc8ff>Contrats ONU : {d.contracts.Count} en cours — carnet [J]</color></size>"));
            contractsText.text = csb.ToString();
            // quest news: the panel's first line for a few seconds, blinking briefly
            if (Time.time < questUntil)
            {
                bool on = Time.time > questUntil - 6f || Mathf.Repeat(Time.time, 0.3f) < 0.2f;
                contractsText.text = (on ? UI.Col("► " + questMsg, questColor) : "") + System.Environment.NewLine + contractsText.text;
            }
            }

            // hotbar (its pictures change with the slots and these upgrades: checked with the slow texts)
            var belt = ToolBelt.I;
            if (slow || hotbarSlots.Count != belt.Slots.Count)
            {
                var sig = sigSb.Clear();
                foreach (var s in belt.Slots) sig.Append(s).Append(',');
                sig.Append(g.Level("laser")).Append(',').Append(g.Level("vacuum_up")).Append(',').Append(ToolBelt.WandKeyForLevel());
                string sigNow = sig.ToString();
                if (sigNow != hotbarSig) { hotbarSig = sigNow; RebuildHotbar(); }
            }
            // in the lander's cabin: no tools, so no tool cards (they slide down and fade out; a line says why
            // for a few seconds after coming in)
            bool inside = ShipInterior.I && ShipInterior.I.Inside;
            if (inside && !wasInside) insideSince = Time.time;
            wasInside = inside;
            hotbarK = Mathf.MoveTowards(hotbarK, inside ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            hotbarGroup.alpha = hotbarK;
            ((RectTransform)hotbar).anchoredPosition = new Vector2(0f, 40f - 60f * (1f - hotbarK) * (1f - hotbarK));
            float stowed = inside ? Mathf.Clamp01((Time.time - insideSince) / 0.4f) * Mathf.Clamp01(1f - (Time.time - insideSince - 4f) / 1.2f) : 0f;
            // after a death the tools are on the body: said where the cards were, until they are fetched
            if (d.toolsBody >= 0 && d.toolsBody < d.fallen.Count && !inside)
            {
                stowed = 1f;
                string body = L.T($"OUTILS RESTÉS SUR LE CORPS DE {d.fallen[d.toolsBody].name.ToUpperInvariant()}  ·  SUIS LA BOUSSOLE",
                                  $"TOOLS LEFT ON {d.fallen[d.toolsBody].name.ToUpperInvariant()}'S BODY  ·  FOLLOW THE COMPASS");
                if (stowedText.text != body) stowedText.text = body;
            }
            else
            {
                string s = L.T("OUTILS RANGÉS  ·  PAS D'OUTILS DANS LE VAISSEAU", "TOOLS STOWED  ·  NO TOOLS INSIDE THE LANDER");
                if (stowedText.text != s) stowedText.text = s;
            }
            var sc = stowedText.color;
            if (!Mathf.Approximately(sc.a, stowed)) stowedText.color = new Color(sc.r, sc.g, sc.b, stowed);
            for (int i = 0; i < hotbarSlots.Count && i < belt.Slots.Count; i++)
            {
                string id = belt.Slots[i];
                bool sel = i == belt.Selected;
                var (bg, key, count, pic, frame) = hotbarSlots[i];
                bg.color = sel ? new Color(0.24f, 0.12f, 0.05f, 0.88f) : UI.PanelBg;
                frame.SetActive(sel);
                key.color = sel ? UI.Orange : UI.Dim;
                pic.color = !pic.texture ? Color.clear : sel ? Color.white : new Color(1f, 1f, 1f, 0.72f);
                ((RectTransform)bg.transform).localScale = Vector3.one * (sel ? 1.08f : 1f);
                // a number only where it matters to play (the capsules left in the seed gun)
                if (slow)
                {
                    count.text = id == ToolBelt.SeedGun ? $"{Mathf.FloorToInt(Gadgets.I.Seeds)}/{Gadgets.I.SeedMax}" : "";
                    if (!pic.texture && count.text == "") count.text = id;   // (no picture could be made: at least the tool's id)
                }
            }

            // prompts
            string p = belt.Target?.Prompt ?? "";
            if (LunarRover.Driving) p = LunarRover.I.HudLine;
            if (p == "" && FuelNetwork.Carrying >= 0)
            {
                float len = FuelNetwork.CarryLength;
                p = UI.Col((L.En ? $"CABLE IN HAND  {len:0} / {FuelNetwork.Range:0} m" : $"CÂBLE EN MAIN  {len:0} / {FuelNetwork.Range:0} m"), len > FuelNetwork.Range ? UI.Red : new Color(1f, 0.78f, 0.45f));
            }
            // no tool hints at all (no hand-holding): only the [E] prompt of what you are looking at.
            // One exception, once per game: the UN flag of the first mission says where it can go.
            if (p == "" && belt.SelectedId == ToolBelt.FlagTool) p = belt.PlacementHint;
            prompt.text = UI.NoKeys(p);
            UpdateCableKeys(belt);
            float holdK = Mathf.Max(belt.HoldProgress, DigSite.ShownProgress);       // (a find being dug with the tool too)
            holdBack.gameObject.SetActive(holdK > 0f);
            UI.SetFill(holdFill, holdK);

            // the scanner, the signal, wrecks and gas clouds are shown on the minimap (blips, coloured arrows)
            scanner.text = "";

            if (!motorCached) motorCached = belt.GetComponent<PlayerMotor>();
            UpdateSuitGauge(motorCached);
            UpdateMiningTank(g, d);
            UpdateErgolsGauge();

            countdown.text = NukeSequence.Running && NukeSequence.Countdown > 0f ? $"IMPACT  {NukeSequence.Countdown:0.0}" : "";

            // feed fade
            for (int i = feedItems.Count - 1; i >= 0; i--)
            {
                float age = Time.time - feedItems[i].time;
                var c = feedItems[i].t.color;
                c.a = Mathf.Clamp01(1f - (age - 6f) / 2f);
                feedItems[i].t.color = c;
                if (age > 8f) { Destroy(feedItems[i].t.gameObject); feedItems.RemoveAt(i); }
            }

            // banner queue
            if (Time.time > bannerUntil && bannerQueue.Count > 0)
            {
                var (t, s, c) = bannerQueue.Dequeue();
                bannerTitle.text = t;
                bannerTitle.color = c;
                bannerSub.text = s;
                bannerUntil = Time.time + 4f;
            }
            float left = bannerUntil - Time.time;
            bannerGroup.alpha = Mathf.Clamp01(Mathf.Min(left, 4f - left) * 3f);
        }

        static string Arrow(ToolBelt belt, Vector3 target)
        {
            Vector3 to = target - belt.transform.position;
            float ang = Vector3.SignedAngle(Vector3.ProjectOnPlane(belt.cam.transform.forward, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up);
            return Mathf.Abs(ang) < 20f ? "▲" : ang > 0 ? (ang > 120f ? "▼ ►" : "►") : (ang < -120f ? "◄ ▼" : "◄");
        }

        static string Fmt(float pct) => pct < 1f ? pct.ToString("0.000") : pct < 10f ? pct.ToString("0.00") : pct.ToString("0.0");
    }
}
