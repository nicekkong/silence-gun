using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using SilenceGun.Player;

namespace SilenceGun.UI
{
    public class TouchLookPadUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, ICancelHandler
    {
        [SerializeField] private PlayerInputBridge inputBridge;
        [SerializeField] private bool enablePinchZoom;
        [SerializeField] private float pinchZoomSpeed = 14f;

        private readonly Dictionary<int, Vector2> _pointers = new Dictionary<int, Vector2>(4);
        private Vector2 _lastPos;
        private int _activePointerId = -999;
        private float _lastPinchDist;

        public void Configure(PlayerInputBridge bridge, bool allowPinchZoom = false)
        {
            inputBridge = bridge;
            enablePinchZoom = allowPinchZoom;
        }

        private void OnDisable()
        {
            _pointers.Clear();
            _activePointerId = -999;
            _lastPinchDist = 0f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _pointers[eventData.pointerId] = eventData.position;

            if (enablePinchZoom && _pointers.Count >= 2)
            {
                _lastPinchDist = GetPinchDistance();
                return;
            }

            _activePointerId = eventData.pointerId;
            _lastPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData)
        {
            _pointers[eventData.pointerId] = eventData.position;

            if (enablePinchZoom && _pointers.Count >= 2)
            {
                float curDist = GetPinchDistance();
                if (_lastPinchDist > 1f)
                {
                    float denom = Mathf.Max(320f, Mathf.Min(Screen.width, Screen.height));
                    float normDelta = (curDist - _lastPinchDist) / denom;
                    if (Mathf.Abs(normDelta) > 0.0005f)
                    {
                        inputBridge?.AdjustZoomDelta(normDelta * pinchZoomSpeed);
                    }
                }
                _lastPinchDist = curDist;
                return;
            }

            if (_activePointerId == -999 || !_pointers.ContainsKey(_activePointerId))
            {
                _activePointerId = eventData.pointerId;
                _lastPos = eventData.position;
                return;
            }
            if (eventData.pointerId != _activePointerId) return;

            Vector2 delta = eventData.position - _lastPos;
            _lastPos = eventData.position;
            inputBridge?.AddLookDelta(delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            RemovePointer(eventData.pointerId);
        }

        public void OnCancel(BaseEventData eventData)
        {
            if (eventData is PointerEventData ped)
            {
                RemovePointer(ped.pointerId);
            }
            else
            {
                _pointers.Clear();
                _activePointerId = -999;
                _lastPinchDist = 0f;
            }
        }

        private void RemovePointer(int pointerId)
        {
            _pointers.Remove(pointerId);
            if (_pointers.Count < 2)
            {
                _lastPinchDist = 0f;
            }

            if (_pointers.Count == 1)
            {
                // Seamless handoff to remaining finger with zero camera jump
                foreach (var kv in _pointers)
                {
                    _activePointerId = kv.Key;
                    _lastPos = kv.Value;
                    break;
                }
            }
            else if (pointerId == _activePointerId || _pointers.Count == 0)
            {
                _activePointerId = -999;
            }
        }

        private float GetPinchDistance()
        {
            int idx = 0;
            Vector2 p0 = Vector2.zero;
            Vector2 p1 = Vector2.zero;
            foreach (var kv in _pointers)
            {
                if (idx == 0) p0 = kv.Value;
                else if (idx == 1) { p1 = kv.Value; break; }
                idx++;
            }
            return Vector2.Distance(p0, p1);
        }
    }
}
