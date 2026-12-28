using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SilenceGun.UI
{
    /// <summary>
    /// Lightweight boot scene loader that lets Android GLES3/URP swapchain and InputSystem
    /// settle for a few frames after the Unity splash screen before loading Stage01 asynchronously.
    /// </summary>
    public class BootSceneLoader : MonoBehaviour
    {
        [SerializeField] private string targetSceneName = "Stage01_NormandyOutpost";

        private GameObject _bootCanvasGo;
        private Image _progressFill;
        private Text _percentText;
        private Text _statusText;

        private void Awake()
        {
            BuildLoadingUI();
        }

        private void BuildLoadingUI()
        {
            Font font = null;
            try
            {
                font = UIFontHelper.GetDefaultFont();
            }
            catch
            {
                font = null;
            }
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            _bootCanvasGo = new GameObject("BootCanvas");
            var canvasGo = _bootCanvasGo;
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Dark tactical olive backdrop (#0D120E)
            var bgGo = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color32(0x0D, 0x12, 0x0E, 0xFF);
            bgImg.raycastTarget = false;

            // Title
            var titleGo = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(canvasGo.transform, false);
            var titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.1f, 0.54f);
            titleRt.anchorMax = new Vector2(0.9f, 0.70f);
            titleRt.offsetMin = Vector2.zero;
            titleRt.offsetMax = Vector2.zero;
            var titleTxt = titleGo.GetComponent<Text>();
            titleTxt.font = font;
            titleTxt.fontSize = 84;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.color = new Color(0.93f, 0.88f, 0.70f, 1f);
            titleTxt.text = "SILENCE GUN";
            titleTxt.raycastTarget = false;

            // Subtitle
            var subGo = new GameObject("StatusText", typeof(RectTransform), typeof(Text));
            subGo.transform.SetParent(canvasGo.transform, false);
            var subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.15f, 0.44f);
            subRt.anchorMax = new Vector2(0.85f, 0.52f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            _statusText = subGo.GetComponent<Text>();
            _statusText.font = font;
            _statusText.fontSize = 32;
            _statusText.alignment = TextAnchor.MiddleCenter;
            _statusText.color = new Color(0.76f, 0.84f, 0.74f, 0.92f);
            _statusText.text = "노르망디 작전 지역 불러오는 중...";
            _statusText.raycastTarget = false;

            // Progress bar track
            var barBgGo = new GameObject("ProgressTrack", typeof(RectTransform), typeof(Image));
            barBgGo.transform.SetParent(canvasGo.transform, false);
            var barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.25f, 0.36f);
            barBgRt.anchorMax = new Vector2(0.75f, 0.39f);
            barBgRt.offsetMin = Vector2.zero;
            barBgRt.offsetMax = Vector2.zero;
            var barBgImg = barBgGo.GetComponent<Image>();
            barBgImg.color = new Color(0.18f, 0.24f, 0.19f, 0.95f);
            barBgImg.raycastTarget = false;

            // Progress bar fill (anchor-based so no sprite required)
            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBgGo.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(0.05f, 1f);
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            _progressFill = fillGo.GetComponent<Image>();
            _progressFill.color = new Color(0.84f, 0.72f, 0.34f, 1f);
            _progressFill.raycastTarget = false;

            // Percentage text
            var pctGo = new GameObject("PercentText", typeof(RectTransform), typeof(Text));
            pctGo.transform.SetParent(canvasGo.transform, false);
            var pctRt = pctGo.GetComponent<RectTransform>();
            pctRt.anchorMin = new Vector2(0.35f, 0.28f);
            pctRt.anchorMax = new Vector2(0.65f, 0.35f);
            pctRt.offsetMin = Vector2.zero;
            pctRt.offsetMax = Vector2.zero;
            _percentText = pctGo.GetComponent<Text>();
            _percentText.font = font;
            _percentText.fontSize = 28;
            _percentText.alignment = TextAnchor.MiddleCenter;
            _percentText.color = new Color(0.88f, 0.84f, 0.68f, 0.95f);
            _percentText.text = "0%";
            _percentText.raycastTarget = false;

            // Subtle device / graphics API footer for non-USB diagnostics
            var infoGo = new GameObject("DeviceInfoText", typeof(RectTransform), typeof(Text));
            infoGo.transform.SetParent(canvasGo.transform, false);
            var infoRt = infoGo.GetComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0.05f, 0.04f);
            infoRt.anchorMax = new Vector2(0.95f, 0.11f);
            infoRt.offsetMin = Vector2.zero;
            infoRt.offsetMax = Vector2.zero;
            var infoTxt = infoGo.GetComponent<Text>();
            infoTxt.font = font;
            infoTxt.fontSize = 22;
            infoTxt.alignment = TextAnchor.MiddleCenter;
            infoTxt.color = new Color32(0x7D, 0x8A, 0x7B, 0xFF);
            infoTxt.text = $"v{Application.version} · {SystemInfo.graphicsDeviceType} · {SystemInfo.graphicsDeviceName}";
            infoTxt.raycastTarget = false;
        }

        private IEnumerator Start()
        {
            // Let Android Vulkan/URP swapchain & InputSystem settle cleanly after splash exit
            yield return null;
            yield return null;
            yield return null;

            AsyncOperation op = SceneManager.LoadSceneAsync(targetSceneName, LoadSceneMode.Single);
            if (op == null)
            {
                if (_statusText != null) _statusText.text = $"씬 로드 실패: {targetSceneName}";
                yield break;
            }

            op.allowSceneActivation = false;

            while (op.progress < 0.9f)
            {
                float pct = Mathf.Clamp01(op.progress / 0.9f) * 0.95f;
                if (_progressFill != null)
                {
                    var rt = _progressFill.rectTransform;
                    rt.anchorMax = new Vector2(Mathf.Max(0.03f, pct), 1f);
                }
                if (_percentText != null)
                {
                    _percentText.text = $"{Mathf.RoundToInt(pct * 100f)}%";
                }
                yield return null;
            }

            if (_statusText != null) _statusText.text = "전장 초기화 중...";
            if (_progressFill != null) _progressFill.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            if (_percentText != null) _percentText.text = "99%";

            // Give the main thread & GPU context a brief breathing window before activation
            yield return new WaitForSecondsRealtime(0.2f);

            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                yield return null;
            }

            if (_bootCanvasGo != null) Destroy(_bootCanvasGo);
            Destroy(gameObject);
        }
    }
}
