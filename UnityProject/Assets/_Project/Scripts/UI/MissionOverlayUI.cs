using UnityEngine;
using UnityEngine.UI;
using SilenceGun.Core;

namespace SilenceGun.UI
{
    public class MissionOverlayUI : MonoBehaviour
    {
        [Header("Top Strip")]
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private Image alertPillImage;
        [SerializeField] private Text alertStageText;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text subHintText;

        [Header("Radio Alert Warning")]
        [SerializeField] private GameObject radioWarningPanel;
        [SerializeField] private Text radioWarningText;

        [Header("Player Health")]
        [SerializeField] private GameObject healthBarRoot;
        [SerializeField] private Image healthFillImage;

        [Header("Mission End Modal")]
        [SerializeField] private GameObject missionEndPanel;
        [SerializeField] private Text missionEndTitleText;
        [SerializeField] private Text missionEndStarsText;
        [SerializeField] private Text missionEndSummaryText;
        [SerializeField] private Button restartButton;

        public void WireReferences(
            GameObject root,
            Image alertImg,
            Text alertTxt,
            Text objTxt,
            Text subTxt,
            GameObject radioPanel,
            Text radioTxt,
            GameObject hpRoot,
            Image hpFill,
            GameObject endPanel,
            Text endTitle,
            Text endStars,
            Text endSummary,
            Button retryBtn)
        {
            overlayRoot = root;
            alertPillImage = alertImg;
            alertStageText = alertTxt;
            objectiveText = objTxt;
            subHintText = subTxt;
            radioWarningPanel = radioPanel;
            radioWarningText = radioTxt;
            healthBarRoot = hpRoot;
            healthFillImage = hpFill;
            missionEndPanel = endPanel;
            missionEndTitleText = endTitle;
            missionEndStarsText = endStars;
            missionEndSummaryText = endSummary;
            restartButton = retryBtn;
        }

        private void Awake()
        {
            if (restartButton != null)
            {
                restartButton.onClick.AddListener(() => MissionStageManager.Instance?.RestartCurrentStage());
            }
            if (radioWarningPanel != null) radioWarningPanel.SetActive(false);
            if (missionEndPanel != null) missionEndPanel.SetActive(false);
            if (healthBarRoot != null) healthBarRoot.SetActive(false);
            HandleAlertStageChanged(AlertStage.Patrol);
        }

        private void OnEnable()
        {
            GameEvents.OnBriefingStateChanged += HandleBriefingChanged;
            GameEvents.OnGlobalAlertStageChanged += HandleAlertStageChanged;
            GameEvents.OnRadioAlertWarning += HandleRadioWarning;
            GameEvents.OnMissionObjectiveUpdated += HandleObjectiveUpdated;
            GameEvents.OnSubObjectivesUpdated += HandleSubObjectivesUpdated;
            GameEvents.OnPlayerHealthChanged += HandleHealthChanged;
            GameEvents.OnMissionEnded += HandleMissionEnded;
        }

        private void OnDisable()
        {
            GameEvents.OnBriefingStateChanged -= HandleBriefingChanged;
            GameEvents.OnGlobalAlertStageChanged -= HandleAlertStageChanged;
            GameEvents.OnRadioAlertWarning -= HandleRadioWarning;
            GameEvents.OnMissionObjectiveUpdated -= HandleObjectiveUpdated;
            GameEvents.OnSubObjectivesUpdated -= HandleSubObjectivesUpdated;
            GameEvents.OnPlayerHealthChanged -= HandleHealthChanged;
            GameEvents.OnMissionEnded -= HandleMissionEnded;
        }

        private void HandleBriefingChanged(bool active)
        {
            if (overlayRoot != null) overlayRoot.SetActive(!active);
        }

        private void HandleAlertStageChanged(AlertStage stage)
        {
            if (alertStageText == null || alertPillImage == null) return;
            switch (stage)
            {
                case AlertStage.Patrol:
                    alertStageText.text = "● 평시 (은신)";
                    alertPillImage.color = new Color(0.14f, 0.24f, 0.16f, 0.84f);
                    break;
                case AlertStage.Suspicious:
                    alertStageText.text = "? 주의 (의심)";
                    alertPillImage.color = new Color(0.62f, 0.50f, 0.10f, 0.88f);
                    break;
                case AlertStage.Searching:
                    alertStageText.text = "! 수색 중";
                    alertPillImage.color = new Color(0.75f, 0.36f, 0.08f, 0.92f);
                    break;
                case AlertStage.Alert:
                    alertStageText.text = "!! 경보 발령 !!";
                    alertPillImage.color = new Color(0.78f, 0.14f, 0.12f, 0.95f);
                    break;
            }
        }

        private void HandleRadioWarning(bool active, string callerName, float remaining)
        {
            if (radioWarningPanel == null) return;
            radioWarningPanel.SetActive(active);
            if (active && radioWarningText != null)
            {
                radioWarningText.text = $"무전 경보 호출 중 ({callerName}) — {remaining:F1}s  [즉시 제압!]";
            }
        }

        private void HandleObjectiveUpdated(string primary, string hint)
        {
            if (objectiveText != null) objectiveText.text = primary;
            if (subHintText != null) subHintText.text = hint;
        }

        private void HandleSubObjectivesUpdated(string checklistText)
        {
            if (subHintText != null) subHintText.text = checklistText;
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (healthBarRoot != null) healthBarRoot.SetActive(current < max);
            if (healthFillImage != null && max > 0f)
            {
                healthFillImage.fillAmount = Mathf.Clamp01(current / max);
            }
        }

        private void HandleMissionEnded(bool victory, int stars, string summary)
        {
            if (missionEndPanel == null) return;
            missionEndPanel.SetActive(true);
            if (radioWarningPanel != null) radioWarningPanel.SetActive(false);

            if (missionEndTitleText != null)
            {
                missionEndTitleText.text = victory ? "작전 완수" : "작전 실패";
                missionEndTitleText.color = victory ? new Color(0.45f, 0.96f, 0.55f) : new Color(0.96f, 0.32f, 0.28f);
            }
            if (missionEndStarsText != null)
            {
                string s = victory ? (new string('★', stars) + new string('☆', Mathf.Max(0, 3 - stars))) : "✕";
                missionEndStarsText.text = s;
            }
            if (missionEndSummaryText != null)
            {
                missionEndSummaryText.text = summary;
            }
        }
    }
}
