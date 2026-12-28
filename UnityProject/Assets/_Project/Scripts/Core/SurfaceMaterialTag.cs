using UnityEngine;

namespace SilenceGun.Core
{
    public enum SurfaceMaterialType
    {
        Dirt,
        Grass,
        Concrete,
        Wood,
        Metal,
        Sandbag,
        HeavyArmor,
        Rubber,
        Foliage
    }

    public class SurfaceMaterialTag : MonoBehaviour
    {
        [SerializeField] private SurfaceMaterialType surfaceType = SurfaceMaterialType.Dirt;

        public SurfaceMaterialType SurfaceType => surfaceType;

        public void Configure(SurfaceMaterialType type)
        {
            surfaceType = type;
        }

        public static SurfaceMaterialType Resolve(Collider col, Vector3 worldPos)
        {
            if (col != null)
            {
                SurfaceMaterialTag tag = col.GetComponentInParent<SurfaceMaterialTag>();
                if (tag != null) return tag.SurfaceType;

                string name = col.gameObject.name;
                string parentName = col.transform.parent != null ? col.transform.parent.name : string.Empty;
                string combined = (name + " " + parentName).ToLowerInvariant();

                if (combined.Contains("bunker") || combined.Contains("concrete") || combined.Contains("barrier") || combined.Contains("bastion") || combined.Contains("facade"))
                    return SurfaceMaterialType.Concrete;
                if (combined.Contains("sandbag") || combined.Contains("bag"))
                    return SurfaceMaterialType.Sandbag;
                if (combined.Contains("crate") || combined.Contains("tower") || combined.Contains("wood") || combined.Contains("sleeper") || combined.Contains("fence") || combined.Contains("ladder"))
                    return SurfaceMaterialType.Wood;
                if (combined.Contains("rail") || combined.Contains("crane") || combined.Contains("barrel") || combined.Contains("alarm") || combined.Contains("generator") || combined.Contains("shutter"))
                    return SurfaceMaterialType.Metal;
                if (combined.Contains("tire") || combined.Contains("wheel"))
                    return SurfaceMaterialType.Rubber;
                if (combined.Contains("bush") || combined.Contains("shrub") || combined.Contains("fern") || combined.Contains("grass") || combined.Contains("foliage"))
                    return SurfaceMaterialType.Foliage;
                if (combined.Contains("tank") || combined.Contains("panzer") || combined.Contains("armor"))
                    return SurfaceMaterialType.HeavyArmor;
                if (combined.Contains("ballast") || combined.Contains("road"))
                    return SurfaceMaterialType.Dirt;
                if (combined.Contains("terrain"))
                {
                    if (Mathf.Abs(worldPos.x) < 4.5f) return SurfaceMaterialType.Dirt;
                    return SurfaceMaterialType.Grass;
                }
            }

            if (Mathf.Abs(worldPos.x) < 4.5f) return SurfaceMaterialType.Dirt;
            return SurfaceMaterialType.Grass;
        }
    }
}
