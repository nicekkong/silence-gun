using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.AI
{
    public class EnemyStatusBadge3D : MonoBehaviour
    {
        private GameObject _badgeGo;
        private Renderer _badgeRenderer;
        private MaterialPropertyBlock _mpb;
        private Transform _camTransform;
        private bool _isRadioCalling;
        private bool _isTagged;
        private AlertStage _stage = AlertStage.Patrol;
        private bool _isAlive = true;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();

            var mat = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                Color.white);

            _badgeGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _badgeGo.name = "StatusBadge3D";
            Destroy(_badgeGo.GetComponent<Collider>());
            _badgeGo.transform.SetParent(transform, false);
            _badgeGo.transform.localPosition = new Vector3(0f, 2.28f, 0f);
            _badgeGo.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            _badgeGo.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            _badgeRenderer = _badgeGo.GetComponent<Renderer>();
            if (mat != null) _badgeRenderer.sharedMaterial = mat;
            _badgeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _badgeRenderer.receiveShadows = false;
            ApplyColor();
        }

        public void SetState(AlertStage stage, bool isAlive, bool radioCalling)
        {
            _stage = stage;
            _isAlive = isAlive;
            _isRadioCalling = radioCalling;

            if (_badgeGo != null)
            {
                _badgeGo.SetActive(_isAlive);
            }
            ApplyColor();
        }

        public void SetTagged(bool tagged, string roleLabel)
        {
            _isTagged = tagged;
            ApplyColor();
        }

        private void LateUpdate()
        {
            if (!_isAlive || _badgeGo == null) return;
            if (_camTransform == null && Camera.main != null) _camTransform = Camera.main.transform;
            if (_camTransform != null)
            {
                Vector3 fwd = _camTransform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.001f)
                {
                    _badgeGo.transform.rotation = Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 0f, 45f);
                }
            }

            if (_isRadioCalling || _stage == AlertStage.Alert)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 11f) * 0.28f;
                _badgeGo.transform.localScale = new Vector3(0.36f * pulse, 0.36f * pulse, 0.36f);
            }
            else
            {
                float s = _isTagged ? 0.42f : (_stage == AlertStage.Patrol ? 0.22f : 0.32f);
                _badgeGo.transform.localScale = new Vector3(s, s, s);
            }
        }

        private void ApplyColor()
        {
            if (_badgeRenderer == null) return;
            Color col;
            if (_isRadioCalling || _stage == AlertStage.Alert) col = new Color(0.96f, 0.16f, 0.14f, 0.95f);
            else if (_stage == AlertStage.Searching) col = new Color(0.98f, 0.56f, 0.12f, 0.92f);
            else if (_stage == AlertStage.Suspicious) col = new Color(0.98f, 0.88f, 0.18f, 0.90f);
            else if (_isTagged) col = new Color(1f, 0.78f, 0.18f, 0.96f);
            else col = new Color(0.88f, 0.92f, 0.90f, 0.35f);

            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_Color", col);
            _badgeRenderer.SetPropertyBlock(_mpb);
        }
    }
}
