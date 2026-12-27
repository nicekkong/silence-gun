using System;
using System.Collections;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Cinematics
{
    public class BulletCamDirector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TacticalCameraController cameraController;

        private GameObject _bulletProxy;
        private TrailRenderer _trailRenderer;
        private Material _bulletMaterial;
        private Material _trailMaterial;
        private Coroutine _activeRoutine;
        private bool _isPlaying;
        private bool _impactFired;
        private Action _pendingImpact;
        private Action _pendingComplete;
        private CameraMode _returnMode = CameraMode.OpticalScope;

        public bool IsPlaying => _isPlaying;

        public void Configure(TacticalCameraController camController)
        {
            cameraController = camController;
        }

        private void Awake()
        {
            CreateBulletProxy();
        }

        private void OnDestroy()
        {
            if (_bulletProxy != null) Destroy(_bulletProxy);
            if (_bulletMaterial != null) Destroy(_bulletMaterial);
            if (_trailMaterial != null) Destroy(_trailMaterial);
        }

        private void CreateBulletProxy()
        {
            _bulletMaterial = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_LitFallback",
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                new Color(0.92f, 0.72f, 0.32f));
            if (_bulletMaterial != null)
            {
                if (_bulletMaterial.HasProperty("_Metallic")) _bulletMaterial.SetFloat("_Metallic", 0.9f);
                if (_bulletMaterial.HasProperty("_Smoothness")) _bulletMaterial.SetFloat("_Smoothness", 0.8f);
            }

            _trailMaterial = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Lit",
                new Color(1f, 0.95f, 0.82f, 0.7f));

            _bulletProxy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            _bulletProxy.name = "[BulletCamProjectile]";
            Destroy(_bulletProxy.GetComponent<Collider>());
            _bulletProxy.transform.localScale = new Vector3(0.032f, 0.08f, 0.032f);
            var ren = _bulletProxy.GetComponent<Renderer>();
            if (ren != null && _bulletMaterial != null) ren.sharedMaterial = _bulletMaterial;

            _trailRenderer = _bulletProxy.AddComponent<TrailRenderer>();
            _trailRenderer.time = 0.28f;
            _trailRenderer.startWidth = 0.045f;
            _trailRenderer.endWidth = 0.005f;
            if (_trailMaterial != null) _trailRenderer.sharedMaterial = _trailMaterial;
            _trailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trailRenderer.receiveShadows = false;
            _trailRenderer.minVertexDistance = 0.08f;

            _bulletProxy.SetActive(false);
        }

        public void PlayBulletCam(
            PredictedTrajectory trajectory,
            CameraMode returnMode,
            string calloutText,
            Action onImpact,
            Action onComplete)
        {
            if (_isPlaying || cameraController == null || trajectory == null || trajectory.PointCount < 2)
            {
                onImpact?.Invoke();
                onComplete?.Invoke();
                return;
            }

            _returnMode = returnMode;
            _pendingImpact = onImpact;
            _pendingComplete = onComplete;
            _impactFired = false;
            _isPlaying = true;

            _activeRoutine = StartCoroutine(BulletCamSequence(trajectory, calloutText));
        }

        public void Skip()
        {
            if (!_isPlaying) return;

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }

            if (!_impactFired)
            {
                _impactFired = true;
                _pendingImpact?.Invoke();
            }

            FinishCleanly();
        }

        private IEnumerator BulletCamSequence(PredictedTrajectory traj, string calloutText)
        {
            Camera cam = cameraController.MainCamera;
            cameraController.SetMode(CameraMode.BulletCam);
            GameEvents.RaiseBulletCamStateChanged(true, calloutText);

            cam.fieldOfView = 42f;
            _bulletProxy.transform.position = traj.Points[0];
            _trailRenderer.Clear();
            _bulletProxy.SetActive(true);

            Vector3 startDir = traj.EvaluateDirectionNormalized(0f);
            Vector3 sideRight = Vector3.Cross(Vector3.up, startDir).normalized;
            if (sideRight.sqrMagnitude < 0.01f) sideRight = Vector3.right;

            // Stage 1: Launch (0.15x slow-mo close-up)
            TimeScaleManager.Instance.SetBulletCamTimeScale(0.15f);
            float launchDuration = 0.36f;
            float elapsed = 0f;
            while (elapsed < launchDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / launchDuration);
                float trajT = Mathf.Lerp(0f, 0.07f, u);
                Vector3 pos = traj.EvaluateNormalized(trajT);
                Vector3 dir = traj.EvaluateDirectionNormalized(trajT);

                _bulletProxy.transform.position = pos;
                _bulletProxy.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, elapsed * 1800f, 0f);

                Vector3 camPos = pos + sideRight * Mathf.Lerp(0.45f, 0.72f, u) + Vector3.up * 0.14f - dir * 0.42f;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation((pos + dir * 0.25f) - camPos));
                yield return null;
            }

            // Stage 2: Flight (0.25x -> 0.10x projectile chase)
            float flightDuration = Mathf.Clamp(0.68f + traj.DistanceMeters * 0.0042f, 0.75f, 1.25f);
            elapsed = 0f;
            while (elapsed < flightDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / flightDuration);
                float smoothU = Mathf.SmoothStep(0f, 1f, u);
                TimeScaleManager.Instance.SetBulletCamTimeScale(Mathf.Lerp(0.25f, 0.10f, smoothU));

                float trajT = Mathf.Lerp(0.07f, 0.99f, smoothU);
                Vector3 pos = traj.EvaluateNormalized(trajT);
                Vector3 dir = traj.EvaluateDirectionNormalized(trajT);

                _bulletProxy.transform.position = pos;
                _bulletProxy.transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(90f, elapsed * 2400f, 0f);

                float sideSweep = Mathf.Lerp(0.72f, 1.05f, smoothU) * Mathf.Cos(smoothU * Mathf.PI * 0.5f);
                Vector3 camOffset = sideRight * (sideSweep + 0.22f) + Vector3.up * Mathf.Lerp(0.2f, 0.36f, smoothU) - dir * Mathf.Lerp(0.75f, 1.15f, smoothU);
                Vector3 camPos = pos + camOffset;
                Vector3 lookTarget = Vector3.Lerp(pos, traj.HitPoint, smoothU * 0.35f);
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(lookTarget - camPos));
                yield return null;
            }

            // Stage 3: External Tactical Impact (0.08x -> 1.0x)
            _bulletProxy.SetActive(false);
            if (!_impactFired)
            {
                _impactFired = true;
                _pendingImpact?.Invoke();
            }

            TimeScaleManager.Instance.SetBulletCamTimeScale(0.08f);
            float impactDuration = 0.92f;
            elapsed = 0f;
            Vector3 impactCamStart = traj.HitPoint - traj.ImpactDirection * 2.1f + sideRight * 1.6f + Vector3.up * 0.85f;
            Vector3 impactCamEnd = traj.HitPoint - traj.ImpactDirection * 3.0f + sideRight * 2.2f + Vector3.up * 1.35f;

            while (elapsed < impactDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / impactDuration);
                TimeScaleManager.Instance.SetBulletCamTimeScale(Mathf.Lerp(0.08f, 0.65f, u * u));

                Vector3 camPos = Vector3.Lerp(impactCamStart, impactCamEnd, u);
                Vector3 lookPt = traj.HitPoint + Vector3.down * 0.15f;
                cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(lookPt - camPos));
                yield return null;
            }

            FinishCleanly();
        }

        private void FinishCleanly()
        {
            _activeRoutine = null;
            _isPlaying = false;
            if (_bulletProxy != null) _bulletProxy.SetActive(false);

            TimeScaleManager.Instance.ClearBulletCamTimeScale();
            GameEvents.RaiseBulletCamStateChanged(false, string.Empty);

            if (cameraController != null)
            {
                cameraController.SetMode(_returnMode);
            }

            Action complete = _pendingComplete;
            _pendingImpact = null;
            _pendingComplete = null;
            complete?.Invoke();
        }
    }
}
