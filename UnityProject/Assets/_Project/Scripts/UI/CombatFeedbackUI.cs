using UnityEngine;
using UnityEngine.UI;
using SilenceGun.Core;

namespace SilenceGun.UI
{
    public class CombatFeedbackUI : MonoBehaviour
    {
        [Header("Hit Marker")]
        [SerializeField] private Image hitMarkerImage;

        [Header("Damage Vignette")]
        [SerializeField] private Image damageVignetteImage;

        [Header("Directional Stealth Threat Arc")]
        [SerializeField] private RectTransform threatArcPivot;
        [SerializeField] private Image threatArcImage;

        private float _hitMarkerAlpha;
        private float _hitMarkerScale = 1f;
        private Color _hitMarkerColor = Color.white;

        private float _damageFlashAlpha;
        private float _lowHpFactor;

        private float _threatAlpha;
        private float _threatLevel;
        private Vector3 _lastThreatWorldPos;
        private float _threatExpireTimer;

        public void WireReferences(Image hitMarker, Image dmgVignette, RectTransform arcPivot, Image arcImg)
        {
            hitMarkerImage = hitMarker;
            damageVignetteImage = dmgVignette;
            threatArcPivot = arcPivot;
            threatArcImage = arcImg;
        }

        private void Awake()
        {
            if (hitMarkerImage != null) hitMarkerImage.color = new Color(1f, 1f, 1f, 0f);
            if (damageVignetteImage != null) damageVignetteImage.color = new Color(0.85f, 0.1f, 0.08f, 0f);
            if (threatArcImage != null) threatArcImage.color = new Color(1f, 0.8f, 0.2f, 0f);
        }

        private void OnEnable()
        {
            GameEvents.OnHitMarkerTriggered += HandleHitMarker;
            GameEvents.OnPlayerHealthChanged += HandlePlayerHealth;
            GameEvents.OnStealthThreatDetected += HandleStealthThreat;
        }

        private void OnDisable()
        {
            GameEvents.OnHitMarkerTriggered -= HandleHitMarker;
            GameEvents.OnPlayerHealthChanged -= HandlePlayerHealth;
            GameEvents.OnStealthThreatDetected -= HandleStealthThreat;
        }

        private void HandleHitMarker(HitZone zone, bool killed, bool helmetDeflected)
        {
            _hitMarkerAlpha = 1f;
            if (helmetDeflected)
            {
                _hitMarkerColor = new Color(1f, 0.78f, 0.18f);
                _hitMarkerScale = 1.45f;
            }
            else if (killed && zone == HitZone.Head)
            {
                _hitMarkerColor = new Color(1f, 0.22f, 0.18f);
                _hitMarkerScale = 1.5f;
            }
            else if (killed)
            {
                _hitMarkerColor = new Color(1f, 0.42f, 0.24f);
                _hitMarkerScale = 1.32f;
            }
            else
            {
                _hitMarkerColor = Color.white;
                _hitMarkerScale = 1.15f;
            }
        }

        private void HandlePlayerHealth(float current, float max)
        {
            _damageFlashAlpha = 0.78f;
            float ratio = max > 0f ? current / max : 1f;
            _lowHpFactor = ratio < 0.35f ? Mathf.InverseLerp(0.35f, 0f, ratio) : 0f;
        }

        private void HandleStealthThreat(Vector3 worldPos, float normalizedThreat)
        {
            _lastThreatWorldPos = worldPos;
            _threatLevel = Mathf.Clamp01(normalizedThreat);
            _threatAlpha = Mathf.Max(_threatAlpha, Mathf.Lerp(0.35f, 0.96f, _threatLevel));
            _threatExpireTimer = 0.45f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Hit Marker animation
            if (hitMarkerImage != null)
            {
                if (_hitMarkerAlpha > 0.001f)
                {
                    _hitMarkerAlpha = Mathf.MoveTowards(_hitMarkerAlpha, 0f, dt * 3.8f);
                    _hitMarkerScale = Mathf.Lerp(_hitMarkerScale, 0.92f, dt * 12f);
                    hitMarkerImage.rectTransform.localScale = Vector3.one * _hitMarkerScale;
                }
                Color c = _hitMarkerColor;
                c.a = _hitMarkerAlpha;
                hitMarkerImage.color = c;
            }

            // Damage Vignette flash + low-HP pulse
            if (damageVignetteImage != null)
            {
                _damageFlashAlpha = Mathf.MoveTowards(_damageFlashAlpha, 0f, dt * 1.9f);
                float pulse = _lowHpFactor > 0.01f ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.2f)) * _lowHpFactor * 0.42f : 0f;
                float alpha = Mathf.Clamp01(Mathf.Max(_damageFlashAlpha, pulse));
                damageVignetteImage.color = new Color(0.85f, 0.08f, 0.06f, alpha);
            }

            // Directional Stealth Threat Arc
            if (threatArcPivot != null && threatArcImage != null)
            {
                if (_threatExpireTimer > 0f) _threatExpireTimer -= dt;
                else _threatAlpha = Mathf.MoveTowards(_threatAlpha, 0f, dt * 2.2f);

                if (_threatAlpha > 0.01f && Camera.main != null)
                {
                    Vector3 camFwd = Camera.main.transform.forward;
                    camFwd.y = 0f;
                    Vector3 toThreat = _lastThreatWorldPos - Camera.main.transform.position;
                    toThreat.y = 0f;
                    if (camFwd.sqrMagnitude > 0.001f && toThreat.sqrMagnitude > 0.001f)
                    {
                        float signedAngle = Vector3.SignedAngle(camFwd.normalized, toThreat.normalized, Vector3.up);
                        threatArcPivot.localRotation = Quaternion.Euler(0f, 0f, -signedAngle);
                    }
                }

                Color arcCol = _threatLevel >= 0.9f
                    ? new Color(1f, 0.16f, 0.14f, _threatAlpha)
                    : _threatLevel >= 0.55f
                        ? new Color(1f, 0.56f, 0.12f, _threatAlpha)
                        : new Color(1f, 0.86f, 0.24f, _threatAlpha);
                threatArcImage.color = arcCol;
            }
        }
    }
}
