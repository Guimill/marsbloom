using UnityEngine;

namespace MarsBloom
{
    /// The game's language: French (the original) or English. Every text the player reads is written in place as
    /// (L.En ? "English" : "Français"), both side by side in the code. It can change at any time from the options
    /// (L.Set): the catalogues take their words again and every screen is rebuilt in the new one (Relocalize). With
    /// no choice saved yet, it follows the system's language (French, or English otherwise).
    public static class L
    {
        public const string Key = "mb_lang";
        static int lang = -1;                       // 0 = French, 1 = English

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Init() => lang = Saved();

        /// English this session?
        public static bool En
        {
            get
            {
                if (lang < 0)
                {
                    try { lang = Saved(); }
                    catch (UnityException) { return false; }    // (read too early, from a constructor: French)
                }
                return lang == 1;
            }
        }

        static int Saved()
        {
            string s = PlayerPrefs.GetString(Key, "");
            if (s == "en") return 1;
            if (s == "fr") return 0;
            return Application.systemLanguage == SystemLanguage.French ? 0 : 1;
        }

        /// The language picked in the options.
        public static bool ChosenEn
        {
            get => Saved() == 1;
            set => Set(value);
        }

        /// Switches the language now, without restarting anything.
        public static void Set(bool en)
        {
            PlayerPrefs.SetString(Key, en ? "en" : "fr");
            PlayerPrefs.Save();
            int want = en ? 1 : 0;
            if (lang == want) return;
            lang = want;
            Relocalize.All();
        }

        /// For the rare text built from parts: the French or the English one.
        public static string T(string fr, string en) => En ? en : fr;
    }
}
