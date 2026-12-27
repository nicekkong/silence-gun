using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilenceGun.Core
{
    public enum MissionState
    {
        Briefing,
        InProgress,
        Victory,
        Failed
    }

    public class MissionStageManager : MonoBehaviour
    {
        private static MissionStageManager _instance;

        [Header("Stage Objectives")]
        [SerializeField] private int totalCriticalTargets = 1;
        [SerializeField] private string primaryObjectiveText = "지휘 장교 제거";

        private MissionState _state = MissionState.Briefing;
        private int _criticalRemaining;
        private bool _everTriggeredAlert;
        private int _accidentKillCount;
        private int _alarmDisabledCount;
        private int _sabotageCount;
        private bool _extractionUnlocked;

        public static MissionStageManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<MissionStageManager>();
                }
                return _instance;
            }
        }

        public MissionState State => _state;
        public bool ExtractionUnlocked => _extractionUnlocked;

        public void Configure(int criticalTargetCount, string objectiveTitle)
        {
            totalCriticalTargets = Mathf.Max(1, criticalTargetCount);
            primaryObjectiveText = objectiveTitle;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            _instance = this;
            _criticalRemaining = totalCriticalTargets;
            _state = MissionState.Briefing;
        }

        private void OnEnable()
        {
            GameEvents.OnEnemyEliminated += HandleEnemyEliminated;
            GameEvents.OnGlobalAlertStageChanged += HandleAlertStageChanged;
            GameEvents.OnSabotageTriggered += HandleSabotageTriggered;
            GameEvents.OnPlayerHealthChanged += HandlePlayerHealthChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnEnemyEliminated -= HandleEnemyEliminated;
            GameEvents.OnGlobalAlertStageChanged -= HandleAlertStageChanged;
            GameEvents.OnSabotageTriggered -= HandleSabotageTriggered;
            GameEvents.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public void BeginMission()
        {
            _state = MissionState.InProgress;
            _criticalRemaining = totalCriticalTargets;
            _extractionUnlocked = false;
            BroadcastObjective();
        }

        public void NotifyExtractionReached()
        {
            if (_state != MissionState.InProgress || !_extractionUnlocked) return;
            _state = MissionState.Victory;

            bool ghost = !_everTriggeredAlert;
            bool tacticalSabotage = _accidentKillCount > 0 || _alarmDisabledCount > 0 || _sabotageCount > 0;

            int stars = 1;
            if (ghost) stars++;
            if (tacticalSabotage) stars++;

            string summary =
                $"★ 작전 완수 (핵심 표적 제거 & 탈출)\n" +
                $"{(ghost ? "★" : "☆")} Ghost 무경보 달성 ({(ghost ? "성공" : "경보 발생")})\n" +
                $"{(tacticalSabotage ? "★" : "☆")} 전술 사보타주/사고사 (사고사 {_accidentKillCount} · 경보기 차단 {_alarmDisabledCount})";

            TimeScaleManager.Instance.ResetAll();
            GameEvents.RaiseMissionEnded(true, stars, summary);
        }

        public void RestartCurrentStage()
        {
            TimeScaleManager.Instance.ResetAll();
            Scene active = SceneManager.GetActiveScene();
            SceneManager.LoadScene(active.buildIndex >= 0 ? active.buildIndex : 0);
        }

        private void HandleEnemyEliminated(string targetName, bool isCritical, KillCause cause)
        {
            if (_state != MissionState.InProgress) return;

            if (cause == KillCause.Accident)
            {
                _accidentKillCount++;
            }

            if (isCritical)
            {
                _criticalRemaining = Mathf.Max(0, _criticalRemaining - 1);
                if (_criticalRemaining == 0)
                {
                    _extractionUnlocked = true;
                    GameEvents.RaiseHitFeedback("핵심 표적 제거 완료! 녹색 탈출 지점으로 이동하세요.");
                }
                BroadcastObjective();
            }
        }

        private void HandleAlertStageChanged(AlertStage stage)
        {
            if (_state == MissionState.InProgress && stage == AlertStage.Alert)
            {
                _everTriggeredAlert = true;
            }
        }

        private void HandleSabotageTriggered(string gimmickName, bool isAlarmDisable)
        {
            if (_state != MissionState.InProgress) return;
            _sabotageCount++;
            if (isAlarmDisable) _alarmDisabledCount++;
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            if (_state != MissionState.InProgress) return;
            if (current <= 0f)
            {
                _state = MissionState.Failed;
                TimeScaleManager.Instance.ResetAll();
                GameEvents.RaiseMissionEnded(false, 0, "작전 실패 — 적 교전 중 쓰러졌습니다.\n재도전하여 은신 경로와 환경 기믹을 활용하세요.");
            }
        }

        private void BroadcastObjective()
        {
            if (_extractionUnlocked)
            {
                GameEvents.RaiseMissionObjectiveUpdated(
                    "탈출 지점으로 이동 (녹색 신호탄)",
                    $"Ghost 유지: {(!_everTriggeredAlert ? "양호" : "해제")}");
            }
            else
            {
                GameEvents.RaiseMissionObjectiveUpdated(
                    $"{primaryObjectiveText} ({totalCriticalTargets - _criticalRemaining}/{totalCriticalTargets})",
                    "화물 고리·경보기 배전반을 활용하세요");
            }
        }
    }
}
