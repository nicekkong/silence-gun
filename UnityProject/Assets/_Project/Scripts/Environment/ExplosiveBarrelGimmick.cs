using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class ExplosiveBarrelGimmick : MonoBehaviour, ISabotageTarget, IDamageable
    {
        [Header("Explosion")]
        [SerializeField] private float blastRadius = 6.8f;
        [SerializeField] private float noiseRadius = 38f;
        [SerializeField] private LayerMask enemyLayerMask;
        [SerializeField] private Renderer[] barrelRenderers;
        [SerializeField] private Collider barrelCollider;

        private bool _detonated;
        private readonly Collider[] _hits = new Collider[16];

        public bool IsAlive => !_detonated;
        public bool IsCriticalTarget => false;
        public string TargetDisplayName => "연료 드럼통";
        public string DisplayLabel => _detonated ? "연료 드럼통 (폭발 완료)" : "연료 드럼통 [유폭]";

        public void Configure(LayerMask enemyMask, Renderer[] renderers, Collider col)
        {
            enemyLayerMask = enemyMask;
            barrelRenderers = renderers;
            barrelCollider = col;
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var result = new DamageResult { Applied = false, Zone = HitZone.Gimmick, TargetName = TargetDisplayName };
            if (_detonated) return result;

            _detonated = true;
            result.Applied = true;
            result.Killed = true;

            if (barrelCollider != null) barrelCollider.enabled = false;
            if (barrelRenderers != null)
            {
                for (int i = 0; i < barrelRenderers.Length; i++)
                {
                    if (barrelRenderers[i] != null) barrelRenderers[i].enabled = false;
                }
            }

            Vector3 center = transform.position + Vector3.up * 0.5f;
            ImpactVfxSpawner.Instance.SpawnSpark(center, Vector3.up);
            ImpactVfxSpawner.Instance.SpawnDust(center, Vector3.up);

            GameEvents.RaiseNoiseEmitted(new NoiseEvent
            {
                Position = center,
                Radius = noiseRadius,
                Type = NoiseType.Explosion
            });

            int count = Physics.OverlapSphereNonAlloc(center, blastRadius, _hits, enemyLayerMask, QueryTriggerInteraction.Ignore);
            var alreadyHit = new HashSet<IDamageable>();
            int killedCount = 0;

            for (int i = 0; i < count; i++)
            {
                IDamageable target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || !target.IsAlive || ReferenceEquals(target, this) || alreadyHit.Contains(target)) continue;
                alreadyHit.Add(target);

                Vector3 blastDir = (_hits[i].transform.position - center).normalized;
                if (blastDir.sqrMagnitude < 0.01f) blastDir = Vector3.up;

                var res = target.ApplyDamage(new DamageInfo
                {
                    Amount = 220f,
                    Penetration = 2f,
                    ImpactImpulse = 26f,
                    HitPoint = _hits[i].transform.position,
                    HitNormal = -blastDir,
                    HitDirection = (blastDir + Vector3.up * 0.35f).normalized,
                    Zone = HitZone.Torso,
                    Cause = KillCause.Bullet,
                    DistanceMeters = Vector3.Distance(center, _hits[i].transform.position)
                });
                if (res.Killed) killedCount++;
            }

            GameEvents.RaiseSabotageTriggered("연료 드럼통", false);
            GameEvents.RaiseHitFeedback(killedCount > 0
                ? $"연료통 유폭! {killedCount}명 제압 (광역 굉음 발생)"
                : "연료통 폭발! (주변 적 시선 유인)");
            return result;
        }
    }
}
