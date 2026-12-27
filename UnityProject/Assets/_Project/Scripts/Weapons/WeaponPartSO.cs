using UnityEngine;

namespace SilenceGun.Weapons
{
    public enum PartSlot
    {
        Optics,
        Suppressor,
        Barrel,
        StockTrigger
    }

    [CreateAssetMenu(menuName = "SILENCE GUN/Weapon Part", fileName = "WeaponPart")]
    public class WeaponPartSO : ScriptableObject
    {
        public string partName = "기본 파츠";
        public PartSlot slot = PartSlot.Barrel;

        [Header("Ballistic Modifiers")]
        public float muzzleVelocityDelta;
        public float penetrationDelta;
        public float noiseRadiusDelta;

        [Header("Handling Modifiers")]
        public float swayMultiplier = 1f;
        public float breathDurationDelta;
        public float boltCycleMultiplier = 1f;

        [Header("Optics (Only for Optics slot)")]
        public float minZoom = 2.5f;
        public float maxZoom = 8f;
    }
}
