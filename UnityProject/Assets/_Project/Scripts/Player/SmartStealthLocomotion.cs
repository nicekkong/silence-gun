using UnityEngine;
using SilenceGun.AI;
using SilenceGun.Cinematics;
using SilenceGun.Core;
using SilenceGun.Environment;

namespace SilenceGun.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class SmartStealthLocomotion : MonoBehaviour, IStealthVisibilityProvider, ISwayProvider, IResupplyReceiver, ILadderClimber
    {
        [Header("References")]
        [SerializeField] private TacticalCameraController cameraController;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private LayerMask coverLayerMask;
        [SerializeField] private LayerMask enemyLayerMask;

        private ICharacterAnimator _charAnimator;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 1.80f;
        [SerializeField] private float runSpeed = 4.15f;
        [SerializeField] private float crouchSpeed = 1.45f;
        [SerializeField] private float proneSpeed = 0.85f;
        [SerializeField] private float accelRate = 10f;
        [SerializeField] private float decelRate = 12f;
        [SerializeField] private float gravity = -18f;
        [SerializeField] private float turnSpeed = 10f;

        [Header("Assassination")]
        [SerializeField] private float assassinationRange = 1.9f;
        [SerializeField] private float rearDotThreshold = -0.35f;

        [Header("Health & Bandages")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private int maxBandages = 2;
        [SerializeField] private float bandageHealAmount = 45f;

        [Header("Distraction Stone")]
        [SerializeField] private float stoneCooldown = 3.5f;
        [SerializeField] private float stoneThrowRange = 13f;
        [SerializeField] private float stoneNoiseRadius = 14f;

        private CharacterController _controller;
        private float _currentHealth = 100f;
        private int _bandagesRemaining = 2;
        private float _stoneCooldownTimer;
        private Vector2 _moveInput;
        private float _currentHorizSpeed;
        private float _verticalVelocity;
        private int _foliageOverlapCount;
        private bool _inCover;
        private float _coverExitTimer;
        private float _footstepNoiseTimer;
        private float _surfaceFootstepTimer;
        private float _contextCheckTimer;
        private bool _isVaulting;
        private bool _isClimbingLadder;
        private EnemyDamageReceiver _carriedCorpse;
        private EnemyDamageReceiver _contextCorpse;
        private IContextInteractable _contextInteractable;
        private Vector3 _vaultLandingPos;
        private bool _canVault;
        private readonly Collider[] _contextHits = new Collider[12];
        private PlayerStance _stance = PlayerStance.Standing;
        private StealthPosture _posture = StealthPosture.Exposed;
        private float _assassinationCheckTimer;
        private EnemyDamageReceiver _assassinationCandidate;
        private readonly Collider[] _enemyHits = new Collider[8];

        public StealthPosture CurrentPosture => _posture;
        public PlayerStance CurrentStance => _stance;
        public int BandagesRemaining => _bandagesRemaining;
        public int MaxBandages => maxBandages;
        public bool IsSupportedAim => _stance == PlayerStance.Prone || _inCover;
        public float StanceSwayMultiplier => _stance == PlayerStance.Prone ? 0.26f : (_inCover ? 0.38f : (_stance == PlayerStance.Crouching ? 0.68f : 1.0f));
        public Transform RootTransform => transform;
        public Vector3 EyePosition
        {
            get
            {
                bool isScoping = cameraController != null && cameraController.CurrentMode == CameraMode.OpticalScope;
                float eyeY = _stance == PlayerStance.Prone
                    ? 0.44f
                    : _stance == PlayerStance.Crouching
                        ? ((isScoping && _inCover) ? 1.42f : 1.05f)
                        : 1.52f;
                return transform.position + Vector3.up * eyeY;
            }
        }
        public bool IsAlive => _currentHealth > 0f;
        public float VisibilityMultiplier
        {
            get
            {
                float baseVis = _stance == PlayerStance.Prone ? 0.25f : (_stance == PlayerStance.Crouching ? 0.55f : 1.0f);
                if (_foliageOverlapCount > 0) baseVis *= 0.50f;
                if (_inCover) baseVis *= 0.65f;
                return Mathf.Clamp(baseVis, 0.14f, 1.0f);
            }
        }

        public void TakeEnemyFire(float amount)
        {
            if (_currentHealth <= 0f) return;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            PlatformServices.Haptics?.TriggerHeavy();
            GameEvents.RaisePlayerHealthChanged(_currentHealth, maxHealth);
            GameEvents.RaiseHitFeedback($"피격! 체력 {_currentHealth:F0}/{maxHealth:F0}");
        }

        public void TeleportTo(Vector3 pos, Quaternion rot)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            if (_controller != null) _controller.enabled = false;
            transform.SetPositionAndRotation(pos, rot);
            if (_controller != null) _controller.enabled = true;
            _verticalVelocity = 0f;
            _foliageOverlapCount = 0;
        }

        public void Configure(
            TacticalCameraController cam,
            Transform visRoot,
            LayerMask coverMask,
            LayerMask enemyMask)
        {
            cameraController = cam;
            visualRoot = visRoot;
            coverLayerMask = coverMask;
            enemyLayerMask = enemyMask;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _charAnimator = GetComponent<ICharacterAnimator>() ?? GetComponentInChildren<ICharacterAnimator>();
            _currentHealth = maxHealth;
            _bandagesRemaining = maxBandages;
            var briefingDirector = FindAnyObjectByType<BriefingDirector>();
            if (briefingDirector != null)
            {
                briefingDirector.RegisterPlayerDeployCallback(TeleportTo);
            }
        }

        private void Start()
        {
            GameEvents.RaiseStanceChanged(_stance);
            GameEvents.RaiseBandageCountChanged(_bandagesRemaining, maxBandages);
            GameEvents.RaiseStoneCooldownChanged(0f);
        }

        public void SetMoveInput(Vector2 input)
        {
            _moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void CycleCrouch()
        {
            if (_stance == PlayerStance.Standing) SetStance(PlayerStance.Crouching);
            else if (HasCeilingClearance(1.85f)) SetStance(_stance == PlayerStance.Prone ? PlayerStance.Crouching : PlayerStance.Standing);
        }

        public void ToggleProne()
        {
            if (_stance == PlayerStance.Prone)
            {
                if (HasCeilingClearance(1.28f)) SetStance(PlayerStance.Crouching);
            }
            else
            {
                SetStance(PlayerStance.Prone);
            }
        }

        private bool HasCeilingClearance(float targetHeight)
        {
            if (_controller == null) return true;
            float curH = _controller.height;
            float extra = targetHeight - curH;
            if (extra <= 0.05f) return true;
            Vector3 origin = transform.position + Vector3.up * (curH - 0.15f);
            return !Physics.SphereCast(origin, 0.25f, Vector3.up, out _, extra + 0.05f, coverLayerMask, QueryTriggerInteraction.Ignore);
        }

        public void SetStance(PlayerStance next)
        {
            if (_stance == next) return;
            _stance = next;
            GameEvents.RaiseStanceChanged(_stance);
            if (_charAnimator is HumanoidRifleAnimator hum)
                hum.SetProne(_stance == PlayerStance.Prone);
            GameEvents.RaisePlaySfx("footstep", false);
        }

        public int AddBandage(int amount)
        {
            int before = _bandagesRemaining;
            _bandagesRemaining = Mathf.Clamp(_bandagesRemaining + amount, 0, maxBandages + 2);
            GameEvents.RaiseBandageCountChanged(_bandagesRemaining, maxBandages);
            return _bandagesRemaining - before;
        }

        public void ReceiveResupply(int roundsPerWeapon, int bandages, out int addedRounds, out int addedBandages)
        {
            var wc = GetComponent<SilenceGun.Weapons.WeaponController>();
            addedRounds = wc != null ? wc.RefillReserveAmmo(roundsPerWeapon) : roundsPerWeapon;
            addedBandages = AddBandage(bandages);
        }

        public bool TryUseBandage()
        {
            if (!IsAlive) return false;
            if (_bandagesRemaining <= 0)
            {
                GameEvents.RaiseHitFeedback("응급 붕대가 없습니다!");
                return false;
            }
            if (_currentHealth >= maxHealth - 0.5f)
            {
                GameEvents.RaiseHitFeedback("체력이 이미 가득 차 있습니다.");
                return false;
            }
            _bandagesRemaining--;
            _currentHealth = Mathf.Min(maxHealth, _currentHealth + bandageHealAmount);
            GameEvents.RaisePlaySfx("bandage_heal", true);
            GameEvents.RaisePlayerHealthChanged(_currentHealth, maxHealth);
            GameEvents.RaiseBandageCountChanged(_bandagesRemaining, maxBandages);
            GameEvents.RaiseHitFeedback($"응급 처치! 체력 +{_currentHealth:F0}/{maxHealth:F0}");
            return true;
        }

        public bool TryThrowStone()
        {
            if (!IsAlive) return false;
            if (_stoneCooldownTimer > 0f)
            {
                GameEvents.RaiseHitFeedback($"돌멩이 준비 중 ({_stoneCooldownTimer:F1}초)");
                return false;
            }
            _stoneCooldownTimer = stoneCooldown;
            GameEvents.RaiseStoneCooldownChanged(1f);

            Vector3 start = transform.position + Vector3.up * (_stance == PlayerStance.Prone ? 0.65f : 1.35f) + transform.forward * 0.45f;
            Vector3 fwd = cameraController != null && cameraController.MainCamera != null
                ? cameraController.MainCamera.transform.forward
                : transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = transform.forward;
            fwd.Normalize();

            Vector3 target = start + fwd * stoneThrowRange;
            if (Physics.Raycast(start, fwd, out RaycastHit wallHit, stoneThrowRange, coverLayerMask | (1 << 0), QueryTriggerInteraction.Ignore))
                target = wallHit.point - fwd * 0.35f;
            if (Physics.Raycast(target + Vector3.up * 4f, Vector3.down, out RaycastHit floorHit, 12f, (1 << 0) | coverLayerMask, QueryTriggerInteraction.Ignore))
                target = floorHit.point + Vector3.up * 0.08f;

            StartCoroutine(StoneArcRoutine(start, target));
            GameEvents.RaiseHitFeedback("돌멩이 투척 — 주변 적 유인!");
            return true;
        }

        private System.Collections.IEnumerator StoneArcRoutine(Vector3 start, Vector3 end)
        {
            var pebble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pebble.name = "DistractionStone";
            Destroy(pebble.GetComponent<Collider>());
            pebble.transform.localScale = Vector3.one * 0.12f;
            var r = pebble.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.55f, 0.52f, 0.48f);

            const float flightDur = 0.58f;
            float t = 0f;
            while (t < flightDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / flightDur);
                Vector3 p = Vector3.Lerp(start, end, u);
                p.y += Mathf.Sin(u * Mathf.PI) * 2.4f;
                pebble.transform.position = p;
                yield return null;
            }

            Destroy(pebble);
            GameEvents.RaisePlaySfx("stone_clink", true);
            ImpactVfxSpawner.Instance.SpawnDust(end, Vector3.up);
            GameEvents.RaiseNoiseEmitted(new NoiseEvent
            {
                Position = end,
                Radius = stoneNoiseRadius,
                Type = NoiseType.Distraction
            });
        }

        public bool TryExecuteAssassination()
        {
            if (_assassinationCandidate == null || !_assassinationCandidate.IsAlive) return false;
            _charAnimator?.TriggerAssassinationLunge();
            _assassinationCandidate.ExecuteSilentAssassination(transform.forward);
            PlatformServices.Haptics?.TriggerHeavy();
            _assassinationCandidate = null;
            GameEvents.RaiseAssassinationPromptChanged(false, string.Empty);
            return true;
        }

        public bool HasAssassinationCandidate => _assassinationCandidate != null && _assassinationCandidate.IsAlive;

        public void BeginLadderClimb(Vector3 bottomWorld, Vector3 topWorld, bool climbUp, Vector3 facing)
        {
            if (_isClimbingLadder || _isVaulting) return;
            if (_carriedCorpse != null) DropCarriedCorpse();
            StartCoroutine(LadderClimbRoutine(bottomWorld, topWorld, climbUp, facing));
        }

        private System.Collections.IEnumerator LadderClimbRoutine(Vector3 bottomWorld, Vector3 topWorld, bool climbUp, Vector3 facing)
        {
            _isClimbingLadder = true;
            _controller.enabled = false;
            if (_charAnimator is HumanoidRifleAnimator hum) hum.SetClimbing(true);
            GameEvents.RaiseContextActionChanged(false, string.Empty);

            Vector3 start = climbUp ? bottomWorld : topWorld;
            Vector3 end = climbUp ? topWorld : bottomWorld;
            Quaternion rot = facing.sqrMagnitude > 0.01f ? Quaternion.LookRotation(new Vector3(facing.x, 0f, facing.z).normalized) : transform.rotation;
            transform.rotation = rot;

            float duration = 1.65f;
            float elapsed = 0f;
            float stepTimer = 0f;
            while (elapsed < duration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    stepTimer = 0.32f;
                    GameEvents.RaisePlaySfx("ladder_step", false);
                }
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                transform.position = Vector3.Lerp(start, end, u);
                yield return null;
            }

            transform.position = end;
            _controller.enabled = true;
            if (_charAnimator is HumanoidRifleAnimator humEnd) humEnd.SetClimbing(false);
            _isClimbingLadder = false;
            GameEvents.RaiseHitFeedback(climbUp ? "망루 고지대 확보!" : "지상 복귀 완료");
        }

        private System.Collections.IEnumerator VaultRoutine(Vector3 landingPos)
        {
            _isVaulting = true;
            _controller.enabled = false;
            GameEvents.RaisePlaySfx("vault_whoosh", true);
            GameEvents.RaiseContextActionChanged(false, string.Empty);

            Vector3 start = transform.position;
            float peakY = Mathf.Max(start.y, landingPos.y) + 1.05f;
            const float dur = 0.48f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                Vector3 p = Vector3.Lerp(start, landingPos, u);
                p.y = Mathf.Lerp(start.y, landingPos.y, u) + Mathf.Sin(u * Mathf.PI) * (peakY - Mathf.Lerp(start.y, landingPos.y, u));
                transform.position = p;
                yield return null;
            }

            transform.position = landingPos;
            _controller.enabled = true;
            ImpactVfxSpawner.Instance.SpawnFootstepDust(landingPos, SurfaceMaterialTag.Resolve(null, landingPos));
            _isVaulting = false;
        }

        public bool TryExecuteContextAction()
        {
            if (_isVaulting || _isClimbingLadder || !IsAlive) return false;

            if (_carriedCorpse != null)
            {
                DropCarriedCorpse();
                return true;
            }
            if (_contextInteractable != null && _contextInteractable.CanInteract(transform))
            {
                _contextInteractable.Interact(transform);
                return true;
            }
            if (_canVault)
            {
                StartCoroutine(VaultRoutine(_vaultLandingPos));
                return true;
            }
            if (_contextCorpse != null && !_contextCorpse.IsAlive)
            {
                if (!_contextCorpse.IsLooted)
                {
                    if (_contextCorpse.TryLoot(this, out string msg))
                    {
                        GameEvents.RaiseHitFeedback(msg);
                    }
                    return true;
                }
                else
                {
                    _carriedCorpse = _contextCorpse;
                    _carriedCorpse.SetCarried(true, transform);
                    if (_charAnimator is HumanoidRifleAnimator hum) hum.SetCarryingBody(true);
                    GameEvents.RaiseHitFeedback($"{_carriedCorpse.TargetDisplayName} 시체 운반 중 — 수풀에 은닉하세요");
                    GameEvents.RaiseContextActionChanged(true, "[내려놓기] 시체 내려놓기");
                    return true;
                }
            }
            return false;
        }

        private void DropCarriedCorpse()
        {
            if (_carriedCorpse == null) return;
            EnemyDamageReceiver c = _carriedCorpse;
            _carriedCorpse = null;
            c.SetCarried(false, null);
            if (_charAnimator is HumanoidRifleAnimator hum) hum.SetCarryingBody(false);

            if (_foliageOverlapCount > 0)
            {
                c.SetHiddenInFoliage(true);
                GameEvents.RaiseHitFeedback("시체 수풀 은닉 완료 — 적 발견 차단!");
            }
            else
            {
                GameEvents.RaiseHitFeedback("시체를 내려놓았습니다.");
            }
            GameEvents.RaiseContextActionChanged(false, string.Empty);
        }

        private void Update()
        {
            if (_stoneCooldownTimer > 0f)
            {
                _stoneCooldownTimer = Mathf.Max(0f, _stoneCooldownTimer - Time.deltaTime);
                GameEvents.RaiseStoneCooldownChanged(Mathf.Clamp01(_stoneCooldownTimer / Mathf.Max(0.1f, stoneCooldown)));
            }

            if (_isVaulting || _isClimbingLadder) return;

            // Smoothly blend CharacterController height/center for Standing / Crouching / Prone
            if (_controller != null)
            {
                float targetH = _stance == PlayerStance.Prone ? 0.62f : (_stance == PlayerStance.Crouching ? 1.22f : 1.80f);
                _controller.height = Mathf.Lerp(_controller.height, targetH, Time.deltaTime * 10f);
                _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);
            }

            if (cameraController != null && cameraController.CurrentMode != CameraMode.TPSExplore)
            {
                _moveInput = Vector2.zero;
                _currentHorizSpeed = 0f;
                ApplyGravityOnly();
                UpdatePostureVisuals();
                return;
            }

            UpdateMovement();
            UpdateCoverDetection();
            UpdatePostureVisuals();
            UpdateAssassinationSensor();
            UpdateContextSensor();
        }

        private void UpdateMovement()
        {
            float dt = Time.deltaTime;
            float yaw = cameraController != null ? cameraController.Yaw : transform.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 moveDir = yawRot * new Vector3(_moveInput.x, 0f, _moveInput.y);

            float inputMag = _moveInput.magnitude;
            float targetSpeed;
            if (inputMag < 0.05f)
            {
                targetSpeed = 0f;
            }
            else if (_stance == PlayerStance.Prone)
            {
                targetSpeed = proneSpeed * inputMag;
            }
            else if (_stance == PlayerStance.Crouching || _inCover)
            {
                targetSpeed = crouchSpeed * inputMag;
            }
            else if (inputMag <= 0.65f)
            {
                targetSpeed = Mathf.Lerp(0f, walkSpeed, inputMag / 0.65f);
            }
            else
            {
                targetSpeed = Mathf.Lerp(walkSpeed, runSpeed, (inputMag - 0.65f) / 0.35f);
            }
            if (_carriedCorpse != null) targetSpeed = Mathf.Min(targetSpeed, 1.45f);

            float rate = targetSpeed >= _currentHorizSpeed ? accelRate : decelRate;
            _currentHorizSpeed = Mathf.MoveTowards(_currentHorizSpeed, targetSpeed, rate * dt);

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            _verticalVelocity += gravity * dt;

            Vector3 velocity = moveDir.sqrMagnitude > 0.001f ? moveDir.normalized * _currentHorizSpeed : Vector3.zero;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * dt);

            if (moveDir.sqrMagnitude > 0.02f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * turnSpeed);
            }

            // Surface-aware footstep SFX + subtle dust/rustle when moving
            if (_controller.isGrounded && _currentHorizSpeed > 0.35f)
            {
                _surfaceFootstepTimer -= dt;
                if (_surfaceFootstepTimer <= 0f)
                {
                    _surfaceFootstepTimer = _stance == PlayerStance.Prone ? 0.62f : (_currentHorizSpeed > 3.1f ? 0.30f : 0.48f);
                    Collider groundCol = null;
                    if (Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out RaycastHit gHit, 1.2f, (1 << 0) | coverLayerMask, QueryTriggerInteraction.Ignore))
                    {
                        groundCol = gHit.collider;
                    }
                    SurfaceMaterialType surf = _foliageOverlapCount > 0 ? SurfaceMaterialType.Foliage : SurfaceMaterialTag.Resolve(groundCol, transform.position);
                    string sfx = surf == SurfaceMaterialType.Foliage ? "bush_rustle"
                        : surf == SurfaceMaterialType.Grass ? "footstep_grass"
                        : surf == SurfaceMaterialType.Concrete ? "footstep_concrete"
                        : surf == SurfaceMaterialType.Wood ? "footstep_wood"
                        : surf == SurfaceMaterialType.Metal ? "footstep_metal"
                        : "footstep";
                    GameEvents.RaisePlaySfx(sfx, _currentHorizSpeed > 3.1f);
                    if (_currentHorizSpeed > 2.8f || _stance == PlayerStance.Prone)
                    {
                        ImpactVfxSpawner.Instance.SpawnFootstepDust(transform.position, surf);
                    }
                }
            }
            else
            {
                _surfaceFootstepTimer = 0.14f;
            }

            // Running footstep noise so enemies react to sprinting nearby (walking / crouching / prone stays silent)
            if (_stance == PlayerStance.Standing && _posture == StealthPosture.Exposed && _currentHorizSpeed > 2.85f)
            {
                _footstepNoiseTimer -= dt;
                if (_footstepNoiseTimer <= 0f)
                {
                    _footstepNoiseTimer = 0.45f;
                    GameEvents.RaiseNoiseEmitted(new NoiseEvent
                    {
                        Position = transform.position,
                        Radius = 8.5f,
                        Type = NoiseType.Footstep
                    });
                }
            }
            else
            {
                _footstepNoiseTimer = 0.12f;
            }
        }

        private void ApplyGravityOnly()
        {
            if (_controller.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * Time.deltaTime;
            _controller.Move(new Vector3(0f, _verticalVelocity, 0f) * Time.deltaTime);
        }

        private void UpdateCoverDetection()
        {
            Vector3 origin = transform.position + Vector3.up * 0.75f;
            bool wallAhead = Physics.SphereCast(origin, 0.25f, transform.forward, out _, 0.78f, coverLayerMask, QueryTriggerInteraction.Ignore);

            // Prevent sprinting past sandbags from snapping straight into crouch-walk
            if (wallAhead && _currentHorizSpeed < 2.25f)
            {
                _inCover = true;
                _coverExitTimer = 0.22f;
            }
            else if (_inCover)
            {
                _coverExitTimer -= Time.deltaTime;
                if (!wallAhead || _currentHorizSpeed >= 2.65f || _coverExitTimer <= 0f)
                {
                    _inCover = false;
                }
            }

            StealthPosture next = _foliageOverlapCount > 0
                ? StealthPosture.FoliageHidden
                : _inCover
                    ? StealthPosture.InCover
                    : StealthPosture.Exposed;

            if (next != _posture)
            {
                _posture = next;
                GameEvents.RaiseStealthPostureChanged(_posture);
            }
        }

        private void UpdatePostureVisuals()
        {
            bool crouched = _stance == PlayerStance.Crouching || _posture != StealthPosture.Exposed;
            cameraController?.SetPostureState(_stance, _inCover, _currentHorizSpeed);

            if (_charAnimator != null)
            {
                float animSpeed = cameraController != null && cameraController.CurrentMode != CameraMode.TPSExplore ? 0f : _currentHorizSpeed;
                _charAnimator.SetExternalState(animSpeed, crouched && _stance != PlayerStance.Prone, _posture == StealthPosture.InCover, false);
                if (_charAnimator is HumanoidRifleAnimator hum)
                    hum.SetProne(_stance == PlayerStance.Prone);
            }
        }

        private void UpdateAssassinationSensor()
        {
            _assassinationCheckTimer += Time.deltaTime;
            if (_assassinationCheckTimer < 0.1f) return;
            _assassinationCheckTimer = 0f;

            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.9f, assassinationRange, _enemyHits, enemyLayerMask, QueryTriggerInteraction.Ignore);
            EnemyDamageReceiver best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                EnemyDamageReceiver enemy = _enemyHits[i].GetComponentInParent<EnemyDamageReceiver>();
                if (enemy == null || !enemy.IsAlive || enemy.IsAlerted) continue;

                Vector3 toPlayer = transform.position - enemy.transform.position;
                toPlayer.y = 0f;
                float distSq = toPlayer.sqrMagnitude;
                if (distSq > assassinationRange * assassinationRange || distSq < 0.001f) continue;

                Vector3 enemyFwd = enemy.transform.forward;
                enemyFwd.y = 0f;
                float dot = Vector3.Dot(enemyFwd.normalized, toPlayer.normalized);
                if (dot < rearDotThreshold && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = enemy;
                }
            }

            if (best != _assassinationCandidate)
            {
                _assassinationCandidate = best;
                GameEvents.RaiseAssassinationPromptChanged(best != null, best != null ? best.TargetDisplayName : string.Empty);
            }
        }

        private void UpdateContextSensor()
        {
            _contextCheckTimer += Time.deltaTime;
            if (_contextCheckTimer < 0.1f) return;
            _contextCheckTimer = 0f;

            if (_carriedCorpse != null)
            {
                GameEvents.RaiseContextActionChanged(true, _foliageOverlapCount > 0 ? "[은닉] 수풀에 시체 숨기기" : "[내려놓기] 시체 내려놓기");
                return;
            }

            // 1. World IContextInteractable (Generator / Watchtower Ladder)
            _contextInteractable = null;
            int bestPrio = -1;
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.9f, 2.8f, _contextHits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < hitCount; i++)
            {
                MonoBehaviour[] monos = _contextHits[i].GetComponentsInParent<MonoBehaviour>();
                for (int m = 0; m < monos.Length; m++)
                {
                    if (monos[m] is IContextInteractable ci && ci.CanInteract(transform) && ci.InteractionPriority > bestPrio)
                    {
                        bestPrio = ci.InteractionPriority;
                        _contextInteractable = ci;
                    }
                }
            }
            if (_contextInteractable != null)
            {
                _canVault = false;
                _contextCorpse = null;
                GameEvents.RaiseContextActionChanged(true, _contextInteractable.InteractionPrompt);
                return;
            }

            // 2. Low cover vaulting check
            _canVault = false;
            if (_stance != PlayerStance.Prone)
            {
                Vector3 rayOrigin = transform.position + Vector3.up * 0.72f;
                if (Physics.Raycast(rayOrigin, transform.forward, out RaycastHit covHit, 1.35f, coverLayerMask, QueryTriggerInteraction.Ignore))
                {
                    CoverSurface cs = covHit.collider.GetComponentInParent<CoverSurface>();
                    if (cs != null && covHit.collider.bounds.max.y - transform.position.y <= 1.32f)
                    {
                        Vector3 beyond = transform.position + transform.forward * (covHit.distance + 1.35f);
                        if (Physics.Raycast(beyond + Vector3.up * 2.2f, Vector3.down, out RaycastHit landHit, 4.0f, (1 << 0) | coverLayerMask, QueryTriggerInteraction.Ignore))
                        {
                            _canVault = true;
                            _vaultLandingPos = landHit.point;
                        }
                    }
                }
            }
            if (_canVault)
            {
                _contextCorpse = null;
                GameEvents.RaiseContextActionChanged(true, "[넘기] 엄폐물 도약");
                return;
            }

            // 3. Dead enemy loot or carry
            _contextCorpse = null;
            int corpseCount = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.8f, 2.2f, _enemyHits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < corpseCount; i++)
            {
                EnemyDamageReceiver e = _enemyHits[i].GetComponentInParent<EnemyDamageReceiver>();
                if (e != null && !e.IsAlive && !e.IsBeingCarried)
                {
                    _contextCorpse = e;
                    break;
                }
            }
            if (_contextCorpse != null)
            {
                string prompt = !_contextCorpse.IsLooted
                    ? "[노획] 탄약·붕대 회수"
                    : "[운반] 시체 옮기기";
                GameEvents.RaiseContextActionChanged(true, prompt);
                return;
            }

            GameEvents.RaiseContextActionChanged(false, string.Empty);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<StealthFoliageZone>() != null)
            {
                _foliageOverlapCount++;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<StealthFoliageZone>() != null)
            {
                _foliageOverlapCount = Mathf.Max(0, _foliageOverlapCount - 1);
            }
        }
    }
}
