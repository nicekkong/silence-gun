using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Cinematics
{
    public sealed class PredictedTrajectory
    {
        public readonly Vector3[] Points;
        public int PointCount;
        public float TotalTime;
        public bool HasHit;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public Vector3 ImpactDirection;
        public Collider HitCollider;
        public HitZone HitZone;
        public bool IsCriticalTarget;
        public bool WillHitHelmet;
        public float DistanceMeters;
        public string TargetName;

        public PredictedTrajectory(int maxPoints = 320)
        {
            Points = new Vector3[maxPoints];
        }

        public void Reset()
        {
            PointCount = 0;
            TotalTime = 0f;
            HasHit = false;
            HitPoint = Vector3.zero;
            HitNormal = Vector3.up;
            ImpactDirection = Vector3.forward;
            HitCollider = null;
            HitZone = HitZone.Torso;
            IsCriticalTarget = false;
            WillHitHelmet = false;
            DistanceMeters = 0f;
            TargetName = string.Empty;
        }

        public Vector3 EvaluateNormalized(float t)
        {
            if (PointCount == 0) return Vector3.zero;
            if (PointCount == 1) return Points[0];

            float fIndex = Mathf.Clamp01(t) * (PointCount - 1);
            int idx0 = Mathf.FloorToInt(fIndex);
            int idx1 = Mathf.Min(idx0 + 1, PointCount - 1);
            float frac = fIndex - idx0;
            return Vector3.Lerp(Points[idx0], Points[idx1], frac);
        }

        public Vector3 EvaluateDirectionNormalized(float t)
        {
            if (PointCount < 2) return ImpactDirection.sqrMagnitude > 0.001f ? ImpactDirection : Vector3.forward;
            float t0 = Mathf.Clamp01(t - 0.02f);
            float t1 = Mathf.Clamp01(t + 0.02f);
            Vector3 d = EvaluateNormalized(t1) - EvaluateNormalized(t0);
            return d.sqrMagnitude > 0.00001f ? d.normalized : ImpactDirection;
        }
    }
}
