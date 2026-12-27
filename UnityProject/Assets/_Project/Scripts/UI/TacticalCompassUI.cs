using UnityEngine;
using UnityEngine.UI;
using SilenceGun.Core;

namespace SilenceGun.UI
{
    /// <summary>
    /// Sleek Sniper Elite style top-center tactical compass showing live cardinal heading,
    /// degree readout, and directional diamond marker toward the primary objective / extraction.
    /// </summary>
    public class TacticalCompassUI : MonoBehaviour
    {
        [SerializeField] private Text headingText;
        [SerializeField] private RectTransform objectiveMarker;
        [SerializeField] private Image objectiveMarkerImage;
        [SerializeField] private float barHalfWidth = 175f;

        private Transform _primaryTarget;
        private Transform _extractionZone;
        private bool _targetAlive = true;

        public void WireReferences(Text heading, RectTransform marker, Image markerImg)
        {
            headingText = heading;
            objectiveMarker = marker;
            objectiveMarkerImage = markerImg;
        }

        private void Start()
        {
            FindTargets();
        }

        private void FindTargets()
        {
            if (_primaryTarget == null)
            {
                var officer = GameObject.Find("Enemy_지휘 장교 · 철모");
                if (officer != null) _primaryTarget = officer.transform;
            }
            if (_extractionZone == null)
            {
                var ext = GameObject.Find("ExtractionZone");
                if (ext != null) _extractionZone = ext.transform;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnBriefingStateChanged += HandleBriefingChanged;
            GameEvents.OnCameraModeChanged += HandleCameraModeChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnBriefingStateChanged -= HandleBriefingChanged;
            GameEvents.OnCameraModeChanged -= HandleCameraModeChanged;
        }

        private void HandleBriefingChanged(bool active)
        {
            gameObject.SetActive(!active);
        }

        private void HandleCameraModeChanged(CameraMode mode)
        {
            gameObject.SetActive(mode == CameraMode.TPSExplore || mode == CameraMode.OpticalScope);
        }

        private void Update()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            float yaw = Mathf.Repeat(cam.transform.eulerAngles.y, 360f);
            if (headingText != null)
            {
                headingText.text = $"{CardinalLabel(yaw)}  ·  {Mathf.RoundToInt(yaw):000}°";
            }

            if (objectiveMarker == null) return;

            Transform target = _primaryTarget;
            if (_primaryTarget != null)
            {
                var dmg = _primaryTarget.GetComponent<IDamageable>();
                _targetAlive = dmg == null || dmg.IsAlive;
                if (!_targetAlive && _extractionZone != null) target = _extractionZone;
            }
            else if (_extractionZone != null)
            {
                target = _extractionZone;
            }

            if (target == null)
            {
                objectiveMarker.gameObject.SetActive(false);
                return;
            }

            objectiveMarker.gameObject.SetActive(true);
            Vector3 fwd = cam.transform.forward;
            fwd.y = 0f;
            Vector3 toTarget = target.position - cam.transform.position;
            toTarget.y = 0f;
            if (fwd.sqrMagnitude < 0.001f || toTarget.sqrMagnitude < 0.001f) return;

            float signedAngle = Vector3.SignedAngle(fwd.normalized, toTarget.normalized, Vector3.up);
            float norm = Mathf.Clamp(signedAngle / 70f, -1f, 1f);
            objectiveMarker.anchoredPosition = new Vector2(norm * barHalfWidth, 0f);

            if (objectiveMarkerImage != null)
            {
                objectiveMarkerImage.color = _targetAlive
                    ? new Color(1f, 0.30f, 0.24f, 0.95f)   // Red diamond: Command Officer
                    : new Color(0.28f, 0.96f, 0.48f, 0.95f); // Green diamond: Extraction
            }
        }

        private static string CardinalLabel(float yaw)
        {
            if (yaw >= 337.5f || yaw < 22.5f) return "N";
            if (yaw < 67.5f) return "NE";
            if (yaw < 112.5f) return "E";
            if (yaw < 157.5f) return "SE";
            if (yaw < 202.5f) return "S";
            if (yaw < 247.5f) return "SW";
            if (yaw < 292.5f) return "W";
            return "NW";
        }
    }
}
