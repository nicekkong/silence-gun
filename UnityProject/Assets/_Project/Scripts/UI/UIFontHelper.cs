using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SilenceGun.UI
{
    public static class UIFontHelper
    {
        private static Font _cachedFont;
        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _cachedFont = null;
            if (_hooked)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                _hooked = false;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallRuntimeFontHook()
        {
            if (!_hooked)
            {
                SceneManager.sceneLoaded += OnSceneLoaded;
                _hooked = true;
            }
            EnsureSceneTextFonts();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureSceneTextFonts();
        }

        public static void EnsureSceneTextFonts()
        {
            Font font = GetDefaultFont();
            if (font == null) return;

            Canvas[] canvases = Object.FindObjectsByType<Canvas>();
            for (int c = 0; c < canvases.Length; c++)
            {
                Text[] texts = canvases[c].GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] == null) continue;
                    // Always replace unsaved Editor OS font in player builds or null references
                    if (!Application.isEditor || texts[i].font == null)
                    {
                        texts[i].font = font;
                    }
                }
            }
        }

        public static Font GetDefaultFont()
        {
            if (_cachedFont != null) return _cachedFont;

            var ordered = new List<string>(24);
            // Fixed prioritized candidates (macOS Editor + Android Korean/CJK + generic fallbacks)
            string[] preferred =
            {
                "AppleSDGothicNeo-Regular",
                "Apple SD Gothic Neo",
                "NotoSansCJKkr-Regular",
                "Noto Sans CJK KR",
                "NotoSansKR-Regular",
                "Noto Sans KR",
                "NanumGothic",
                "SamsungKorean",
                "SEC-Korean",
                "DroidSansFallback",
                "SecRoboto",
                "Roboto"
            };
            ordered.AddRange(preferred);

            // Dynamically inspect device-installed OS fonts on Android/iOS/desktop
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                if (installed != null)
                {
                    var koreanMatches = new List<string>();
                    var generalMatches = new List<string>();
                    for (int i = 0; i < installed.Length; i++)
                    {
                        string name = installed[i];
                        if (string.IsNullOrEmpty(name) || ordered.Contains(name)) continue;
                        string lower = name.ToLowerInvariant();
                        if (lower.Contains("cjk") || lower.Contains("kr") || lower.Contains("korean") ||
                            lower.Contains("hangul") || lower.Contains("nanum") || lower.Contains("gothic") ||
                            lower.Contains("malgun") || lower.Contains("samsung"))
                        {
                            koreanMatches.Add(name);
                        }
                        else if (lower.Contains("noto") || lower.Contains("fallback") || lower.Contains("roboto"))
                        {
                            generalMatches.Add(name);
                        }
                    }
                    // Prioritize device Korean/CJK fonts ahead of generic fallbacks on Android
                    int insertIdx = Application.platform == RuntimePlatform.Android ? 0 : ordered.Count;
                    ordered.InsertRange(insertIdx, koreanMatches);
                    ordered.AddRange(generalMatches);
                }
            }
            catch
            {
                // Ignore OS enumeration errors and proceed with preferred candidates
            }

            if (ordered.Count > 8)
            {
                ordered.RemoveRange(8, ordered.Count - 8);
            }

            try
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont(ordered.ToArray(), 24);
            }
            catch
            {
                _cachedFont = null;
            }
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return _cachedFont;
        }
    }
}
