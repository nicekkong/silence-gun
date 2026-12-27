using UnityEngine;

namespace SilenceGun.Weapons
{
    public struct ComputedWeaponStats
    {
        public string WeaponName;
        public bool IsSemiAuto;
        public float Damage;
        public float MuzzleVelocity;
        public float GravityScale;
        public float Penetration;
        public float NoiseRadius;
        public float SwayAmplitude;
        public float BreathDuration;
        public float BoltCycleTime;
        public int MagazineSize;
        public float ImpactImpulse;
        public float MinZoom;
        public float MaxZoom;
    }

    [CreateAssetMenu(menuName = "SILENCE GUN/Weapon Definition", fileName = "WeaponDef")]
    public class WeaponDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string weaponName = "De Lisle Commando Carbine";
        public string eraLabel = "1943 / 영국";
        public bool isSemiAuto;

        [Header("Ballistics")]
        public float baseDamage = 110f;
        public float baseMuzzleVelocity = 260f;
        public float gravityScale = 1.6f;
        public float basePenetration = 0.45f;
        public float baseNoiseRadius = 4f;
        public float impactImpulse = 16f;

        [Header("Handling")]
        public float baseSwayAmplitude = 0.55f;
        public float baseBreathDuration = 4.5f;
        public float baseBoltCycleTime = 1.15f;
        public int magazineSize = 5;

        [Header("Default Optics")]
        public float defaultMinZoom = 2.5f;
        public float defaultMaxZoom = 6f;

        public ComputedWeaponStats ComputeStats(WeaponPartSO[] equippedParts)
        {
            var s = new ComputedWeaponStats
            {
                WeaponName = weaponName,
                IsSemiAuto = isSemiAuto,
                Damage = baseDamage,
                MuzzleVelocity = baseMuzzleVelocity,
                GravityScale = gravityScale,
                Penetration = basePenetration,
                NoiseRadius = baseNoiseRadius,
                SwayAmplitude = baseSwayAmplitude,
                BreathDuration = baseBreathDuration,
                BoltCycleTime = baseBoltCycleTime,
                MagazineSize = magazineSize,
                ImpactImpulse = impactImpulse,
                MinZoom = defaultMinZoom,
                MaxZoom = defaultMaxZoom
            };

            if (equippedParts == null) return s;

            for (int i = 0; i < equippedParts.Length; i++)
            {
                WeaponPartSO p = equippedParts[i];
                if (p == null) continue;

                s.MuzzleVelocity = Mathf.Max(120f, s.MuzzleVelocity + p.muzzleVelocityDelta);
                s.Penetration = Mathf.Clamp(s.Penetration + p.penetrationDelta, 0.1f, 2f);
                s.NoiseRadius = Mathf.Max(1.5f, s.NoiseRadius + p.noiseRadiusDelta);
                s.SwayAmplitude *= Mathf.Clamp(p.swayMultiplier, 0.3f, 2f);
                s.BreathDuration = Mathf.Max(2f, s.BreathDuration + p.breathDurationDelta);
                s.BoltCycleTime = Mathf.Max(0.25f, s.BoltCycleTime * Mathf.Clamp(p.boltCycleMultiplier, 0.4f, 1.8f));

                if (p.slot == PartSlot.Optics)
                {
                    s.MinZoom = Mathf.Max(1.5f, p.minZoom);
                    s.MaxZoom = Mathf.Max(s.MinZoom + 0.5f, p.maxZoom);
                }
            }

            return s;
        }
    }
}
