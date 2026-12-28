using UnityEngine;

namespace SilenceGun.Core
{
    public enum HitZone
    {
        Head,
        Neck,
        Torso,
        Limb,
        Gimmick
    }

    public enum KillCause
    {
        Bullet,
        SilentAssassination,
        Accident
    }

    public enum CameraMode
    {
        TPSExplore,
        OpticalScope,
        BulletCam,
        Briefing
    }

    public enum AlertStage
    {
        Patrol,
        Suspicious,
        Searching,
        Alert
    }

    public enum EnemyRole
    {
        Infantry,
        RadioOperator,
        WatchtowerSniper,
        HeavyHelmetGuard
    }

    public enum NoiseType
    {
        Gunshot,
        BulletImpact,
        Explosion,
        Footstep,
        Distraction
    }

    public struct NoiseEvent
    {
        public Vector3 Position;
        public float Radius;
        public NoiseType Type;
    }

    public enum StealthPosture
    {
        Exposed,
        FoliageHidden,
        InCover
    }

    public enum PlayerStance
    {
        Standing,
        Crouching,
        Prone
    }

    public struct DamageInfo
    {
        public float Amount;
        public float Penetration;
        public float ImpactImpulse;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public Vector3 HitDirection;
        public HitZone Zone;
        public KillCause Cause;
        public float DistanceMeters;
    }

    public struct DamageResult
    {
        public bool Applied;
        public bool Killed;
        public bool HelmetDeflected;
        public bool HelmetPenetrated;
        public HitZone Zone;
        public string TargetName;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        bool IsCriticalTarget { get; }
        string TargetDisplayName { get; }
        DamageResult ApplyDamage(DamageInfo info);
    }

    public interface ISabotageTarget
    {
        string DisplayLabel { get; }
    }

    public interface IAlarmNode
    {
        bool IsDisabled { get; }
        Vector3 Position { get; }
        bool TryTriggerAlarm();
    }

    public interface IStealthVisibilityProvider
    {
        Transform RootTransform { get; }
        Vector3 EyePosition { get; }
        float VisibilityMultiplier { get; }
        bool IsAlive { get; }
        void TakeEnemyFire(float amount);
    }

    public interface ISwayProvider
    {
        float StanceSwayMultiplier { get; }
        bool IsSupportedAim { get; }
    }

    public interface IContextInteractable
    {
        string InteractionPrompt { get; }
        int InteractionPriority { get; }
        bool CanInteract(Transform actor);
        void Interact(Transform actor);
    }

    public interface IExplosionShockable
    {
        void ApplyExplosionShock(Vector3 blastCenter);
    }

    public interface ILadderClimber
    {
        void BeginLadderClimb(Vector3 bottomWorld, Vector3 topWorld, bool climbUp, Vector3 facing);
    }

    public interface ICoverSurfaceMarker
    {
    }

    public interface ICrewAlertable
    {
        void NotifySquadAlert(Vector3 pos);
    }

    public interface IVehicleWeakPoint
    {
        bool IsHeavyArmorHull { get; }
        bool ShouldTriggerBulletCam { get; }
        string BulletCamCallout { get; }
        string DisplayLabel { get; }
        string TargetDisplayName { get; }
    }

    public interface IResupplyReceiver
    {
        void ReceiveResupply(int roundsPerWeapon, int bandages, out int addedRounds, out int addedBandages);
    }

    public interface IRadarEnemy
    {
        Transform RadarTransform { get; }
        bool IsAlive { get; }
        bool IsCritical { get; }
        bool IsTagged { get; }
        AlertStage CurrentStage { get; }
        float MidVisionDistance { get; }
        float VisionHalfAngleDeg { get; }
    }

    public static class SoundMaskingState
    {
        public static bool IsActive;
        public static float RemainingSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            IsActive = false;
            RemainingSeconds = 0f;
        }
    }
}
