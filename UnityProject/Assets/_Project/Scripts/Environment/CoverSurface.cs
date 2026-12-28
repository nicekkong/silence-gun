using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class CoverSurface : MonoBehaviour, ICoverSurfaceMarker
    {
        [SerializeField] private float coverHeight = 1.15f;
        [SerializeField] private float snapOffset = 0.45f;

        public float CoverHeight => coverHeight;
        public float SnapOffset => snapOffset;
    }
}
