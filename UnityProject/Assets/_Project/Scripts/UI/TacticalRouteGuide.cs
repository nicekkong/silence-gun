using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.UI
{
    /// <summary>
    /// Animated 3D terrain-hugging tactical route chevron ribbon guiding the sniper
    /// from the chosen insertion point through stealth cover to the Command Officer (amber-gold)
    /// and automatically switching to the Extraction Zone (emerald green) once unlocked.
    /// </summary>
    public class TacticalRouteGuide : MonoBehaviour
    {
        private static TacticalRouteGuide _instance;
        public static TacticalRouteGuide Instance => _instance;

        private static readonly Vector2[] WestInfiltration =
        {
            new Vector2(-14.5f, 11.0f),
            new Vector2(-13.8f, 22.0f),
            new Vector2(-9.5f, 31.5f),
            new Vector2(-11.0f, 43.0f)
        };

        private static readonly Vector2[] EastInfiltration =
        {
            new Vector2(12.5f, 16.5f),
            new Vector2(10.0f, 27.5f),
            new Vector2(13.0f, 45.5f)
        };

        private static readonly Vector2[] WestExtraction =
        {
            new Vector2(-13.0f, 24.0f),
            new Vector2(-16.0f, 12.0f),
            new Vector2(-20.0f, 2.0f)
        };

        private static readonly Vector2[] EastExtraction =
        {
            new Vector2(9.0f, 26.0f),
            new Vector2(-8.0f, 20.0f),
            new Vector2(-15.0f, 10.0f),
            new Vector2(-20.0f, 2.0f)
        };

        private static readonly Color InfiltrationColor = new Color(0.98f, 0.82f, 0.24f, 0.86f);
        private static readonly Color ExtractionColor = new Color(0.24f, 0.96f, 0.48f, 0.90f);

        private Transform _playerTf;
        private Transform _officerTf;
        private Transform _extractionTf;

        private GameObject _ribbonGo;
        private MeshFilter _ribbonMf;
        private MeshRenderer _ribbonMr;
        private Mesh _ribbonMesh;
        private Material _ribbonMat;
        private MaterialPropertyBlock _mpb;

        private GameObject _beaconGo;
        private MeshRenderer _beaconMr;
        private Material _beaconMat;

        private bool _routeEnabled = true;
        private bool _inBriefing = true;
        private CameraMode _camMode = CameraMode.Briefing;
        private bool _isWestRoute = true;
        private bool _isExtractionPhase;
        private int _waypointIndex;
        private float _rebuildTimer;
        private Vector3 _lastBuildPlayerPos = new Vector3(9999f, 0f, 9999f);

        private readonly List<Vector3> _activePoints = new List<Vector3>(16);
        private readonly List<Vector3> _sampledPoints = new List<Vector3>(128);
        private readonly List<Vector3> _verts = new List<Vector3>(256);
        private readonly List<Vector2> _uvs = new List<Vector2>(256);
        private readonly List<int> _tris = new List<int>(768);

        public bool IsRouteEnabled => _routeEnabled;
        public bool IsExtractionPhase => _isExtractionPhase;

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
            _mpb = new MaterialPropertyBlock();
            CreateVisuals();
        }

        private void OnEnable()
        {
            GameEvents.OnCameraModeChanged += HandleCameraModeChanged;
            GameEvents.OnBriefingStateChanged += HandleBriefingChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraModeChanged -= HandleCameraModeChanged;
            GameEvents.OnBriefingStateChanged -= HandleBriefingChanged;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_ribbonMesh != null) Destroy(_ribbonMesh);
            if (_ribbonMat != null) Destroy(_ribbonMat);
            if (_beaconMat != null) Destroy(_beaconMat);
        }

        private void Start()
        {
            ResolveReferences();
            _inBriefing = MissionStageManager.Instance != null && MissionStageManager.Instance.State == MissionState.Briefing;
            UpdateVisibility();
        }

        public bool ToggleRoute()
        {
            _routeEnabled = !_routeEnabled;
            UpdateVisibility();
            if (_routeEnabled) _rebuildTimer = 0f;
            return _routeEnabled;
        }

        public void GetRemainingWaypoints(List<Vector3> outList)
        {
            outList.Clear();
            if (!_routeEnabled || _inBriefing) return;
            for (int i = 0; i < _activePoints.Count; i++)
            {
                outList.Add(_activePoints[i]);
            }
        }

        private void ResolveReferences()
        {
            if (_playerTf == null)
            {
                var p = GameObject.Find("Player_Agent");
                if (p != null) _playerTf = p.transform;
            }
            if (_officerTf == null)
            {
                var o = GameObject.Find("Enemy_지휘 장교 · 철모");
                if (o != null) _officerTf = o.transform;
            }
            if (_extractionTf == null)
            {
                var e = GameObject.Find("ExtractionZone");
                if (e != null) _extractionTf = e.transform;
            }
        }

        private void CreateVisuals()
        {
            // Terrain-hugging glowing chevron ribbon
            _ribbonGo = new GameObject("RouteRibbonMesh");
            _ribbonGo.transform.SetParent(transform, false);
            _ribbonMf = _ribbonGo.AddComponent<MeshFilter>();
            _ribbonMr = _ribbonGo.AddComponent<MeshRenderer>();
            _ribbonMesh = new Mesh { name = "TacticalRouteRibbon" };
            _ribbonMesh.MarkDynamic();
            _ribbonMf.sharedMesh = _ribbonMesh;

            _ribbonMat = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_RouteGuide",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                InfiltrationColor);
            if (_ribbonMat != null) _ribbonMr.sharedMaterial = _ribbonMat;
            _ribbonMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _ribbonMr.receiveShadows = false;

            // Pulsing ground ring beacon at the active next waypoint
            _beaconGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _beaconGo.name = "RouteWaypointBeacon";
            Destroy(_beaconGo.GetComponent<Collider>());
            _beaconGo.transform.SetParent(transform, false);
            _beaconGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _beaconGo.transform.localScale = Vector3.one * 1.45f;
            _beaconMr = _beaconGo.GetComponent<MeshRenderer>();
            _beaconMat = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                InfiltrationColor);
            if (_beaconMat != null)
            {
                // Make beacon semi-transparent soft diamond ring
                Texture2D ringTex = CreateBeaconRingTexture(64);
                if (_beaconMat.HasProperty("_BaseMap")) _beaconMat.SetTexture("_BaseMap", ringTex);
                if (_beaconMat.HasProperty("_MainTex")) _beaconMat.SetTexture("_MainTex", ringTex);
                if (_beaconMat.HasProperty("_Surface"))
                {
                    _beaconMat.SetFloat("_Surface", 1f);
                    _beaconMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    _beaconMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    _beaconMat.SetInt("_ZWrite", 0);
                    _beaconMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    _beaconMat.renderQueue = 3001;
                }
                _beaconMr.sharedMaterial = _beaconMat;
            }
            _beaconMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _beaconMr.receiveShadows = false;
        }

        private void HandleCameraModeChanged(CameraMode mode)
        {
            _camMode = mode;
            UpdateVisibility();
        }

        private void HandleBriefingChanged(bool active)
        {
            bool leavingBriefing = _inBriefing && !active;
            _inBriefing = active;
            if (leavingBriefing)
            {
                ResolveReferences();
                _isWestRoute = _playerTf == null || _playerTf.position.x < 0f;
                _isExtractionPhase = false;
                _waypointIndex = 0;
                _rebuildTimer = 0f;
                _lastBuildPlayerPos = new Vector3(9999f, 0f, 9999f);
            }
            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            bool show = _routeEnabled && !_inBriefing && _camMode == CameraMode.TPSExplore;
            if (_ribbonGo != null) _ribbonGo.SetActive(show);
            if (_beaconGo != null) _beaconGo.SetActive(show);
        }

        private void Update()
        {
            if (!_routeEnabled || _inBriefing) return;
            ResolveReferences();
            if (_playerTf == null) return;

            bool extractNow = MissionStageManager.Instance != null && MissionStageManager.Instance.ExtractionUnlocked;
            if (extractNow != _isExtractionPhase)
            {
                _isExtractionPhase = extractNow;
                _isWestRoute = _playerTf.position.x < 0f;
                _waypointIndex = 0;
                _rebuildTimer = 0f;
            }

            Vector2[] route = GetActiveRouteArray();
            if (route.Length == 0) return;

            // Advance waypoint index when player reaches current waypoint
            Vector3 pPos = _playerTf.position;
            while (_waypointIndex < route.Length - 1)
            {
                float dx = pPos.x - route[_waypointIndex].x;
                float dz = pPos.z - route[_waypointIndex].y;
                if (dx * dx + dz * dz < 4.5f * 4.5f)
                {
                    _waypointIndex++;
                    _rebuildTimer = 0f;
                }
                else
                {
                    break;
                }
            }

            // Rebuild ribbon path every 0.15s or after >0.6m movement
            _rebuildTimer -= Time.deltaTime;
            bool moved = (pPos - _lastBuildPlayerPos).sqrMagnitude > 0.36f;
            if (_rebuildTimer <= 0f || moved)
            {
                _rebuildTimer = 0.15f;
                _lastBuildPlayerPos = pPos;
                RebuildActivePointsAndMesh(route, pPos);
            }

            // Smooth scrolling chevron animation + color tint
            Color c = _isExtractionPhase ? ExtractionColor : InfiltrationColor;
            float scrollY = -Time.time * 1.15f;
            if (_ribbonMat != null)
            {
                if (_ribbonMat.HasProperty("_BaseColor")) _ribbonMat.SetColor("_BaseColor", c);
                if (_ribbonMat.HasProperty("_Color")) _ribbonMat.SetColor("_Color", c);
                _ribbonMat.mainTextureOffset = new Vector2(0f, scrollY);
                if (_ribbonMat.HasProperty("_BaseMap_ST"))
                    _ribbonMat.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, scrollY));
            }
            else if (_ribbonMr != null)
            {
                _mpb.SetColor("_BaseColor", c);
                _mpb.SetColor("_Color", c);
                _ribbonMr.SetPropertyBlock(_mpb);
            }

            // Pulse next waypoint ground beacon
            if (_beaconGo != null && _activePoints.Count >= 2)
            {
                Vector3 wp = _activePoints[1];
                _beaconGo.transform.position = new Vector3(wp.x, wp.y + 0.08f, wp.z);
                float pulse = 1.25f + Mathf.Sin(Time.time * 4.5f) * 0.28f;
                _beaconGo.transform.localScale = new Vector3(pulse, pulse, 1f);
                if (_beaconMat != null)
                {
                    Color bc = c;
                    bc.a = 0.55f + Mathf.Sin(Time.time * 4.5f) * 0.25f;
                    if (_beaconMat.HasProperty("_BaseColor")) _beaconMat.SetColor("_BaseColor", bc);
                    if (_beaconMat.HasProperty("_Color")) _beaconMat.SetColor("_Color", bc);
                }
            }
        }

        private Vector2[] GetActiveRouteArray()
        {
            if (_isExtractionPhase) return _isWestRoute ? WestExtraction : EastExtraction;
            return _isWestRoute ? WestInfiltration : EastInfiltration;
        }

        private void RebuildActivePointsAndMesh(Vector2[] route, Vector3 playerPos)
        {
            _activePoints.Clear();
            _activePoints.Add(SampleGround(playerPos));

            for (int i = _waypointIndex; i < route.Length; i++)
            {
                _activePoints.Add(SampleGround(new Vector3(route[i].x, playerPos.y, route[i].y)));
            }

            // Append final dynamic destination (Officer vantage line or ExtractionZone)
            if (!_isExtractionPhase && _officerTf != null)
            {
                Vector3 offPos = _officerTf.position;
                Vector3 last = _activePoints[_activePoints.Count - 1];
                if (Vector2.Distance(new Vector2(last.x, last.z), new Vector2(offPos.x, offPos.z)) > 5f)
                {
                    _activePoints.Add(SampleGround(offPos));
                }
            }
            else if (_isExtractionPhase && _extractionTf != null)
            {
                _activePoints.Add(SampleGround(_extractionTf.position));
            }

            // Subdivide segments every ~1.2m so ribbon hugs terrain smoothly
            _sampledPoints.Clear();
            for (int i = 0; i < _activePoints.Count - 1; i++)
            {
                Vector3 a = _activePoints[i];
                Vector3 b = _activePoints[i + 1];
                float dist = Vector3.Distance(a, b);
                int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 1.2f));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    Vector3 p = Vector3.Lerp(a, b, t);
                    _sampledPoints.Add(SampleGround(p));
                }
            }
            _sampledPoints.Add(_activePoints[_activePoints.Count - 1]);

            if (_sampledPoints.Count < 2)
            {
                _ribbonMesh.Clear();
                return;
            }

            _verts.Clear();
            _uvs.Clear();
            _tris.Clear();

            const float halfWidth = 0.425f;
            float accumLen = 0f;
            for (int i = 0; i < _sampledPoints.Count; i++)
            {
                Vector3 cur = _sampledPoints[i];
                if (i > 0) accumLen += Vector3.Distance(_sampledPoints[i - 1], cur);

                Vector3 dir;
                if (i == 0) dir = _sampledPoints[1] - cur;
                else if (i == _sampledPoints.Count - 1) dir = cur - _sampledPoints[i - 1];
                else dir = _sampledPoints[i + 1] - _sampledPoints[i - 1];
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) dir = Vector3.forward;
                dir.Normalize();

                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized * halfWidth;
                _verts.Add(cur - right);
                _verts.Add(cur + right);
                float vCoord = accumLen / 2.2f;
                _uvs.Add(new Vector2(0f, vCoord));
                _uvs.Add(new Vector2(1f, vCoord));

                if (i > 0)
                {
                    int b0 = (i - 1) * 2;
                    int b1 = b0 + 1;
                    int c0 = i * 2;
                    int c1 = c0 + 1;
                    _tris.Add(b0); _tris.Add(c0); _tris.Add(b1);
                    _tris.Add(b1); _tris.Add(c0); _tris.Add(c1);
                }
            }

            _ribbonMesh.Clear();
            _ribbonMesh.SetVertices(_verts);
            _ribbonMesh.SetUVs(0, _uvs);
            _ribbonMesh.SetTriangles(_tris, 0);
            _ribbonMesh.RecalculateBounds();
        }

        private static Vector3 SampleGround(Vector3 pos)
        {
            Terrain t = Terrain.activeTerrain;
            if (t != null)
            {
                float ty = t.transform.position.y + t.SampleHeight(pos);
                return new Vector3(pos.x, ty + 0.14f, pos.z);
            }
            int mask = ~((1 << 9) | (1 << 12));
            if (Physics.Raycast(pos + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 15f, mask, QueryTriggerInteraction.Ignore))
            {
                return new Vector3(pos.x, hit.point.y + 0.14f, pos.z);
            }
            return new Vector3(pos.x, pos.y + 0.14f, pos.z);
        }

        private static Texture2D CreateBeaconRingTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            float outer = size * 0.44f;
            float inner = size * 0.30f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float ring = Mathf.Clamp01(1f - Mathf.Abs(d - (outer + inner) * 0.5f) / ((outer - inner) * 0.55f));
                float dot = Mathf.Clamp01(1f - d / (size * 0.12f)) * 0.85f;
                float a = Mathf.Max(ring, dot);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }
    }
}
