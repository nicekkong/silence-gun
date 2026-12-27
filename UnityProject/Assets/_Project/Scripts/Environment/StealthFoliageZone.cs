using UnityEngine;

namespace SilenceGun.Environment
{
    [RequireComponent(typeof(Collider))]
    public class StealthFoliageZone : MonoBehaviour
    {
        [Range(0.1f, 1f)]
        [SerializeField] private float visibilityMultiplier = 0.35f;

        public float VisibilityMultiplier => visibilityMultiplier;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }
    }
}
