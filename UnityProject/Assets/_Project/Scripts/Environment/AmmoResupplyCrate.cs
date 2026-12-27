using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    /// <summary>
    /// Interactive military ammo resupply crate placed around Normandy Outpost.
    /// Grants reserve rounds (+10 per weapon) and +1 field bandage when the player approaches.
    /// </summary>
    public class AmmoResupplyCrate : MonoBehaviour
    {
        [SerializeField] private int roundsPerWeapon = 10;
        [SerializeField] private int bandageGrant = 1;
        [SerializeField] private float triggerRadius = 2.4f;

        private bool _consumed;
        private GameObject _beaconRing;

        public void Configure(int rounds, int bandages, float radius = 2.4f)
        {
            roundsPerWeapon = rounds;
            bandageGrant = bandages;
            triggerRadius = radius;
        }

        private void Start()
        {
            var col = GetComponent<SphereCollider>();
            if (col == null) col = gameObject.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = triggerRadius;

            // Subtle floating golden ammo indicator ring so players spot resupply boxes cleanly
            _beaconRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _beaconRing.name = "ResupplyBeacon";
            Destroy(_beaconRing.GetComponent<Collider>());
            _beaconRing.transform.SetParent(transform, false);
            _beaconRing.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            _beaconRing.transform.localScale = new Vector3(0.32f, 0.03f, 0.32f);
            var ren = _beaconRing.GetComponent<Renderer>();
            var mat = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                new Color(0.98f, 0.84f, 0.28f, 0.90f));
            if (mat != null && ren != null) ren.sharedMaterial = mat;
            if (ren != null) ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Update()
        {
            if (_consumed || _beaconRing == null) return;
            float bob = Mathf.Sin(Time.time * 3.0f) * 0.08f;
            _beaconRing.transform.localPosition = new Vector3(0f, 0.62f + bob, 0f);
            _beaconRing.transform.Rotate(0f, 75f * Time.deltaTime, 0f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_consumed) return;
            var receiver = other.GetComponentInParent<IResupplyReceiver>();
            if (receiver == null) return;

            receiver.ReceiveResupply(roundsPerWeapon, bandageGrant, out int addedRounds, out int addedBandages);

            _consumed = true;
            if (_beaconRing != null) _beaconRing.SetActive(false);

            GameEvents.RaisePlaySfx("ammo_pickup", true);
            GameEvents.RaiseHitFeedback($"보급 상자 획득! 탄약 +{addedRounds}발 · 붕대 +{addedBandages}");
        }
    }
}
