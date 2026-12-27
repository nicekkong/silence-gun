using UnityEngine;

namespace SilenceGun.Core
{
    public class TimeScaleManager : MonoBehaviour
    {
        private const float BaseFixedDeltaTime = 0.02f;

        private static TimeScaleManager _instance;
        private bool _bulletCamActive;
        private float _bulletCamScale = 1f;
        private bool _focusSlowMoActive;
        private float _focusSlowMoScale = 1f;

        public static TimeScaleManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<TimeScaleManager>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[TimeScaleManager]");
                        _instance = go.AddComponent<TimeScaleManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            ApplyScale(1f);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                ApplyScale(1f);
                _instance = null;
            }
        }

        public void SetBulletCamTimeScale(float scale)
        {
            _bulletCamActive = true;
            _bulletCamScale = Mathf.Clamp(scale, 0.02f, 1f);
            Refresh();
        }

        public void ClearBulletCamTimeScale()
        {
            _bulletCamActive = false;
            _bulletCamScale = 1f;
            Refresh();
        }

        public void SetFocusTimeScale(float scale)
        {
            _focusSlowMoActive = true;
            _focusSlowMoScale = Mathf.Clamp(scale, 0.25f, 1f);
            Refresh();
        }

        public void ClearFocusTimeScale()
        {
            _focusSlowMoActive = false;
            _focusSlowMoScale = 1f;
            Refresh();
        }

        public void ResetAll()
        {
            _bulletCamActive = false;
            _bulletCamScale = 1f;
            _focusSlowMoActive = false;
            _focusSlowMoScale = 1f;
            ApplyScale(1f);
        }

        private void Refresh()
        {
            if (_bulletCamActive)
            {
                ApplyScale(_bulletCamScale);
            }
            else if (_focusSlowMoActive)
            {
                ApplyScale(_focusSlowMoScale);
            }
            else
            {
                ApplyScale(1f);
            }
        }

        private static void ApplyScale(float scale)
        {
            Time.timeScale = scale;
            Time.fixedDeltaTime = BaseFixedDeltaTime * scale;
        }
    }
}
