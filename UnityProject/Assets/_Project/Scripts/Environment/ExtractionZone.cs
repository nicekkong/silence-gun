using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    [RequireComponent(typeof(Collider))]
    public class ExtractionZone : MonoBehaviour
    {
        [SerializeField] private Renderer beaconRenderer;
        private MaterialPropertyBlock _mpb;
        private bool _lastUnlocked;

        public void Configure(Renderer beacon)
        {
            beaconRenderer = beacon;
        }

        private void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            _mpb = new MaterialPropertyBlock();
            UpdateVisual(false);
        }

        private void Update()
        {
            bool unlocked = MissionStageManager.Instance != null && MissionStageManager.Instance.ExtractionUnlocked;
            if (unlocked != _lastUnlocked)
            {
                _lastUnlocked = unlocked;
                UpdateVisual(unlocked);
            }
        }

        private void UpdateVisual(bool unlocked)
        {
            if (beaconRenderer == null) return;
            Color c = unlocked ? new Color(0.22f, 0.95f, 0.42f, 0.72f) : new Color(0.45f, 0.48f, 0.46f, 0.25f);
            _mpb.SetColor("_BaseColor", c);
            _mpb.SetColor("_Color", c);
            beaconRenderer.SetPropertyBlock(_mpb);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (MissionStageManager.Instance == null || !MissionStageManager.Instance.ExtractionUnlocked) return;
            if (other.GetComponent<IStealthVisibilityProvider>() != null || other.GetComponentInParent<IStealthVisibilityProvider>() != null)
            {
                MissionStageManager.Instance.NotifyExtractionReached();
            }
        }
    }
}
