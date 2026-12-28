using System.Collections;
using UnityEngine;
using SilenceGun.Cinematics;
using SilenceGun.Core;

namespace SilenceGun.Weapons
{
    public class WeaponController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TacticalCameraController cameraController;
        [SerializeField] private OpticalScopeController scopeController;
        [SerializeField] private BallisticsSimulator ballistics;
        [SerializeField] private BulletCamDirector bulletCamDirector;
        [SerializeField] private Transform muzzleTransform;

        [Header("Loadout")]
        [SerializeField] private WeaponDefinitionSO[] loadout;
        [SerializeField] private WeaponPartSO[] defaultParts;
        [SerializeField] private LayerMask projectileHitMask = ~0;
        [SerializeField] private float bulletCamMinHeadshotDistance = 45f;

        [Header("Reload Tuning")]
        [SerializeField] private float tacticalReloadDuration = 1.75f;
        [SerializeField] private float emptyReloadDuration = 2.35f;

        private int _currentWeaponIndex;
        private ComputedWeaponStats _currentStats;
        private int[] _magAmmo;
        private int[] _reserveAmmo;
        private bool _isCyclingBolt;
        private bool _isReloading;
        private Coroutine _boltRoutine;
        private Coroutine _reloadRoutine;
        private ICharacterAnimator _charAnim;

        public ComputedWeaponStats CurrentStats => _currentStats;
        public int CurrentAmmo => (_magAmmo != null && _currentWeaponIndex < _magAmmo.Length) ? _magAmmo[_currentWeaponIndex] : 0;
        public int CurrentReserve => (_reserveAmmo != null && _currentWeaponIndex < _reserveAmmo.Length) ? _reserveAmmo[_currentWeaponIndex] : 0;
        public bool IsCyclingBolt => _isCyclingBolt;
        public bool IsReloading => _isReloading;

        public void Configure(
            TacticalCameraController cam,
            OpticalScopeController scope,
            BallisticsSimulator sim,
            BulletCamDirector director,
            Transform muzzle,
            WeaponDefinitionSO[] weapons,
            WeaponPartSO[] parts,
            LayerMask hitMask)
        {
            cameraController = cam;
            scopeController = scope;
            ballistics = sim;
            bulletCamDirector = director;
            muzzleTransform = muzzle;
            loadout = weapons;
            defaultParts = parts;
            projectileHitMask = hitMask;
        }

        private void Start()
        {
            _charAnim = GetComponent<ICharacterAnimator>() ?? GetComponentInChildren<ICharacterAnimator>();
            InitializeAmmoPools();
            EquipWeapon(0);
        }

        private void InitializeAmmoPools()
        {
            if (loadout == null || loadout.Length == 0) return;
            _magAmmo = new int[loadout.Length];
            _reserveAmmo = new int[loadout.Length];
            for (int i = 0; i < loadout.Length; i++)
            {
                if (loadout[i] == null) continue;
                ComputedWeaponStats st = loadout[i].ComputeStats(defaultParts);
                _magAmmo[i] = st.MagazineSize;
                _reserveAmmo[i] = st.MagazineSize * 4;
            }
        }

        public void EquipWeapon(int index)
        {
            if (loadout == null || loadout.Length == 0) return;
            if (_magAmmo == null || _magAmmo.Length != loadout.Length) InitializeAmmoPools();

            if (_reloadRoutine != null) { StopCoroutine(_reloadRoutine); _reloadRoutine = null; }
            _isReloading = false;
            _isCyclingBolt = false;

            _currentWeaponIndex = ((index % loadout.Length) + loadout.Length) % loadout.Length;
            WeaponDefinitionSO def = loadout[_currentWeaponIndex];
            if (def == null) return;

            _currentStats = def.ComputeStats(defaultParts);
            scopeController?.ApplyWeaponStats(_currentStats);
            BroadcastAmmo(0f);
        }

        public void SwitchNextWeapon()
        {
            if (loadout == null || loadout.Length < 2) return;
            EquipWeapon(_currentWeaponIndex + 1);
            GameEvents.RaiseHitFeedback($"무기 전환: {_currentStats.WeaponName} (탄창 {CurrentAmmo}/{_currentStats.MagazineSize} · 예비 {CurrentReserve})");
        }

        public int RefillReserveAmmo(int roundsPerWeapon)
        {
            if (_reserveAmmo == null || loadout == null) return 0;
            for (int i = 0; i < _reserveAmmo.Length; i++)
            {
                _reserveAmmo[i] += Mathf.Max(0, roundsPerWeapon);
            }
            BroadcastAmmo(0f);
            return roundsPerWeapon;
        }

        public void TryFire()
        {
            if (_isReloading || _isCyclingBolt || cameraController == null || ballistics == null) return;
            if (cameraController.CurrentMode == CameraMode.Briefing) return;
            if (bulletCamDirector != null && bulletCamDirector.IsPlaying) return;
            if (_magAmmo == null || _magAmmo.Length == 0) InitializeAmmoPools();

            if (_magAmmo[_currentWeaponIndex] <= 0)
            {
                GameEvents.RaisePlaySfx("dry_fire", true);
                TryReload();
                return;
            }

            _magAmmo[_currentWeaponIndex]--;
            Vector3 origin = cameraController.MainCamera != null
                ? cameraController.MainCamera.transform.position
                : transform.position + Vector3.up * 1.5f;
            Vector3 dir = cameraController.MainCamera != null
                ? cameraController.MainCamera.transform.forward
                : transform.forward;

            // Emit gunshot noise (masked silently when bomber flies overhead!)
            bool masked = SoundMaskingState.IsActive;
            GameEvents.RaisePlaySfx(_currentStats.MuzzleVelocity > 400f ? "shot_heavy" : "shot_quiet", true);
            GameEvents.RaiseNoiseEmitted(new NoiseEvent
            {
                Position = transform.position,
                Radius = masked ? 4.5f : _currentStats.NoiseRadius,
                Type = NoiseType.Gunshot
            });
            if (masked)
            {
                GameEvents.RaiseHitFeedback("폭격기 굉음 마스킹! 무소음 사격 성공!");
            }

            if (_charAnim is HumanoidRifleAnimator hum) hum.TriggerFire();

            PredictedTrajectory predicted = ballistics.PredictTrajectory(origin, dir, _currentStats, projectileHitMask);
            bool shouldPlayBulletCam = ShouldTriggerBulletCam(predicted);
            if (shouldPlayBulletCam && bulletCamDirector != null)
            {
                PlatformServices.Haptics?.TriggerHeavy();
                CameraMode returnMode = scopeController != null && scopeController.IsScoped
                    ? CameraMode.OpticalScope
                    : CameraMode.TPSExplore;

                string callout = BuildCallout(predicted);
                ComputedWeaponStats shotStats = _currentStats;

                bulletCamDirector.PlayBulletCam(
                    predicted,
                    returnMode,
                    callout,
                    onImpact: () =>
                    {
                        BallisticsSimulator.ApplyImpactToCollider(
                            predicted.HitCollider,
                            predicted.HitPoint,
                            predicted.HitNormal,
                            predicted.ImpactDirection,
                            predicted.DistanceMeters,
                            shotStats);
                    },
                    onComplete: StartBoltCycleOrReload);
            }
            else
            {
                PlatformServices.Haptics?.TriggerLight();
                Vector3 visualOrigin = scopeController != null && scopeController.IsScoped
                    ? origin + dir * 0.6f
                    : (muzzleTransform != null ? muzzleTransform.position : origin + dir * 0.6f);

                ballistics.SpawnRealTimeBullet(origin, dir, _currentStats, projectileHitMask);
                if (scopeController != null && !scopeController.IsScoped)
                {
                    ImpactVfxSpawner.Instance.SpawnMuzzleSmoke(visualOrigin, dir);
                }

                cameraController.AddRecoilKick(0.48f, Random.Range(-0.18f, 0.18f));
                StartBoltCycleOrReload();
            }

            BroadcastAmmo(0f);
        }

        public void Reload() => TryReload();

        public void TryReload()
        {
            if (_isReloading || _isCyclingBolt) return;
            if (_magAmmo == null || _magAmmo.Length == 0) InitializeAmmoPools();

            int mag = _magAmmo[_currentWeaponIndex];
            int res = _reserveAmmo[_currentWeaponIndex];
            if (mag >= _currentStats.MagazineSize)
            {
                GameEvents.RaiseHitFeedback("탄창이 가득 차 있습니다.");
                return;
            }
            if (res <= 0)
            {
                GameEvents.RaisePlaySfx("dry_fire", true);
                GameEvents.RaiseHitFeedback("예비 탄약 없음! 탄약 상자에서 보급하세요.");
                return;
            }

            bool isEmpty = mag == 0;
            float duration = isEmpty ? emptyReloadDuration : tacticalReloadDuration;
            if (_reloadRoutine != null) StopCoroutine(_reloadRoutine);
            _reloadRoutine = StartCoroutine(ReloadRoutine(duration, isEmpty));
        }

        private IEnumerator ReloadRoutine(float duration, bool isEmpty)
        {
            _isReloading = true;
            // Preserve current Optical Scope mode and posture (Standing / Crouching / Prone) while reloading!
            if (_charAnim is HumanoidRifleAnimator humReload) humReload.TriggerReload();
            GameEvents.RaisePlaySfx("reload_mag", true);
            GameEvents.RaiseHitFeedback(isEmpty ? "탄창 소진 — 재장전 중..." : "전술 재장전 중...");

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                BroadcastAmmo(Mathf.Clamp01(t / Mathf.Max(0.1f, duration)));
                yield return null;
            }

            int needed = _currentStats.MagazineSize - _magAmmo[_currentWeaponIndex];
            int taken = Mathf.Min(needed, _reserveAmmo[_currentWeaponIndex]);
            _magAmmo[_currentWeaponIndex] += taken;
            _reserveAmmo[_currentWeaponIndex] -= taken;

            _isReloading = false;
            _reloadRoutine = null;
            BroadcastAmmo(0f);
            GameEvents.RaiseHitFeedback($"재장전 완료 ({_magAmmo[_currentWeaponIndex]}/{_currentStats.MagazineSize} · 예비 {_reserveAmmo[_currentWeaponIndex]})");
        }

        private bool ShouldTriggerBulletCam(PredictedTrajectory traj)
        {
            if (!traj.HasHit) return false;
            if (traj.HitZone == HitZone.Gimmick) return true;
            if (traj.WillHitHelmet) return true;
            if (traj.IsCriticalTarget && (traj.HitZone == HitZone.Head || traj.HitZone == HitZone.Torso || traj.HitZone == HitZone.Neck)) return true;
            if (traj.HitZone == HitZone.Head && traj.DistanceMeters >= bulletCamMinHeadshotDistance) return true;
            return false;
        }

        private static string BuildCallout(PredictedTrajectory traj)
        {
            if (traj.HitZone == HitZone.Gimmick && !string.IsNullOrEmpty(traj.TargetName))
                return $"{traj.TargetName} · {traj.DistanceMeters:F0}m";
            if (traj.WillHitHelmet) return $"철모 타격! · {traj.DistanceMeters:F0}m";
            if (traj.HitZone == HitZone.Head) return $"장거리 헤드샷 · {traj.DistanceMeters:F0}m";
            if (traj.IsCriticalTarget) return $"핵심 표적 제거 · {traj.DistanceMeters:F0}m";
            return $"타격 추적 · {traj.DistanceMeters:F0}m";
        }

        private void StartBoltCycleOrReload()
        {
            if (_magAmmo[_currentWeaponIndex] <= 0 && _reserveAmmo[_currentWeaponIndex] > 0)
            {
                StartCoroutine(DelayedAutoReload(0.35f));
            }
            else
            {
                StartBoltCycle(_currentStats.BoltCycleTime);
            }
        }

        private IEnumerator DelayedAutoReload(float delay)
        {
            _isCyclingBolt = true;
            yield return new WaitForSecondsRealtime(delay);
            _isCyclingBolt = false;
            TryReload();
        }

        private void StartBoltCycle(float duration)
        {
            if (_boltRoutine != null) StopCoroutine(_boltRoutine);
            _boltRoutine = StartCoroutine(BoltCycleRoutine(duration));
        }

        private IEnumerator BoltCycleRoutine(float duration)
        {
            _isCyclingBolt = true;
            GameEvents.RaisePlaySfx("bolt_cycle", false);
            BroadcastAmmo(0f);

            float ejectWait = duration * 0.35f;
            yield return new WaitForSecondsRealtime(ejectWait);

            if (cameraController != null && cameraController.MainCamera != null)
            {
                Transform camT = cameraController.MainCamera.transform;
                Vector3 ejectPos = muzzleTransform != null && (scopeController == null || !scopeController.IsScoped)
                    ? Vector3.Lerp(transform.position + Vector3.up * 1.42f, muzzleTransform.position, 0.25f)
                    : camT.position + camT.forward * 0.55f + camT.right * 0.22f - camT.up * 0.12f;
                ImpactVfxSpawner.Instance.SpawnBrassShell(ejectPos, camT.right, Vector3.up);
            }

            yield return new WaitForSecondsRealtime(Mathf.Max(0.05f, duration - ejectWait));
            _isCyclingBolt = false;
            BroadcastAmmo(0f);
        }

        private void BroadcastAmmo(float reloadProgress)
        {
            GameEvents.RaiseWeaponStateChanged(_currentStats.WeaponName, CurrentAmmo, _currentStats.MagazineSize, _isCyclingBolt || _isReloading);
            GameEvents.RaiseAmmoDetailedChanged(_currentStats.WeaponName, CurrentAmmo, _currentStats.MagazineSize, CurrentReserve, _isReloading, reloadProgress);
        }
    }
}
