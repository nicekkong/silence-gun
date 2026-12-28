using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.AI
{
    public class EnemyStealthAgent : MonoBehaviour, IRadarEnemy, IExplosionShockable, ICrewAlertable
    {
        [Header("Role & References")]
        [SerializeField] private EnemyRole role = EnemyRole.Infantry;
        [SerializeField] private EnemyDamageReceiver damageReceiver;
        [SerializeField] private EnemyStatusBadge3D statusBadge;
        [SerializeField] private Transform[] patrolWaypoints;
        [SerializeField] private LayerMask visionObstacleMask;

        [Header("Movement Speeds (Matched to WW2_Enemy_Humanoid: Patrol=1.45 / Run=4.15)")]
        [SerializeField] private float patrolSpeed = 1.45f;
        [SerializeField] private float suspiciousSpeed = 1.75f;
        [SerializeField] private float searchSprintSpeed = 4.15f;
        [SerializeField] private float alertSpeed = 4.15f;
        [SerializeField] private float turnSpeed = 8.5f;

        [Header("Sensors")]
        [SerializeField] private float nearVisionDistance = 9.5f;
        [SerializeField] private float midVisionDistance = 30f;
        [SerializeField] private float visionHalfAngleDeg = 60f;
        [SerializeField] private float corpseDetectRange = 13f;

        [Header("Escalation")]
        [SerializeField] private float radioCallDuration = 4.5f;
        [SerializeField] private float alarmSprintRange = 28f;
        [SerializeField] private float enemyShotDamage = 14f;
        [SerializeField] private float enemyShotInterval = 1.35f;

        private AlertStage _stage = AlertStage.Patrol;
        private int _waypointIndex;
        private float _waypointWaitTimer;
        private float _sensorTimer;
        private float _suspicionGauge;
        private float _stateTimer;
        private float _timeSinceLastSawPlayer;
        private float _radioCountdown;
        private bool _isRadioCalling;
        private bool _briefingPaused = true;
        private float _shotTimer;
        private float _frameMoveSpeed;
        private bool _frameCrouching;
        private bool _frameAiming;
        private Vector3 _lookWorldPoint;
        private float _lookWeight;
        private float _lookBodyWeight = 0.25f;
        private float _scanPhase;
        private float _baseScanYaw;
        private bool _scanYawCaptured;
        private float _searchRepositionTimer;
        private Vector3 _searchSubPoint;
        private bool _hasSearchSubPoint;
        private bool _alertCrouchStance;
        private float _alertStanceTimer;
        private float _stunTimer;
        private bool _isLimping;
        private Vector3 _coverPoint;
        private bool _hasCoverPoint;
        private float _coverRefreshTimer;
        private float _coverPeekTimer;
        private bool _coverPeeking;
        private readonly Collider[] _coverHits = new Collider[12];
        private ICharacterAnimator _charAnim;

        private Vector3 _investigatePoint;
        private IAlarmNode _targetAlarmNode;
        private IStealthVisibilityProvider _player;
        private readonly HashSet<EnemyDamageReceiver> _checkedCorpses = new HashSet<EnemyDamageReceiver>();
        private readonly RaycastHit[] _losHits = new RaycastHit[8];
        private static readonly List<EnemyDamageReceiver> AllEnemiesCache = new List<EnemyDamageReceiver>(24);
        private static readonly List<IAlarmNode> AlarmNodesCache = new List<IAlarmNode>(12);

        public AlertStage CurrentStage => _stage;
        public EnemyRole Role => role;
        public Transform RadarTransform => transform;
        public bool IsAlive => damageReceiver != null && damageReceiver.IsAlive;
        public bool IsCritical => damageReceiver != null && damageReceiver.IsCriticalTarget;
        public bool IsTagged => damageReceiver != null && damageReceiver.IsTagged;
        public float VisionHalfAngleDeg => visionHalfAngleDeg;
        public float MidVisionDistance => midVisionDistance;

        public void Configure(
            EnemyRole enemyRole,
            EnemyDamageReceiver receiver,
            EnemyStatusBadge3D badge,
            Transform[] waypoints,
            LayerMask obstacleMask,
            float midVision = 28f)
        {
            role = enemyRole;
            damageReceiver = receiver;
            statusBadge = badge;
            patrolWaypoints = waypoints;
            visionObstacleMask = obstacleMask;
            midVisionDistance = midVision;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticCaches()
        {
            AllEnemiesCache.Clear();
            AlarmNodesCache.Clear();
        }

        private void OnEnable()
        {
            GameEvents.OnNoiseEmitted += HandleNoise;
            GameEvents.OnBriefingStateChanged += HandleBriefingChanged;
            if (damageReceiver != null) damageReceiver.OnDamagedOrKilled += HandleDamagedOrKilled;
        }

        private void OnDisable()
        {
            GameEvents.OnNoiseEmitted -= HandleNoise;
            GameEvents.OnBriefingStateChanged -= HandleBriefingChanged;
            if (damageReceiver != null) damageReceiver.OnDamagedOrKilled -= HandleDamagedOrKilled;
            StealthAlertManager.Instance?.Unregister(this);
            if (_isRadioCalling)
            {
                _isRadioCalling = false;
                GameEvents.RaiseRadioAlertWarning(false, string.Empty, 0f);
            }
        }

        private void Start()
        {
            if (damageReceiver == null) damageReceiver = GetComponent<EnemyDamageReceiver>();
            if (statusBadge == null) statusBadge = GetComponent<EnemyStatusBadge3D>();
            _charAnim = GetComponent<ICharacterAnimator>() ?? GetComponentInChildren<ICharacterAnimator>();

            StealthAlertManager.Instance?.Register(this);
            if (damageReceiver != null && !AllEnemiesCache.Contains(damageReceiver))
            {
                AllEnemiesCache.Add(damageReceiver);
            }

            if (AlarmNodesCache.Count == 0)
            {
                var monos = FindObjectsByType<MonoBehaviour>();
                for (int i = 0; i < monos.Length; i++)
                {
                    if (monos[i] is IAlarmNode node) AlarmNodesCache.Add(node);
                }
            }

            FindPlayer();
            _briefingPaused = MissionStageManager.Instance != null && MissionStageManager.Instance.State == MissionState.Briefing;
            SyncBadge();
        }

        private void FindPlayer()
        {
            if (_player != null) return;
            var monos = FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < monos.Length; i++)
            {
                if (monos[i] is IStealthVisibilityProvider provider)
                {
                    _player = provider;
                    break;
                }
            }
        }

        private void HandleBriefingChanged(bool active)
        {
            _briefingPaused = active;
        }

        private void HandleDamagedOrKilled(DamageInfo info, DamageResult result)
        {
            if (result.Killed)
            {
                if (_isRadioCalling)
                {
                    _isRadioCalling = false;
                    GameEvents.RaiseRadioAlertWarning(false, string.Empty, 0f);
                    GameEvents.RaiseHitFeedback("무전병 제압 — 경보 호출 차단 성공!");
                }
                SyncBadge();
                return;
            }

            // Survived hit (e.g., helmet deflected or body shot) -> immediately investigate shot source!
            if (_player != null)
            {
                _investigatePoint = _player.RootTransform.position;
            }
            SetStage(AlertStage.Searching);
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (!IsAlive || _briefingPaused) return;
            float dist = Vector3.Distance(transform.position, noise.Position);
            if (dist > noise.Radius) return;

            _investigatePoint = noise.Position;
            if (noise.Type == NoiseType.Explosion)
            {
                SetStage(AlertStage.Searching);
            }
            else if (noise.Type == NoiseType.Distraction && _stage < AlertStage.Alert)
            {
                if (_stage == AlertStage.Patrol) SetStage(AlertStage.Suspicious);
                GameEvents.RaiseHitFeedback($"{damageReceiver.TargetDisplayName}: 돌멩이 소리에 이끌려 이동 중");
            }
            else if (_stage == AlertStage.Patrol)
            {
                SetStage(AlertStage.Suspicious);
            }
            else if (_stage == AlertStage.Suspicious)
            {
                SetStage(AlertStage.Searching);
            }
        }

        public void ForceEnterAlert(Vector3 knownPlayerPos)
        {
            if (!IsAlive) return;
            _investigatePoint = knownPlayerPos;
            _timeSinceLastSawPlayer = 0f;
            SetStage(AlertStage.Alert);
        }

        public void NotifyCorpseOrSquadAlert(Vector3 pos)
        {
            if (!IsAlive || _stage == AlertStage.Alert) return;
            _investigatePoint = pos;
            SetStage(AlertStage.Searching);
        }

        public void NotifySquadAlert(Vector3 pos) => NotifyCorpseOrSquadAlert(pos);

        public void ApplyHitReaction(HitZone zone, float stunDuration, bool inflictLimp)
        {
            if (!IsAlive) return;
            _stunTimer = Mathf.Max(_stunTimer, stunDuration);
            if (inflictLimp) _isLimping = true;
        }

        public void ApplyExplosionShock(Vector3 blastCenter)
        {
            if (!IsAlive) return;
            _stunTimer = Mathf.Max(_stunTimer, 1.35f);
            _frameCrouching = true;
            _investigatePoint = blastCenter;
            if (_charAnim is HumanoidRifleAnimator hum)
            {
                hum.PlayHitReaction(HitZone.Torso, (transform.position - blastCenter).normalized);
            }
            if (_stage < AlertStage.Searching) SetStage(AlertStage.Searching);
        }

        public void ResetAgentState()
        {
            _stunTimer = 0f;
            _isLimping = false;
            _suspicionGauge = 0f;
            SetStage(AlertStage.Patrol);
        }

        private void Update()
        {
            if (_briefingPaused || !IsAlive) return;
            if (MissionStageManager.Instance != null && MissionStageManager.Instance.State != MissionState.InProgress) return;

            float dt = Time.deltaTime;
            _stateTimer += dt;
            _timeSinceLastSawPlayer += dt;

            _sensorTimer += dt;
            if (_sensorTimer >= 0.1f)
            {
                float step = _sensorTimer;
                _sensorTimer = 0f;
                TickVisionSensor(step);
                TickCorpseSensor();
            }

            _frameMoveSpeed = 0f;
            _frameCrouching = false;
            _frameAiming = _stage >= AlertStage.Searching;
            _lookWeight = 0f;
            _lookBodyWeight = 0.25f;

            // Brief pain stagger pause so enemy visibly reels when struck
            if (_stunTimer > 0f)
            {
                _stunTimer = Mathf.Max(0f, _stunTimer - dt);
                if (_charAnim != null)
                {
                    _charAnim.SetExternalState(0f, _isLimping, false, false);
                }
                return;
            }

            switch (_stage)
            {
                case AlertStage.Patrol:
                    TickPatrol(dt);
                    break;
                case AlertStage.Suspicious:
                    TickSuspicious(dt);
                    break;
                case AlertStage.Searching:
                    TickSearching(dt);
                    break;
                case AlertStage.Alert:
                    TickAlert(dt);
                    break;
            }

            if (_charAnim != null)
            {
                _charAnim.SetExternalState(_frameMoveSpeed, _frameCrouching, false, _frameAiming);
                if (_charAnim is HumanoidRifleAnimator hum)
                {
                    hum.SetLookScan(_lookWorldPoint, _lookWeight, _lookBodyWeight);
                }
            }
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to, Transform targetRoot)
        {
            Vector3 delta = to - from;
            float dist = delta.magnitude;
            if (dist <= 0.05f) return true;

            int hitCount = Physics.RaycastNonAlloc(from, delta / dist, _losHits, dist, visionObstacleMask, QueryTriggerInteraction.Ignore);
            Transform selfRoot = transform.root;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _losHits[i].collider;
                if (col == null) continue;
                Transform hitRoot = col.transform.root;
                if (hitRoot == selfRoot || (targetRoot != null && hitRoot == targetRoot)) continue;
                return false;
            }
            return true;
        }

        private void TickVisionSensor(float dt)
        {
            FindPlayer();
            if (_player == null || !_player.IsAlive) return;

            Vector3 eyePos = transform.position + Vector3.up * 1.55f;
            Vector3 playerEye = _player.EyePosition;
            Vector3 toPlayer = playerEye - eyePos;
            float dist = toPlayer.magnitude;
            bool playerConcealed = _player.VisibilityMultiplier < 0.8f;
            float effectiveMid = midVisionDistance * _player.VisibilityMultiplier;
            float effectiveNear = nearVisionDistance * Mathf.Lerp(0.55f, 1f, _player.VisibilityMultiplier);

            if (dist > effectiveMid)
            {
                _suspicionGauge = Mathf.Max(0f, _suspicionGauge - dt * 0.35f);
                return;
            }

            Vector3 flatFwd = transform.forward;
            flatFwd.y = 0f;
            Vector3 flatTo = toPlayer;
            flatTo.y = 0f;
            float angle = flatTo.sqrMagnitude > 0.0001f ? Vector3.Angle(flatFwd, flatTo) : 0f;

            // Outside vision cone — allow 360° close-proximity awareness only when exposed (keep rear stealth-kill working when crouched!)
            bool inCloseProximity = !playerConcealed && dist <= 3.6f;
            bool inVisionCone = angle <= visionHalfAngleDeg;
            if (!inVisionCone && !inCloseProximity)
            {
                _suspicionGauge = Mathf.Max(0f, _suspicionGauge - dt * 0.35f);
                return;
            }

            if (!HasLineOfSight(eyePos, playerEye, _player.RootTransform))
            {
                _suspicionGauge = Mathf.Max(0f, _suspicionGauge - dt * 0.35f);
                return;
            }

            // Line of sight confirmed!
            _timeSinceLastSawPlayer = 0f;
            _investigatePoint = _player.RootTransform.position;

            if (inCloseProximity && !inVisionCone)
            {
                if (dist <= 2.3f)
                {
                    _suspicionGauge = 1f;
                    SetStage(AlertStage.Alert);
                    StealthAlertManager.Instance?.TriggerGlobalAlert(_investigatePoint);
                    GameEvents.RaiseStealthThreatDetected(transform.position, 1f);
                    return;
                }
                _suspicionGauge = Mathf.Clamp01(_suspicionGauge + dt * 1.6f);
            }
            else
            {
                // Immediate close-range alert inside vision cone
                float instantDist = playerConcealed ? 2.4f : 4.5f;
                if (dist <= instantDist)
                {
                    _suspicionGauge = 1f;
                    SetStage(AlertStage.Alert);
                    StealthAlertManager.Instance?.TriggerGlobalAlert(_investigatePoint);
                    GameEvents.RaiseStealthThreatDetected(transform.position, 1f);
                    return;
                }

                float fillRate = dist <= effectiveNear
                    ? 1.65f
                    : Mathf.Lerp(0.95f, 0.35f, dist / Mathf.Max(1f, effectiveMid));
                _suspicionGauge = Mathf.Clamp01(_suspicionGauge + dt * fillRate);
            }

            if (_suspicionGauge >= 0.95f)
            {
                SetStage(AlertStage.Alert);
                StealthAlertManager.Instance?.TriggerGlobalAlert(_investigatePoint);
            }
            else if (_suspicionGauge >= 0.78f && _stage == AlertStage.Suspicious)
            {
                SetStage(AlertStage.Searching);
            }
            else if (_suspicionGauge >= 0.35f && _stage == AlertStage.Patrol)
            {
                SetStage(AlertStage.Suspicious);
            }

            if (_suspicionGauge > 0.08f || _stage == AlertStage.Alert)
            {
                GameEvents.RaiseStealthThreatDetected(transform.position, _stage == AlertStage.Alert ? 1f : _suspicionGauge);
            }
        }

        private void TickCorpseSensor()
        {
            Vector3 eyePos = transform.position + Vector3.up * 1.55f;
            for (int i = 0; i < AllEnemiesCache.Count; i++)
            {
                EnemyDamageReceiver other = AllEnemiesCache[i];
                if (other == null || other == damageReceiver || other.IsAlive || other.IsHiddenInFoliage || other.IsBeingCarried || _checkedCorpses.Contains(other)) continue;

                Vector3 corpsePos = other.transform.position + Vector3.up * 0.5f;
                Vector3 toCorpse = corpsePos - eyePos;
                float dist = toCorpse.magnitude;
                if (dist > corpseDetectRange) continue;

                if (Vector3.Angle(transform.forward, toCorpse) > 65f) continue;
                if (!HasLineOfSight(eyePos, corpsePos, other.transform.root)) continue;

                _checkedCorpses.Add(other);
                _investigatePoint = other.transform.position;

                if (other.IsAccidentDeath)
                {
                    // Accident kill exemption — does NOT escalate to Searching/Alert!
                    GameEvents.RaiseHitFeedback("적군이 화물 낙하 사고를 확인 중 (저격수 미발각)");
                    if (_stage == AlertStage.Patrol) SetStage(AlertStage.Suspicious);
                }
                else
                {
                    GameEvents.RaiseHitFeedback($"{damageReceiver.TargetDisplayName}: 시체 발견! 수색 돌입");
                    SetStage(AlertStage.Searching);
                    StealthAlertManager.Instance?.BroadcastSearchNear(transform.position, 22f);
                }
                break;
            }
        }

        private void ApplyScanLook(float dt, float yawAmplitudeDeg, float bodyFraction, float speedRad, float ikWeight, float bodyWeight)
        {
            if (!_scanYawCaptured)
            {
                _baseScanYaw = transform.eulerAngles.y;
                _scanYawCaptured = true;
            }
            _scanPhase += dt * speedRad;
            float offsetDeg = Mathf.Sin(_scanPhase) * yawAmplitudeDeg;

            Quaternion bodyRot = Quaternion.Euler(0f, _baseScanYaw + offsetDeg * bodyFraction, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, bodyRot, dt * 4.0f);

            Vector3 lookDir = Quaternion.Euler(0f, _baseScanYaw + offsetDeg, 0f) * Vector3.forward;
            _lookWorldPoint = transform.position + Vector3.up * 1.55f + lookDir * 9f;
            _lookWeight = ikWeight;
            _lookBodyWeight = bodyWeight;
        }

        private void TickPatrol(float dt)
        {
            if (role == EnemyRole.WatchtowerSniper || patrolWaypoints == null || patrolWaypoints.Length == 0)
            {
                // Watchtower sniper smoothly sweeps left/right across the Normandy valley
                ApplyScanLook(dt, yawAmplitudeDeg: 52f, bodyFraction: 0.65f, speedRad: 0.55f, ikWeight: 0.72f, bodyWeight: 0.25f);
                return;
            }

            Transform targetWp = patrolWaypoints[_waypointIndex];
            if (targetWp == null) return;

            if (MoveToward(targetWp.position, patrolSpeed, dt, stoppingDist: 0.45f))
            {
                // Pause at waypoint and genuinely look left & right before pivoting away
                _waypointWaitTimer += dt;
                ApplyScanLook(dt, yawAmplitudeDeg: 48f, bodyFraction: 0.35f, speedRad: 1.85f, ikWeight: 0.78f, bodyWeight: 0.28f);
                if (_waypointWaitTimer >= 2.8f)
                {
                    _waypointWaitTimer = 0f;
                    _scanYawCaptured = false;
                    _waypointIndex = (_waypointIndex + 1) % patrolWaypoints.Length;
                }
            }
            else
            {
                _scanYawCaptured = false;
            }
        }

        private void TickSuspicious(float dt)
        {
            // Initial startled stop: pivot and stare sharply toward noise/sighting before moving
            if (_stateTimer < 0.85f)
            {
                LookToward(_investigatePoint, dt);
                _lookWorldPoint = _investigatePoint + Vector3.up * 1.35f;
                _lookWeight = 0.88f;
                _lookBodyWeight = 0.38f;
                _scanYawCaptured = false;
                return;
            }

            if (role != EnemyRole.WatchtowerSniper && Vector3.Distance(transform.position, _investigatePoint) > 2.2f)
            {
                _scanYawCaptured = false;
                MoveToward(_investigatePoint, suspiciousSpeed, dt, 1.9f);
                _lookWorldPoint = _investigatePoint + Vector3.up * 1.35f;
                _lookWeight = 0.70f;
                _lookBodyWeight = 0.28f;
            }
            else
            {
                // Arrived at suspicious spot — sweep left & right actively searching!
                ApplyScanLook(dt, yawAmplitudeDeg: 68f, bodyFraction: 0.62f, speedRad: 1.55f, ikWeight: 0.90f, bodyWeight: 0.42f);
            }

            if (_stateTimer >= 7.5f)
            {
                SetStage(AlertStage.Patrol);
            }
        }

        private void TickSearching(float dt)
        {
            if (role == EnemyRole.RadioOperator)
            {
                if (!_isRadioCalling)
                {
                    _isRadioCalling = true;
                    _radioCountdown = radioCallDuration;
                    SyncBadge();
                }

                // Kneel defensively while calling HQ and glancing nervously around
                _frameCrouching = true;
                _frameAiming = false;
                ApplyScanLook(dt, yawAmplitudeDeg: 45f, bodyFraction: 0.30f, speedRad: 2.1f, ikWeight: 0.82f, bodyWeight: 0.30f);

                _radioCountdown -= dt;
                GameEvents.RaiseRadioAlertWarning(true, damageReceiver.TargetDisplayName, Mathf.Max(0f, _radioCountdown));

                if (_radioCountdown <= 0f)
                {
                    _isRadioCalling = false;
                    GameEvents.RaiseRadioAlertWarning(false, string.Empty, 0f);
                    GameEvents.RaiseHitFeedback("무전 경보 호출 완료! 전 구역 경보 발령!");
                    StealthAlertManager.Instance?.TriggerGlobalAlert(_investigatePoint);
                }
                return;
            }

            if (role != EnemyRole.WatchtowerSniper)
            {
                // High-alert infantry SPRINTS (4.35 m/s pure Rifle_Run) to nearest alarm box!
                if (_targetAlarmNode == null) _targetAlarmNode = FindNearestAlarmNode();
                if (_targetAlarmNode != null)
                {
                    _scanYawCaptured = false;
                    _frameAiming = false;
                    if (MoveToward(_targetAlarmNode.Position, searchSprintSpeed, dt, 1.4f))
                    {
                        bool triggered = _targetAlarmNode.TryTriggerAlarm();
                        _targetAlarmNode = null;
                        if (triggered)
                        {
                            StealthAlertManager.Instance?.TriggerGlobalAlert(_investigatePoint);
                            return;
                        }
                    }
                    else
                    {
                        return;
                    }
                }

                // Move aggressively to last known position, then sweep and flank nearby
                Vector3 goal = _hasSearchSubPoint ? _searchSubPoint : _investigatePoint;
                if (MoveToward(goal, searchSprintSpeed, dt, 2.0f))
                {
                    _frameAiming = true;
                    ApplyScanLook(dt, yawAmplitudeDeg: 75f, bodyFraction: 0.72f, speedRad: 2.05f, ikWeight: 0.92f, bodyWeight: 0.45f);
                    _searchRepositionTimer += dt;
                    if (_searchRepositionTimer >= 3.2f)
                    {
                        _searchRepositionTimer = 0f;
                        _scanYawCaptured = false;
                        Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(3.0f, 5.2f);
                        _searchSubPoint = _investigatePoint + new Vector3(offset.x, 0f, offset.y);
                        _hasSearchSubPoint = true;
                    }
                }
                else
                {
                    _frameAiming = false;
                    _scanYawCaptured = false;
                }
            }
            else
            {
                _frameAiming = true;
                ApplyScanLook(dt, yawAmplitudeDeg: 62f, bodyFraction: 0.75f, speedRad: 1.9f, ikWeight: 0.92f, bodyWeight: 0.42f);
            }

            if (_timeSinceLastSawPlayer >= 11.5f && _stateTimer >= 11.5f)
            {
                SetStage(AlertStage.Patrol);
                GameEvents.RaiseHitFeedback($"{damageReceiver.TargetDisplayName} 경계 해제 — 순찰 복귀");
            }
        }

        private void TickAlert(float dt)
        {
            if (_player == null || !_player.IsAlive) return;

            Vector3 targetPos = _timeSinceLastSawPlayer < 2f ? _player.RootTransform.position : _investigatePoint;
            float dist = Vector3.Distance(transform.position, _player.RootTransform.position);

            _lookWorldPoint = _timeSinceLastSawPlayer < 2f ? _player.EyePosition : (_investigatePoint + Vector3.up * 1.45f);
            _lookWeight = 0.92f;
            _lookBodyWeight = 0.45f;

            if (role != EnemyRole.WatchtowerSniper)
            {
                _coverRefreshTimer -= dt;
                if (!_hasCoverPoint || _coverRefreshTimer <= 0f)
                {
                    _coverRefreshTimer = 7.0f;
                    _hasCoverPoint = TryFindTacticalCover(targetPos, out _coverPoint);
                }

                if (_hasCoverPoint)
                {
                    if (MoveToward(_coverPoint, alertSpeed, dt, 0.9f))
                    {
                        LookToward(targetPos, dt);
                        _coverPeekTimer += dt;
                        if (_coverPeeking && _coverPeekTimer >= 1.55f)
                        {
                            _coverPeeking = false;
                            _coverPeekTimer = 0f;
                        }
                        else if (!_coverPeeking && _coverPeekTimer >= 1.25f)
                        {
                            _coverPeeking = true;
                            _coverPeekTimer = 0f;
                        }
                        _frameCrouching = !_coverPeeking || _isLimping;
                        _frameAiming = _coverPeeking;
                    }
                    else
                    {
                        _frameCrouching = false;
                        _frameAiming = false;
                    }
                }
                else if (dist > 15f)
                {
                    // Sprint cleanly toward cover/range before stopping to shoot
                    _frameCrouching = false;
                    _frameAiming = false;
                    MoveToward(targetPos, alertSpeed, dt, 11.5f);
                }
                else
                {
                    LookToward(targetPos, dt);
                    _frameAiming = true;
                    _alertStanceTimer += dt;
                    if (_alertStanceTimer >= 3.5f)
                    {
                        _alertStanceTimer = 0f;
                        _alertCrouchStance = !_alertCrouchStance;
                    }
                    _frameCrouching = _isLimping || _alertCrouchStance;
                }
            }
            else
            {
                LookToward(targetPos, dt);
                _frameAiming = true;
                _frameCrouching = false;
            }

            bool canShoot = _timeSinceLastSawPlayer < 1.2f && dist <= 42f && (!_hasCoverPoint || _coverPeeking || role == EnemyRole.WatchtowerSniper);
            if (canShoot)
            {
                _shotTimer -= dt;
                if (_shotTimer <= 0f)
                {
                    _shotTimer = enemyShotInterval;
                    if (_charAnim is HumanoidRifleAnimator humAnim) humAnim.TriggerFire();
                    GameEvents.RaisePlaySfx("enemy_shot", dist < 24f);
                    ImpactVfxSpawner.Instance.SpawnSpark(transform.position + Vector3.up * (_frameCrouching ? 1.05f : 1.45f) + transform.forward * 0.55f, transform.forward);
                    _player.TakeEnemyFire(enemyShotDamage);
                }
            }

            if (_timeSinceLastSawPlayer >= 12f)
            {
                SetStage(AlertStage.Searching);
            }
        }

        private bool MoveToward(Vector3 worldPos, float speed, float dt, float stoppingDist)
        {
            Vector3 flatDelta = worldPos - transform.position;
            flatDelta.y = 0f;
            float dist = flatDelta.magnitude;
            if (dist <= stoppingDist) return true;

            Vector3 dir = flatDelta / dist;
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, dt * turnSpeed);

            // Cap speed sharply when leg-wounded so enemy visibly limps and cannot sprint to alarm box
            float effectiveSpeed = _isLimping ? Mathf.Min(speed, patrolSpeed * 0.58f) : speed;
            // Only advance along transform.forward once body aligns — eliminates crab-walking/moonwalking!
            float turnAngle = Vector3.Angle(transform.forward, dir);
            float alignFactor = turnAngle > 52f ? 0f : Mathf.InverseLerp(52f, 12f, turnAngle);
            float moveSpeed = effectiveSpeed * alignFactor;
            _frameMoveSpeed = moveSpeed;
            transform.position += transform.forward * (moveSpeed * dt);
            return false;
        }

        private void LookToward(Vector3 worldPos, float dt)
        {
            Vector3 flat = worldPos - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat.normalized), dt * turnSpeed);
        }

        private bool TryFindTacticalCover(Vector3 threatPos, out Vector3 bestSpot)
        {
            bestSpot = Vector3.zero;
            int coverMask = 1 << 8;
            int count = Physics.OverlapSphereNonAlloc(transform.position, 14f, _coverHits, coverMask, QueryTriggerInteraction.Ignore);
            float bestScore = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                ICoverSurfaceMarker cs = _coverHits[i].GetComponentInParent<ICoverSurfaceMarker>();
                if (cs == null) continue;
                Vector3 cPos = _coverHits[i].bounds.center;
                if (Mathf.Abs(cPos.y - transform.position.y) > 2.2f) continue;

                Vector3 away = cPos - threatPos;
                away.y = 0f;
                if (away.sqrMagnitude < 1.0f) continue;
                away.Normalize();

                Vector3 spot = cPos + away * 1.15f;
                spot.y = transform.position.y;
                float score = Vector3.Distance(transform.position, spot);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestSpot = spot;
                    found = true;
                }
            }
            return found;
        }

        private IAlarmNode FindNearestAlarmNode()
        {
            IAlarmNode best = null;
            float bestDistSq = alarmSprintRange * alarmSprintRange;
            for (int i = 0; i < AlarmNodesCache.Count; i++)
            {
                IAlarmNode node = AlarmNodesCache[i];
                if (node == null) continue;
                float dSq = (node.Position - transform.position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = node;
                }
            }
            return best;
        }

        private void SetStage(AlertStage next)
        {
            if (_stage == next) return;
            AlertStage prev = _stage;
            _stage = next;
            _stateTimer = 0f;
            _scanYawCaptured = false;
            _hasSearchSubPoint = false;
            _searchRepositionTimer = 0f;
            _alertStanceTimer = 0f;
            _alertCrouchStance = false;
            if (_stage != AlertStage.Searching && _isRadioCalling)
            {
                _isRadioCalling = false;
                GameEvents.RaiseRadioAlertWarning(false, string.Empty, 0f);
            }

            if (damageReceiver != null)
            {
                damageReceiver.SetAlertFlag(_stage == AlertStage.Alert);
                if (prev < AlertStage.Suspicious && _stage == AlertStage.Suspicious)
                {
                    GameEvents.RaisePlaySfx("alert_sting", false);
                    GameEvents.RaiseHitFeedback($"{damageReceiver.TargetDisplayName}: 수상한 움직임 포착!");
                }
                else if (prev != AlertStage.Alert && _stage == AlertStage.Alert)
                {
                    GameEvents.RaisePlaySfx("alert_sting", true);
                    GameEvents.RaiseHitFeedback($"발각! {damageReceiver.TargetDisplayName}이(가) 저격수를 발견했습니다!");
                }
            }
            SyncBadge();
        }

        private void SyncBadge()
        {
            if (statusBadge != null)
            {
                statusBadge.SetState(_stage, IsAlive, _isRadioCalling);
            }
        }
    }
}
