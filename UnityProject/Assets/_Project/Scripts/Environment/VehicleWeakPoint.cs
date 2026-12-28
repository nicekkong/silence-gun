using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public enum VehiclePartType
    {
        Tire,
        EngineGrille,
        ExternalFuelTank,
        DriverViewport,
        CommanderHatch,
        HeavyArmorHull
    }

    public class VehicleWeakPoint : MonoBehaviour, ISabotageTarget, IDamageable, IVehicleWeakPoint
    {
        [Header("Weak Point Spec")]
        [SerializeField] private VehiclePartType partType = VehiclePartType.Tire;
        [SerializeField] private string partDisplayName = "타이어";
        [SerializeField] private float partHealth = 60f;
        [SerializeField] private float requiredPenetration = 0.0f;
        [SerializeField] private bool triggersBulletCam = true;
        [SerializeField] private string weakPointCallout = "타이어 파열 · 기동 불능!";
        [SerializeField] private Transform partVisualRoot;
        [SerializeField] private TacticalReconVehicle ownerRecon;
        [SerializeField] private TacticalPanzerTank ownerTank;

        private float _currentHealth;
        private bool _destroyed;

        public VehiclePartType PartType => partType;
        public bool IsAlive => !_destroyed;
        public bool IsCriticalTarget => partType != VehiclePartType.HeavyArmorHull;
        public string TargetDisplayName => partDisplayName;
        public bool IsHeavyArmorHull => partType == VehiclePartType.HeavyArmorHull;
        public bool ShouldTriggerBulletCam => IsAlive && triggersBulletCam && partType != VehiclePartType.HeavyArmorHull;
        public string BulletCamCallout => weakPointCallout;
        public Transform PartVisualRoot => partVisualRoot != null ? partVisualRoot : transform;

        public string DisplayLabel
        {
            get
            {
                if (_destroyed) return $"{partDisplayName} (파괴됨)";
                switch (partType)
                {
                    case VehiclePartType.HeavyArmorHull:
                        return $"{partDisplayName} [도탄]";
                    case VehiclePartType.ExternalFuelTank:
                        return $"[약점] {partDisplayName} [폭발]";
                    case VehiclePartType.DriverViewport:
                        return $"[약점] {partDisplayName} [관통]";
                    case VehiclePartType.Tire:
                        return $"[약점] {partDisplayName} [정지]";
                    case VehiclePartType.EngineGrille:
                        return $"[약점] {partDisplayName} [과열]";
                    case VehiclePartType.CommanderHatch:
                        return $"[약점] {partDisplayName} [차단]";
                    default:
                        return partDisplayName;
                }
            }
        }

        public void Configure(
            VehiclePartType type,
            string displayName,
            float health,
            float minPen,
            bool bulletCam,
            string callout,
            Transform visual,
            TacticalReconVehicle recon = null,
            TacticalPanzerTank tank = null)
        {
            partType = type;
            partDisplayName = displayName;
            partHealth = Mathf.Max(10f, health);
            _currentHealth = partHealth;
            requiredPenetration = minPen;
            triggersBulletCam = bulletCam;
            weakPointCallout = callout;
            partVisualRoot = visual;
            ownerRecon = recon;
            ownerTank = tank;
        }

        private void Awake()
        {
            _currentHealth = Mathf.Max(10f, partHealth);
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var res = new DamageResult
            {
                Applied = false,
                Zone = partType == VehiclePartType.HeavyArmorHull ? HitZone.Torso : HitZone.Gimmick,
                TargetName = partDisplayName
            };

            if (_destroyed) return res;
            res.Applied = true;

            if (partType == VehiclePartType.HeavyArmorHull || info.Penetration < requiredPenetration)
            {
                res.HelmetDeflected = true;
                res.Killed = false;
                ImpactVfxSpawner.Instance.SpawnSurfaceImpact(SurfaceMaterialType.HeavyArmor, info.HitPoint, info.HitNormal);
                GameEvents.RaiseHitMarkerTriggered(HitZone.Torso, false, true);
                GameEvents.RaiseHitFeedback("중장갑 도탄! 조종석 관측창 또는 후면 연료통을 노리세요!");
                return res;
            }

            // Spawn material-appropriate hit feedback
            switch (partType)
            {
                case VehiclePartType.Tire:
                    ImpactVfxSpawner.Instance.SpawnSurfaceImpact(SurfaceMaterialType.Rubber, info.HitPoint, info.HitNormal);
                    break;
                case VehiclePartType.DriverViewport:
                    ImpactVfxSpawner.Instance.SpawnSpark(info.HitPoint, info.HitNormal);
                    ImpactVfxSpawner.Instance.SpawnImpactRed(info.HitPoint, info.HitNormal);
                    break;
                case VehiclePartType.ExternalFuelTank:
                    ImpactVfxSpawner.Instance.SpawnSpark(info.HitPoint, info.HitNormal);
                    break;
                default:
                    ImpactVfxSpawner.Instance.SpawnSurfaceImpact(SurfaceMaterialType.Metal, info.HitPoint, info.HitNormal);
                    break;
            }

            _currentHealth -= Mathf.Max(20f, info.Amount);
            if (_currentHealth <= 0f)
            {
                _currentHealth = 0f;
                _destroyed = true;
                res.Killed = true;
                GameEvents.RaiseHitMarkerTriggered(HitZone.Gimmick, true, false);
                ownerRecon?.OnWeakPointDestroyed(this, info);
                ownerTank?.OnWeakPointDestroyed(this, info);
            }
            else
            {
                GameEvents.RaiseHitMarkerTriggered(HitZone.Gimmick, false, false);
                GameEvents.RaiseHitFeedback($"{partDisplayName} 손상! (남은 내구 {_currentHealth:F0}/{partHealth:F0})");
            }
            return res;
        }
    }
}
