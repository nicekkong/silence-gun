using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SilenceGun.Core;
using SilenceGun.Player;

namespace SilenceGun.UI
{
    /// <summary>
    /// Procedural circular heading-up tactical radar minimap showing:
    /// player heading & stance color, enemy dots + rotated vision cone wedges,
    /// tagged rings, expanding noise rings, and objective / extraction diamond.
    /// </summary>
    public class TacticalRadarUI : MonoBehaviour
    {
        [SerializeField] private float radarRangeMeters = 42f;
        [SerializeField] private float taggedRangeMeters = 68f;
        [SerializeField] private float radarPixelRadius = 82f;

        private RectTransform _root;
        private Image _playerArrow;
        private RectTransform _objDiamond;
        private Image _objDiamondImg;
        private SmartStealthLocomotion _player;
        private Transform _extractionTransform;

        private Sprite _dotSprite;
        private Sprite _ringSprite;
        private Sprite _coneSprite;
        private Sprite _arrowSprite;

        private readonly List<EnemyBlip> _blips = new List<EnemyBlip>(12);
        private readonly List<NoiseRing> _noiseRings = new List<NoiseRing>(8);
        private readonly List<Image> _routeDots = new List<Image>(10);
        private readonly List<Vector3> _routeCache = new List<Vector3>(16);

        private sealed class EnemyBlip
        {
            public IRadarEnemy Agent;
            public RectTransform Container;
            public Image Dot;
            public Image TagRing;
            public RectTransform ConePivot;
            public Image ConeImg;
        }

        private sealed class NoiseRing
        {
            public Vector3 WorldPos;
            public float MaxRadius;
            public float Age;
            public float Duration;
            public RectTransform Rt;
            public Image Img;
            public Color BaseColor;
        }

        private void Awake()
        {
            _root = GetComponent<RectTransform>();
            _dotSprite = CreateCircleSprite(32, filled: true);
            _ringSprite = CreateCircleSprite(64, filled: false);
            _coneSprite = CreateVisionConeSprite(96, 120f);
            _arrowSprite = CreateArrowSprite(32);

            var bg = GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = _dotSprite;
                bg.color = new Color(0.05f, 0.08f, 0.06f, 0.80f);
                bg.raycastTarget = false;
            }

            // Outer brass tactical ring
            var borderRt = MakeChild("RadarBorder", _root, new Vector2(184f, 184f));
            var borderImg = borderRt.gameObject.AddComponent<Image>();
            borderImg.sprite = _ringSprite;
            borderImg.color = new Color(0.76f, 0.72f, 0.48f, 0.68f);
            borderImg.raycastTarget = false;

            // Inner 20m range ring
            var innerRt = MakeChild("RadarInnerRing", _root, new Vector2(90f, 90f));
            var innerImg = innerRt.gameObject.AddComponent<Image>();
            innerImg.sprite = _ringSprite;
            innerImg.color = new Color(0.55f, 0.68f, 0.56f, 0.28f);
            innerImg.raycastTarget = false;

            // Objective / Extraction diamond
            _objDiamond = MakeChild("RadarObjective", _root, new Vector2(12f, 12f));
            _objDiamond.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _objDiamondImg = _objDiamond.gameObject.AddComponent<Image>();
            _objDiamondImg.color = new Color(1f, 0.28f, 0.22f, 0.95f);
            _objDiamondImg.raycastTarget = false;

            // Route breadcrumb dots (behind player arrow)
            for (int i = 0; i < 10; i++)
            {
                var dRt = MakeChild($"RouteDot_{i}", _root, new Vector2(6f, 6f));
                var dImg = dRt.gameObject.AddComponent<Image>();
                dImg.sprite = _dotSprite;
                dImg.color = new Color(0.98f, 0.82f, 0.24f, 0.82f);
                dImg.raycastTarget = false;
                dRt.gameObject.SetActive(false);
                _routeDots.Add(dImg);
            }

            // Center player heading arrow
            var pRt = MakeChild("RadarPlayer", _root, new Vector2(16f, 18f));
            _playerArrow = pRt.gameObject.AddComponent<Image>();
            _playerArrow.sprite = _arrowSprite;
            _playerArrow.color = new Color(0.98f, 0.90f, 0.42f, 0.98f);
            _playerArrow.raycastTarget = false;
        }

        private void OnEnable()
        {
            GameEvents.OnNoiseEmitted += HandleNoise;
        }

        private void OnDisable()
        {
            GameEvents.OnNoiseEmitted -= HandleNoise;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<SmartStealthLocomotion>();
            var extGo = GameObject.Find("ExtractionZone");
            if (extGo != null) _extractionTransform = extGo.transform;

            var monos = FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < monos.Length; i++)
            {
                if (monos[i] is IRadarEnemy enemy)
                {
                    CreateEnemyBlip(enemy, monos[i].name);
                }
            }
        }

        private void CreateEnemyBlip(IRadarEnemy agent, string objName)
        {
            var container = MakeChild("Blip_" + objName, _root, Vector2.zero);

            var conePivot = MakeChild("Cone", container, new Vector2(68f, 68f));
            var coneImg = conePivot.gameObject.AddComponent<Image>();
            coneImg.sprite = _coneSprite;
            coneImg.color = new Color(0.28f, 0.82f, 0.92f, 0.22f);
            coneImg.raycastTarget = false;

            var tagRt = MakeChild("TagRing", container, new Vector2(18f, 18f));
            var tagImg = tagRt.gameObject.AddComponent<Image>();
            tagImg.sprite = _ringSprite;
            tagImg.color = new Color(1f, 0.84f, 0.24f, 0.95f);
            tagImg.raycastTarget = false;
            tagRt.gameObject.SetActive(false);

            var dotRt = MakeChild("Dot", container, new Vector2(9f, 9f));
            var dotImg = dotRt.gameObject.AddComponent<Image>();
            dotImg.sprite = _dotSprite;
            dotImg.color = agent.IsCritical ? new Color(1f, 0.24f, 0.20f, 0.98f) : new Color(0.88f, 0.94f, 0.96f, 0.92f);
            dotImg.raycastTarget = false;

            // Keep player arrow above blips
            if (_playerArrow != null) _playerArrow.transform.SetAsLastSibling();

            _blips.Add(new EnemyBlip
            {
                Agent = agent,
                Container = container,
                Dot = dotImg,
                TagRing = tagImg,
                ConePivot = conePivot,
                ConeImg = coneImg
            });
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (_root == null) return;
            var rt = MakeChild("NoiseRing", _root, new Vector2(12f, 12f));
            rt.SetAsFirstSibling();
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _ringSprite;
            img.raycastTarget = false;

            Color c = noise.Type == NoiseType.Distraction
                ? new Color(0.98f, 0.88f, 0.30f, 0.85f)
                : noise.Type == NoiseType.Footstep
                    ? new Color(0.75f, 0.85f, 0.95f, 0.55f)
                    : new Color(1f, 0.32f, 0.22f, 0.88f);
            img.color = c;

            _noiseRings.Add(new NoiseRing
            {
                WorldPos = noise.Position,
                MaxRadius = Mathf.Clamp(noise.Radius, 4f, 38f),
                Age = 0f,
                Duration = noise.Type == NoiseType.Footstep ? 0.55f : 1.15f,
                Rt = rt,
                Img = img,
                BaseColor = c
            });
        }

        private void Update()
        {
            if (_player == null) _player = FindAnyObjectByType<SmartStealthLocomotion>();
            if (_player == null || Camera.main == null) return;

            Vector3 pPos = _player.transform.position;
            float camYaw = Camera.main.transform.eulerAngles.y;
            Quaternion invYaw = Quaternion.Euler(0f, -camYaw, 0f);

            // Player arrow color reflects stealth stance
            if (_playerArrow != null)
            {
                _playerArrow.color = _player.CurrentStance == PlayerStance.Prone
                    ? new Color(0.32f, 0.96f, 0.52f, 0.98f)
                    : _player.CurrentStance == PlayerStance.Crouching
                        ? new Color(0.98f, 0.88f, 0.34f, 0.98f)
                        : new Color(0.96f, 0.96f, 0.92f, 0.95f);
            }

            // Route breadcrumb dots matching active 3D TacticalRouteGuide
            TacticalRouteGuide guide = TacticalRouteGuide.Instance;
            if (guide != null && guide.IsRouteEnabled)
            {
                guide.GetRemainingWaypoints(_routeCache);
            }
            else
            {
                _routeCache.Clear();
            }

            Color routeCol = (guide != null && guide.IsExtractionPhase)
                ? new Color(0.24f, 0.96f, 0.48f, 0.88f)
                : new Color(0.98f, 0.82f, 0.24f, 0.86f);

            int dotUsed = 0;
            if (_routeCache.Count >= 2)
            {
                float pxScale = radarPixelRadius / radarRangeMeters;
                for (int s = 0; s < _routeCache.Count - 1 && dotUsed < _routeDots.Count; s++)
                {
                    Vector3 a = _routeCache[s];
                    Vector3 b = _routeCache[s + 1];
                    float segDist = Vector3.Distance(a, b);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(segDist / 5.5f));
                    for (int k = 1; k <= steps && dotUsed < _routeDots.Count; k++)
                    {
                        Vector3 wp = Vector3.Lerp(a, b, k / (float)steps);
                        Vector3 rel = wp - pPos; rel.y = 0f;
                        if (rel.magnitude > radarRangeMeters - 2f) continue;
                        Vector3 local = invYaw * rel;
                        Image dImg = _routeDots[dotUsed++];
                        dImg.rectTransform.anchoredPosition = new Vector2(local.x * pxScale, local.z * pxScale);
                        dImg.color = routeCol;
                        dImg.gameObject.SetActive(true);
                    }
                }
            }
            for (int i = dotUsed; i < _routeDots.Count; i++)
            {
                _routeDots[i].gameObject.SetActive(false);
            }

            // Enemies + Vision Cones
            Transform criticalTarget = null;
            for (int i = 0; i < _blips.Count; i++)
            {
                EnemyBlip b = _blips[i];
                if (b.Agent == null || b.Agent.RadarTransform == null || !b.Agent.IsAlive)
                {
                    b.Container.gameObject.SetActive(false);
                    continue;
                }
                Transform enemyTf = b.Agent.RadarTransform;
                if (b.Agent.IsCritical) criticalTarget = enemyTf;

                Vector3 rel = enemyTf.position - pPos;
                rel.y = 0f;
                float dist = rel.magnitude;
                float maxR = b.Agent.IsTagged || b.Agent.IsCritical ? taggedRangeMeters : radarRangeMeters;
                if (dist > maxR && !b.Agent.IsTagged)
                {
                    b.Container.gameObject.SetActive(false);
                    continue;
                }

                b.Container.gameObject.SetActive(true);
                Vector3 local = invYaw * rel;
                float pxScale = radarPixelRadius / radarRangeMeters;
                Vector2 uiPos = new Vector2(local.x * pxScale, local.z * pxScale);
                if (uiPos.magnitude > radarPixelRadius - 6f)
                    uiPos = uiPos.normalized * (radarPixelRadius - 6f);
                b.Container.anchoredPosition = uiPos;

                // Vision cone rotated relative to camera heading
                float relYaw = Mathf.DeltaAngle(camYaw, enemyTf.eulerAngles.y);
                b.ConePivot.localRotation = Quaternion.Euler(0f, 0f, -relYaw);
                float conePx = Mathf.Clamp(b.Agent.MidVisionDistance * pxScale * 1.45f, 34f, 108f);
                b.ConePivot.sizeDelta = new Vector2(conePx, conePx);

                Color cCol;
                Color dCol;
                switch (b.Agent.CurrentStage)
                {
                    case AlertStage.Alert:
                        cCol = new Color(1f, 0.22f, 0.18f, 0.36f);
                        dCol = new Color(1f, 0.22f, 0.18f, 1f);
                        break;
                    case AlertStage.Searching:
                        cCol = new Color(1f, 0.56f, 0.14f, 0.30f);
                        dCol = new Color(1f, 0.56f, 0.14f, 1f);
                        break;
                    case AlertStage.Suspicious:
                        cCol = new Color(0.98f, 0.88f, 0.20f, 0.26f);
                        dCol = new Color(0.98f, 0.88f, 0.20f, 1f);
                        break;
                    default:
                        cCol = new Color(0.32f, 0.84f, 0.94f, 0.20f);
                        dCol = b.Agent.IsCritical ? new Color(1f, 0.30f, 0.24f, 1f) : new Color(0.86f, 0.94f, 0.96f, 0.92f);
                        break;
                }
                b.ConeImg.color = cCol;
                b.Dot.color = dCol;
                b.TagRing.gameObject.SetActive(b.Agent.IsTagged);
            }

            // Objective / Extraction beacon pinned to edge
            if (_objDiamond != null)
            {
                bool extract = MissionStageManager.Instance != null && MissionStageManager.Instance.ExtractionUnlocked;
                Transform target = extract && _extractionTransform != null ? _extractionTransform : criticalTarget;
                if (target != null)
                {
                    _objDiamond.gameObject.SetActive(true);
                    Vector3 rel = target.position - pPos; rel.y = 0f;
                    Vector3 local = invYaw * rel;
                    Vector2 uiPos = new Vector2(local.x, local.z) * (radarPixelRadius / radarRangeMeters);
                    if (uiPos.magnitude > radarPixelRadius - 4f) uiPos = uiPos.normalized * (radarPixelRadius - 4f);
                    _objDiamond.anchoredPosition = uiPos;
                    _objDiamondImg.color = extract ? new Color(0.28f, 0.96f, 0.48f, 1f) : new Color(1f, 0.26f, 0.22f, 1f);
                }
                else
                {
                    _objDiamond.gameObject.SetActive(false);
                }
            }

            // Expanding noise rings
            float dt = Time.deltaTime;
            for (int i = _noiseRings.Count - 1; i >= 0; i--)
            {
                NoiseRing nr = _noiseRings[i];
                nr.Age += dt;
                if (nr.Age >= nr.Duration)
                {
                    Destroy(nr.Rt.gameObject);
                    _noiseRings.RemoveAt(i);
                    continue;
                }
                float u = nr.Age / nr.Duration;
                Vector3 rel = nr.WorldPos - pPos; rel.y = 0f;
                Vector3 local = invYaw * rel;
                nr.Rt.anchoredPosition = new Vector2(local.x, local.z) * (radarPixelRadius / radarRangeMeters);
                float dia = Mathf.Lerp(8f, nr.MaxRadius * (radarPixelRadius / radarRangeMeters) * 2f, u);
                nr.Rt.sizeDelta = new Vector2(dia, dia);
                Color col = nr.BaseColor;
                col.a = (1f - u) * nr.BaseColor.a;
                nr.Img.color = col;
            }
        }

        private static RectTransform MakeChild(string name, Transform parent, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        private static Sprite CreateCircleSprite(int size, bool filled)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f - 1.5f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a;
                if (filled) a = Mathf.Clamp01(r - d + 1f);
                else a = Mathf.Clamp01(1f - Mathf.Abs(d - r) / 1.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateVisionConeSprite(int size, float totalAngleDeg)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float maxR = size * 0.48f;
            float halfAngle = totalAngleDeg * 0.5f;
            Vector2 c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 v = new Vector2(x + 0.5f, y + 0.5f) - c;
                float d = v.magnitude;
                if (d < 1f || d > maxR)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }
                float ang = Vector2.Angle(Vector2.up, v);
                if (ang <= halfAngle)
                {
                    float edge = Mathf.Clamp01((halfAngle - ang) / 6f);
                    float falloff = Mathf.Clamp01(1f - d / maxR);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, edge * Mathf.Lerp(0.18f, 0.85f, falloff)));
                }
                else tex.SetPixel(x, y, Color.clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateArrowSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size - 0.5f;
                float ny = (y + 0.5f) / size;
                float halfW = Mathf.Lerp(0.42f, 0.0f, Mathf.Clamp01(ny));
                bool inside = ny > 0.14f && Mathf.Abs(nx) < halfW;
                if (ny < 0.28f && Mathf.Abs(nx) < 0.14f) inside = false;
                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
