using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.AI
{
    [RequireComponent(typeof(Collider))]
    public class HitboxPart : MonoBehaviour
    {
        [SerializeField] private HitZone zone = HitZone.Torso;
        [SerializeField] private float damageMultiplier = 1f;
        [SerializeField] private EnemyDamageReceiver owner;

        public HitZone Zone => zone;
        public float DamageMultiplier => damageMultiplier;
        public EnemyDamageReceiver Owner => owner;

        public void Configure(EnemyDamageReceiver receiver, HitZone hitZone, float multiplier)
        {
            owner = receiver;
            zone = hitZone;
            damageMultiplier = multiplier;
        }
    }
}
