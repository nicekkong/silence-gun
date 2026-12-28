using UnityEngine;
using SilenceGun.AI;
using SilenceGun.Cinematics;
using SilenceGun.Core;

namespace SilenceGun.Weapons
{
    public class OpticalScopeController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TacticalCameraController cameraController;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private BallisticsSimulator ballistics;
        private ISwayProvider _swayProvider;

        [Header("Rangefinder")]
        [SerializeField] private LayerMask rangefinderMask = ~0;
        [SerializeField] private float maxRangeDistance = 260f;

        [Header("Focus / Breath")]
        [SerializeField] private float focusSlowMoScale = 0.65f;
        [SerializeField] private float staminaRecoveryRate = 0.28f;
        [SerializeField] private float hyperventilationDuration = 2.5f;

        private bool _isScoped;
        private float _minZoom = 2.5f;
        private float _maxZoom = 8f;
        private float _currentZoom = 4f;
        private float _baseSwayAmp = 0.55f;
        private float _breathDuration = 4.5f;
        private float _lungStamina = 1f;
        private bool _wantsHoldBreath;
        private bool _isHoldingBreath;
        private bool _isHyperventilating;
        private float _hyperTimer;
        private float _swayTime;
        private float _rangeTimer;
        private EnemyDamageReceiver _spotTarget;
        private float _spotTimer;
        private float _dropTimer;
        private bool _lastSupportedAim;

        private readonly RaycastHit[] _rangeHits = new RaycastHit[4];

        public bool IsScoped => _isScoped;
        public float CurrentZoom => _currentZoom;
        public float MinZoom => _minZoom;
        public float MaxZoom => _maxZoom;
        public bool IsHoldingBreath => _isHoldingBreath;
        public bool IsHyperventilating => _isHyperventilating;

        public void Configure(TacticalCameraController cam, LayerMask mask)
        {
            cameraController = cam;
            rangefinderMask = mask;
        }

        private void Awake()
        {
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
            if (ballistics == null) ballistics = GetComponent<BallisticsSimulator>();
            _swayProvider = GetComponent<ISwayProvider>() ?? GetComponentInChildren<ISwayProvider>();
        }

        public void ApplyWeaponStats(ComputedWeaponStats stats)
        {
            _minZoom = stats.MinZoom;
            _maxZoom = stats.MaxZoom;
            _baseSwayAmp = stats.SwayAmplitude;
            _breathDuration = stats.BreathDuration;
            _currentZoom = Mathf.Clamp(_currentZoom, _minZoom, _maxZoom);

            if (_isScoped && cameraController != null)
            {
                cameraController.ApplyScopeZoom(_currentZoom);
            }
            GameEvents.RaiseScopeZoomChanged(_currentZoom, _minZoom, _maxZoom);
        }

        public void SetScoped(bool scoped)
        {
            if (_isScoped == scoped) return;
            _isScoped = scoped;

            if (_isScoped)
            {
                cameraController?.ApplyScopeZoom(_currentZoom);
                cameraController?.SetMode(CameraMode.OpticalScope);
                GameEvents.RaiseScopeZoomChanged(_currentZoom, _minZoom, _maxZoom);
            }
            else
            {
                SetHoldBreath(false);
                _spotTarget = null;
                _spotTimer = 0f;
                TimeScaleManager.Instance.ClearFocusTimeScale();
                cameraController?.SetSwayDegrees(Vector2.zero);
                cameraController?.SetMode(CameraMode.TPSExplore);
                GameEvents.RaiseBallisticDropUpdated(false, Vector2.zero);
                _lastSupportedAim = false;
                GameEvents.RaiseSupportedAimChanged(false);
            }
        }

        public void ToggleScope()
        {
            if (cameraController != null && cameraController.CurrentMode == CameraMode.BulletCam) return;
            SetScoped(!_isScoped);
        }

        public void SetZoomNormalized(float normalized01)
        {
            _currentZoom = Mathf.Lerp(_minZoom, _maxZoom, Mathf.Clamp01(normalized01));
            if (_isScoped && cameraController != null)
            {
                cameraController.ApplyScopeZoom(_currentZoom);
            }
            GameEvents.RaiseScopeZoomChanged(_currentZoom, _minZoom, _maxZoom);
        }

        public void AdjustZoomDelta(float deltaZoom)
        {
            _currentZoom = Mathf.Clamp(_currentZoom + deltaZoom, _minZoom, _maxZoom);
            if (_isScoped && cameraController != null)
            {
                cameraController.ApplyScopeZoom(_currentZoom);
            }
            GameEvents.RaiseScopeZoomChanged(_currentZoom, _minZoom, _maxZoom);
        }

        public void SetHoldBreath(bool hold)
        {
            _wantsHoldBreath = hold;
        }

        public float GetLookSensitivityMultiplier()
        {
            if (!_isScoped) return 1f;
            return Mathf.Max(0.24f, 1f / Mathf.Pow(Mathf.Max(1f, _currentZoom), 0.72f));
        }

        private void Update()
        {
            if (!_isScoped || (cameraController != null && cameraController.CurrentMode == CameraMode.BulletCam))
            {
                if (_isHoldingBreath)
                {
                    _isHoldingBreath = false;
                    TimeScaleManager.Instance.ClearFocusTimeScale();
                }
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (_isHyperventilating)
            {
                _hyperTimer -= dt;
                _isHoldingBreath = false;
                TimeScaleManager.Instance.ClearFocusTimeScale();
                _lungStamina = Mathf.Clamp01(_lungStamina + dt * staminaRecoveryRate * 0.65f);
                if (_hyperTimer <= 0f) _isHyperventilating = false;
            }
            else if (_wantsHoldBreath && _lungStamina > 0.01f)
            {
                _isHoldingBreath = true;
                _lungStamina = Mathf.Clamp01(_lungStamina - dt / Mathf.Max(1f, _breathDuration));
                TimeScaleManager.Instance.SetFocusTimeScale(focusSlowMoScale);

                if (_lungStamina <= 0.01f)
                {
                    _isHyperventilating = true;
                    _hyperTimer = hyperventilationDuration;
                    _isHoldingBreath = false;
                    TimeScaleManager.Instance.ClearFocusTimeScale();
                }
            }
            else
            {
                _isHoldingBreath = false;
                TimeScaleManager.Instance.ClearFocusTimeScale();
                _lungStamina = Mathf.Clamp01(_lungStamina + dt * staminaRecoveryRate);
            }

            GameEvents.RaiseBreathUpdated(_lungStamina, _isHoldingBreath, _isHyperventilating);

            // Breathing Figure-8 + Perlin sway (scaled dramatically by Stance & Supported Aim!)
            _swayTime += dt * (_isHyperventilating ? 2.4f : 1.15f);
            float stanceMult = _swayProvider != null ? _swayProvider.StanceSwayMultiplier : 1.0f;
            bool supportedNow = _swayProvider != null && _swayProvider.IsSupportedAim;
            if (supportedNow != _lastSupportedAim)
            {
                _lastSupportedAim = supportedNow;
                GameEvents.RaiseSupportedAimChanged(supportedNow);
            }
            float amp = _baseSwayAmp * stanceMult;
            if (_isHoldingBreath) amp *= 0.15f;
            else if (_isHyperventilating) amp *= 1.6f;

            float x = (Mathf.Sin(_swayTime) * 0.65f + (Mathf.PerlinNoise(_swayTime * 0.7f, 1.3f) - 0.5f) * 0.6f) * amp;
            float y = (Mathf.Sin(_swayTime * 2f) * 0.35f + (Mathf.PerlinNoise(4.1f, _swayTime * 0.7f) - 0.5f) * 0.5f) * amp;
            cameraController?.SetSwayDegrees(new Vector2(x, y));

            // Rangefinder + Enemy Tagging tick (10 Hz)
            _rangeTimer += dt;
            if (_rangeTimer >= 0.1f)
            {
                _rangeTimer = 0f;
                UpdateRangefinder();
            }

            // Hold-Breath Ballistic Drop Diamond prediction (20 Hz)
            _dropTimer += dt;
            if (_dropTimer >= 0.05f)
            {
                _dropTimer = 0f;
                UpdateBallisticDropPrediction();
            }
        }

        private void UpdateBallisticDropPrediction()
        {
            if (!_isHoldingBreath || ballistics == null || weaponController == null || cameraController == null || cameraController.MainCamera == null)
            {
                GameEvents.RaiseBallisticDropUpdated(false, Vector2.zero);
                return;
            }
            Camera cam = cameraController.MainCamera;
            PredictedTrajectory traj = ballistics.PredictTrajectory(cam.transform.position, cam.transform.forward, weaponController.CurrentStats, rangefinderMask);
            if (!traj.HasHit)
            {
                GameEvents.RaiseBallisticDropUpdated(false, Vector2.zero);
                return;
            }
            Vector3 vp = cam.WorldToViewportPoint(traj.HitPoint);
            if (vp.z <= 0.1f)
            {
                GameEvents.RaiseBallisticDropUpdated(false, Vector2.zero);
                return;
            }
            GameEvents.RaiseBallisticDropUpdated(true, new Vector2(vp.x - 0.5f, vp.y - 0.5f));
        }

        private void UpdateRangefinder()
        {
            if (cameraController == null || cameraController.MainCamera == null) return;

            Transform camT = cameraController.MainCamera.transform;
            int count = Physics.RaycastNonAlloc(camT.position, camT.forward, _rangeHits, maxRangeDistance, rangefinderMask, QueryTriggerInteraction.Ignore);
            if (count == 0)
            {
                _spotTarget = null;
                _spotTimer = 0f;
                GameEvents.RaiseRangefinderUpdated(false, 0f, string.Empty);
                return;
            }

            RaycastHit closest = _rangeHits[0];
            for (int i = 1; i < count; i++)
            {
                if (_rangeHits[i].distance < closest.distance) closest = _rangeHits[i];
            }

            string label = string.Empty;
            var weakPoint = closest.collider.GetComponent<IVehicleWeakPoint>();
            var sabotage = weakPoint == null ? closest.collider.GetComponentInParent<ISabotageTarget>() : null;
            var enemy = closest.collider.GetComponentInParent<EnemyDamageReceiver>();
            if (weakPoint != null)
            {
                label = weakPoint.DisplayLabel;
                _spotTarget = null;
                _spotTimer = 0f;
            }
            else if (sabotage != null)
            {
                label = sabotage.DisplayLabel;
                _spotTarget = null;
                _spotTimer = 0f;
            }
            else if (enemy != null && enemy.IsAlive)
            {
                label = enemy.IsTagged ? $"[태그] {enemy.TargetDisplayName}" : enemy.TargetDisplayName;
                if (!enemy.IsTagged)
                {
                    if (_spotTarget == enemy)
                    {
                        _spotTimer += 0.1f;
                        if (_spotTimer >= 0.65f)
                        {
                            if (enemy.TryTag())
                            {
                                GameEvents.RaiseHitFeedback($"표적 태그 완료: {enemy.TargetDisplayName} ({closest.distance:F0}m)");
                            }
                            _spotTimer = 0f;
                        }
                    }
                    else
                    {
                        _spotTarget = enemy;
                        _spotTimer = 0.1f;
                    }
                }
            }
            else
            {
                _spotTarget = null;
                _spotTimer = 0f;
                var damageable = closest.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive)
                {
                    label = damageable.TargetDisplayName;
                }
            }

            GameEvents.RaiseRangefinderUpdated(true, closest.distance, label);
        }
    }
}
