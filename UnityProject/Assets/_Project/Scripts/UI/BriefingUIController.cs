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
