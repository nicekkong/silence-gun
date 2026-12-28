using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using SilenceGun.Cinematics;
using SilenceGun.Core;

namespace SilenceGun.UI
{
    public class BriefingUIController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BriefingDirector director;
        [SerializeField] private GameObject briefingRootPanel;
        [SerializeField] private Text eraLocationText;
        [SerializeField] private Text missionCodeText;
        [SerializeField] private Text commanderLogText;

        [Header("Interactive Map & Intel Card")]
        [SerializeField] private RectTransform mapContainer;
        [SerializeField] private GameObject intelCardPanel;
        [SerializeField] private Image intelReconPhotoImage;
        [SerializeField] private Text intelTitleText;
        [SerializeField] private Text intelCategoryText;
        [SerializeField] private Text intelStoryText;

        [Header("Insertion & Actions")]
        [SerializeField] private RectTransform insertionListRoot;
        [SerializeField] private Text selectedInsertionNoteText;
        [SerializeField] private Button acceptStampButton;
        [SerializeField] private Button skipButton;
        [SerializeField] private Button overviewButton;

        private string _selectedSpawnAnchor;
        private Button[] _insertionButtons;
        private Coroutine _typewriterRoutine;
        private bool _builtMapWidgets;
        private RectTransform _routeOverlayRoot;

        public void WireReferences(
            BriefingDirector dir,
            GameObject root,
            Text eraTxt,
            Text codeTxt,
            Text cmdTxt,
            RectTransform mapRt,
            GameObject intelPanel,
            Text intelTitle,
            Text intelCat,
            Text intelStory,
            RectTransform insertRoot,
            Text insertNote,
            Button acceptBtn,
            Button skipBtn,
            Button overviewBtn)
        {
            director = dir;
            briefingRootPanel = root;
            eraLocationText = eraTxt;
            missionCodeText = codeTxt;
            commanderLogText = cmdTxt;
            mapContainer = mapRt;
            intelCardPanel = intelPanel;
            intelTitleText = intelTitle;
            intelCategoryText = intelCat;
            intelStoryText = intelStory;
            insertionListRoot = insertRoot;
            selectedInsertionNoteText = insertNote;
            acceptStampButton = acceptBtn;
            skipButton = skipBtn;
            overviewButton = overviewBtn;
        }

        public void WireReconPhoto(Image photoImage)
        {
            intelReconPhotoImage = photoImage;
        }

        private void Awake()
        {
            if (acceptStampButton != null) acceptStampButton.onClick.AddListener(HandleAcceptClicked);
            if (skipButton != null) skipButton.onClick.AddListener(HandleSkipClicked);
            if (overviewButton != null) overviewButton.onClick.AddListener(() =>
            {
                if (intelCardPanel != null) intelCardPanel.SetActive(false);
                director?.FocusOverview();
            });
            if (intelCardPanel != null) intelCardPanel.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.OnBriefingStateChanged += HandleBriefingStateChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnBriefingStateChanged -= HandleBriefingStateChanged;
        }

        private void Start()
        {
            if (director != null && director.IsBriefingActive)
            {
                HandleBriefingStateChanged(true);
            }
            else if (briefingRootPanel != null)
            {
                briefingRootPanel.SetActive(false);
            }
        }

        private void HandleBriefingStateChanged(bool active)
        {
            if (briefingRootPanel != null) briefingRootPanel.SetActive(active);
            if (!active)
            {
                if (_typewriterRoutine != null) StopCoroutine(_typewriterRoutine);
                return;
            }

            MissionBriefingSO data = director != null ? director.BriefingData : null;
            if (data == null) return;

            if (eraLocationText != null) eraLocationText.text = data.eraDateLocation;
            if (missionCodeText != null) missionCodeText.text = data.missionCodeName;

            if (!_builtMapWidgets)
            {
                _builtMapWidgets = true;
                BuildHotspotPins(data);
                BuildInsertionButtons(data);
            }

            if (_typewriterRoutine != null) StopCoroutine(_typewriterRoutine);
            _typewriterRoutine = StartCoroutine(TypewriterRoutine(data.commanderBriefingText));
        }

        private void BuildHotspotPins(MissionBriefingSO data)
        {
            if (mapContainer == null || data.hotspots == null) return;
            Font font = UIFontHelper.GetDefaultFont();

            // Route overlay container kept behind clickable pins so taps always register
            var routeGo = new GameObject("RouteOverlayRoot", typeof(RectTransform));
            _routeOverlayRoot = routeGo.GetComponent<RectTransform>();
            _routeOverlayRoot.SetParent(mapContainer, false);
            _routeOverlayRoot.anchorMin = Vector2.zero;
            _routeOverlayRoot.anchorMax = Vector2.one;
            _routeOverlayRoot.offsetMin = Vector2.zero;
            _routeOverlayRoot.offsetMax = Vector2.zero;
            _routeOverlayRoot.SetAsFirstSibling();

            // Extraction zone non-blocking marker badge
            var extGo = new GameObject("Pin_Extraction", typeof(RectTransform), typeof(Image));
            var extRt = extGo.GetComponent<RectTransform>();
            extRt.SetParent(mapContainer, false);
            extRt.anchorMin = new Vector2(0.12f, 0.14f);
            extRt.anchorMax = new Vector2(0.12f, 0.14f);
            extRt.anchoredPosition = Vector2.zero;
            extRt.sizeDelta = new Vector2(106f, 34f);
            var extImg = extGo.GetComponent<Image>();
            extImg.color = new Color(0.14f, 0.62f, 0.30f, 0.94f);
            extImg.raycastTarget = false;
            var extLbl = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var extLblRt = extLbl.GetComponent<RectTransform>();
            extLblRt.SetParent(extRt, false);
            extLblRt.anchorMin = Vector2.zero;
            extLblRt.anchorMax = Vector2.one;
            extLblRt.offsetMin = Vector2.zero;
            extLblRt.offsetMax = Vector2.zero;
            var extTxt = extLbl.GetComponent<Text>();
            extTxt.font = font;
            extTxt.text = "탈출 지점";
            extTxt.fontSize = 15;
            extTxt.alignment = TextAnchor.MiddleCenter;
            extTxt.color = Color.white;
            extTxt.raycastTarget = false;

            // Subtle bottom-center route legend pill
            var legGo = new GameObject("RouteLegendPill", typeof(RectTransform), typeof(Image));
            var legRt = legGo.GetComponent<RectTransform>();
            legRt.SetParent(mapContainer, false);
            legRt.anchorMin = new Vector2(0.5f, 0.04f);
            legRt.anchorMax = new Vector2(0.5f, 0.04f);
            legRt.anchoredPosition = Vector2.zero;
            legRt.sizeDelta = new Vector2(360f, 28f);
            var legImg = legGo.GetComponent<Image>();
            legImg.color = new Color(0.05f, 0.07f, 0.06f, 0.84f);
            legImg.raycastTarget = false;
            var legTxtGo = new GameObject("LegendText", typeof(RectTransform), typeof(Text));
            var legTxtRt = legTxtGo.GetComponent<RectTransform>();
            legTxtRt.SetParent(legRt, false);
            legTxtRt.anchorMin = Vector2.zero;
            legTxtRt.anchorMax = Vector2.one;
            legTxtRt.offsetMin = Vector2.zero;
            legTxtRt.offsetMax = Vector2.zero;
            var legTxt = legTxtGo.GetComponent<Text>();
            legTxt.font = font;
            legTxt.text = "▸ 노랑: 침투 경로   ▸ 초록: 탈출 경로";
            legTxt.fontSize = 15;
            legTxt.alignment = TextAnchor.MiddleCenter;
            legTxt.color = new Color(0.95f, 0.92f, 0.72f, 0.96f);
            legTxt.raycastTarget = false;

            for (int i = 0; i < data.hotspots.Length; i++)
            {
                IntelHotspotData hs = data.hotspots[i];
                if (hs == null) continue;

                var pinGo = new GameObject($"Pin_{hs.id}");
                var rt = pinGo.AddComponent<RectTransform>();
                rt.SetParent(mapContainer, false);
                rt.anchorMin = hs.mapNormalizedPos;
                rt.anchorMax = hs.mapNormalizedPos;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(138f, 44f);

                var img = pinGo.AddComponent<Image>();
                img.color = hs.pinColor;
                var btn = pinGo.AddComponent<Button>();
                btn.targetGraphic = img;

                var lblGo = new GameObject("Label");
                var lblRt = lblGo.AddComponent<RectTransform>();
                lblRt.SetParent(rt, false);
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = new Vector2(4f, 2f);
                lblRt.offsetMax = new Vector2(-4f, -2f);
                var txt = lblGo.AddComponent<Text>();
                txt.font = font;
                txt.text = hs.title;
                txt.fontSize = 18;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = Color.white;
                txt.raycastTarget = false;

                IntelHotspotData captured = hs;
                btn.onClick.AddListener(() => SelectHotspot(captured));
            }
        }

        private void BuildInsertionButtons(MissionBriefingSO data)
        {
            if (insertionListRoot == null || data.insertionPoints == null || data.insertionPoints.Length == 0) return;
            Font font = UIFontHelper.GetDefaultFont();

            _insertionButtons = new Button[data.insertionPoints.Length];
            for (int i = 0; i < data.insertionPoints.Length; i++)
            {
                InsertionPointData ip = data.insertionPoints[i];
                if (ip == null) continue;

                var btnGo = new GameObject($"Insert_{ip.id}");
                var rt = btnGo.AddComponent<RectTransform>();
                rt.SetParent(insertionListRoot, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -i * 62f);
                rt.sizeDelta = new Vector2(0f, 54f);

                var img = btnGo.AddComponent<Image>();
                img.color = new Color(0.18f, 0.22f, 0.20f, 0.9f);
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = img;
                _insertionButtons[i] = btn;

                var lblGo = new GameObject("Label");
                var lblRt = lblGo.AddComponent<RectTransform>();
                lblRt.SetParent(rt, false);
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = new Vector2(12f, 0f);
                lblRt.offsetMax = new Vector2(-12f, 0f);
                var txt = lblGo.AddComponent<Text>();
                txt.font = font;
                txt.text = $"▸ {ip.label}";
                txt.fontSize = 22;
                txt.alignment = TextAnchor.MiddleLeft;
                txt.color = Color.white;
                txt.raycastTarget = false;

                int idx = i;
                InsertionPointData captured = ip;
                btn.onClick.AddListener(() => SelectInsertion(idx, captured));
            }

            SelectInsertion(0, data.insertionPoints[0]);
        }

        private void SelectHotspot(IntelHotspotData hs)
        {
            PlatformServices.Haptics?.TriggerLight();
            if (intelCardPanel != null) intelCardPanel.SetActive(true);
            if (intelTitleText != null) intelTitleText.text = hs.title;
            if (intelCategoryText != null) intelCategoryText.text = hs.pinCategory == "Target" ? "● 핵심 암살 표적" : hs.pinCategory == "Alarm" ? "▲ 경보 / 통신 시설" : "◆ 환경 사보타주 기믹";
            if (intelStoryText != null) intelStoryText.text = hs.storyNote;
            if (intelReconPhotoImage != null)
            {
                intelReconPhotoImage.sprite = hs.reconPhoto;
                intelReconPhotoImage.enabled = hs.reconPhoto != null;
            }

            director?.FocusHotspot(hs.cameraAnchorName);
        }

        private void SelectInsertion(int index, InsertionPointData ip)
        {
            _selectedSpawnAnchor = ip.spawnAnchorName;
            if (selectedInsertionNoteText != null) selectedInsertionNoteText.text = $"침투 거점: {ip.label}\n{ip.tacticalNote}";

                if (_insertionButtons != null)
            {
                for (int i = 0; i < _insertionButtons.Length; i++)
                {
                    if (_insertionButtons[i] == null) continue;
                    var img = _insertionButtons[i].GetComponent<Image>();
                    if (img != null)
                    {
                        img.color = i == index
                            ? new Color(0.24f, 0.42f, 0.28f, 0.96f)
                            : new Color(0.18f, 0.20f, 0.20f, 0.85f);
                    }
                }
            }

            RebuildBriefingRouteOverlay(index);
        }

        private void RebuildBriefingRouteOverlay(int insertionIndex)
        {
            if (_routeOverlayRoot == null || mapContainer == null) return;

            for (int i = _routeOverlayRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_routeOverlayRoot.GetChild(i).gameObject);
            }

            Vector2 size = mapContainer.rect.size;
            if (size.x < 10f || size.y < 10f) size = new Vector2(680f, 420f);

            Vector2[] infilPts = insertionIndex == 0
                ? new[]
                {
                    new Vector2(0.18f, 0.18f),
                    new Vector2(0.22f, 0.34f),
                    new Vector2(0.25f, 0.50f),
                    new Vector2(0.32f, 0.66f),
                    new Vector2(0.50f, 0.80f)
                }
                : new[]
                {
                    new Vector2(0.82f, 0.18f),
                    new Vector2(0.76f, 0.36f),
                    new Vector2(0.74f, 0.54f),
                    new Vector2(0.68f, 0.70f),
                    new Vector2(0.50f, 0.80f)
                };

            Vector2[] extractPts =
            {
                new Vector2(0.32f, 0.66f),
                new Vector2(0.20f, 0.38f),
                new Vector2(0.12f, 0.14f)
            };

            DrawDashedRoute(infilPts, size, new Color(0.98f, 0.82f, 0.24f, 0.92f));
            DrawDashedRoute(extractPts, size, new Color(0.26f, 0.94f, 0.48f, 0.88f));
        }

        private void DrawDashedRoute(Vector2[] normPts, Vector2 mapSize, Color col)
        {
            Font font = UIFontHelper.GetDefaultFont();
            for (int i = 0; i < normPts.Length - 1; i++)
            {
                Vector2 a = new Vector2((normPts[i].x - 0.5f) * mapSize.x, (normPts[i].y - 0.5f) * mapSize.y);
                Vector2 b = new Vector2((normPts[i + 1].x - 0.5f) * mapSize.x, (normPts[i + 1].y - 0.5f) * mapSize.y);
                Vector2 diff = b - a;
                float len = diff.magnitude;
                if (len < 2f) continue;

                float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                const float step = 22f;
                int dashes = Mathf.Max(1, Mathf.FloorToInt(len / step));
                for (int d = 0; d < dashes; d++)
                {
                    float t = (d + 0.5f) / dashes;
                    Vector2 p = Vector2.Lerp(a, b, t);
                    var segGo = new GameObject("RouteDash", typeof(RectTransform), typeof(Image));
                    var rt = segGo.GetComponent<RectTransform>();
                    rt.SetParent(_routeOverlayRoot, false);
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = p;
                    rt.sizeDelta = new Vector2(12f, 4.5f);
                    rt.localRotation = Quaternion.Euler(0f, 0f, angle);
                    var img = segGo.GetComponent<Image>();
                    img.color = col;
                    img.raycastTarget = false;
                }

                // Mid-segment directional chevron arrow
                Vector2 mid = (a + b) * 0.5f;
                var chevGo = new GameObject("RouteChevron", typeof(RectTransform), typeof(Text));
                var crt = chevGo.GetComponent<RectTransform>();
                crt.SetParent(_routeOverlayRoot, false);
                crt.anchorMin = new Vector2(0.5f, 0.5f);
                crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = mid;
                crt.sizeDelta = new Vector2(26f, 26f);
                crt.localRotation = Quaternion.Euler(0f, 0f, angle);
                var ctxt = chevGo.GetComponent<Text>();
                ctxt.font = font;
                ctxt.text = "▸";
                ctxt.fontSize = 24;
                ctxt.alignment = TextAnchor.MiddleCenter;
                ctxt.color = col;
                ctxt.raycastTarget = false;
            }
        }

        private void HandleAcceptClicked()
        {
            PlatformServices.Haptics?.TriggerHeavy();
            GameEvents.RaisePlaySfx("stamp_slam", false);
            StartCoroutine(StampAndDeployRoutine());
        }

        private void HandleSkipClicked()
        {
            PlatformServices.Haptics?.TriggerLight();
            director?.AcceptMissionAndDeploy(_selectedSpawnAnchor);
        }

        private IEnumerator StampAndDeployRoutine()
        {
            if (acceptStampButton != null)
            {
                acceptStampButton.interactable = false;
                RectTransform rt = acceptStampButton.GetComponent<RectTransform>();
                rt.localScale = Vector3.one * 1.18f;
                yield return new WaitForSecondsRealtime(0.12f);
                rt.localScale = Vector3.one * 0.96f;
                yield return new WaitForSecondsRealtime(0.14f);
                rt.localScale = Vector3.one;
                acceptStampButton.interactable = true;
            }
            director?.AcceptMissionAndDeploy(_selectedSpawnAnchor);
        }

        private IEnumerator TypewriterRoutine(string fullText)
        {
            if (commanderLogText == null) yield break;
            commanderLogText.text = string.Empty;
            if (string.IsNullOrEmpty(fullText)) yield break;

            for (int i = 1; i <= fullText.Length; i++)
            {
                commanderLogText.text = fullText.Substring(0, i);
                if (i % 4 == 1 && fullText[i - 1] != ' ' && fullText[i - 1] != '\n')
                {
                    GameEvents.RaisePlaySfx("typewriter", false);
                }
                yield return new WaitForSecondsRealtime(0.018f);
            }
        }
    }
}
