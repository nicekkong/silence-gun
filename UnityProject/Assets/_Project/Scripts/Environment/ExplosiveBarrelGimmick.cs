using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class ExplosiveBarrelGimmick : MonoBehaviour, ISabotageTarget, IDamageable
    {
        [Header("Explosion")]
        [SerializeField] private float blastRadius = 8.0f;
        [SerializeField] private float shockwaveStaggerRadius = 13.5f;
        [SerializeField] private float chainRadius = 6.8f;
        [SerializeField] private float noiseRadius = 46f;
        [SerializeField] private float blastScale = 1.15f;
        [SerializeField] private bool isAmmoCrate;
        [SerializeField] private string depotGroupId = string.Empty;
        [SerializeField] private LayerMask enemyLayerMask;
        [SerializeField] private Renderer[] barrelRenderers;
        [SerializeField] private Collider barrelCollider;
        [SerializeField] private Material scorchedMaterial;

        private bool _detonated;
        private bool _chainQueued;
        private readonly Collider[] _hits = new Collider[32];

        public bool IsAlive => !_detonated;
        public bool IsCriticalTarget => false;
        public string TargetDisplayName => isAmmoCrate ? "탄약 상자" : "연료 드럼통";
        public string DisplayLabel => _detonated
            ? $"{TargetDisplayName} (폭발 완료)"
            : $"{TargetDisplayName} [연쇄 유폭]";

        public void Configure(
            LayerMask enemyMask,
            Renderer[] renderers,
            Collider col,
            bool ammoCrate = false,
            string groupId = "",
            float scale = 1.15f,
            Material scorchMat = null)
        {
            enemyLayerMask = enemyMask;
            barrelRenderers = renderers;
            barrelCollider = col;
            isAmmoCrate = ammoCrate;
            depotGroupId = groupId;
            blastScale = scale;
            scorchedMaterial = scorchMat;
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var result = new DamageResult { Applied = false, Zone = HitZone.Gimmick, TargetName = TargetDisplayName };
            if (_detonated) return result;

            int killed = DetonateNow(fromChain: false);
            result.Applied = true;
            result.Killed = true;
            if (killed > 0)
            {
                GameEvents.RaiseHitFeedback($"{TargetDisplayName} 대폭발! {killed}명 일괄 제압!");
            }
            return result;
        }

        public void TriggerChainDetonation(float delaySeconds)
        {
            if (_detonated || _chainQueued) return;
            _chainQueued = true;
            StartCoroutine(ChainDetonateRoutine(delaySeconds));
        }

        private IEnumerator ChainDetonateRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!_detonated)
            {
                int killed = DetonateNow(fromChain: true);
                if (killed > 0)
                {
                    GameEvents.RaiseHitFeedback($"연쇄 유폭! 추가 {killed}명 제압!");
                }
            }
        }

        private int DetonateNow(bool fromChain)
        {
            _detonated = true;
            if (barrelCollider != null) barrelCollider.enabled = false;

            // Leave blackened charred wreck instead of vanishing cleanly
            if (barrelRenderers != null)
            {
                for (int i = 0; i < barrelRenderers.Length; i++)
                {
                    if (barrelRenderers[i] == null) continue;
                    if (scorchedMaterial != null)
                    {
                        barrelRenderers[i].sharedMaterial = scorchedMaterial;
                    }
                    else
                    {
                        var mpb = new MaterialPropertyBlock();
                        mpb.SetColor("_BaseColor", new Color(0.10f, 0.09f, 0.09f, 1f));
                        mpb.SetColor("_Color", new Color(0.10f, 0.09f, 0.09f, 1f));
                        barrelRenderers[i].SetPropertyBlock(mpb);
                    }
                }
            }
            transform.rotation = transform.rotation * Quaternion.Euler(Random.Range(-18f, 18f), Random.Range(-35f, 35f), Random.Range(-22f, 22f));

            Vector3 center = transform.position + Vector3.up * 0.55f;
            ImpactVfxSpawner.Instance.SpawnBigExplosion(center, blastScale, leaveScorch: !fromChain);
            ImpactVfxSpawner.Instance.SpawnPersistentFireSmoke(transform, fromChain ? 9f : 14f, withFlame: true);
            GameEvents.RaisePlaySfx("explosion_big", true);

            GameEvents.RaiseNoiseEmitted(new NoiseEvent
            {
                Position = center,
                Radius = noiseRadius,
                Type = NoiseType.Explosion
            });

            // 1. Lethal blast damage (Accident kill!)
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
                    Amount = 260f,
                    Penetration = 2f,
                    ImpactImpulse = 28f,
                    HitPoint = _hits[i].transform.position,
                    HitNormal = -blastDir,
                    HitDirection = (blastDir + Vector3.up * 0.35f).normalized,
                    Zone = HitZone.Torso,
                    Cause = KillCause.Accident,
                    DistanceMeters = Vector3.Distance(center, _hits[i].transform.position)
                });
                if (res.Killed) killedCount++;
            }

            // 2. Shockwave stagger for surviving enemies in outer radius
            int shockCount = Physics.OverlapSphereNonAlloc(center, shockwaveStaggerRadius, _hits, enemyLayerMask, QueryTriggerInteraction.Ignore);
            var alreadyShocked = new HashSet<IExplosionShockable>();
            for (int i = 0; i < shockCount; i++)
            {
                IExplosionShockable shockable = _hits[i].GetComponentInParent<IExplosionShockable>();
                if (shockable == null || alreadyShocked.Contains(shockable)) continue;
                alreadyShocked.Add(shockable);
                shockable.ApplyExplosionShock(center);
            }

            // 3. Chain detonation across nearby barrels & ammo crates
            int sabotageMask = 1 << 11;
            int chainCount = Physics.OverlapSphereNonAlloc(center, chainRadius, _hits, sabotageMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < chainCount; i++)
            {
                ExplosiveBarrelGimmick other = _hits[i].GetComponentInParent<ExplosiveBarrelGimmick>();
                if (other != null && other != this && other.IsAlive)
                {
                    other.TriggerChainDetonation(Random.Range(0.16f, 0.30f));
                }
            }

            if (!string.IsNullOrEmpty(depotGroupId))
            {
                MissionStageManager.Instance?.NotifySubObjectiveProgress(depotGroupId);
            }

            GameEvents.RaiseSabotageTriggered(TargetDisplayName, false);
            if (!fromChain && killedCount == 0)
            {
                GameEvents.RaiseHitFeedback($"{TargetDisplayName} 대폭발! (충격파 및 광역 굉음 발생)");
            }
            return killedCount;
        }
    }
}
