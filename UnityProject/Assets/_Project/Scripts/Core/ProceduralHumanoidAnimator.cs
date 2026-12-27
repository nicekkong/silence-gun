using UnityEngine;

namespace SilenceGun.Core
{
    public class ProceduralHumanoidAnimator : MonoBehaviour, ICharacterAnimator
    {
        [Header("Core Joints")]
        [SerializeField] private Transform pelvisPivot;
        [SerializeField] private Transform spinePivot;
        [SerializeField] private Transform headPivot;

        [Header("Legs (2-Bone Articulated)")]
        [SerializeField] private Transform hipL;
        [SerializeField] private Transform kneeL;
        [SerializeField] private Transform hipR;
        [SerializeField] private Transform kneeR;

        [Header("Arms (2-Bone Articulated)")]
        [SerializeField] private Transform shoulderL;
        [SerializeField] private Transform elbowL;
        [SerializeField] private Transform shoulderR;
        [SerializeField] private Transform elbowR;

        [Header("Weapon Mount")]
        [SerializeField] private Transform riflePivot;

        [Header("Tuning")]
        [SerializeField] private bool isPlayer;
        [SerializeField] private float maxWalkSpeed = 4.2f;
        [SerializeField] private float strideFrequency = 2.55f;
        [SerializeField] private float standingPelvisY = 0.88f;
        [SerializeField] private float crouchPelvisY = 0.62f;

        private bool _isAlive = true;
        private float _extSpeed;
        private bool _crouching;
        private bool _inCover;
        private bool _alerted;

        private Vector3 _lastWorldPos;
        private float _smoothedSpeed;
        private float _crouchBlend;
        private float _alertBlend;
        private float _gaitPhase;
        private float _prevSinSign;
        private float _idleTime;
        private float _lungeTimer;
        private Vector3 _baseRifleLocalPos;
        private Quaternion _baseRifleLocalRot;

        public void Configure(
            Transform pelvis, Transform spine, Transform head,
            Transform hL, Transform kL, Transform hR, Transform kR,
            Transform shL, Transform elL, Transform shR, Transform elR,
            Transform rifle, bool player)
        {
            pelvisPivot = pelvis;
            spinePivot = spine;
            headPivot = head;
            hipL = hL; kneeL = kL;
            hipR = hR; kneeR = kR;
            shoulderL = shL; elbowL = elL;
            shoulderR = shR; elbowR = elR;
            riflePivot = rifle;
            isPlayer = player;

            if (riflePivot != null)
            {
                _baseRifleLocalPos = riflePivot.localPosition;
                _baseRifleLocalRot = riflePivot.localRotation;
            }
        }

        public void SetExternalState(float moveSpeed, bool crouching, bool inCover, bool alerted)
        {
            _extSpeed = Mathf.Max(0f, moveSpeed);
            _crouching = crouching;
            _inCover = inCover;
            _alerted = alerted;
        }

        public void TriggerAssassinationLunge()
        {
            _lungeTimer = 0.45f;
        }

        public void SetAlive(bool alive)
        {
            _isAlive = alive;
        }

        public void SetAlive(bool alive, Vector3 impactDirection)
        {
            _isAlive = alive;
        }

        private void Awake()
        {
            _lastWorldPos = transform.position;
            _idleTime = UnityEngine.Random.Range(0f, 10f);
            if (riflePivot != null)
            {
                _baseRifleLocalPos = riflePivot.localPosition;
                _baseRifleLocalRot = riflePivot.localRotation;
            }
        }

        private void LateUpdate()
        {
            if (!_isAlive || pelvisPivot == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            // Measure actual horizontal displacement speed so feet match world travel
            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _lastWorldPos;
            delta.y = 0f;
            float measuredSpeed = delta.magnitude / dt;
            _lastWorldPos = curPos;

            float rawSpeed = Mathf.Max(_extSpeed, measuredSpeed > 0.05f && measuredSpeed < 12f ? measuredSpeed : 0f);
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, dt * 11f);
            float moveNorm = Mathf.Clamp01(_smoothedSpeed / Mathf.Max(0.5f, maxWalkSpeed));

            _crouchBlend = Mathf.Lerp(_crouchBlend, _crouching ? 1f : 0f, dt * 9f);
            _alertBlend = Mathf.Lerp(_alertBlend, _alerted ? 1f : 0f, dt * 7f);
            _idleTime += dt;

            // Gait phase advances proportionally to actual speed
            if (_smoothedSpeed > 0.12f)
            {
                _gaitPhase += dt * strideFrequency * Mathf.Lerp(0.85f, 1.45f, moveNorm) * Mathf.PI * 2f * 0.5f;
            }
            else
            {
                _gaitPhase = Mathf.Lerp(_gaitPhase, Mathf.Round(_gaitPhase / Mathf.PI) * Mathf.PI, dt * 6f);
            }

            float sinP = Mathf.Sin(_gaitPhase);
            float cosP = Mathf.Cos(_gaitPhase);
            float absSin = Mathf.Abs(sinP);

            // Heel-strike footstep audio sync for player
            if (isPlayer && _smoothedSpeed > 0.45f)
            {
                float curSign = sinP >= 0f ? 1f : -1f;
                if (curSign != _prevSinSign && _prevSinSign != 0f)
                {
                    GameEvents.RaisePlaySfx("footstep", !_crouching);
                }
                _prevSinSign = curSign;
            }
            else
            {
                _prevSinSign = 0f;
            }

            // Assassination lunge envelope
            float lungeAmt = 0f;
            if (_lungeTimer > 0f)
            {
                _lungeTimer = Mathf.Max(0f, _lungeTimer - dt);
                lungeAmt = Mathf.Sin((_lungeTimer / 0.45f) * Mathf.PI);
            }

            // 1. Pelvis bounce, crouch drop & subtle hip roll
            float targetY = Mathf.Lerp(standingPelvisY, crouchPelvisY, _crouchBlend);
            float bounce = absSin * 0.042f * moveNorm * Mathf.Lerp(1f, 0.55f, _crouchBlend);
            pelvisPivot.localPosition = new Vector3(
                sinP * 0.018f * moveNorm,
                targetY + bounce - lungeAmt * 0.08f,
                lungeAmt * 0.22f);
            pelvisPivot.localRotation = Quaternion.Euler(
                0f,
                sinP * 4.5f * moveNorm,
                -sinP * 2.8f * moveNorm);

            // 2. Spine forward stealth lean, breathing & counter-twist
            float breathe = Mathf.Sin(_idleTime * 2.1f) * 1.4f;
            float baseLean = Mathf.Lerp(4f, 24f, _crouchBlend) + moveNorm * 6f + lungeAmt * 16f;
            if (_inCover) baseLean += 6f;
            spinePivot.localRotation = Quaternion.Euler(
                baseLean + breathe * 0.7f,
                -sinP * 6.5f * moveNorm + lungeAmt * -28f,
                0f);

            // 3. Head compensation + enemy tactical scan
            if (headPivot != null)
            {
                float scanYaw = 0f;
                if (!isPlayer)
                {
                    float scanSpeed = Mathf.Lerp(0.55f, 1.35f, _alertBlend);
                    float scanAmp = Mathf.Lerp(13f, 22f, _alertBlend);
                    scanYaw = Mathf.Sin(_idleTime * scanSpeed) * scanAmp;
                }
                headPivot.localRotation = Quaternion.Euler(-baseLean * 0.65f + breathe * 0.35f, scanYaw, 0f);
            }

            // 4. Legs: asymmetric hip swing + natural swing-phase knee flexion + crouch bend
            float strideAngle = Mathf.Lerp(26f, 19f, _crouchBlend) * moveNorm;
            float crouchHip = -36f * _crouchBlend;
            float crouchKnee = 60f * _crouchBlend;

            float hipLAngle = crouchHip + sinP * strideAngle;
            float hipRAngle = crouchHip - sinP * strideAngle;

            float kneeLFlex = Mathf.Max(0f, cosP) * 52f * moveNorm + Mathf.Max(0f, sinP) * 10f * moveNorm;
            float kneeRFlex = Mathf.Max(0f, -cosP) * 52f * moveNorm + Mathf.Max(0f, -sinP) * 10f * moveNorm;

            if (hipL != null) hipL.localRotation = Quaternion.Euler(hipLAngle, 0f, 0f);
            if (kneeL != null) kneeL.localRotation = Quaternion.Euler(crouchKnee + kneeLFlex, 0f, 0f);
            if (hipR != null) hipR.localRotation = Quaternion.Euler(hipRAngle, 0f, 0f);
            if (kneeR != null) kneeR.localRotation = Quaternion.Euler(crouchKnee + kneeRFlex, 0f, 0f);

            // 5. Arms: Two-handed tactical rifle carry + subtle stride bob + takedown sweep
            float armBob = sinP * 4.2f * moveNorm;
            float aimLift = Mathf.Lerp(0f, -14f, _alertBlend);

            if (shoulderL != null) shoulderL.localRotation = Quaternion.Euler(-38f + aimLift - armBob, 26f, -8f);
            if (elbowL != null) elbowL.localRotation = Quaternion.Euler(-58f + armBob * 0.5f, 0f, 0f);

            if (shoulderR != null) shoulderR.localRotation = Quaternion.Euler(-30f + aimLift + armBob - lungeAmt * 42f, -18f + lungeAmt * 35f, 6f);
            if (elbowR != null) elbowR.localRotation = Quaternion.Euler(-52f - lungeAmt * 25f, 0f, 0f);

            // 6. Rifle slight sway & alert raise synced to torso
            if (riflePivot != null)
            {
                riflePivot.localPosition = _baseRifleLocalPos + new Vector3(
                    sinP * 0.012f * moveNorm,
                    Mathf.Abs(cosP) * 0.016f * moveNorm + breathe * 0.004f + _alertBlend * 0.04f,
                    lungeAmt * 0.08f);
                riflePivot.localRotation = _baseRifleLocalRot * Quaternion.Euler(
                    Mathf.Lerp(6f, -4f, _alertBlend) + sinP * 1.8f * moveNorm,
                    Mathf.Lerp(-10f, 0f, _alertBlend),
                    -sinP * 1.6f * moveNorm);
            }
        }
    }
}
