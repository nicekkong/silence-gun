using UnityEngine;
using UnityEngine.EventSystems;
using SilenceGun.Player;

namespace SilenceGun.UI
{
    public class VirtualJoystickUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private PlayerInputBridge inputBridge;
        [SerializeField] private RectTransform joystickBase;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float maxRadius = 85f;

        private RectTransform _zoneRect;
        private Vector2 _centerLocal;
        private bool _dragging;

        public void Configure(PlayerInputBridge bridge, RectTransform baseRt, RectTransform handleRt)
        {
            inputBridge = bridge;
            joystickBase = baseRt;
            handle = handleRt;
        }

        private void Awake()
        {
            _zoneRect = GetComponent<RectTransform>();
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_zoneRect == null || joystickBase == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoneRect, eventData.position, eventData.pressEventCamera, out _centerLocal);
            joystickBase.anchoredPosition = _centerLocal;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            joystickBase.gameObject.SetActive(true);
            _dragging = true;
            inputBridge?.SetMoveInput(Vector2.zero, true);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || _zoneRect == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoneRect, eventData.position, eventData.pressEventCamera, out Vector2 current);
            Vector2 delta = current - _centerLocal;
            Vector2 clamped = Vector2.ClampMagnitude(delta, maxRadius);
            if (handle != null) handle.anchoredPosition = clamped;
            inputBridge?.SetMoveInput(clamped / maxRadius, true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _dragging = false;
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
            inputBridge?.SetMoveInput(Vector2.zero, false);
        }
    }
}
