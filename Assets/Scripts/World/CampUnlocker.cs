using System.Collections.Generic;
using UnityEngine;

namespace MarsBloom
{
    /// Shows the props around the lander tier by tier as the "Extension de la base" upgrade is bought.
    public class CampUnlocker : MonoBehaviour
    {
        static readonly List<(GameObject go, int tier)> props = new List<(GameObject, int)>();
        int shownLevel = -1;
        float timer;

        public static void Register(GameObject go, int tier)
        {
            props.Add((go, tier));
            go.SetActive(false);
        }

        public static void Reset() => props.Clear();

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f || IntroSequence.Playing) return;
            timer = 0.5f;
            int lvl = Game.I.Level("camp");
            if (lvl == shownLevel) return;
            bool announce = shownLevel >= 0 && lvl > shownLevel;
            shownLevel = lvl;
            foreach (var (go, tier) in props)
            {
                if (!go) continue;
                bool show = lvl >= tier;
                if (show && !go.activeSelf && announce)
                {
                    var dust = Art.Particles("Deploy", null, Vector3.zero, new Color(0.75f, 0.5f, 0.35f, 0.7f), 0f, 1.2f, 3f, 1.5f, 0.05f);
                    dust.transform.position = go.transform.position + Vector3.up * 0.5f;
                    dust.Emit(40);
                    Destroy(dust.gameObject, 3f);
                }
                go.SetActive(show);
            }
            if (announce) Game.I.Notify($"Base agrandie — niveau {lvl}", UI.Orange);
        }
    }
}
