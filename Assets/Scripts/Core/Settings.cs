using UnityEngine;

namespace MarsBloom
{
    /// Player preferences (PlayerPrefs), applied at startup and whenever the options screen changes one.
    public static class Settings
    {
        public static float Volume = 0.8f;
        public static float Sensitivity = 2f;
        public static bool InvertY;
        public static float Fov = 70f;
        public static bool CameraShake = true;
        public static bool VSync = true;
        public static int Quality = -1;          // -1 = keep the project default
        public static bool Fullscreen = true;
        public static int ResolutionIndex = -1;  // index in Resolutions(), -1 = current
        public static float UiScale = 1f;        // size of the interface (0.8 – 1.3)
        public static float VisorFx = 1f;        // frost, condensation, dust on the visor (0 – 1)
        public static bool PipTips = true;       // PIP's tips and remarks

        static bool loaded;

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Volume = PlayerPrefs.GetFloat("mb_volume", Volume);
            Sensitivity = PlayerPrefs.GetFloat("mb_sens", Sensitivity);
            InvertY = PlayerPrefs.GetInt("mb_invert", 0) == 1;
            Fov = PlayerPrefs.GetFloat("mb_fov", Fov);
            CameraShake = PlayerPrefs.GetInt("mb_shake", 1) == 1;
            VSync = PlayerPrefs.GetInt("mb_vsync", 1) == 1;
            Quality = PlayerPrefs.GetInt("mb_quality", -1);
            Fullscreen = PlayerPrefs.GetInt("mb_fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            ResolutionIndex = PlayerPrefs.GetInt("mb_res", -1);
            UiScale = PlayerPrefs.GetFloat("mb_uiscale", 1f);
            VisorFx = PlayerPrefs.GetFloat("mb_visorfx", 1f);
            PipTips = PlayerPrefs.GetInt("mb_piptips", 1) == 1;
            Apply(!ScreenshotTour.Active);
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("mb_volume", Volume);
            PlayerPrefs.SetFloat("mb_sens", Sensitivity);
            PlayerPrefs.SetInt("mb_invert", InvertY ? 1 : 0);
            PlayerPrefs.SetFloat("mb_fov", Fov);
            PlayerPrefs.SetInt("mb_shake", CameraShake ? 1 : 0);
            PlayerPrefs.SetInt("mb_vsync", VSync ? 1 : 0);
            PlayerPrefs.SetInt("mb_quality", Quality);
            PlayerPrefs.SetInt("mb_fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("mb_res", ResolutionIndex);
            PlayerPrefs.SetFloat("mb_uiscale", UiScale);
            PlayerPrefs.SetFloat("mb_visorfx", VisorFx);
            PlayerPrefs.SetInt("mb_piptips", PipTips ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// Applies everything; the display mode only when asked (changing it every frame would flicker).
        public static void Apply(bool display)
        {
            AudioListener.volume = Volume;
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            if (Quality >= 0 && Quality < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != Quality)
                QualitySettings.SetQualityLevel(Quality, true);
            var cam = GameCamera;
            if (cam) cam.fieldOfView = Fov;
            foreach (var sc in Object.FindObjectsByType<UnityEngine.UI.CanvasScaler>(FindObjectsSortMode.None))
                if (sc.uiScaleMode == UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize) sc.referenceResolution = ReferenceResolution;
            if (!display || Application.isEditor) return;
            var res = Resolutions();
            if (ResolutionIndex >= 0 && ResolutionIndex < res.Length)
                Screen.SetResolution(res[ResolutionIndex].width, res[ResolutionIndex].height,
                    Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            else Screen.fullScreenMode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        /// The first-person camera (tagged MainCamera by the bootstrap).
        public static Camera GameCamera;

        /// The canvases' reference resolution: smaller = bigger interface.
        public static Vector2 ReferenceResolution => new Vector2(1920f, 1080f) / Mathf.Clamp(UiScale, 0.6f, 1.6f);

        public static Resolution[] Resolutions()
        {
            var list = new System.Collections.Generic.List<Resolution>();
            foreach (var r in Screen.resolutions)
                if (!list.Exists(x => x.width == r.width && x.height == r.height)) list.Add(r);
            return list.ToArray();
        }

        public static string QualityName => QualitySettings.names.Length == 0 ? "—"
            : QualitySettings.names[Mathf.Clamp(Quality < 0 ? QualitySettings.GetQualityLevel() : Quality, 0, QualitySettings.names.Length - 1)];
    }
}
