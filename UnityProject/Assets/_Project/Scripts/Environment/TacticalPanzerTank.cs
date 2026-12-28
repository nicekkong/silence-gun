using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class TacticalPanzerTank : MonoBehaviour, IRadarEnemy
    {
        [Header("Patrol")]
        [SerializeField] private string vehicleName = "4호 전차";
        [SerializeField] private Transform[] patrolWaypoints;
        [SerializeField] private float patrolSpeed = 2.2f;
        [SerializeField] private float turnSpeed = 1.6f;

        [Header("Turret & Crew")]
        [SerializeField] private Transform turretTransform;
        [SerializeField] private Transform commanderHatchPivot;
        [SerializeField] private GameObject tankCommander;
        [SerializeField] private Transform engineSmokeAnchor;
        [SerializeField] private Renderer[] hullRenderers;
        [SerializeField] private Material scorchedMaterial;
        [SerializeField] private LayerMask enemyLayerMask;

        private int _wpIndex;
        private float _scanPhase;
        private float _fireTimer = 3.0f;
        private bool _driverDead;
        private bool _turretDisabled;
        private bool _burning;
        private bool _destroyed;
        private bool _subReported;
        private bool _briefingPaused = true;
        private AlertStage _globalAlertStage = AlertStage.Patrol;
        private IStealthVisibilityProvider _player;
        private readonly Collider[] _blastHits = new Collider[24];

        public Transform RadarTransform => transform;
        public bool IsAlive => !_destroyed;
        public bool IsCritical => false;
        public bool IsTagged => true;
        public AlertStage CurrentStage => _destroyed ? AlertStage.Patrol : (_driverDead ? AlertStage.Searching : AlertStage.Patrol);
        public float MidVisionDistance => 24f;
        public float VisionHalfAngleDeg => 50f;

        public void Configure(
            Transform[] waypoints,
            Transform turret,
            Transform hatchPivot,
            GameObject commander,
            Transform smokeAnchor,
            Renderer[] renderers,
            Material scorchMat,
            LayerMask enemyMask)
        {
            patrolWaypoints = waypoints;
            turretTransform = turret;
            commanderHatchPivot = hatchPivot;
            tankCommander = commander;
            engineSmokeAnchor = smokeAnchor;
            hullRenderers = renderers;
            scorchedMaterial = scorchMat;
            enemyLayerMask = enemyMask;
        }

        private void OnEnable()
        {
            GameEvents.OnBriefingStateChanged += HandleBriefingChanged;
            GameEvents.OnGlobalAlertStageChanged += HandleGlobalAlertChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnBriefingStateChanged -= HandleBriefingChanged;
            GameEvents.OnGlobalAlertStageChanged -= HandleGlobalAlertChanged;
        }

        private void HandleGlobalAlertChanged(AlertStage stage) => _globalAlertStage = stage;

        private void Start()
        {
            _briefingPaused = MissionStageManager.Instance != null && MissionStageManager.Instance.State == MissionState.Briefing;
            if (tankCommander != null) tankCommander.SetActive(false);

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

            // Hull movement stops permanently once driver is eliminated
            if (!_driverDead && patrolWaypoints != null && patrolWaypoints.Length > 0)
            {
                Vector3 target = patrolWaypoints[_wpIndex].position;
                target.y = transform.position.y;
                Vector3 toTarget = target - transform.position;
                float dist = toTarget.magnitude;
                if (dist < 0.8f)
                {
                    _wpIndex = (_wpIndex + 1) % patrolWaypoints.Length;
                }
                else
                {
                    Vector3 dir = toTarget / dist;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir, Vector3.up), Time.deltaTime * turnSpeed);
                    transform.position += transform.forward * Mathf.Min(patrolSpeed * Time.deltaTime, dist);
                }
            }

            // Turret scan & suppressive fire if alert
            if (!_turretDisabled && turretTransform != null)
            {
                _scanPhase += Time.deltaTime * 0.42f;
                float yaw = Mathf.Sin(_scanPhase) * 32f;
                turretTransform.localRotation = Quaternion.Euler(0f, yaw, 0f);

                if (_globalAlertStage == AlertStage.Alert && _player != null && _player.IsAlive)
                {
                    _fireTimer -= Time.deltaTime;
                    if (_fireTimer <= 0f)
                    {
                        _fireTimer = 3.2f;
                        Vector3 toP = _player.EyePosition - turretTransform.position;
                        if (toP.magnitude < 48f && Vector3.Dot(turretTransform.forward, toP.normalized) > 0.45f)
                        {
                            GameEvents.RaisePlaySfx("enemy_shot", true);
                            ImpactVfxSpawner.Instance.SpawnMuzzleSmoke(turretTransform.position + turretTransform.forward * 2.2f + Vector3.up * 0.25f, turretTransform.forward);
                            _player.TakeEnemyFire(16f);
                        }
                    }
                }
            }
        }

        public void OnWeakPointDestroyed(VehicleWeakPoint part, DamageInfo info)
        {
            if (_destroyed) return;
            ReportSubObjectiveOnce();

            if (part.PartType == VehiclePartType.DriverViewport)
            {
                _driverDead = true;
                GameEvents.RaiseVehicleStateChanged(vehicleName, "조종수 관통 · 기동 정지");
                GameEvents.RaiseHitFeedback("조종수 관통! 전차 기동 정지 — 전차장 해치 개방!");
                StartCoroutine(OpenCommanderHatchRoutine());
            }
            else if (part.PartType == VehiclePartType.CommanderHatch)
            {
                _turretDisabled = true;
                GameEvents.RaiseVehicleStateChanged(vehicleName, "전차장 해치 무력화");
                GameEvents.RaiseHitFeedback("전차장 해치 무력화 — 포탑 경계 차단!");
            }
            else if (part.PartType == VehiclePartType.ExternalFuelTank)
            {
                if (!_burning)
                {
                    _burning = true;
                    Transform smokePt = engineSmokeAnchor != null ? engineSmokeAnchor : transform;
                    ImpactVfxSpawner.Instance.SpawnPersistentFireSmoke(smokePt, 8f, withFlame: true);
                    GameEvents.RaisePlaySfx("vehicle_stall", true);
                    GameEvents.RaiseHitFeedback("전차 후면 연료통 피격 — 엔진 화재! 탄약고 유폭 임박!");
                    StartCoroutine(DelayedAmmoRackExplosion(2.0f));
                }
            }
        }

        private IEnumerator OpenCommanderHatchRoutine()
        {
            Quaternion start = commanderHatchPivot != null ? commanderHatchPivot.localRotation : Quaternion.identity;
            Quaternion end = Quaternion.Euler(-75f, 0f, 0f);
            float t = 0f;
            while (t < 0.65f && !_destroyed)
            {
                t += Time.deltaTime;
                if (commanderHatchPivot != null) commanderHatchPivot.localRotation = Quaternion.Slerp(start, end, Mathf.Clamp01(t / 0.65f));
                yield return null;
            }
            if (!_destroyed && tankCommander != null && turretTransform != null)
            {
                tankCommander.transform.SetParent(turretTransform, true);
                tankCommander.transform.localPosition = new Vector3(0.0f, 0.35f, -0.18f);
                tankCommander.transform.localRotation = Quaternion.identity;
                tankCommander.SetActive(true);
            }
        }

        private IEnumerator DelayedAmmoRackExplosion(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_destroyed) yield break;
            _destroyed = true;
            _driverDead = true;
            _turretDisabled = true;

            Vector3 center = transform.position + Vector3.up * 1.4f;
            ImpactVfxSpawner.Instance.SpawnBigExplosion(center, 1.85f, leaveScorch: true);
            ImpactVfxSpawner.Instance.SpawnPersistentFireSmoke(transform, 28f, withFlame: true);
            GameEvents.RaisePlaySfx("explosion_big", true);
            GameEvents.RaiseNoiseEmitted(new NoiseEvent { Position = center, Radius = 58f, Type = NoiseType.Explosion });

            if (hullRenderers != null && scorchedMaterial != null)
            {
                for (int i = 0; i < hullRenderers.Length; i++)
                {
                    if (hullRenderers[i] != null) hullRenderers[i].sharedMaterial = scorchedMaterial;
                }
            }
            if (turretTransform != null) turretTransform.localRotation *= Quaternion.Euler(-8f, 14f, 6f);

            int killed = 0;
            if (tankCommander != null && tankCommander.activeSelf)
            {
                IDamageable cmdDmg = tankCommander.GetComponent<IDamageable>();
                if (cmdDmg != null && cmdDmg.IsAlive)
                {
                    var cr = cmdDmg.ApplyDamage(new DamageInfo
                    {
                        Amount = 320f,
                        Penetration = 2f,
                        ImpactImpulse = 28f,
                        HitPoint = tankCommander.transform.position + Vector3.up * 1.1f,
                        HitNormal = Vector3.up,
                        HitDirection = Vector3.up,
                        Zone = HitZone.Torso,
                        Cause = KillCause.Accident,
                        DistanceMeters = 1f
                    });
                    if (cr.Killed) killed++;
                }
            }

            int count = Physics.OverlapSphereNonAlloc(center, 10.0f, _blastHits, enemyLayerMask, QueryTriggerInteraction.Ignore);
            var hitSet = new HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                IDamageable d = _blastHits[i].GetComponentInParent<IDamageable>();
                if (d == null || !d.IsAlive || hitSet.Contains(d) || d is VehicleWeakPoint) continue;
                hitSet.Add(d);
                var r = d.ApplyDamage(new DamageInfo
                {
                    Amount = 300f,
                    Penetration = 2f,
                    ImpactImpulse = 30f,
                    HitPoint = _blastHits[i].transform.position,
                    HitNormal = Vector3.up,
                    HitDirection = (_blastHits[i].transform.position - center + Vector3.up * 0.4f).normalized,
                    Zone = HitZone.Torso,
                    Cause = KillCause.Accident,
                    DistanceMeters = Vector3.Distance(center, _blastHits[i].transform.position)
                });
                if (r.Killed) killed++;
            }

            GameEvents.RaiseVehicleStateChanged(vehicleName, "탄약고 유폭 · 완전 무력화");
            GameEvents.RaiseSabotageTriggered("4호 전차 연료통", false);
            GameEvents.RaiseHitFeedback(killed > 0 ? $"전차 탄약고 대폭발! {killed}명 일괄 제압!" : "4호 전차 탄약고 대폭발! 완전 무력화!");
        }

        private void ReportSubObjectiveOnce()
        {
            if (_subReported) return;
            _subReported = true;
            MissionStageManager.Instance?.NotifySubObjectiveProgress("Vehicle");
        }
    }
}
