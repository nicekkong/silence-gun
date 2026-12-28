using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class TacticalReconVehicle : MonoBehaviour, IRadarEnemy
    {
        [Header("Patrol")]
        [SerializeField] private string vehicleName = "정찰차";
        [SerializeField] private Transform[] patrolWaypoints;
        [SerializeField] private float patrolSpeed = 5.2f;
        [SerializeField] private float turnSpeed = 4.2f;
        [SerializeField] private float waypointWaitSeconds = 1.4f;

        [Header("Components")]
        [SerializeField] private Transform hullVisual;
        [SerializeField] private Transform[] wheels;
        [SerializeField] private Transform engineSmokeAnchor;
        [SerializeField] private Renderer[] hullRenderers;
        [SerializeField] private Material scorchedMaterial;
        [SerializeField] private GameObject[] escortCrew;
        [SerializeField] private LayerMask enemyLayerMask;

        private int _wpIndex;
        private float _waitTimer;
        private float _currentSpeed;
        private float _dustTimer;
        private float _visionTimer;
        private bool _immobilized;
        private bool _destroyed;
        private bool _crewDismounted;
        private bool _subReported;
        private bool _briefingPaused = true;
        private IStealthVisibilityProvider _player;
        private readonly Collider[] _blastHits = new Collider[24];

        public Transform RadarTransform => transform;
        public bool IsAlive => !_destroyed;
        public bool IsCritical => false;
        public bool IsTagged => true;
        public AlertStage CurrentStage => _destroyed ? AlertStage.Patrol : (_immobilized ? AlertStage.Searching : AlertStage.Patrol);
        public float MidVisionDistance => 18f;
        public float VisionHalfAngleDeg => 45f;

        public void Configure(
            Transform[] waypoints,
            Transform hull,
            Transform[] wheelTransforms,
            Transform smokeAnchor,
            Renderer[] renderers,
            Material scorchMat,
            GameObject[] crew,
            LayerMask enemyMask)
        {
            patrolWaypoints = waypoints;
            hullVisual = hull;
            wheels = wheelTransforms;
            engineSmokeAnchor = smokeAnchor;
            hullRenderers = renderers;
            scorchedMaterial = scorchMat;
            escortCrew = crew;
            enemyLayerMask = enemyMask;
        }

        private void OnEnable()
        {
            GameEvents.OnBriefingStateChanged += HandleBriefingChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnBriefingStateChanged -= HandleBriefingChanged;
        }

        private void Start()
        {
            _currentSpeed = patrolSpeed;
            _briefingPaused = MissionStageManager.Instance != null && MissionStageManager.Instance.State == MissionState.Briefing;
            if (escortCrew != null)
            {
                for (int i = 0; i < escortCrew.Length; i++)
                {
                    if (escortCrew[i] != null) escortCrew[i].SetActive(false);
                }
            }
            var monos = FindObjectsByType<MonoBehaviour>();
            for (int i = 0; i < monos.Length; i++)
            {
                if (monos[i] is IStealthVisibilityProvider p) { _player = p; break; }
            }
        }

        private void HandleBriefingChanged(bool active) => _briefingPaused = active;

        private void Update()
        {
            if (_briefingPaused || _destroyed) return;
            if (MissionStageManager.Instance != null && MissionStageManager.Instance.State != MissionState.InProgress) return;
            if (_immobilized) return;
            if (patrolWaypoints == null || patrolWaypoints.Length == 0) return;

            if (_waitTimer > 0f)
            {
                _waitTimer -= Time.deltaTime;
                return;
            }

            Vector3 target = patrolWaypoints[_wpIndex].position;
            target.y = transform.position.y;
            Vector3 toTarget = target - transform.position;
            float dist = toTarget.magnitude;

            if (dist < 0.7f)
            {
                _wpIndex = (_wpIndex + 1) % patrolWaypoints.Length;
                _waitTimer = waypointWaitSeconds;
                return;
            }

            Vector3 dir = toTarget / dist;
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);

            float moveStep = _currentSpeed * Time.deltaTime;
            transform.position += transform.forward * Mathf.Min(moveStep, dist);

            if (wheels != null)
            {
                float spinDeg = (moveStep / 0.42f) * Mathf.Rad2Deg;
                for (int i = 0; i < wheels.Length; i++)
                {
                    if (wheels[i] != null) wheels[i].Rotate(Vector3.right, spinDeg, Space.Self);
                }
            }

            _dustTimer -= Time.deltaTime;
            if (_dustTimer <= 0f)
            {
                _dustTimer = 0.28f;
                ImpactVfxSpawner.Instance.SpawnFootstepDust(transform.position - transform.forward * 1.4f, SurfaceMaterialType.Dirt);
            }

            // Simple close-range detection while patrolling
            _visionTimer -= Time.deltaTime;
            if (_visionTimer <= 0f && _player != null && _player.IsAlive)
            {
                _visionTimer = 0.35f;
                Vector3 toP = _player.RootTransform.position - transform.position;
                float pDist = toP.magnitude;
                if (pDist < 15f * _player.VisibilityMultiplier && Vector3.Dot(transform.forward, toP.normalized) > 0.35f)
                {
                    GameEvents.RaiseStealthThreatDetected(transform.position, 0.75f);
                }
            }
        }

        public void OnWeakPointDestroyed(VehicleWeakPoint part, DamageInfo info)
        {
            if (_destroyed) return;
            ReportSubObjectiveOnce();

            if (part.PartType == VehiclePartType.Tire)
            {
                Transform visual = part.PartVisualRoot;
                if (visual != null)
                {
                    visual.localScale = new Vector3(visual.localScale.x, visual.localScale.y * 0.42f, visual.localScale.z * 0.78f);
                }

                if (!_immobilized)
                {
                    _immobilized = true;
                    float tiltDir = transform.InverseTransformPoint(part.transform.position).x >= 0f ? -7.5f : 7.5f;
                    StartCoroutine(SkidToStopRoutine(0.85f, tiltDir));
                    GameEvents.RaiseVehicleStateChanged(vehicleName, "타이어 파열 · 기동 불능");
                    GameEvents.RaiseHitFeedback("정찰차 타이어 파열 — 기동 불능! 탑승병 하차!");
                }
                else
                {
                    GameEvents.RaiseHitFeedback("정찰차 추가 타이어 파열!");
                }
                DismountCrew(transform.position);
            }
            else if (part.PartType == VehiclePartType.EngineGrille)
            {
                if (!_immobilized)
                {
                    _immobilized = true;
                    GameEvents.RaisePlaySfx("vehicle_stall", true);
                    StartCoroutine(SkidToStopRoutine(1.30f, 0f));
                    ImpactVfxSpawner.Instance.SpawnPersistentFireSmoke(engineSmokeAnchor != null ? engineSmokeAnchor : transform, 18f, withFlame: false);
                    GameEvents.RaiseVehicleStateChanged(vehicleName, "엔진 과열 · 정지");
                    GameEvents.RaiseHitFeedback("정찰차 엔진 정지! 흰 연기 발생 · 탑승병 하차!");
                    DismountCrew(transform.position);
                }
            }
            else if (part.PartType == VehiclePartType.ExternalFuelTank)
            {
                ExplodeVehicle();
            }
        }

        private IEnumerator SkidToStopRoutine(float duration, float rollTiltDeg)
        {
            float startSpeed = _currentSpeed;
            Quaternion startHull = hullVisual != null ? hullVisual.localRotation : Quaternion.identity;
            Quaternion targetHull = Quaternion.Euler(0f, 0f, rollTiltDeg);
            float t = 0f;
            while (t < duration && !_destroyed)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                _currentSpeed = Mathf.Lerp(startSpeed, 0f, u);
                transform.position += transform.forward * (_currentSpeed * Time.deltaTime);
                if (hullVisual != null) hullVisual.localRotation = Quaternion.Slerp(startHull, targetHull, u);
                if (u < 0.7f && Random.value < 0.35f)
                {
                    ImpactVfxSpawner.Instance.SpawnDust(transform.position - transform.forward * 1.1f, Vector3.up);
                }
                yield return null;
            }
            _currentSpeed = 0f;
        }

        private void DismountCrew(Vector3 origin)
        {
            if (_crewDismounted || _destroyed || escortCrew == null) return;
            _crewDismounted = true;
            for (int i = 0; i < escortCrew.Length; i++)
            {
                GameObject member = escortCrew[i];
                if (member == null) continue;
                float side = (i % 2 == 0) ? -2.2f : 2.2f;
                Vector3 spawnPos = origin + transform.right * side - transform.forward * (i * 0.6f);
                spawnPos.y = origin.y;
                member.transform.SetPositionAndRotation(spawnPos, Quaternion.LookRotation(transform.forward));
                member.SetActive(true);
                member.GetComponent<ICrewAlertable>()?.NotifySquadAlert(origin);
            }
        }

        private void ExplodeVehicle()
        {
            _destroyed = true;
            _immobilized = true;
            _currentSpeed = 0f;

            Vector3 center = transform.position + Vector3.up * 0.9f;
            ImpactVfxSpawner.Instance.SpawnBigExplosion(center, 1.45f, leaveScorch: true);
            ImpactVfxSpawner.Instance.SpawnPersistentFireSmoke(transform, 22f, withFlame: true);
            GameEvents.RaisePlaySfx("explosion_big", true);
            GameEvents.RaiseNoiseEmitted(new NoiseEvent { Position = center, Radius = 52f, Type = NoiseType.Explosion });

            if (hullRenderers != null && scorchedMaterial != null)
            {
                for (int i = 0; i < hullRenderers.Length; i++)
                {
                    if (hullRenderers[i] != null) hullRenderers[i].sharedMaterial = scorchedMaterial;
                }
            }
            if (hullVisual != null) hullVisual.localRotation = Quaternion.Euler(3.5f, 0f, 8f);

            int killed = 0;
            // Eliminate any un-dismounted crew cleanly
            if (!_crewDismounted && escortCrew != null)
            {
                _crewDismounted = true;
                for (int i = 0; i < escortCrew.Length; i++)
                {
                    if (escortCrew[i] == null) continue;
                    escortCrew[i].transform.position = transform.position + transform.right * (i == 0 ? -1.8f : 1.8f);
                    escortCrew[i].SetActive(true);
                    IDamageable dmg = escortCrew[i].GetComponent<IDamageable>();
                    if (dmg == null) continue;
                    var r = dmg.ApplyDamage(new DamageInfo
                    {
                        Amount = 300f,
                        Penetration = 2f,
                        ImpactImpulse = 26f,
                        HitPoint = escortCrew[i].transform.position + Vector3.up * 1.1f,
                        HitNormal = Vector3.up,
                        HitDirection = (escortCrew[i].transform.position - center + Vector3.up * 0.4f).normalized,
                        Zone = HitZone.Torso,
                        Cause = KillCause.Accident,
                        DistanceMeters = 2.5f
                    });
                    if (r.Killed) killed++;
                }
            }

            // Blast nearby infantry in 8.5m radius
            int count = Physics.OverlapSphereNonAlloc(center, 8.5f, _blastHits, enemyLayerMask, QueryTriggerInteraction.Ignore);
            var hitSet = new HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                IDamageable d = _blastHits[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.IsAlive || hitSet.Contains(d)) continue;
                if (d is VehicleWeakPoint) continue;
                hitSet.Add(d);
                var r = d.ApplyDamage(new DamageInfo
                {
                    Amount = 280f,
                    Penetration = 2f,
                    ImpactImpulse = 28f,
                    HitPoint = _blastHits[i].transform.position,
                    HitNormal = Vector3.up,
                    HitDirection = (_blastHits[i].transform.position - center + Vector3.up * 0.35f).normalized,
                    Zone = HitZone.Torso,
                    Cause = KillCause.Accident,
                    DistanceMeters = Vector3.Distance(center, _blastHits[i].transform.position)
                });
                if (r.Killed) killed++;
            }

            GameEvents.RaiseVehicleStateChanged(vehicleName, "연료통 대폭발 · 완파");
            GameEvents.RaiseSabotageTriggered("정찰차 연료통", false);
            GameEvents.RaiseHitFeedback(killed > 0 ? $"정찰차 연료통 완파! {killed}명 일괄 제압!" : "정찰차 연료통 대폭발! 완파!");
        }

        private void ReportSubObjectiveOnce()
        {
            if (_subReported) return;
            _subReported = true;
            MissionStageManager.Instance?.NotifySubObjectiveProgress("Vehicle");
        }
    }
}
