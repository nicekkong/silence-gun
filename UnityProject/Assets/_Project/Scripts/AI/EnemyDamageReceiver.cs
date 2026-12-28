using System;
using System.Collections;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.AI
{
    public class EnemyDamageReceiver : MonoBehaviour, IDamageable
    {
        [Header("Identity")]
        [SerializeField] private string targetName = "보초병";
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool isCriticalTarget;
        [SerializeField] private bool isAlerted;

        [Header("Armor Helmet")]
        [SerializeField] private bool startsWithHelmet;
        [SerializeField] private float helmetArmorThreshold = 0.7f;
        [SerializeField] private Transform helmetTransform;
        [SerializeField] private Rigidbody helmetRigidbody;
        [SerializeField] private Collider helmetCollider;

        [Header("Ragdoll")]
        [SerializeField] private Rigidbody[] ragdollBodies;
        [SerializeField] private Transform visualRoot;

        private float _currentHealth;
        private bool _hasHelmet;
        private bool _isAlive = true;
        private bool _isTagged;
        private bool _isLooted;
        private bool _isHiddenInFoliage;
        private bool _isBeingCarried;
        private static int _totalTaggedCount;

        private struct CachedTransform
        {
            public Transform Transform;
            public Transform Parent;
            public Vector3 LocalPos;
            public Quaternion LocalRot;
        }

        private CachedTransform[] _cachedRagdollStates;
        private CachedTransform _cachedHelmetState;
        private Coroutine _staggerRoutine;
        private ICharacterAnimator _charAnim;

        public bool IsAlive => _isAlive;
        public bool IsCriticalTarget => isCriticalTarget;
        public bool IsAlerted => isAlerted;
        public bool HasHelmet => _hasHelmet;
        public bool IsTagged => _isTagged;
        public bool IsLooted => _isLooted;
        public bool IsHiddenInFoliage => _isHiddenInFoliage;
        public bool IsBeingCarried => _isBeingCarried;
        public string TargetDisplayName => targetName;
        public KillCause DeathCause { get; private set; } = KillCause.Bullet;
        public bool IsAccidentDeath => !_isAlive && DeathCause == KillCause.Accident;

        public bool TryLoot(IResupplyReceiver receiver, out string feedback)
        {
            if (_isAlive || _isLooted || receiver == null)
            {
                feedback = string.Empty;
                return false;
            }
            _isLooted = true;
            int rounds = isCriticalTarget ? 6 : 3;
            int bandages = isCriticalTarget ? 1 : (UnityEngine.Random.value < 0.45f ? 1 : 0);
            receiver.ReceiveResupply(rounds, bandages, out int addedRounds, out int addedBandages);
            GameEvents.RaisePlaySfx("ammo_pickup", true);
            feedback = addedBandages > 0
                ? $"노획 완료: 탄약 +{addedRounds}, 붕대 +{addedBandages}"
                : $"노획 완료: 탄약 +{addedRounds}";
            return true;
        }

        public void SetCarried(bool carried, Transform carrierAnchor)
        {
            _isBeingCarried = carried;
            if (carried)
            {
                _isHiddenInFoliage = false;
                if (carrierAnchor != null)
                {
                    transform.SetParent(carrierAnchor, false);
                    transform.localPosition = new Vector3(0.42f, 0.15f, -0.35f);
                    transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }
            }
            else
            {
                transform.SetParent(null, true);
                Vector3 p = transform.position;
                if (Physics.Raycast(p + Vector3.up * 2.0f, Vector3.down, out RaycastHit hit, 5.0f, (1 << 0) | (1 << 8), QueryTriggerInteraction.Ignore))
                {
                    p.y = hit.point.y;
                }
                transform.position = p;
            }
        }

        public void SetHiddenInFoliage(bool hidden)
        {
            _isHiddenInFoliage = hidden;
        }

        public event Action<DamageInfo, DamageResult> OnDamagedOrKilled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTagCounter()
        {
            _totalTaggedCount = 0;
        }

        public bool TryTag()
        {
            if (!_isAlive || _isTagged) return false;
            _isTagged = true;
            _totalTaggedCount++;
            var badge = GetComponent<EnemyStatusBadge3D>();
            badge?.SetTagged(true, targetName);
            GameEvents.RaisePlaySfx("tag_ping", true);
            GameEvents.RaiseEnemyTagged(targetName, _totalTaggedCount);
            return true;
        }

        public void SetAlertFlag(bool alerted)
        {
            isAlerted = alerted;
        }

        public void Configure(
            string displayName,
            bool critical,
            bool withHelmet,
            float armorThreshold,
            Transform helmet,
            Rigidbody helmetRb,
            Collider helmetCol,
            Rigidbody[] ragdolls,
            Transform visRoot)
        {
            targetName = displayName;
            isCriticalTarget = critical;
            startsWithHelmet = withHelmet;
            helmetArmorThreshold = armorThreshold;
            helmetTransform = helmet;
            helmetRigidbody = helmetRb;
            helmetCollider = helmetCol;
            ragdollBodies = ragdolls;
            visualRoot = visRoot;
        }

        private void Awake()
        {
            _charAnim = GetComponent<ICharacterAnimator>() ?? GetComponentInChildren<ICharacterAnimator>();
            CacheInitialTransforms();
            InitializeFreshState();
        }

        private void InitializeFreshState()
        {
            _isAlive = true;
            _currentHealth = maxHealth;
            _hasHelmet = startsWithHelmet;
            _isTagged = false;
            _isLooted = false;
            _isHiddenInFoliage = false;
            _isBeingCarried = false;
            DeathCause = KillCause.Bullet;
            isAlerted = false;

            if (ragdollBodies != null)
            {
                for (int i = 0; i < ragdollBodies.Length; i++)
                {
                    Rigidbody rb = ragdollBodies[i];
                    if (rb == null) continue;
                    rb.isKinematic = true;
                }
            }

            if (helmetTransform != null)
            {
                helmetTransform.gameObject.SetActive(startsWithHelmet);
                if (helmetRigidbody != null) helmetRigidbody.isKinematic = true;
                if (helmetCollider != null) helmetCollider.enabled = false;
            }
            SetHitboxCollidersEnabled(true);
        }

        private void SetHitboxCollidersEnabled(bool enabled)
        {
            var hitboxes = GetComponentsInChildren<HitboxPart>(true);
            for (int i = 0; i < hitboxes.Length; i++)
            {
                if (hitboxes[i] == null) continue;
                var col = hitboxes[i].GetComponent<Collider>();
                if (col != null) col.enabled = enabled;
            }
        }

        private void CacheInitialTransforms()
        {
            if (ragdollBodies != null && ragdollBodies.Length > 0)
            {
                _cachedRagdollStates = new CachedTransform[ragdollBodies.Length];
                for (int i = 0; i < ragdollBodies.Length; i++)
                {
                    if (ragdollBodies[i] == null) continue;
                    Transform t = ragdollBodies[i].transform;
                    _cachedRagdollStates[i] = new CachedTransform
                    {
                        Transform = t,
                        Parent = t.parent,
                        LocalPos = t.localPosition,
                        LocalRot = t.localRotation
                    };
                }
            }

            if (helmetTransform != null)
            {
                _cachedHelmetState = new CachedTransform
                {
                    Transform = helmetTransform,
                    Parent = helmetTransform.parent,
                    LocalPos = helmetTransform.localPosition,
                    LocalRot = helmetTransform.localRotation
                };
            }
        }

        public void ResetDummy()
        {
            if (_staggerRoutine != null)
            {
                StopCoroutine(_staggerRoutine);
                _staggerRoutine = null;
            }

            _isAlive = true;
            _currentHealth = maxHealth;
            _hasHelmet = startsWithHelmet;
            _isTagged = false;
            _isLooted = false;
            _isHiddenInFoliage = false;
            _isBeingCarried = false;
            DeathCause = KillCause.Bullet;
            isAlerted = false;
            var badge = GetComponent<EnemyStatusBadge3D>();
            badge?.SetTagged(false, string.Empty);
            GetComponent<EnemyStealthAgent>()?.ResetAgentState();
            _charAnim?.SetAlive(true, Vector3.zero);

            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
            }

            if (ragdollBodies != null && _cachedRagdollStates != null)
            {
                for (int i = 0; i < ragdollBodies.Length; i++)
                {
                    Rigidbody rb = ragdollBodies[i];
                    if (rb == null) continue;
                    if (!rb.isKinematic)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }
                    rb.isKinematic = true;
                    rb.transform.SetParent(_cachedRagdollStates[i].Parent, false);
                    rb.transform.localPosition = _cachedRagdollStates[i].LocalPos;
                    rb.transform.localRotation = _cachedRagdollStates[i].LocalRot;
                }
            }

            if (helmetTransform != null && _cachedHelmetState.Transform != null)
            {
                helmetTransform.gameObject.SetActive(startsWithHelmet);
                helmetTransform.SetParent(_cachedHelmetState.Parent, false);
                helmetTransform.localPosition = _cachedHelmetState.LocalPos;
                helmetTransform.localRotation = _cachedHelmetState.LocalRot;
                if (helmetRigidbody != null)
                {
                    if (!helmetRigidbody.isKinematic)
                    {
                        helmetRigidbody.linearVelocity = Vector3.zero;
                        helmetRigidbody.angularVelocity = Vector3.zero;
                    }
                    helmetRigidbody.isKinematic = true;
                }
                if (helmetCollider != null) helmetCollider.enabled = false;
            }
            SetHitboxCollidersEnabled(true);
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var result = new DamageResult
            {
                Applied = false,
                Zone = info.Zone,
                TargetName = targetName
            };

            if (!_isAlive) return result;
            result.Applied = true;

            if (info.Zone == HitZone.Head && _hasHelmet)
            {
                PopOffHelmet(info.HitDirection, info.HitPoint);
                if (info.Penetration < helmetArmorThreshold)
                {
                    result.HelmetDeflected = true;
                    result.Killed = false;
                    isAlerted = true;
                    ImpactVfxSpawner.Instance.SpawnSpark(info.HitPoint, info.HitNormal);
                    GameEvents.RaisePlaySfx("enemy_pain", true);
                    if (_charAnim is HumanoidRifleAnimator humDeflect)
                        humDeflect.PlayHitReaction(HitZone.Head, info.HitDirection);
                    GetComponent<EnemyStealthAgent>()?.ApplyHitReaction(HitZone.Head, 1.15f, false);
                    if (_staggerRoutine != null) StopCoroutine(_staggerRoutine);
                    _staggerRoutine = StartCoroutine(PlayStaggerRoutine());
                    GameEvents.RaiseHitFeedback($"{targetName} — 철모 도탄! (관통력 부족)");
                    GameEvents.RaiseHitMarkerTriggered(info.Zone, false, true);
                    OnDamagedOrKilled?.Invoke(info, result);
                    return result;
                }

                result.HelmetPenetrated = true;
                ImpactVfxSpawner.Instance.SpawnSpark(info.HitPoint, info.HitNormal);
            }

            float finalDamage = info.Amount;
            _currentHealth -= finalDamage;

            if (_currentHealth <= 0f)
            {
                _currentHealth = 0f;
                _isAlive = false;
                DeathCause = info.Cause;
                result.Killed = true;

                if (_staggerRoutine != null) { StopCoroutine(_staggerRoutine); _staggerRoutine = null; }
                if (visualRoot != null) visualRoot.localRotation = Quaternion.identity;
                SetHitboxCollidersEnabled(false);

                if (info.Cause == KillCause.Bullet)
                {
                    ImpactVfxSpawner.Instance.SpawnImpactRed(info.HitPoint, info.HitNormal);
                    GameEvents.RaisePlaySfx("hit_flesh", true);
                    GameEvents.RaisePlaySfx("enemy_death", true);
                }

                Vector3 killImpulse = info.HitDirection.normalized * info.ImpactImpulse;
                if (_charAnim is HumanoidRifleAnimator humKill)
                {
                    humKill.DieWithZone(info.Zone, info.HitPoint, killImpulse);
                }
                else
                {
                    EnterRagdoll(info.HitPoint, killImpulse);
                }

                string label = info.Cause == KillCause.Accident
                    ? $"{targetName} — 사고사 제압!"
                    : result.HelmetPenetrated
                        ? $"{targetName} — 철모 관통 헤드샷! ({info.DistanceMeters:F0}m)"
                        : info.Zone == HitZone.Head
                            ? $"{targetName} — 헤드샷 즉사 제압! ({info.DistanceMeters:F0}m)"
                            : info.Zone == HitZone.Limb
                                ? $"{targetName} — 다리 치명타 제압 ({info.DistanceMeters:F0}m)"
                                : $"{targetName} — 몸통 치명타 제압 ({info.DistanceMeters:F0}m)";
                GameEvents.RaiseHitFeedback(label);
                GameEvents.RaiseHitMarkerTriggered(info.Zone, true, false);
                GameEvents.RaiseEnemyEliminated(targetName, isCriticalTarget, info.Cause);
            }
            else
            {
                isAlerted = true;
                ImpactVfxSpawner.Instance.SpawnImpactRed(info.HitPoint, info.HitNormal);
                GameEvents.RaisePlaySfx("hit_flesh", true);
                GameEvents.RaisePlaySfx("enemy_pain", true);

                float stunDur = info.Zone == HitZone.Limb ? 0.90f : (info.Zone == HitZone.Head || info.Zone == HitZone.Neck ? 1.0f : 0.70f);
                bool inflictLimp = info.Zone == HitZone.Limb;
                if (_charAnim is HumanoidRifleAnimator humHit)
                    humHit.PlayHitReaction(info.Zone, info.HitDirection);
                GetComponent<EnemyStealthAgent>()?.ApplyHitReaction(info.Zone, stunDur, inflictLimp);

                string hitMsg = info.Zone == HitZone.Limb
                    ? $"{targetName} — 다리 명중! 기동력 저하 (-{finalDamage:F0})"
                    : (info.Zone == HitZone.Head || info.Zone == HitZone.Neck)
                        ? $"{targetName} — 두부 타격! (-{finalDamage:F0})"
                        : $"{targetName} — 몸통 명중! 비틀거림 (-{finalDamage:F0})";
                GameEvents.RaiseHitFeedback(hitMsg);
                GameEvents.RaiseHitMarkerTriggered(info.Zone, false, false);
            }

            OnDamagedOrKilled?.Invoke(info, result);
            return result;
        }

        public DamageResult ExecuteSilentAssassination(Vector3 killerForward)
        {
            var info = new DamageInfo
            {
                Amount = 999f,
                Penetration = 2f,
                ImpactImpulse = 4.5f,
                HitPoint = transform.position + Vector3.up * 1.1f,
                HitNormal = -killerForward,
                HitDirection = killerForward,
                Zone = HitZone.Neck,
                Cause = KillCause.SilentAssassination,
                DistanceMeters = 1.2f
            };
            var res = ApplyDamage(info);
            if (res.Killed)
            {
                GameEvents.RaiseHitFeedback($"{targetName} — 무소음 배후 암살");
            }
            return res;
        }

        private void PopOffHelmet(Vector3 hitDirection, Vector3 hitPoint)
        {
            _hasHelmet = false;
            if (helmetTransform == null) return;

            helmetTransform.SetParent(null, true);
            if (helmetCollider != null) helmetCollider.enabled = true;
            if (helmetRigidbody != null)
            {
                helmetRigidbody.isKinematic = false;
                helmetRigidbody.linearVelocity = Vector3.zero;
                Vector3 popDir = (hitDirection.normalized * 0.7f + Vector3.up * 1.15f + UnityEngine.Random.insideUnitSphere * 0.15f).normalized;
                helmetRigidbody.AddForceAtPosition(popDir * 6.5f, hitPoint, ForceMode.Impulse);
                helmetRigidbody.AddTorque(new Vector3(UnityEngine.Random.Range(-14f, 14f), UnityEngine.Random.Range(-10f, 10f), UnityEngine.Random.Range(-14f, 14f)), ForceMode.Impulse);
            }
        }

        private void EnterRagdoll(Vector3 hitPoint, Vector3 impulse)
        {
            _charAnim?.SetAlive(false, impulse.sqrMagnitude > 0.001f ? impulse.normalized : -transform.forward);
            if (ragdollBodies == null || ragdollBodies.Length == 0) return;

            Rigidbody closest = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < ragdollBodies.Length; i++)
            {
                Rigidbody rb = ragdollBodies[i];
                if (rb == null) continue;
                rb.isKinematic = false;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;

                float dSq = (rb.worldCenterOfMass - hitPoint).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    closest = rb;
                }
            }

            if (closest != null)
            {
                closest.AddForceAtPosition(impulse, hitPoint, ForceMode.Impulse);
            }
        }

        private IEnumerator PlayStaggerRoutine()
        {
            if (visualRoot == null) yield break;
            float t = 0f;
            const float duration = 0.45f;
            while (t < duration && _isAlive)
            {
                t += Time.unscaledDeltaTime;
                float angle = Mathf.Sin((t / duration) * Mathf.PI) * -18f;
                visualRoot.localRotation = Quaternion.Euler(angle, 0f, 0f);
                yield return null;
            }
            if (visualRoot != null) visualRoot.localRotation = Quaternion.identity;
        }
    }
}
