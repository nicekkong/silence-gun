using UnityEngine;
using UnityEngine.UI;

namespace SilenceGun.UI
{
    /// <summary>
    /// Persistent lightweight exception banner. Invisible during normal gameplay.
    /// Appears at the top of the screen ONLY when a LogType.Exception occurs so
    /// mobile testers can report exact C# errors without USB adb access.
    /// </summary>
    public class RuntimeExceptionOverlay : MonoBehaviour
    {
        private static RuntimeExceptionOverlay _instance;

        private Canvas _canvas;
        private Text _bannerText;
        private bool _hasError;
        private string _lastMessage;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception) return;
            _hasError = true;
            string firstStack = string.Empty;
            if (!string.IsNullOrEmpty(stackTrace))
            {
                int nl = stackTrace.IndexOf('\n');
                firstStack = nl >= 0 ? stackTrace.Substring(0, nl) : stackTrace;
            }
            _lastMessage = $"[ERR] {condition}\n{firstStack}";
            EnsureBannerAndShow();
        }

        private void EnsureBannerAndShow()
        {
            if (!_hasError) return;
            if (_canvas == null)
            {
                var canvasGo = new GameObject("RuntimeExceptionCanvas");
                canvasGo.transform.SetParent(transform, false);
                _canvas = canvasGo.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.sortingOrder = 9999;
                var scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);

                var bgGo = new GameObject("ErrorBanner", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(canvasGo.transform, false);
                var bgRt = bgGo.GetComponent<RectTransform>();
                bgRt.anchorMin = new Vector2(0.05f, 0.84f);
                bgRt.anchorMax = new Vector2(0.95f, 0.98f);
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
                var bgImg = bgGo.GetComponent<Image>();
                bgImg.color = new Color(0.55f, 0.08f, 0.08f, 0.92f);
                bgImg.raycastTarget = false;

                var textGo = new GameObject("ErrorText", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(bgGo.transform, false);
                var tRt = textGo.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(20f, 8f);
                tRt.offsetMax = new Vector2(-20f, -8f);
                _bannerText = textGo.GetComponent<Text>();
                _bannerText.font = UIFontHelper.GetDefaultFont() ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _bannerText.fontSize = 24;
                _bannerText.color = Color.white;
                _bannerText.alignment = TextAnchor.MiddleLeft;
                _bannerText.horizontalOverflow = HorizontalWrapMode.Wrap;
                _bannerText.verticalOverflow = VerticalWrapMode.Truncate;
                _bannerText.raycastTarget = false;
            }

            if (_bannerText != null)
            {
                _bannerText.text = _lastMessage;
            }
        }
    }
}
