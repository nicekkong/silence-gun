using System.Collections;
using UnityEngine;

namespace SilenceGun.Core
{
    public class SoldierSkinnedAnimator : MonoBehaviour, ICharacterAnimator
    {
        [Header("References")]
        [SerializeField] private Transform modelPivot;
        [SerializeField] private Animation legacyAnimation;

        [Header("Clip Names (Auto-Detected if Empty)")]
        [SerializeField] private string idleClipName = "Idle";
        [SerializeField] private string walkClipName = "Walk";
        [SerializeField] private string runClipName = "Run";

        [Header("Tuning")]
        [SerializeField] private bool isPlayer;
        [SerializeField] private float crouchDropY = -0.22f;
        [SerializeField] private float walkThreshold = 0.12f;
        [SerializeField] private float runThreshold = 2.9f;
        [SerializeField] private float walkRefSpeed = 1.85f;
        [SerializeField] private float runRefSpeed = 3.85f;

        private bool _isAlive = true;
        private float _extSpeed;
        private bool _crouching;
        private bool _inCover;
        private bool _alerted;

        private Vector3 _lastWorldPos;
        private float _smoothedSpeed;
        private float _crouchBlend;
        private float _lungeTimer;
        private float _footstepTimer;
        private string _activeClip;
        private Vector3 _basePivotPos;
        private Quaternion _basePivotRot;
        private Coroutine _deathRoutine;

        public void Configure(Transform pivot, Animation anim, bool player)
        {
            modelPivot = pivot;
            legacyAnimation = anim;
            isPlayer = player;
        }

        private void Awake()
        {
            InitializeRig();
        }

        private void Start()
        {
            if (legacyAnimation == null || string.IsNullOrEmpty(_activeClip))
            {
                InitializeRig();
            }
        }

        private void InitializeRig()
        {
            _lastWorldPos = transform.position;
            if (modelPivot == null) modelPivot = transform;
            _basePivotPos = modelPivot.localPosition;
            _basePivotRot = modelPivot.localRotation;

            if (legacyAnimation == null)
            {
                legacyAnimation = modelPivot.GetComponentInChildren<Animation>(true) ?? GetComponentInChildren<Animation>(true);
            }

            if (legacyAnimation != null)
            {
                legacyAnimation.enabled = true;
                legacyAnimation.cullingType = AnimationCullingType.AlwaysAnimate;
                DetectClips();
                if (!string.IsNullOrEmpty(idleClipName) && legacyAnimation[idleClipName] != null)
                {
                    legacyAnimation.clip = legacyAnimation[idleClipName].clip;
                    legacyAnimation.Play(idleClipName);
                    legacyAnimation.Sample();
                    _activeClip = idleClipName;
                }
            }
        }

        private void DetectClips()
        {
            if (legacyAnimation == null) return;
            foreach (AnimationState state in legacyAnimation)
            {
                if (state == null || state.clip == null) continue;
                string lower = state.name.ToLowerInvariant();
                if (lower.Contains("tpose") || lower.Contains("t-pose") || lower.Contains("t_pose")) continue;
                state.wrapMode = WrapMode.Loop;
                state.layer = 0;
                if (lower.Contains("idle")) idleClipName = state.name;
                else if (lower.Contains("walk")) walkClipName = state.name;
                else if (lower.Contains("run")) runClipName = state.name;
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
            _lungeTimer = 0.42f;
        }

        public void SetAlive(bool alive, Vector3 impactDirection)
        {
            if (_isAlive == alive) return;
            _isAlive = alive;

            if (_deathRoutine != null)
            {
                StopCoroutine(_deathRoutine);
                _deathRoutine = null;
            }

            if (!alive)
            {
                if (legacyAnimation != null) legacyAnimation.Stop();
                _deathRoutine = StartCoroutine(DeathCollapseRoutine(impactDirection));
            }
            else
            {
                if (modelPivot != null)
                {
                    modelPivot.localPosition = _basePivotPos;
                    modelPivot.localRotation = _basePivotRot;
                }
                if (legacyAnimation != null && !string.IsNullOrEmpty(idleClipName) && legacyAnimation[idleClipName] != null)
                {
                    legacyAnimation.Play(idleClipName);
                    _activeClip = idleClipName;
                }
            }
        }

        private void LateUpdate()
        {
            if (!_isAlive || modelPivot == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _lastWorldPos;
            delta.y = 0f;
            float measuredSpeed = delta.magnitude / dt;
            _lastWorldPos = curPos;

            float rawSpeed = Mathf.Max(_extSpeed, measuredSpeed > 0.05f && measuredSpeed < 12f ? measuredSpeed : 0f);
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, dt * 10f);
            _crouchBlend = Mathf.Lerp(_crouchBlend, _crouching ? 1f : 0f, dt * 8f);

            // CrossFade real skeletal mocap clips
            if (legacyAnimation != null)
            {
                string desired = idleClipName;
                float speedScale = 1f;

                if (_smoothedSpeed > runThreshold && legacyAnimation[runClipName] != null)
                {
                    desired = runClipName;
                    speedScale = Mathf.Clamp(_smoothedSpeed / runRefSpeed, 0.75f, 1.55f);
                }
                else if (_smoothedSpeed > walkThreshold && legacyAnimation[walkClipName] != null)
                {
                    desired = walkClipName;
                    speedScale = Mathf.Clamp(_smoothedSpeed / walkRefSpeed, 0.65f, 1.55f);
                }

                if (!string.IsNullOrEmpty(desired) && legacyAnimation[desired] != null)
                {
                    if (_activeClip != desired)
                    {
                        legacyAnimation.CrossFade(desired, 0.16f);
                        _activeClip = desired;
                    }
                    legacyAnimation[desired].speed = speedScale;
                }
            }

            // Footstep audio sync for player
            if (isPlayer && _smoothedSpeed > 0.35f)
            {
                float interval = _smoothedSpeed > runThreshold ? 0.30f : (_crouching ? 0.56f : 0.44f);
                _footstepTimer -= dt;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = interval;
                    GameEvents.RaisePlaySfx("footstep", !_crouching);
                }
            }
            else
            {
                _footstepTimer = 0.08f;
            }

            // Smooth crouch drop & takedown lunge
            float lungeAmt = 0f;
            if (_lungeTimer > 0f)
            {
                _lungeTimer = Mathf.Max(0f, _lungeTimer - dt);
                lungeAmt = Mathf.Sin((_lungeTimer / 0.42f) * Mathf.PI);
            }

            modelPivot.localPosition = _basePivotPos + new Vector3(0f, _crouchBlend * crouchDropY, lungeAmt * 0.32f);
            float forwardLean = (_crouching ? 12f : 0f) + (_inCover ? 5f : 0f) + (_alerted ? 3f : 0f) + lungeAmt * 18f;
            modelPivot.localRotation = _basePivotRot * Quaternion.Euler(-forwardLean, 0f, 0f); // glTF rotated 180°, so -X leans forward in world +Z
        }

        private IEnumerator DeathCollapseRoutine(Vector3 impactDir)
        {
            if (modelPivot == null) yield break;

            Vector3 localDir = transform.InverseTransformDirection(impactDir.sqrMagnitude > 0.01f ? impactDir.normalized : -transform.forward);
            bool fallBackward = localDir.z > -0.1f; // Hit from front -> falls back
            Quaternion startRot = modelPivot.localRotation;
            // glTF model faces -Z inside pivot (rotated 180 on Y), so tipping on local X swings torso flat
            Quaternion endRot = _basePivotRot * Quaternion.Euler(fallBackward ? 88f : -88f, UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-12f, 12f));

            Vector3 startPos = modelPivot.localPosition;
            Vector3 endPos = _basePivotPos + new Vector3(0f, 0.14f, fallBackward ? -0.35f : 0.35f);

            float t = 0f;
            const float dur = 0.46f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float eased = u * u * (3f - 2f * u);
                modelPivot.localRotation = Quaternion.Slerp(startRot, endRot, eased);
                modelPivot.localPosition = Vector3.Lerp(startPos, endPos, eased);
                yield return null;
            }
        }
    }
}
