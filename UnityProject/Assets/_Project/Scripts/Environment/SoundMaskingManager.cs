using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    /// <summary>
    /// Periodic Normandy twin-prop bomber flyover sound masking system.
    /// While active (~5.0s every 18-24s), even high-powered rifles fire silently.
    /// </summary>
    public class SoundMaskingManager : MonoBehaviour
    {
        private static SoundMaskingManager _instance;
        private static bool _isMaskingActive;
        private static float _remainingSeconds;

        [SerializeField] private float firstFlyoverDelay = 10f;
        [SerializeField] private float minInterval = 18f;
        [SerializeField] private float maxInterval = 24f;
        [SerializeField] private float maskingDuration = 4.8f;

        private float _nextTimer;
        private float _uiTickTimer;

        public static SoundMaskingManager Instance => _instance;
        public static bool IsMaskingActive => _isMaskingActive;
        public static float RemainingSeconds => _remainingSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
            _isMaskingActive = false;
            _remainingSeconds = 0f;
        }

        private void Awake()
        {
            _instance = this;
            _isMaskingActive = false;
            _remainingSeconds = 0f;
            SoundMaskingState.IsActive = false;
            SoundMaskingState.RemainingSeconds = 0f;
            _nextTimer = firstFlyoverDelay;
        }

        public void TriggerManualMasking(float durationSeconds, string sourceLabel)
        {
            _isMaskingActive = true;
            _remainingSeconds = Mathf.Max(_remainingSeconds, durationSeconds);
            SoundMaskingState.IsActive = true;
            SoundMaskingState.RemainingSeconds = _remainingSeconds;
            _uiTickTimer = 0f;
            GameEvents.RaiseSoundMaskingChanged(true, _remainingSeconds);
            GameEvents.RaiseHitFeedback($"{sourceLabel}! {_remainingSeconds:F0}초간 무소음 저격 창구 확보!");
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                _isMaskingActive = false;
                _remainingSeconds = 0f;
                SoundMaskingState.IsActive = false;
                SoundMaskingState.RemainingSeconds = 0f;
            }
        }

        private void Update()
        {
            if (MissionStageManager.Instance != null && MissionStageManager.Instance.State != MissionState.InProgress)
                return;

            float dt = Time.deltaTime;
            if (_isMaskingActive)
            {
                _remainingSeconds -= dt;
                _uiTickTimer -= dt;
                if (_remainingSeconds <= 0f)
                {
                    _isMaskingActive = false;
                    _remainingSeconds = 0f;
                    SoundMaskingState.IsActive = false;
                    SoundMaskingState.RemainingSeconds = 0f;
                    _nextTimer = Random.Range(minInterval, maxInterval);
                    GameEvents.RaiseSoundMaskingChanged(false, 0f);
                }
                else if (_uiTickTimer <= 0f)
                {
                    _uiTickTimer = 0.1f;
                    SoundMaskingState.RemainingSeconds = _remainingSeconds;
                    GameEvents.RaiseSoundMaskingChanged(true, _remainingSeconds);
                }
            }
            else
            {
                _nextTimer -= dt;
                if (_nextTimer <= 0f)
                {
                    _isMaskingActive = true;
                    _remainingSeconds = maskingDuration;
                    SoundMaskingState.IsActive = true;
                    SoundMaskingState.RemainingSeconds = _remainingSeconds;
                    _uiTickTimer = 0f;
                    GameEvents.RaisePlaySfx("bomber_mask", true);
                    GameEvents.RaiseSoundMaskingChanged(true, _remainingSeconds);
                    GameEvents.RaiseHitFeedback("폭격기 상공 통과! 굉음 중 사격 시 무소음 처리됩니다.");
                }
            }
        }
    }
}
