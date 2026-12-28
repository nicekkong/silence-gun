using UnityEngine;

namespace SilenceGun.Core
{
    /// <summary>
    /// Modern Unity Mecanim Humanoid animator with two-hand Rifle IK grips,
    /// head look-at tracking, footstep sync, and physics ragdoll collapse on death.
    /// Ready for Mixamo Rifle Pack + Sketchfab CC-BY WW2 Humanoid FBX characters.
    /// </summary>
    public class HumanoidRifleAnimator : MonoBehaviour, ICharacterAnimator
    {
        [Header("References")]
        [SerializeField] private Animator animator;
        [SerializeField] private Transform riflePivot;
        [SerializeField] private Transform rightHandGrip;
        [SerializeField] private Transform leftHandGrip;
        [SerializeField] private Transform aimLookTarget;
        [SerializeField] private bool isPlayer;

        [Header("IK Tuning")]
        [SerializeField] private float handIkWeight = 0f;
        [SerializeField] private float lookAtWeight = 0.55f;
        [SerializeField] private bool hasNativeProneClip;

        [Header("Physics Ragdoll")]
        [SerializeField] private Rigidbody[] ragdollBodies;
        [SerializeField] private Collider[] ragdollColliders;
        [SerializeField] private Rigidbody impactTargetBody;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashCrouching = Animator.StringToHash("Crouching");
        private static readonly int HashProne = Animator.StringToHash("Prone");
        private static readonly int HashAiming = Animator.StringToHash("Aiming");
        private static readonly int HashAlerted = Animator.StringToHash("Alerted");
        private static readonly int HashDead = Animator.StringToHash("Dead");
        private static readonly int HashFire = Animator.StringToHash("Fire");
        private static readonly int HashReload = Animator.StringToHash("Reload");
        private static readonly int HashAssassinate = Animator.StringToHash("Assassinate");
        private static readonly int HashHitTorso = Animator.StringToHash("HitTorso");
        private static readonly int HashHitHead = Animator.StringToHash("HitHead");
        private static readonly int HashHitLimb = Animator.StringToHash("HitLimb");
        private static readonly int HashDeathType = Animator.StringToHash("DeathType");

        private bool _isAlive = true;
        private float _extSpeed;
        private bool _crouching;
        private bool _isProne;
        private bool _inCover;
        private bool _alerted;
        private float _proneTiltWeight;
        private Transform _visualChild;
        private float _smoothedSpeed;
        private float _currentLeftIkWeight;
        private float _currentRightIkWeight;
        private float _footstepTimer;
        private Vector3 _lastWorldPos;
        private AnimatorIkRelay _ikRelay;
        private Vector3 _lookScanWorldPos;
        private float _targetLookWeight;
        private float _currentLookWeight;
        private float _targetBodyLookWeight = 0.25f;

        // Cached Humanoid bones for LateUpdate two-hand rifle palm alignment
        private Transform _rightHand;
        private Transform _rightMiddle;
        private Transform _leftHand;
        private Transform _leftMiddle;
        private Transform _chest;
        private Transform _headBone;
        private Transform _spineBone;
        private float _twoHandBlend = 1f;
        private Quaternion _lastRifleRot = Quaternion.identity;
        private bool _hasLastRifleRot;
        private Quaternion _reloadLocalOffset = Quaternion.identity;
        private bool _wasReloading;
        private bool _isCarryingBody;
        private bool _isClimbing;
        private float _wallAvoidWeight;

        // Procedural directional hit-zone flinch & rifle drop cache
        private float _flinchTimer;
        private const float FlinchDuration = 0.34f;
        private HitZone _flinchZone = HitZone.Torso;
        private Vector3 _flinchLocalDir = Vector3.back;
        private Coroutine _deathRoutine;
        private Transform _rifleOrigParent;
        private Vector3 _rifleOrigLocalPos;
        private Quaternion _rifleOrigLocalRot;
        private bool _rifleDetached;
        private bool _rifleCached;
        private Quaternion _visualOrigLocalRot = Quaternion.identity;
        private Coroutine _rifleSettleRoutine;

        public void Configure(
            Animator anim,
            Transform rGrip,
            Transform lGrip,
            Transform lookTarget,
            bool player,
            Rigidbody[] rBodies,
            Collider[] rCols,
            Rigidbody impulseBody,
            Transform rifleMount = null)
        {
            animator = anim;
            if (rifleMount != null) riflePivot = rifleMount;
            rightHandGrip = rGrip;
            leftHandGrip = lGrip;
            aimLookTarget = lookTarget;
            isPlayer = player;
            ragdollBodies = rBodies;
            ragdollColliders = rCols;
            impactTargetBody = impulseBody;
            CacheBones();
            BindIkRelay();
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            _lastWorldPos = transform.position;
            CacheBones();
            BindIkRelay();
            SetRagdollActive(false, Vector3.zero);
        }

        public void SetHasNativeProneClip(bool hasNative)
        {
            hasNativeProneClip = hasNative;
        }

        public void SetProne(bool prone)
        {
            _isProne = prone;
            if (animator != null) animator.SetBool(HashProne, prone);
        }

        public void SetCarryingBody(bool carrying)
        {
            _isCarryingBody = carrying;
        }

        public void SetClimbing(bool climbing)
        {
            _isClimbing = climbing;
        }

        public void SetLookScan(Vector3 worldLookPoint, float weight, float bodyWeight = 0.28f)
        {
            _lookScanWorldPos = worldLookPoint;
            _targetLookWeight = Mathf.Clamp01(weight);
            _targetBodyLookWeight = Mathf.Clamp01(bodyWeight);
            if (aimLookTarget != null && weight > 0.01f)
            {
                aimLookTarget.position = worldLookPoint;
            }
        }

        private void CacheBones()
        {
            if (animator == null) return;
            _visualChild = animator.transform != transform ? animator.transform : null;
            if (_visualChild != null) _visualOrigLocalRot = _visualChild.localRotation;
            if (!animator.isHuman) return;
            _rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            _rightMiddle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            _leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            _leftMiddle = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            _chest = animator.GetBoneTransform(HumanBodyBones.UpperChest)
                ?? animator.GetBoneTransform(HumanBodyBones.Chest)
                ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            _headBone = animator.GetBoneTransform(HumanBodyBones.Head);
            _spineBone = animator.GetBoneTransform(HumanBodyBones.Spine);
            if (riflePivot != null && !_rifleCached)
            {
                _rifleOrigParent = riflePivot.parent;
                _rifleOrigLocalPos = riflePivot.localPosition;
                _rifleOrigLocalRot = riflePivot.localRotation;
                _rifleCached = true;
            }
        }

        private void BindIkRelay()
        {
            if (animator == null || animator.gameObject == gameObject) return;
            _ikRelay = animator.GetComponent<AnimatorIkRelay>();
            if (_ikRelay == null) _ikRelay = animator.gameObject.AddComponent<AnimatorIkRelay>();
            _ikRelay.Bind(this);
        }

        public void SetExternalState(float moveSpeed, bool crouching, bool inCover, bool alerted)
        {
            _extSpeed = Mathf.Max(0f, moveSpeed);
            _crouching = crouching;
            _inCover = inCover;
            _alerted = alerted;
        }

        public void TriggerFire()
        {
            if (animator != null && _isAlive) animator.SetTrigger(HashFire);
        }

        public void TriggerReload()
        {
            if (animator != null && _isAlive) animator.SetTrigger(HashReload);
        }

        public void TriggerAssassinationLunge()
        {
            if (animator != null && _isAlive) animator.SetTrigger(HashAssassinate);
        }

        public void PlayHitReaction(HitZone zone, Vector3 hitDirection)
        {
            if (!_isAlive || animator == null) return;
            _flinchZone = zone;
            _flinchTimer = FlinchDuration;
            _flinchLocalDir = transform.InverseTransformDirection(hitDirection.sqrMagnitude > 0.001f ? hitDirection.normalized : -transform.forward);

            switch (zone)
            {
                case HitZone.Head:
                case HitZone.Neck:
                    animator.SetTrigger(HashHitHead);
                    break;
                case HitZone.Limb:
                    animator.SetTrigger(HashHitLimb);
                    break;
                default:
                    animator.SetTrigger(HashHitTorso);
                    break;
            }
        }

        public void DieWithZone(HitZone zone, Vector3 hitPoint, Vector3 impulse)
        {
            if (!_isAlive) return;
            _isAlive = false;

            // Keep procedural ragdoll bones disabled to prevent unconstrained CharacterJoint leg twists & floating explosions
            SetRagdollActive(false, Vector3.zero);

            if (_deathRoutine != null) { StopCoroutine(_deathRoutine); _deathRoutine = null; }
            DropRiflePhysically(impulse);

            Vector3 flatShotDir = new Vector3(impulse.x, 0f, impulse.z);
            bool hasDir = flatShotDir.sqrMagnitude > 0.001f;
            if (hasDir) flatShotDir.Normalize();
            float frontDot = hasDir ? Vector3.Dot(transform.forward, -flatShotDir) : 1f;
            bool fallForward = (zone == HitZone.Limb) || (hasDir && frontDot < -0.15f);

            // Short clamped upper-body snap only (never modifies legs/hips)
            _flinchZone = zone;
            _flinchTimer = 0.22f;
            _flinchLocalDir = transform.InverseTransformDirection(hasDir ? flatShotDir : -transform.forward);

            if (animator != null)
            {
                animator.enabled = true;
                if (animator.layerCount > 1) animator.SetLayerWeight(1, 0f);
                animator.SetInteger(HashDeathType, fallForward ? 1 : 0);
                animator.SetBool(HashDead, true);
                if (animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    animator.CrossFadeInFixedTime(fallForward ? "Death_Forward" : "Death_Back", 0.08f, 0);
                }
            }

            _deathRoutine = StartCoroutine(GroundCollapseRoutine(fallForward, hasDir ? flatShotDir : Vector3.zero));
        }

        private System.Collections.IEnumerator GroundCollapseRoutine(bool fallForward, Vector3 flatShotDir)
        {
            Vector3 startPos = transform.position;
            Quaternion startRootRot = transform.rotation;
            Quaternion targetRootRot = startRootRot;
            if (flatShotDir.sqrMagnitude > 0.01f)
            {
                Vector3 desiredFwd = fallForward ? flatShotDir : -flatShotDir;
                desiredFwd.y = 0f;
                if (desiredFwd.sqrMagnitude > 0.01f)
                {
                    targetRootRot = Quaternion.LookRotation(desiredFwd.normalized, Vector3.up);
                }
            }

            float groundY = startPos.y;
            Vector3 groundNormal = Vector3.up;
            int groundMask = ~((1 << 9) | (1 << 12));
            if (Physics.Raycast(startPos + Vector3.up * 1.4f, Vector3.down, out RaycastHit hit, 4.0f, groundMask, QueryTriggerInteraction.Ignore))
            {
                groundY = hit.point.y;
                groundNormal = hit.normal;
            }
            Vector3 clampedNormal = Vector3.RotateTowards(Vector3.up, groundNormal, 20f * Mathf.Deg2Rad, 0f).normalized;
            Quaternion slopeTilt = Quaternion.FromToRotation(Vector3.up, clampedNormal);
            Quaternion startVisRot = _visualChild != null ? _visualChild.localRotation : Quaternion.identity;
            Quaternion targetVisRot = Quaternion.Inverse(targetRootRot) * slopeTilt * targetRootRot * _visualOrigLocalRot;

            const float duration = 0.45f;
            float elapsed = 0f;
            while (elapsed < duration && !_isAlive)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float rotU = Mathf.Clamp01(elapsed / 0.16f);

                transform.rotation = Quaternion.Slerp(startRootRot, targetRootRot, rotU);
                Vector3 p = transform.position;
                p.y = Mathf.Lerp(startPos.y, groundY, u);
                transform.position = p;

                if (_visualChild != null)
                {
                    _visualChild.localRotation = Quaternion.Slerp(startVisRot, targetVisRot, u);
                }
                yield return null;
            }

            if (!_isAlive)
            {
                transform.rotation = targetRootRot;
                Vector3 p = transform.position;
                p.y = groundY;
                transform.position = p;
                if (_visualChild != null) _visualChild.localRotation = targetVisRot;
            }
            _deathRoutine = null;
        }

        private void DropRiflePhysically(Vector3 impulse)
        {
            if (isPlayer || riflePivot == null || _rifleDetached) return;
            if (!_rifleCached)
            {
                _rifleOrigParent = riflePivot.parent;
                _rifleOrigLocalPos = riflePivot.localPosition;
                _rifleOrigLocalRot = riflePivot.localRotation;
                _rifleCached = true;
            }
            _rifleDetached = true;
            riflePivot.SetParent(null, true);

            var col = riflePivot.GetComponent<BoxCollider>();
            if (col == null)
            {
                col = riflePivot.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(0.08f, 0.14f, 0.96f);
                col.center = new Vector3(0f, 0.02f, 0.30f);
            }
            col.enabled = true;

            var rb = riflePivot.GetComponent<Rigidbody>();
            if (rb == null) rb = riflePivot.gameObject.AddComponent<Rigidbody>();
            rb.mass = 3.2f;
            rb.isKinematic = false;
            Vector3 flatImpulse = new Vector3(impulse.x, 0f, impulse.z);
            Vector3 push = (flatImpulse.sqrMagnitude > 0.01f ? flatImpulse.normalized : transform.right) * 1.15f + Vector3.up * 0.95f;
            rb.AddForce(push, ForceMode.Impulse);
            rb.AddTorque(new Vector3(Random.Range(-3.5f, 3.5f), Random.Range(-3.5f, 3.5f), Random.Range(-3.5f, 3.5f)), ForceMode.Impulse);
            StartCoroutine(PlayRifleDropSfxDelayed(0.28f));
            if (_rifleSettleRoutine != null) StopCoroutine(_rifleSettleRoutine);
            _rifleSettleRoutine = StartCoroutine(SettleDroppedRifleAfter(2.2f));
        }

        private System.Collections.IEnumerator SettleDroppedRifleAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_rifleDetached && riflePivot != null)
            {
                var rb = riflePivot.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    if (!rb.isKinematic)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    rb.isKinematic = true;
                }
                var col = riflePivot.GetComponent<BoxCollider>();
                if (col != null) col.enabled = false;
            }
            _rifleSettleRoutine = null;
        }

        private System.Collections.IEnumerator PlayRifleDropSfxDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            GameEvents.RaisePlaySfx("rifle_drop", true);
        }

        private void RestoreRifleAttachment()
        {
            if (riflePivot == null || !_rifleDetached) return;
            var rb = riflePivot.GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }
            var col = riflePivot.GetComponent<BoxCollider>();
            if (col != null) col.enabled = false;
            riflePivot.SetParent(_rifleOrigParent, false);
            riflePivot.localPosition = _rifleOrigLocalPos;
            riflePivot.localRotation = _rifleOrigLocalRot;
            _rifleDetached = false;
        }

        public void SetAlive(bool alive, Vector3 impactDirection)
        {
            if (!alive)
            {
                DieWithZone(HitZone.Torso, transform.position + Vector3.up * 1.2f, impactDirection * 22f);
                return;
            }
            if (_isAlive) return;
            if (_deathRoutine != null) { StopCoroutine(_deathRoutine); _deathRoutine = null; }
            if (_rifleSettleRoutine != null) { StopCoroutine(_rifleSettleRoutine); _rifleSettleRoutine = null; }
            _isAlive = true;
            _flinchTimer = 0f;
            RestoreRifleAttachment();
            SetRagdollActive(false, Vector3.zero);
            if (_visualChild != null) _visualChild.localRotation = _visualOrigLocalRot;
            if (animator != null)
            {
                animator.enabled = true;
                if (animator.layerCount > 1) animator.SetLayerWeight(1, 1f);
                animator.SetBool(HashDead, false);
                if (animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    animator.Play("Locomotion", 0, 0f);
                }
            }
        }

        private void SetRagdollActive(bool active, Vector3 impactDirection)
        {
            if (ragdollBodies != null)
            {
                for (int i = 0; i < ragdollBodies.Length; i++)
                {
                    if (ragdollBodies[i] == null) continue;
                    ragdollBodies[i].isKinematic = !active;
                    if (active)
                    {
                        ragdollBodies[i].linearVelocity = Vector3.zero;
                        ragdollBodies[i].angularVelocity = Vector3.zero;
                    }
                }
            }

            if (ragdollColliders != null)
            {
                for (int i = 0; i < ragdollColliders.Length; i++)
                {
                    if (ragdollColliders[i] != null) ragdollColliders[i].enabled = active;
                }
            }

            if (active && impactTargetBody != null && impactDirection.sqrMagnitude > 0.001f)
            {
                impactTargetBody.AddForce(impactDirection.normalized * 22f + Vector3.up * 4f, ForceMode.Impulse);
            }
        }

        private void Update()
        {
            if (!_isAlive || animator == null) return;

            float dt = Time.deltaTime;
            if (dt <= 0.0001f) return;

            Vector3 curPos = transform.position;
            Vector3 delta = curPos - _lastWorldPos;
            delta.y = 0f;
            float measured = delta.magnitude / dt;
            _lastWorldPos = curPos;

            float rawSpeed = _extSpeed > 0.001f
                ? _extSpeed
                : (measured > 0.05f && measured < 8f ? measured : 0f);
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, dt * 9f);
            if (_smoothedSpeed < 0.02f && rawSpeed <= 0.001f) _smoothedSpeed = 0f;

            float desiredLookW = _targetLookWeight > 0.01f ? _targetLookWeight : ((_alerted || _inCover) ? lookAtWeight : 0f);
            _currentLookWeight = Mathf.Lerp(_currentLookWeight, desiredLookW, dt * 7f);

            animator.SetFloat(HashSpeed, _smoothedSpeed);
            animator.SetBool(HashCrouching, _crouching);
            animator.SetBool(HashProne, _isProne);
            animator.SetBool(HashAlerted, _alerted);
            animator.SetBool(HashAiming, _alerted || _inCover);

            // Visual prone tilt fallback if Mixamo Prone FBX clips are not present
            if (!hasNativeProneClip && _visualChild != null)
            {
                _proneTiltWeight = Mathf.Lerp(_proneTiltWeight, _isProne ? 1f : 0f, dt * 8f);
                _visualChild.localRotation = Quaternion.Euler(_proneTiltWeight * 74f, 0f, 0f);
                Vector3 lp = _visualChild.localPosition;
                lp.y = _proneTiltWeight * 0.24f;
                lp.z = _proneTiltWeight * -0.45f;
                _visualChild.localPosition = lp;
            }

            AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
            bool isReloading = (animator.layerCount > 1 && animator.GetCurrentAnimatorStateInfo(1).IsName("Reload")) || st.IsName("Reload");
            bool suppressLeftIk = !_isAlive || handIkWeight <= 0.001f || isReloading || st.IsName("Death");
            float targetLeftIk = (!suppressLeftIk && leftHandGrip != null) ? handIkWeight : 0f;
            float targetRightIk = (_isAlive && handIkWeight > 0.001f && rightHandGrip != null) ? handIkWeight : 0f;
            _currentLeftIkWeight = Mathf.Lerp(_currentLeftIkWeight, targetLeftIk, dt * 10f);
            _currentRightIkWeight = Mathf.Lerp(_currentRightIkWeight, targetRightIk, dt * 10f);

            if (isPlayer && _smoothedSpeed > 0.35f)
            {
                float interval = _smoothedSpeed > 2.9f ? 0.30f : (_crouching ? 0.56f : 0.44f);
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
        }

        private void LateUpdate()
        {
            if (animator == null) return;
            if (_rightHand == null) CacheBones();

            // Short clamped upper-body impact snap (also plays briefly at death frame 0, never touches legs/hips)
            if (_flinchTimer > 0f)
            {
                _flinchTimer = Mathf.Max(0f, _flinchTimer - Time.deltaTime);
                float u = _flinchTimer / FlinchDuration;
                float kick = Mathf.Sin(u * Mathf.PI) * u;
                float pitch = -_flinchLocalDir.z;
                float roll = _flinchLocalDir.x;

                if ((_flinchZone == HitZone.Head || _flinchZone == HitZone.Neck) && _headBone != null)
                {
                    float headPitch = Mathf.Clamp(pitch * 22f * kick, -22f, 22f);
                    float headRoll = Mathf.Clamp(roll * 18f * kick, -18f, 18f);
                    _headBone.localRotation *= Quaternion.Euler(headPitch, 0f, headRoll);
                    if (_chest != null) _chest.localRotation *= Quaternion.Euler(Mathf.Clamp(pitch * 10f * kick, -10f, 10f), 0f, 0f);
                }
                else if (_flinchZone == HitZone.Limb && _chest != null && _isAlive)
                {
                    _chest.localRotation *= Quaternion.Euler(Mathf.Clamp(12f * kick, -14f, 14f), Mathf.Clamp(roll * 12f * kick, -14f, 14f), 0f);
                }
                else if (_chest != null)
                {
                    float chestPitch = Mathf.Clamp(pitch * 14f * kick, -14f, 14f);
                    float chestRoll = Mathf.Clamp(roll * 10f * kick, -14f, 14f);
                    _chest.localRotation *= Quaternion.Euler(chestPitch, chestRoll, 0f);
                }
            }

            if (!_isAlive || riflePivot == null) return;

            if (_rightHand == null || _rifleDetached) return;

            Vector3 rightPalm = _rightMiddle != null
                ? Vector3.Lerp(_rightHand.position, _rightMiddle.position, 0.45f)
                : _rightHand.position;
            Vector3 leftPalm = (_leftHand != null && _leftMiddle != null)
                ? Vector3.Lerp(_leftHand.position, _leftMiddle.position, 0.45f)
                : (_leftHand != null ? _leftHand.position : rightPalm + transform.forward * 0.3f);

            AnimatorStateInfo st = animator.GetCurrentAnimatorStateInfo(0);
            bool isReloading = (animator.layerCount > 1 && animator.GetCurrentAnimatorStateInfo(1).IsName("Reload")) || st.IsName("Reload");
            bool twoHandValid = !isReloading && !st.IsName("Death") && _leftHand != null;

            float dt = Time.deltaTime;
            _twoHandBlend = Mathf.MoveTowards(_twoHandBlend, twoHandValid ? 1f : 0f, dt * 8f);

            riflePivot.position = rightPalm;

            if (_isClimbing || _isCarryingBody)
            {
                // Stow/lower rifle cleanly while climbing a ladder or carrying a downed enemy
                Quaternion stowRot = transform.rotation * Quaternion.Euler(_isClimbing ? -68f : 42f, 24f, 0f);
                riflePivot.position = (_chest != null ? _chest.position : transform.position + Vector3.up * 1.25f)
                    - transform.forward * (_isClimbing ? 0.24f : -0.14f)
                    + transform.right * 0.22f;
                riflePivot.rotation = _hasLastRifleRot ? Quaternion.Slerp(_lastRifleRot, stowRot, dt * 10f) : stowRot;
                _lastRifleRot = riflePivot.rotation;
                _hasLastRifleRot = true;
                return;
            }

            Vector3 aimVec = leftPalm - rightPalm;
            if (twoHandValid && aimVec.sqrMagnitude > 0.02f && aimVec.sqrMagnitude < 0.42f)
            {
                _wasReloading = false;
                Vector3 fwd = aimVec.normalized;
                Vector3 upRef = (_chest != null ? Vector3.Slerp(Vector3.up, _chest.up, 0.25f) : Vector3.up).normalized;
                if (Mathf.Abs(Vector3.Dot(fwd, upRef)) > 0.92f) upRef = transform.up;

                Quaternion twoHandRot = Quaternion.LookRotation(fwd, upRef);
                riflePivot.rotation = _hasLastRifleRot
                    ? Quaternion.Slerp(_lastRifleRot, twoHandRot, Mathf.Clamp01(_twoHandBlend))
                    : twoHandRot;
                _lastRifleRot = riflePivot.rotation;
                _hasLastRifleRot = true;
            }
            else if (isReloading && _chest != null)
            {
                if (!_wasReloading)
                {
                    _wasReloading = true;
                    _reloadLocalOffset = Quaternion.Inverse(_chest.rotation) * (_hasLastRifleRot ? _lastRifleRot : transform.rotation);
                }
                Quaternion targetRot = _chest.rotation * _reloadLocalOffset;
                riflePivot.rotation = _hasLastRifleRot
                    ? Quaternion.Slerp(_lastRifleRot, targetRot, dt * 8f)
                    : targetRot;
                _lastRifleRot = riflePivot.rotation;
                _hasLastRifleRot = true;
            }

            // Weapon Wall-Avoidance for player: tuck rifle back & pitch muzzle up near walls
            if (isPlayer)
            {
                Vector3 checkOrigin = transform.position + Vector3.up * (_isProne ? 0.55f : (_crouching ? 1.05f : 1.38f));
                int wallMask = (1 << 0) | (1 << 8);
                bool hitWall = Physics.SphereCast(checkOrigin, 0.14f, transform.forward, out RaycastHit wHit, 0.92f, wallMask, QueryTriggerInteraction.Ignore);
                float targetAvoid = hitWall ? Mathf.Clamp01(1f - (wHit.distance - 0.28f) / 0.64f) : 0f;
                _wallAvoidWeight = Mathf.Lerp(_wallAvoidWeight, targetAvoid, dt * 10f);
                if (_wallAvoidWeight > 0.01f)
                {
                    riflePivot.position -= transform.forward * (0.22f * _wallAvoidWeight);
                    riflePivot.rotation = Quaternion.Slerp(
                        riflePivot.rotation,
                        riflePivot.rotation * Quaternion.Euler(-44f, 0f, 0f),
                        _wallAvoidWeight);
                }
            }
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (animator != null && animator.gameObject == gameObject)
                HandleAnimatorIK(layerIndex);
        }

        /// <summary>
        /// Forwarded from AnimatorIkRelay on the Animator GameObject (or direct OnAnimatorIK when co-located).
        /// Keeps RightHand free to follow Mixamo Rifle animations unless rightHandGrip is explicitly set,
        /// while gently locking LeftHand onto the rifle forend grip (releasing during Reload/Death).
        /// </summary>
        public void HandleAnimatorIK(int layerIndex)
        {
            if (animator == null) return;
            if (!_isAlive)
            {
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
                animator.SetLookAtWeight(0f);
                return;
            }

            if (rightHandGrip != null && _currentRightIkWeight > 0.01f)
            {
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _currentRightIkWeight);
                animator.SetIKRotationWeight(AvatarIKGoal.RightHand, _currentRightIkWeight);
                animator.SetIKPosition(AvatarIKGoal.RightHand, rightHandGrip.position);
                animator.SetIKRotation(AvatarIKGoal.RightHand, rightHandGrip.rotation);
            }
            else
            {
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            }

            if (leftHandGrip != null && _currentLeftIkWeight > 0.01f)
            {
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _currentLeftIkWeight);
                animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, _currentLeftIkWeight * 0.5f);
                animator.SetIKPosition(AvatarIKGoal.LeftHand, leftHandGrip.position);
                animator.SetIKRotation(AvatarIKGoal.LeftHand, leftHandGrip.rotation);
            }
            else
            {
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0f);
                animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, 0f);
            }

            if (_currentLookWeight > 0.01f)
            {
                Vector3 lookPos = _lookScanWorldPos.sqrMagnitude > 0.01f
                    ? _lookScanWorldPos
                    : (aimLookTarget != null ? aimLookTarget.position : transform.position + transform.forward * 6f + Vector3.up * 1.55f);
                animator.SetLookAtWeight(_currentLookWeight, _targetBodyLookWeight, 0.88f, 0.95f, 0.5f);
                animator.SetLookAtPosition(lookPos);
            }
            else
            {
                animator.SetLookAtWeight(0f);
            }
        }
    }
}
