using UnityEngine;
using UnityEngine.InputSystem;
using SilenceGun.AI;
using SilenceGun.Cinematics;
using SilenceGun.Weapons;

namespace SilenceGun.Player
{
    public class PlayerInputBridge : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SmartStealthLocomotion locomotion;
        [SerializeField] private TacticalCameraController cameraController;
        [SerializeField] private OpticalScopeController scopeController;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private BulletCamDirector bulletCamDirector;

        private bool _touchMoveActive;
        private Vector2 _touchMoveInput;
        private bool _releaseToFire;
        private bool _cursorLocked;
        private EnemyDamageReceiver[] _allDummies;

        public bool ReleaseToFire
        {
            get => _releaseToFire;
            set => _releaseToFire = value;
        }

        public void Configure(
            SmartStealthLocomotion loco,
            TacticalCameraController cam,
            OpticalScopeController scope,
            WeaponController weapon,
            BulletCamDirector director)
        {
            locomotion = loco;
            cameraController = cam;
            scopeController = scope;
            weaponController = weapon;
            bulletCamDirector = director;
        }

        private void Start()
        {
            _allDummies = FindObjectsByType<EnemyDamageReceiver>();
        }

        // --- Mobile Touch UI Hooks ---
        public void SetMoveInput(Vector2 move, bool active)
        {
            _touchMoveActive = active;
            _touchMoveInput = move;
            locomotion?.SetMoveInput(move);
        }

        public void AddLookDelta(Vector2 pixelDelta)
        {
            if (cameraController == null) return;
            float mult = scopeController != null ? scopeController.GetLookSensitivityMultiplier() : 1f;
            cameraController.AddLookDelta(pixelDelta, mult);
        }

        public void ToggleScope() => scopeController?.ToggleScope();
        public void SetZoomNormalized(float n) => scopeController?.SetZoomNormalized(n);
        public void AdjustZoomDelta(float deltaZoom) => scopeController?.AdjustZoomDelta(deltaZoom);
        public void SetHoldBreath(bool hold) => scopeController?.SetHoldBreath(hold);
        public void TriggerFire() => weaponController?.TryFire();
        public void TriggerReload() => weaponController?.TryReload();
        public void CycleCrouch() => locomotion?.CycleCrouch();
        public void ToggleProne() => locomotion?.ToggleProne();
        public void ThrowStone() => locomotion?.TryThrowStone();
        public void UseBandage() => locomotion?.TryUseBandage();
        public void ToggleCameraDistance() => cameraController?.ToggleCameraDistancePreset();
        public void FlipShoulder() => cameraController?.FlipShoulder();
        public void TriggerAssassination() => locomotion?.TryExecuteAssassination();
        public void TriggerContextAction() => locomotion?.TryExecuteContextAction();
        public void SkipBulletCam() => bulletCamDirector?.Skip();
        public void SwitchWeapon() => weaponController?.SwitchNextWeapon();

        public void ResetRangeDummies()
        {
            if (_allDummies == null || _allDummies.Length == 0)
            {
                _allDummies = FindObjectsByType<EnemyDamageReceiver>();
            }
            for (int i = 0; i < _allDummies.Length; i++)
            {
                if (_allDummies[i] != null) _allDummies[i].ResetDummy();
            }
        }

        // --- Desktop Editor Verification Bindings (New Input System ONLY) ---
        private void Update()
        {
            if (cameraController != null && cameraController.CurrentMode == SilenceGun.Core.CameraMode.Briefing)
            {
                if (_cursorLocked) SetCursorLock(false);
                return;
            }

            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            bool isScoped = scopeController != null && scopeController.IsScoped;

            if (kb != null)
            {
                if (kb.lKey.wasPressedThisFrame) SetCursorLock(!_cursorLocked);
                if (kb.escapeKey.wasPressedThisFrame && _cursorLocked) SetCursorLock(false);
            }

            if (kb != null && !_touchMoveActive)
            {
                Vector2 move = Vector2.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

                if (isScoped && cameraController != null)
                {
                    locomotion?.SetMoveInput(Vector2.zero);
                    if (move.sqrMagnitude > 0.001f)
                    {
                        float mult = scopeController.GetLookSensitivityMultiplier();
                        float speedDeg = 46f * mult;
                        cameraController.AddScopeAngularDelta(move.x * speedDeg * Time.unscaledDeltaTime, move.y * speedDeg * Time.unscaledDeltaTime);
                    }
                }
                else
                {
                    locomotion?.SetMoveInput(move);
                }
            }

            if (kb != null)
            {
                if (kb.eKey.wasPressedThisFrame) ToggleScope();
                if (kb.fKey.wasPressedThisFrame)
                {
                    if (locomotion != null && locomotion.HasAssassinationCandidate) TriggerAssassination();
                    else TriggerContextAction();
                }
                if (kb.tabKey.wasPressedThisFrame) SwitchWeapon();
                if (kb.cKey.wasPressedThisFrame) CycleCrouch();
                if (kb.xKey.wasPressedThisFrame) ToggleProne();
                if (kb.rKey.wasPressedThisFrame) TriggerReload();
                if (kb.gKey.wasPressedThisFrame) ThrowStone();
                if (kb.hKey.wasPressedThisFrame) UseBandage();
                if (kb.vKey.wasPressedThisFrame) ToggleCameraDistance();
                if (!isScoped && kb.qKey.wasPressedThisFrame) FlipShoulder();
                if (kb.f9Key.wasPressedThisFrame) ResetRangeDummies();
                if (kb.spaceKey.wasPressedThisFrame)
                {
                    if (bulletCamDirector != null && bulletCamDirector.IsPlaying) SkipBulletCam();
                    else TriggerFire();
                }

                if (isScoped)
                {
                    if (kb.leftShiftKey.wasPressedThisFrame) SetHoldBreath(true);
                    if (kb.leftShiftKey.wasReleasedThisFrame) SetHoldBreath(false);
                    if (kb.equalsKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) AdjustZoomDelta(1.0f);
                    if (kb.minusKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame) AdjustZoomDelta(-1.0f);
                }
            }

            if (mouse != null)
            {
                if (mouse.rightButton.wasPressedThisFrame)
                {
                    ToggleScope();
                }

                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f && isScoped)
                {
                    scopeController.AdjustZoomDelta(scrollY > 0f ? 0.5f : -0.5f);
                }

                if (_cursorLocked || mouse.middleButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    if (d.sqrMagnitude > 0.001f) AddLookDelta(d);
                }
            }
        }

        private void SetCursorLock(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
