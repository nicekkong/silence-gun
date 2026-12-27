using UnityEngine;

namespace SilenceGun.Environment
{
    public class CoverSurface : MonoBehaviour
    {
        [SerializeField] private float coverHeight = 1.15f;
        [SerializeField] private float snapOffset = 0.45f;

        public float CoverHeight => coverHeight;
        public float SnapOffset => snapOffset;
    }
}
