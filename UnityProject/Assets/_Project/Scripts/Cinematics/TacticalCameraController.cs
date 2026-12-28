using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Cinematics
{
    public class TacticalCameraController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform followTarget;
        [SerializeField] private Transform scopeEyeAnchor;

        [Header("TPS Settings (Zoomed-Out Tactical View)")]
        [SerializeField] private Vector3 tpsShoulderOffset = new Vector3(0.62f, 1.72f, 0f);
        [SerializeField] private float tpsDistance = 5.0f;
        [SerializeField] private float tpsFov = 65f;
        [SerializeField] private float tpsWideDistance = 6.4f;
        [SerializeField] private float tpsWideFov = 70f;
        [SerializeField] private float minPitch = -55f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float lookSensitivity = 0.28f;
        [SerializeField] private LayerMask cameraClipMask = ~0;

        [Header("Optical Scope Settings")]
        [SerializeField] private float scopeBaseFov = 58f;
        [SerializeField] private float scopeMaxYawOffset = 60f;
        [SerializeField] private float scopeMaxPitchOffset = 35f;
        [SerializeField] private float scopeMinPitch = -60f;
        [SerializeField] private float scopeMaxPitch = 60f;

        private CameraMode _mode = CameraMode.TPSExplore;
        private float _yaw;
        private float _pitch = 6f;
        private float _scopeOriginYaw;
        private float _scopeOriginPitch;
        private float _currentZoom = 4f;
        private float _targetScopeFov = 15f;
        private float _baseLodBias = 1f;
        private Vector2 _swayDegrees;
        private float _coverShoulderSign = 1f;
        private float _targetHeightOffset;
        private float _currentHeightOffset;
        private float _targetTpsDistance = 5.0f;
        private float _currentTpsDistance = 5.0f;
        private float _targetTpsFov = 65f;
        private float _currentScopeEyeY = 1.56f;
        private float _targetScopeEyeY = 1.56f;
        private bool _isWidePreset;
        private Vector3 _recoilShakeOffset;
        private Vector3 _recoilShakeVel;

        public bool IsWidePreset => _isWidePreset;

        public Camera MainCamera => mainCamera;
        public CameraMode CurrentMode => _mode;
        public float Yaw => _yaw;
        public float Pitch => _pitch;
        public float CurrentZoom => _currentZoom;
        public Vector3 ScopeOrigin => scopeEyeAnchor != null ? scopeEyeAnchor.position : mainCamera.transform.position;

        public Vector3 AimDirection
        {
            get
            {
                float finalPitch = Mathf.Clamp(_pitch + _swayDegrees.y, -80f, 80f);
                float finalYaw = _yaw + _swayDegrees.x;
                return Quaternion.Euler(finalPitch, finalYaw, 0f) * Vector3.forward;
            }
        }

        public void Configure(Camera cam, Transform follow, Transform eyeAnchor, LayerMask clipMask)
        {
            mainCamera = cam;
            followTarget = follow;
            scopeEyeAnchor = eyeAnchor;
            cameraClipMask = clipMask;
        }

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            _baseLodBias = QualitySettings.lodBias;
            _targetTpsDistance = tpsDistance;
            _currentTpsDistance = tpsDistance;
            _targetTpsFov = tpsFov;
            if (followTarget != null) _yaw = followTarget.eulerAngles.y;
        }

        private void OnEnable()
        {
            GameEvents.OnExplosionShakeRequested += HandleExplosionShake;
        }

        private void OnDisable()
        {
            GameEvents.OnExplosionShakeRequested -= HandleExplosionShake;
            QualitySettings.lodBias = _baseLodBias;
        }

        private void HandleExplosionShake(Vector3 explosionPos, float strength)
        {
            AddExplosionShake(explosionPos, strength);
        }

        public void SetMode(CameraMode newMode)
        {
            _mode = newMode;
            if (_mode == CameraMode.OpticalScope)
            {
                _scopeOriginYaw = _yaw;
                _scopeOriginPitch = _pitch;
                ApplyScopeZoom(_currentZoom);
                if (mainCamera != null) mainCamera.fieldOfView = _targetScopeFov;
                GameEvents.RaiseScopeAngleUpdated(0f, false);
            }
            else if (_mode == CameraMode.TPSExplore)
            {
                QualitySettings.lodBias = _baseLodBias;
                if (mainCamera != null) mainCamera.fieldOfView = tpsFov;
                _swayDegrees = Vector2.zero;
            }
            GameEvents.RaiseCameraModeChanged(_mode);
        }

        public void SetPostureHeightOffset(float offset)
        {
            _targetHeightOffset = offset;
        }

        public void SetPostureState(PlayerStance stance, bool inCover, float moveSpeed)
        {
            float baseDist = _isWidePreset ? tpsWideDistance : tpsDistance;
            _targetTpsFov = _isWidePreset ? tpsWideFov : tpsFov;

            if (stance == PlayerStance.Prone)
            {
                _targetHeightOffset = -0.96f;
                _targetTpsDistance = baseDist - 0.35f;
                _targetScopeEyeY = 0.54f;
            }
            else if (stance == PlayerStance.Crouching)
            {
                _targetHeightOffset = -0.40f;
                _targetTpsDistance = baseDist - 0.15f;
                // Cover Peek: rise cleanly above sandbag wall when scoped!
                _targetScopeEyeY = inCover ? 1.46f : 1.12f;
            }
            else
            {
                _targetHeightOffset = 0f;
                _targetTpsDistance = baseDist + (moveSpeed > 3.0f ? 0.45f : 0f);
                _targetScopeEyeY = 1.56f;
            }
        }

        public void ToggleCameraDistancePreset()
        {
            _isWidePreset = !_isWidePreset;
            _targetTpsFov = _isWidePreset ? tpsWideFov : tpsFov;
            _targetTpsDistance = _isWidePreset ? tpsWideDistance : tpsDistance;
            GameEvents.RaiseCameraPresetChanged(_isWidePreset);
            GameEvents.RaiseHitFeedback(_isWidePreset ? "카메라: 와이드 시야" : "카메라: 표준 시야");
        }

        public void SetSwayDegrees(Vector2 swayDeg)
        {
            _swayDegrees = swayDeg;
        }

        public void ApplyScopeZoom(float zoom)
        {
            _currentZoom = Mathf.Max(1f, zoom);
            if (_mode != CameraMode.OpticalScope || mainCamera == null) return;

            float baseRad = scopeBaseFov * Mathf.Deg2Rad;
            float zoomedRad = 2f * Mathf.Atan(Mathf.Tan(baseRad * 0.5f) / _currentZoom);
            _targetScopeFov = Mathf.Clamp(zoomedRad * Mathf.Rad2Deg, 3f, scopeBaseFov);

            QualitySettings.lodBias = _baseLodBias * Mathf.Clamp(_currentZoom, 1f, 8f);
        }

        public void AddLookDelta(Vector2 pixelDelta, float sensitivityMultiplier = 1f)
        {
            if (_mode == CameraMode.BulletCam || _mode == CameraMode.Briefing) return;

            float effSens = lookSensitivity * sensitivityMultiplier;
            if (_mode == CameraMode.OpticalScope)
            {
                AddScopeAngularDelta(pixelDelta.x * effSens, -pixelDelta.y * effSens);
                return;
            }

            _yaw += pixelDelta.x * effSens;
            _pitch = Mathf.Clamp(_pitch - pixelDelta.y * effSens, minPitch, maxPitch);
        }

        public void AddScopeAngularDelta(float yawDeltaDeg, float pitchDeltaDeg)
        {
            float relYaw = Mathf.DeltaAngle(_scopeOriginYaw, _yaw + yawDeltaDeg);
            float clampedYaw = Mathf.Clamp(relYaw, -scopeMaxYawOffset, scopeMaxYawOffset);
            bool hitYawLimit = Mathf.Abs(relYaw) >= scopeMaxYawOffset - 0.1f;
            _yaw = _scopeOriginYaw + clampedYaw;

            float targetPitch = _pitch + pitchDeltaDeg;
            float relPitch = targetPitch - _scopeOriginPitch;
            float clampedRelPitch = Mathf.Clamp(relPitch, -scopeMaxPitchOffset, scopeMaxPitchOffset);
            bool hitPitchLimit = Mathf.Abs(relPitch) >= scopeMaxPitchOffset - 0.1f;
            _pitch = Mathf.Clamp(_scopeOriginPitch + clampedRelPitch, scopeMinPitch, scopeMaxPitch);

            GameEvents.RaiseScopeAngleUpdated(
                scopeMaxYawOffset > 0.01f ? clampedYaw / scopeMaxYawOffset : 0f,
                hitYawLimit || hitPitchLimit);
        }

        public void FlipShoulder()
        {
            _coverShoulderSign *= -1f;
        }

        public void AddRecoilKick(float pitchKickDeg, float yawKickDeg)
        {
            _pitch = Mathf.Clamp(_pitch - pitchKickDeg, scopeMinPitch, scopeMaxPitch);
            _yaw += yawKickDeg;
            _recoilShakeVel += new Vector3(Random.Range(-0.25f, 0.25f), 0.35f, -1.65f);
        }

        public void AddExplosionShake(Vector3 explosionPos, float baseStrength = 1.0f)
        {
            if (followTarget == null) return;
            float dist = Vector3.Distance(followTarget.position, explosionPos);
            const float maxRange = 60f;
            if (dist > maxRange) return;

            float atten = 1f - Mathf.Clamp01(dist / maxRange);
            float mag = atten * atten * baseStrength;
            _recoilShakeVel += new Vector3(
                Random.Range(-3.2f, 3.2f) * mag,
                Random.Range(2.1f, 3.6f) * mag,
                -4.2f * mag);

            float pitchKick = Random.Range(0.45f, 1.35f) * mag;
            float yawKick = Random.Range(-0.95f, 0.95f) * mag;
            _pitch = Mathf.Clamp(_pitch - pitchKick, scopeMinPitch, scopeMaxPitch);
            _yaw += yawKick;

            if (dist <= 35f)
            {
                PlatformServices.Haptics?.TriggerHeavy();
            }
        }

        private void LateUpdate()
        {
            if (mainCamera == null || followTarget == null) return;
            if (_mode == CameraMode.BulletCam || _mode == CameraMode.Briefing) return;

            float udt = Time.unscaledDeltaTime;
            _currentHeightOffset = Mathf.Lerp(_currentHeightOffset, _targetHeightOffset, udt * 8f);
            _currentTpsDistance = Mathf.Lerp(_currentTpsDistance, _targetTpsDistance, udt * 6f);
            _currentScopeEyeY = Mathf.Lerp(_currentScopeEyeY, _targetScopeEyeY, udt * 10f);

            // Spring-damper physical recoil shoulder punch
            float sdt = Mathf.Min(0.05f, udt);
            Vector3 springForce = -_recoilShakeOffset * 180f - _recoilShakeVel * 18f;
            _recoilShakeVel += springForce * sdt;
            _recoilShakeOffset += _recoilShakeVel * sdt;

            if (_mode == CameraMode.TPSExplore)
            {
                mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, _targetTpsFov, Mathf.Clamp01(udt * 7f));
                Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
                Vector3 pivot = followTarget.position
                    + new Vector3(0f, tpsShoulderOffset.y + _currentHeightOffset, 0f)
                    + Quaternion.Euler(0f, _yaw, 0f) * new Vector3(tpsShoulderOffset.x * _coverShoulderSign, 0f, 0f);

                Vector3 desiredPos = pivot + rot * (Vector3.back * _currentTpsDistance);
                Vector3 toCam = desiredPos - pivot;
                float dist = toCam.magnitude;

                if (dist > 0.05f && Physics.SphereCast(pivot, 0.22f, toCam.normalized, out RaycastHit hit, dist, cameraClipMask, QueryTriggerInteraction.Ignore))
                {
                    desiredPos = pivot + toCam.normalized * Mathf.Max(0.4f, hit.distance - 0.15f);
                }

                mainCamera.transform.SetPositionAndRotation(desiredPos + rot * _recoilShakeOffset, rot);
            }
            else if (_mode == CameraMode.OpticalScope)
            {
                mainCamera.fieldOfView = Mathf.Lerp(mainCamera.fieldOfView, _targetScopeFov, Mathf.Clamp01(udt * 14f));
                Vector3 pos = followTarget.position + Vector3.up * _currentScopeEyeY;
                Quaternion rot = Quaternion.Euler(_pitch + _swayDegrees.y, _yaw + _swayDegrees.x, 0f);
                mainCamera.transform.SetPositionAndRotation(pos + rot * (_recoilShakeOffset * 0.25f), rot);
            }
        }
    }
}
