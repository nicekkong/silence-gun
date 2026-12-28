using System.Collections.Generic;
using UnityEngine;
using SilenceGun.AI;
using SilenceGun.Cinematics;
using SilenceGun.Core;

namespace SilenceGun.Weapons
{
    public class BallisticsSimulator : MonoBehaviour
    {
        private const float PredictStepDt = 0.012f;
        private const int MaxPredictSteps = 260;

        private readonly RaycastHit[] _hitBuffer = new RaycastHit[8];
        private readonly List<ActiveBullet> _activeBullets = new List<ActiveBullet>(16);

        private Material _tracerMat;

        private sealed class ActiveBullet
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public Vector3 Gravity;
            public float Age;
            public float MaxLifetime;
            public float DistanceTraveled;
            public LayerMask HitMask;
            public ComputedWeaponStats Stats;
            public GameObject TracerGo;
        }

        private void Awake()
        {
            _tracerMat = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                new Color(1f, 0.9f, 0.65f, 0.85f));
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _activeBullets.Count; i++)
            {
                if (_activeBullets[i].TracerGo != null) Destroy(_activeBullets[i].TracerGo);
            }
            if (_tracerMat != null) Destroy(_tracerMat);
        }

        public PredictedTrajectory PredictTrajectory(
            Vector3 origin,
            Vector3 direction,
            ComputedWeaponStats stats,
            LayerMask hitMask,
            float maxDistance = 260f)
        {
            var traj = new PredictedTrajectory(MaxPredictSteps + 2);
            traj.Reset();

            Vector3 pos = origin;
            Vector3 vel = direction.normalized * stats.MuzzleVelocity;
            Vector3 gravity = Physics.gravity * stats.GravityScale;
            float traveled = 0f;

            traj.Points[traj.PointCount++] = pos;

            for (int step = 0; step < MaxPredictSteps; step++)
            {
                vel += gravity * PredictStepDt;
                Vector3 nextPos = pos + vel * PredictStepDt;
                Vector3 seg = nextPos - pos;
                float segLen = seg.magnitude;
                if (segLen < 0.0001f) continue;

                int hitCount = Physics.RaycastNonAlloc(pos, seg / segLen, _hitBuffer, segLen, hitMask, QueryTriggerInteraction.Ignore);
                if (hitCount > 0)
                {
                    RaycastHit closest = GetClosestHit(hitCount);
                    traj.HasHit = true;
                    traj.HitPoint = closest.point;
                    traj.HitNormal = closest.normal;
                    traj.ImpactDirection = seg / segLen;
                    traj.HitCollider = closest.collider;
                    traj.DistanceMeters = traveled + closest.distance;
                    traj.TotalTime = (step + 1) * PredictStepDt;
                    traj.Points[traj.PointCount++] = closest.point;

                    PopulateTargetInfo(traj, closest.collider);
                    return traj;
                }

                pos = nextPos;
                traveled += segLen;
                if (traj.PointCount < traj.Points.Length)
                {
                    traj.Points[traj.PointCount++] = pos;
                }

                if (traveled >= maxDistance)
                {
                    traj.TotalTime = (step + 1) * PredictStepDt;
                    traj.DistanceMeters = traveled;
                    traj.ImpactDirection = vel.normalized;
                    return traj;
                }
            }

            traj.TotalTime = MaxPredictSteps * PredictStepDt;
            traj.DistanceMeters = traveled;
            traj.ImpactDirection = vel.normalized;
            return traj;
        }

        public void SpawnRealTimeBullet(Vector3 origin, Vector3 direction, ComputedWeaponStats stats, LayerMask hitMask)
        {
            var tracer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tracer.name = "[BallisticTracer]";
            Destroy(tracer.GetComponent<Collider>());
            tracer.transform.localScale = Vector3.one * 0.055f;
            tracer.transform.position = origin;
            if (_tracerMat != null) tracer.GetComponent<Renderer>().sharedMaterial = _tracerMat;

            _activeBullets.Add(new ActiveBullet
            {
                Position = origin,
                Velocity = direction.normalized * stats.MuzzleVelocity,
                Gravity = Physics.gravity * stats.GravityScale,
                Age = 0f,
                MaxLifetime = 2.6f,
                DistanceTraveled = 0f,
                HitMask = hitMask,
                Stats = stats,
                TracerGo = tracer
            });
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            for (int i = _activeBullets.Count - 1; i >= 0; i--)
            {
                ActiveBullet b = _activeBullets[i];
                b.Age += dt;
                b.Velocity += b.Gravity * dt;
                Vector3 nextPos = b.Position + b.Velocity * dt;
                Vector3 seg = nextPos - b.Position;
                float segLen = seg.magnitude;

                bool remove = false;
                if (segLen > 0.0001f)
                {
                    int hitCount = Physics.RaycastNonAlloc(b.Position, seg / segLen, _hitBuffer, segLen, b.HitMask, QueryTriggerInteraction.Ignore);
                    if (hitCount > 0)
                    {
                        RaycastHit hit = GetClosestHit(hitCount);
                        ApplyImpactToCollider(hit.collider, hit.point, hit.normal, seg / segLen, b.DistanceTraveled + hit.distance, b.Stats);
                        remove = true;
                    }
                }

                b.Position = nextPos;
                b.DistanceTraveled += segLen;
                if (b.TracerGo != null) b.TracerGo.transform.position = b.Position;

                if (remove || b.Age >= b.MaxLifetime || b.DistanceTraveled > 280f)
                {
                    if (b.TracerGo != null) Destroy(b.TracerGo);
                    _activeBullets.RemoveAt(i);
                }
            }
        }

        public static void ApplyImpactToCollider(
            Collider col,
            Vector3 hitPoint,
            Vector3 hitNormal,
            Vector3 impactDirection,
            float distanceMeters,
            ComputedWeaponStats stats)
        {
            if (col == null) return;

            HitboxPart hitbox = col.GetComponent<HitboxPart>();
            if (hitbox != null && hitbox.Owner != null)
            {
                var info = new DamageInfo
                {
                    Amount = stats.Damage * hitbox.DamageMultiplier,
                    Penetration = stats.Penetration,
                    ImpactImpulse = stats.ImpactImpulse,
                    HitPoint = hitPoint,
                    HitNormal = hitNormal,
                    HitDirection = impactDirection,
                    Zone = hitbox.Zone,
                    Cause = KillCause.Bullet,
                    DistanceMeters = distanceMeters
                };
                hitbox.Owner.ApplyDamage(info);
                return;
            }

            IDamageable damageable = col.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                var info = new DamageInfo
                {
                    Amount = stats.Damage,
                    Penetration = stats.Penetration,
                    ImpactImpulse = stats.ImpactImpulse,
                    HitPoint = hitPoint,
                    HitNormal = hitNormal,
                    HitDirection = impactDirection,
                    Zone = HitZone.Torso,
                    Cause = KillCause.Bullet,
                    DistanceMeters = distanceMeters
                };
                damageable.ApplyDamage(info);
                return;
            }

            SurfaceMaterialType surface = SurfaceMaterialTag.Resolve(col, hitPoint);
            ImpactVfxSpawner.Instance.SpawnSurfaceImpact(surface, hitPoint, hitNormal);
            GameEvents.RaiseNoiseEmitted(new NoiseEvent
            {
                Position = hitPoint,
                Radius = 7.5f,
                Type = NoiseType.BulletImpact
            });
        }

        private RaycastHit GetClosestHit(int hitCount)
        {
            RaycastHit closest = _hitBuffer[0];
            for (int i = 1; i < hitCount; i++)
            {
                if (_hitBuffer[i].distance < closest.distance)
                {
                    closest = _hitBuffer[i];
                }
            }
            return closest;
        }

        private static void PopulateTargetInfo(PredictedTrajectory traj, Collider col)
        {
            HitboxPart hitbox = col.GetComponent<HitboxPart>();
            if (hitbox != null && hitbox.Owner != null)
            {
                traj.HitZone = hitbox.Zone;
                traj.IsCriticalTarget = hitbox.Owner.IsCriticalTarget;
                traj.WillHitHelmet = hitbox.Zone == HitZone.Head && hitbox.Owner.HasHelmet;
                traj.TargetName = hitbox.Owner.TargetDisplayName;
                return;
            }

            IVehicleWeakPoint weakPoint = col.GetComponent<IVehicleWeakPoint>();
            if (weakPoint != null)
            {
                if (weakPoint.IsHeavyArmorHull || !weakPoint.ShouldTriggerBulletCam)
                {
                    traj.HitZone = HitZone.Torso;
                    traj.IsCriticalTarget = false;
                    traj.TargetName = weakPoint.TargetDisplayName;
                }
                else
                {
                    traj.HitZone = HitZone.Gimmick;
                    traj.IsCriticalTarget = true;
                    traj.TargetName = weakPoint.BulletCamCallout;
                }
                return;
            }

            ISabotageTarget sabotage = col.GetComponentInParent<ISabotageTarget>();
            if (sabotage != null)
            {
                traj.HitZone = HitZone.Gimmick;
                traj.IsCriticalTarget = true;
                traj.TargetName = sabotage.DisplayLabel;
            }
        }
    }
}
