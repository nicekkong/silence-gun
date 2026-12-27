using System;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Cinematics
{
    [Serializable]
    public class BriefingCameraAnchor
    {
        public string anchorName;
        public Transform anchorTransform;
    }

    public class BriefingDirector : MonoBehaviour
    {
        [Header("Data & References")]
        [SerializeField] private MissionBriefingSO briefingData;
        [SerializeField] private TacticalCameraController cameraController;
        [SerializeField] private Transform overviewAnchor;
        [SerializeField] private BriefingCameraAnchor[] hotspotAnchors;
        [SerializeField] private BriefingCameraAnchor[] insertionAnchors;
        [SerializeField] private float blendSpeed = 4.2f;

        private bool _isBriefingActive;
        private Transform _targetCamAnchor;
        private Vector3 _smoothedPos;
        private Quaternion _smoothedRot;
        private float _orbitPhase;
        private Action<Vector3, Quaternion> _deployPlayerCallback;

        public MissionBriefingSO BriefingData => briefingData;
        public bool IsBriefingActive => _isBriefingActive;

        public void Configure(
            MissionBriefingSO data,
            TacticalCameraController cam,
            Transform overview,
            BriefingCameraAnchor[] hotspots,
            BriefingCameraAnchor[] insertions)
        {
            briefingData = data;
            cameraController = cam;
            overviewAnchor = overview;
            hotspotAnchors = hotspots;
            insertionAnchors = insertions;
        }

        public void RegisterPlayerDeployCallback(Action<Vector3, Quaternion> callback)
        {
            _deployPlayerCallback = callback;
        }

        private void Start()
        {
            if (briefingData == null || cameraController == null) return;
            StartBriefing();
        }

        public void StartBriefing()
        {
            _isBriefingActive = true;
            _targetCamAnchor = overviewAnchor;
            cameraController.SetMode(CameraMode.Briefing);
            if (_targetCamAnchor != null && cameraController.MainCamera != null)
            {
                _smoothedPos = _targetCamAnchor.position;
                _smoothedRot = _targetCamAnchor.rotation;
                cameraController.MainCamera.transform.SetPositionAndRotation(_smoothedPos, _smoothedRot);
                cameraController.MainCamera.fieldOfView = 56f;
            }
            GameEvents.RaiseBriefingStateChanged(true);
        }

        public void FocusHotspot(string anchorName)
        {
            if (!_isBriefingActive || hotspotAnchors == null) return;
            for (int i = 0; i < hotspotAnchors.Length; i++)
            {
                if (hotspotAnchors[i] != null && hotspotAnchors[i].anchorName == anchorName && hotspotAnchors[i].anchorTransform != null)
                {
                    _targetCamAnchor = hotspotAnchors[i].anchorTransform;
                    return;
                }
            }
            if (overviewAnchor != null) _targetCamAnchor = overviewAnchor;
        }

        public void FocusOverview()
        {
            _targetCamAnchor = overviewAnchor;
        }

        public void AcceptMissionAndDeploy(string spawnAnchorName)
        {
            if (!_isBriefingActive) return;

            Transform spawn = FindAnchor(insertionAnchors, spawnAnchorName);
            if (spawn != null)
            {
                _deployPlayerCallback?.Invoke(spawn.position, spawn.rotation);
            }

            _isBriefingActive = false;
            GameEvents.RaiseBriefingStateChanged(false);
            cameraController?.SetMode(CameraMode.TPSExplore);
            MissionStageManager.Instance?.BeginMission();
        }

        private static Transform FindAnchor(BriefingCameraAnchor[] list, string name)
        {
            if (list == null || list.Length == 0) return null;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] != null && list[i].anchorName == name && list[i].anchorTransform != null)
                {
                    return list[i].anchorTransform;
                }
            }
            return list[0].anchorTransform;
        }

        private void LateUpdate()
        {
            if (!_isBriefingActive || _targetCamAnchor == null || cameraController == null || cameraController.MainCamera == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _orbitPhase += dt * 0.45f;

            Vector3 drift = new Vector3(Mathf.Sin(_orbitPhase) * 1.1f, Mathf.Sin(_orbitPhase * 0.7f) * 0.35f, Mathf.Cos(_orbitPhase) * 0.8f);
            Vector3 desiredPos = _targetCamAnchor.position + drift;
            Quaternion desiredRot = _targetCamAnchor.rotation;

            _smoothedPos = Vector3.Lerp(_smoothedPos, desiredPos, dt * blendSpeed);
            _smoothedRot = Quaternion.Slerp(_smoothedRot, desiredRot, dt * blendSpeed);
            cameraController.MainCamera.transform.SetPositionAndRotation(_smoothedPos, _smoothedRot);
        }
    }
}
