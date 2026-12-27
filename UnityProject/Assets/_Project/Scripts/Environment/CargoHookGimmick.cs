using System.Collections;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class CargoHookGimmick : MonoBehaviour, ISabotageTarget, IDamageable
    {
        [Header("References")]
        [SerializeField] private Rigidbody suspendedCargoRb;
        [SerializeField] private Transform ropeVisual;
        [SerializeField] private LayerMask enemyLayerMask;

        [Header("Tuning")]
        [SerializeField] private float crushRadius = 4.5f;
        [SerializeField] private float dropImpactHeightOffset = 1.6f;

        private bool _triggered;
        private readonly Collider[] _hits = new Collider[12];

        public bool IsAlive => !_triggered;
        public bool IsCriticalTarget => false;
        public string TargetDisplayName => "화물 고리";
        public string DisplayLabel => _triggered ? "화물 고리 (낙하 완료)" : "매달린 화물 고리 [사고사]";

        public void Configure(Rigidbody cargoRb, Transform rope, LayerMask enemyMask, float radius = 4.5f)
        {
            suspendedCargoRb = cargoRb;
            ropeVisual = rope;
            enemyLayerMask = enemyMask;
            crushRadius = radius;
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var result = new DamageResult { Applied = false, Zone = HitZone.Gimmick, TargetName = TargetDisplayName };
            if (_triggered) return result;

            _triggered = true;
            result.Applied = true;
            result.Killed = true;

            ImpactVfxSpawner.Instance.SpawnSpark(info.HitPoint, info.HitNormal);
            if (ropeVisual != null) ropeVisual.gameObject.SetActive(false);

            if (suspendedCargoRb != null)
            {
                suspendedCargoRb.isKinematic = false;
                suspendedCargoRb.linearVelocity = Vector3.down * 1.5f;
                StartCoroutine(MonitorDropRoutine());
            }

            GameEvents.RaiseSabotageTriggered("매달린 화물 고리", false);
            GameEvents.RaiseHitFeedback("화물 고리 절단! — 중량 화물 낙하!");
            return result;
        }

        private IEnumerator MonitorDropRoutine()
        {
            if (suspendedCargoRb == null) yield break;

            float elapsed = 0f;
            float startY = suspendedCargoRb.position.y;
            while (elapsed < 2.2f)
            {
                elapsed += Time.fixedDeltaTime;
                if (suspendedCargoRb.position.y <= startY - 3.6f || (elapsed > 0.45f && Mathf.Abs(suspendedCargoRb.linearVelocity.y) < 0.25f))
                {
                    break;
                }
                yield return new WaitForFixedUpdate();
            }

            Vector3 impactCenter = suspendedCargoRb.position;
            ImpactVfxSpawner.Instance.SpawnDust(impactCenter + Vector3.down * dropImpactHeightOffset * 0.4f, Vector3.up);
            GameEvents.RaiseNoiseEmitted(new NoiseEvent
            {
                Position = impactCenter,
                Radius = 18f,
                Type = NoiseType.BulletImpact
            });

            int count = Physics.OverlapSphereNonAlloc(impactCenter, crushRadius, _hits, enemyLayerMask, QueryTriggerInteraction.Ignore);
            int crushed = 0;
            var alreadyHit = new System.Collections.Generic.HashSet<IDamageable>();

            for (int i = 0; i < count; i++)
            {
                IDamageable target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || ReferenceEquals(target, this) || alreadyHit.Contains(target)) continue;
                alreadyHit.Add(target);

                var res = target.ApplyDamage(new DamageInfo
                {
                    Amount = 999f,
                    Penetration = 5f,
                    ImpactImpulse = 10f,
                    HitPoint = _hits[i].transform.position,
                    HitNormal = Vector3.up,
                    HitDirection = Vector3.down,
                    Zone = HitZone.Torso,
                    Cause = KillCause.Accident,
                    DistanceMeters = 0f
                });
                if (res.Killed) crushed++;
            }

            if (crushed > 0)
            {
                GameEvents.RaiseHitFeedback($"화물 낙하 사고사 {crushed}명! (저격수 미발각 판정)");
            }
        }
    }
}
