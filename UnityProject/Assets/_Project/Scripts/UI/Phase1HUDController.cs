using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SilenceGun.Core;
using SilenceGun.Player;

namespace SilenceGun.UI
{
    public class Phase1HUDController : MonoBehaviour
    {
        [Header("Bridge")]
        [SerializeField] private PlayerInputBridge inputBridge;

        [Header("Mode Panels")]
        [SerializeField] private GameObject tpsPanel;
        [SerializeField] private GameObject scopePanel;
        [SerializeField] private GameObject bulletCamPanel;

        [Header("TPS Widgets")]
        [SerializeField] private Text postureText;
        [SerializeField] private Text weaponBadgeText;
        [SerializeField] private Button assassinateButton;
        [SerializeField] private Text assassinateButtonText;
        [SerializeField] private Button scopeToggleButton;
        [SerializeField] private Button switchWeaponButton;
        [SerializeField] private Button resetDummiesButton;
        [SerializeField] private Button routeToggleButton;
        [SerializeField] private Text routeToggleText;
        [SerializeField] private Image routeToggleImage;

        [Header("Scope Widgets")]
        [SerializeField] private Image scopeMaskImage;
        [SerializeField] private Image reticleImage;
        [SerializeField] private RectTransform scopeAngleMarker;
        [SerializeField] private Text scopeAngleText;
        [SerializeField] private Text rangefinderText;
        [SerializeField] private Text zoomValueText;
        [SerializeField] private Slider zoomSlider;
        [SerializeField] private Button zoomInButton;
        [SerializeField] private Button zoomOutButton;
        [SerializeField] private Image breathFillImage;
        [SerializeField] private Text breathStatusText;
        [SerializeField] private Button holdBreathButton;
        [SerializeField] private Button fireButton;
        [SerializeField] private Button exitScopeButton;
        [SerializeField] private Toggle releaseToFireToggle;
        [SerializeField] private Text scopeWeaponStatusText;

        [Header("BulletCam & Toast")]
        [SerializeField] private Text bulletCamCalloutText;
        [SerializeField] private Button bulletCamSkipButton;
        [SerializeField] private Text feedbackToastText;

        [Header("Phase 1+2 Tactical Controls")]
        [SerializeField] private Button crouchButton;
        [SerializeField] private Text crouchButtonText;
        [SerializeField] private Button proneButton;
        [SerializeField] private Text proneButtonText;
        [SerializeField] private Button reloadButton;
        [SerializeField] private Button scopeReloadButton;
        [SerializeField] private Button stoneButton;
        [SerializeField] private Text stoneButtonText;
        [SerializeField] private Button bandageButton;
        [SerializeField] private Text bandageButtonText;
        [SerializeField] private Button camPresetButton;
        [SerializeField] private Text camPresetButtonText;
        [SerializeField] private Button shoulderButton;
        [SerializeField] private GameObject reloadBarRoot;
        [SerializeField] private Image reloadBarFill;
        [SerializeField] private Text reloadBarText;
        [SerializeField] private GameObject maskBannerRoot;
        [SerializeField] private Text maskBannerText;
        [SerializeField] private GameObject scopeMaskBadgeRoot;
        [SerializeField] private Text scopeMaskBadgeText;
        [SerializeField] private RectTransform dropDiamondRt;
        [SerializeField] private RectTransform scopeLensRt;
        [SerializeField] private Button contextActionButton;
        [SerializeField] private Text contextActionText;
        [SerializeField] private GameObject supportedAimBadgeRoot;

        private Coroutine _toastRoutine;
        private bool _updatingZoomSlider;
        private int _zoomHoldDir;
        private float _zoomHoldDelay;

        public void WireReferences(
            PlayerInputBridge bridge,
            GameObject tps,
            GameObject scope,
            GameObject bcam,
            Text posture,
            Text weaponBadge,
            Button assassinateBtn,
            Text assassinateTxt,
            Button scopeBtn,
            Button switchBtn,
            Button resetBtn,
            Image maskImg,
            Image retImg,
            Text rangeTxt,
            Text zoomTxt,
            Slider zoomSld,
            Image breathFill,
            Text breathTxt,
            Button breathBtn,
            Button fireBtn,
            Button exitBtn,
            Toggle releaseToggle,
            Text scopeWeaponTxt,
            Text bcamCallout,
            Button bcamSkip,
            Text toastTxt)
        {
            inputBridge = bridge;
            tpsPanel = tps;
            scopePanel = scope;
            bulletCamPanel = bcam;
            postureText = posture;
            weaponBadgeText = weaponBadge;
            assassinateButton = assassinateBtn;
            assassinateButtonText = assassinateTxt;
            scopeToggleButton = scopeBtn;
            switchWeaponButton = switchBtn;
            resetDummiesButton = resetBtn;
            scopeMaskImage = maskImg;
            reticleImage = retImg;
            rangefinderText = rangeTxt;
            zoomValueText = zoomTxt;
            zoomSlider = zoomSld;
            breathFillImage = breathFill;
            breathStatusText = breathTxt;
            holdBreathButton = breathBtn;
            fireButton = fireBtn;
            exitScopeButton = exitBtn;
            releaseToFireToggle = releaseToggle;
            scopeWeaponStatusText = scopeWeaponTxt;
            bulletCamCalloutText = bcamCallout;
            bulletCamSkipButton = bcamSkip;
            feedbackToastText = toastTxt;
        }

        private void Awake()
        {
            if (scopeMaskImage != null && scopeMaskImage.sprite == null)
            {
                scopeMaskImage.sprite = ScopeReticleGenerator.CreateOpticalMaskSprite(512);
            }
            if (reticleImage != null && reticleImage.sprite == null)
            {
                reticleImage.sprite = ScopeReticleGenerator.CreateReticleSprite(512);
            }

            BindButtons();
            ApplyCameraMode(CameraMode.TPSExplore);
            if (assassinateButton != null) assassinateButton.gameObject.SetActive(false);
            if (feedbackToastText != null) feedbackToastText.text = string.Empty;
        }

        private void OnEnable()
        {
            GameEvents.OnCameraModeChanged += ApplyCameraMode;
            GameEvents.OnStealthPostureChanged += HandlePostureChanged;
            GameEvents.OnAssassinationPromptChanged += HandleAssassinationPrompt;
            GameEvents.OnScopeZoomChanged += HandleScopeZoomChanged;
            GameEvents.OnRangefinderUpdated += HandleRangefinderUpdated;
            GameEvents.OnBreathUpdated += HandleBreathUpdated;
            GameEvents.OnWeaponStateChanged += HandleWeaponStateChanged;
            GameEvents.OnBulletCamStateChanged += HandleBulletCamStateChanged;
            GameEvents.OnHitFeedback += ShowToast;
            GameEvents.OnScopeAngleUpdated += HandleScopeAngleUpdated;
            GameEvents.OnStanceChanged += HandleStanceChanged;
            GameEvents.OnAmmoDetailedChanged += HandleAmmoDetailedChanged;
            GameEvents.OnSoundMaskingChanged += HandleSoundMaskingChanged;
            GameEvents.OnBandageCountChanged += HandleBandageCountChanged;
            GameEvents.OnStoneCooldownChanged += HandleStoneCooldownChanged;
            GameEvents.OnBallisticDropUpdated += HandleBallisticDropUpdated;
            GameEvents.OnCameraPresetChanged += HandleCameraPresetChanged;
            GameEvents.OnContextActionChanged += HandleContextActionChanged;
            GameEvents.OnSupportedAimChanged += HandleSupportedAimChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnCameraModeChanged -= ApplyCameraMode;
            GameEvents.OnStealthPostureChanged -= HandlePostureChanged;
            GameEvents.OnAssassinationPromptChanged -= HandleAssassinationPrompt;
            GameEvents.OnScopeZoomChanged -= HandleScopeZoomChanged;
            GameEvents.OnRangefinderUpdated -= HandleRangefinderUpdated;
            GameEvents.OnBreathUpdated -= HandleBreathUpdated;
            GameEvents.OnWeaponStateChanged -= HandleWeaponStateChanged;
            GameEvents.OnBulletCamStateChanged -= HandleBulletCamStateChanged;
            GameEvents.OnHitFeedback -= ShowToast;
            GameEvents.OnScopeAngleUpdated -= HandleScopeAngleUpdated;
            GameEvents.OnStanceChanged -= HandleStanceChanged;
            GameEvents.OnAmmoDetailedChanged -= HandleAmmoDetailedChanged;
            GameEvents.OnSoundMaskingChanged -= HandleSoundMaskingChanged;
            GameEvents.OnBandageCountChanged -= HandleBandageCountChanged;
            GameEvents.OnStoneCooldownChanged -= HandleStoneCooldownChanged;
            GameEvents.OnBallisticDropUpdated -= HandleBallisticDropUpdated;
            GameEvents.OnCameraPresetChanged -= HandleCameraPresetChanged;
            GameEvents.OnContextActionChanged -= HandleContextActionChanged;
            GameEvents.OnSupportedAimChanged -= HandleSupportedAimChanged;
        }

        public void WireTacticalControls(
            Button crouchBtn, Text crouchTxt,
            Button proneBtn, Text proneTxt,
            Button reloadBtn, Button scopeRelBtn,
            Button stoneBtn, Text stoneTxt,
            Button bandageBtn, Text bandageTxt,
            Button camBtn, Text camTxt,
            Button shoulderBtn,
            GameObject relRoot, Image relFill, Text relTxt,
            GameObject maskRoot, Text maskTxt,
            GameObject scMaskRoot, Text scMaskTxt,
            RectTransform dropRt, RectTransform lensRt)
        {
            crouchButton = crouchBtn; crouchButtonText = crouchTxt;
            proneButton = proneBtn; proneButtonText = proneTxt;
            reloadButton = reloadBtn; scopeReloadButton = scopeRelBtn;
            stoneButton = stoneBtn; stoneButtonText = stoneTxt;
            bandageButton = bandageBtn; bandageButtonText = bandageTxt;
            camPresetButton = camBtn; camPresetButtonText = camTxt;
            shoulderButton = shoulderBtn;
            reloadBarRoot = relRoot; reloadBarFill = relFill; reloadBarText = relTxt;
            maskBannerRoot = maskRoot; maskBannerText = maskTxt;
            scopeMaskBadgeRoot = scMaskRoot; scopeMaskBadgeText = scMaskTxt;
            dropDiamondRt = dropRt; scopeLensRt = lensRt;
        }

        public void WireScopeAngleBar(RectTransform marker, Text angleLabel)
        {
            scopeAngleMarker = marker;
            scopeAngleText = angleLabel;
        }

        public void WireZoomButtons(Button zoomInBtn, Button zoomOutBtn)
        {
            zoomInButton = zoomInBtn;
            zoomOutButton = zoomOutBtn;
        }

        public void WireRouteToggle(Button btn, Text label, Image bg)
        {
            routeToggleButton = btn;
            routeToggleText = label;
            routeToggleImage = bg;
        }

        public void WireInteractionControls(Button ctxBtn, Text ctxTxt, GameObject supportedBadge)
        {
            contextActionButton = ctxBtn;
            contextActionText = ctxTxt;
            supportedAimBadgeRoot = supportedBadge;
        }

        private void Update()
        {
            if (_zoomHoldDir == 0) return;
            float dt = Time.unscaledDeltaTime;
            if (_zoomHoldDelay > 0f)
            {
                _zoomHoldDelay -= dt;
                return;
            }
            inputBridge?.AdjustZoomDelta(_zoomHoldDir * 4.5f * dt);
        }

        private void HandleScopeAngleUpdated(float yawNormalized, bool atLimit)
        {
            if (scopeAngleMarker != null)
            {
                scopeAngleMarker.anchoredPosition = new Vector2(Mathf.Clamp(yawNormalized, -1f, 1f) * 140f, 0f);
            }
            if (scopeAngleText != null)
            {
                float deg = yawNormalized * 60f;
                scopeAngleText.text = atLimit ? $"▲ {deg:+0;-0;0}° [각도 한계]" : $"▲ {deg:+0;-0;0}°";
                scopeAngleText.color = atLimit ? new Color(1f, 0.72f, 0.24f) : new Color(0.88f, 0.94f, 0.88f);
            }
        }

        private void BindButtons()
        {
            if (scopeToggleButton != null) scopeToggleButton.onClick.AddListener(() => inputBridge?.ToggleScope());
            if (exitScopeButton != null) exitScopeButton.onClick.AddListener(() => inputBridge?.ToggleScope());
            if (assassinateButton != null) assassinateButton.onClick.AddListener(() => inputBridge?.TriggerAssassination());
            if (switchWeaponButton != null) switchWeaponButton.onClick.AddListener(() => inputBridge?.SwitchWeapon());
            if (resetDummiesButton != null) resetDummiesButton.onClick.AddListener(() =>
            {
                inputBridge?.ResetRangeDummies();
                ShowToast("표적 더미가 초기화되었습니다");
            });
            if (bulletCamSkipButton != null) bulletCamSkipButton.onClick.AddListener(() => inputBridge?.SkipBulletCam());
            if (crouchButton != null) crouchButton.onClick.AddListener(() => inputBridge?.CycleCrouch());
            if (proneButton != null) proneButton.onClick.AddListener(() => inputBridge?.ToggleProne());
            if (reloadButton != null) reloadButton.onClick.AddListener(() => inputBridge?.TriggerReload());
            if (scopeReloadButton != null) scopeReloadButton.onClick.AddListener(() => inputBridge?.TriggerReload());
            if (stoneButton != null) stoneButton.onClick.AddListener(() => inputBridge?.ThrowStone());
            if (bandageButton != null) bandageButton.onClick.AddListener(() => inputBridge?.UseBandage());
            if (camPresetButton != null) camPresetButton.onClick.AddListener(() => inputBridge?.ToggleCameraDistance());
            if (shoulderButton != null) shoulderButton.onClick.AddListener(() => inputBridge?.FlipShoulder());
            if (routeToggleButton != null) routeToggleButton.onClick.AddListener(() =>
            {
                bool on = TacticalRouteGuide.Instance != null && TacticalRouteGuide.Instance.ToggleRoute();
                if (routeToggleText != null) routeToggleText.text = on ? "▸ 경로 ON" : "▸ 경로 OFF";
                if (routeToggleImage != null) routeToggleImage.color = on ? new Color(0.28f, 0.30f, 0.14f, 0.92f) : new Color(0.16f, 0.18f, 0.18f, 0.78f);
            });
            if (contextActionButton != null)
            {
                contextActionButton.onClick.AddListener(() => inputBridge?.TriggerContextAction());
                contextActionButton.gameObject.SetActive(false);
            }
            if (supportedAimBadgeRoot != null) supportedAimBadgeRoot.SetActive(false);
            if (reloadBarRoot != null) reloadBarRoot.SetActive(false);
            if (maskBannerRoot != null) maskBannerRoot.SetActive(false);
            if (scopeMaskBadgeRoot != null) scopeMaskBadgeRoot.SetActive(false);
            if (dropDiamondRt != null) dropDiamondRt.gameObject.SetActive(false);

            if (zoomSlider != null)
            {
                zoomSlider.onValueChanged.AddListener(v =>
                {
                    if (!_updatingZoomSlider) inputBridge?.SetZoomNormalized(v);
                });
            }

            // Zoom In / Out tactile buttons (tap = crisp step, hold = smooth continuous zoom)
            if (zoomInButton != null)
            {
                AddPointerTrigger(zoomInButton.gameObject, EventTriggerType.PointerDown, _ =>
                {
                    inputBridge?.AdjustZoomDelta(0.75f);
                    _zoomHoldDir = 1;
                    _zoomHoldDelay = 0.22f;
                });
                AddPointerTrigger(zoomInButton.gameObject, EventTriggerType.PointerUp, _ => _zoomHoldDir = 0);
                AddPointerTrigger(zoomInButton.gameObject, EventTriggerType.PointerExit, _ => _zoomHoldDir = 0);
            }
            if (zoomOutButton != null)
            {
                AddPointerTrigger(zoomOutButton.gameObject, EventTriggerType.PointerDown, _ =>
                {
                    inputBridge?.AdjustZoomDelta(-0.75f);
                    _zoomHoldDir = -1;
                    _zoomHoldDelay = 0.22f;
                });
                AddPointerTrigger(zoomOutButton.gameObject, EventTriggerType.PointerUp, _ => _zoomHoldDir = 0);
                AddPointerTrigger(zoomOutButton.gameObject, EventTriggerType.PointerExit, _ => _zoomHoldDir = 0);
            }

            if (releaseToFireToggle != null)
            {
                releaseToFireToggle.onValueChanged.AddListener(on =>
                {
                    if (inputBridge != null) inputBridge.ReleaseToFire = on;
                });
            }

            // Hold-breath pointer down/up
            if (holdBreathButton != null)
            {
                AddPointerTrigger(holdBreathButton.gameObject, EventTriggerType.PointerDown, _ => inputBridge?.SetHoldBreath(true));
                AddPointerTrigger(holdBreathButton.gameObject, EventTriggerType.PointerUp, _ => inputBridge?.SetHoldBreath(false));
                AddPointerTrigger(holdBreathButton.gameObject, EventTriggerType.PointerExit, _ => inputBridge?.SetHoldBreath(false));
            }

            // Fire button supports both instant tap and Release-to-Fire option
            if (fireButton != null)
            {
                AddPointerTrigger(fireButton.gameObject, EventTriggerType.PointerDown, _ =>
                {
                    if (inputBridge != null && !inputBridge.ReleaseToFire)
                    {
                        inputBridge.TriggerFire();
                    }
                });
                AddPointerTrigger(fireButton.gameObject, EventTriggerType.PointerUp, _ =>
                {
                    if (inputBridge != null && inputBridge.ReleaseToFire)
                    {
                        inputBridge.TriggerFire();
                    }
                });
            }
        }

        private static void AddPointerTrigger(GameObject target, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> callback)
        {
            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(callback);
            trigger.triggers.Add(entry);
        }

        private void ApplyCameraMode(CameraMode mode)
        {
            if (tpsPanel != null) tpsPanel.SetActive(mode == CameraMode.TPSExplore);
            if (scopePanel != null) scopePanel.SetActive(mode == CameraMode.OpticalScope);
            if (bulletCamPanel != null) bulletCamPanel.SetActive(mode == CameraMode.BulletCam);
            if (assassinateButton != null && mode != CameraMode.TPSExplore) assassinateButton.gameObject.SetActive(false);
        }

        private void HandlePostureChanged(StealthPosture posture)
        {
            if (postureText == null) return;
            switch (posture)
            {
                case StealthPosture.FoliageHidden:
                    postureText.text = "● 은신 (수풀)";
                    postureText.color = new Color(0.45f, 0.95f, 0.55f);
                    break;
                case StealthPosture.InCover:
                    postureText.text = "■ 엄폐 중";
                    postureText.color = new Color(0.95f, 0.85f, 0.35f);
                    break;
                default:
                    postureText.text = "○ 노출 상태";
                    postureText.color = new Color(0.92f, 0.92f, 0.92f);
                    break;
            }
        }

        private void HandleAssassinationPrompt(bool available, string targetName)
        {
            if (assassinateButton == null) return;
            assassinateButton.gameObject.SetActive(available);
            if (assassinateButtonText != null && available)
            {
                assassinateButtonText.text = $"무소음 암살\n({targetName})";
            }
        }

        private void HandleScopeZoomChanged(float current, float min, float max)
        {
            if (zoomValueText != null) zoomValueText.text = $"ZOOM {current:F1}x";
            if (zoomSlider != null && max > min)
            {
                _updatingZoomSlider = true;
                zoomSlider.value = Mathf.InverseLerp(min, max, current);
                _updatingZoomSlider = false;
            }
        }

        private void HandleRangefinderUpdated(bool hasTarget, float distance, string highlight)
        {
            if (rangefinderText == null) return;
            if (!hasTarget)
            {
                rangefinderText.text = "--- m";
                rangefinderText.color = Color.white;
                return;
            }

            if (!string.IsNullOrEmpty(highlight))
            {
                rangefinderText.text = $"{distance:F0} m\n{highlight}";
                rangefinderText.color = new Color(1f, 0.82f, 0.32f);
            }
            else
            {
                rangefinderText.text = $"{distance:F0} m";
                rangefinderText.color = new Color(0.88f, 0.96f, 0.88f);
            }
        }

        private void HandleBreathUpdated(float stamina01, bool holding, bool hyper)
        {
            if (breathFillImage != null)
            {
                breathFillImage.fillAmount = stamina01;
                breathFillImage.color = hyper
                    ? new Color(0.92f, 0.25f, 0.22f)
                    : holding
                        ? new Color(0.35f, 0.85f, 1f)
                        : new Color(0.85f, 0.9f, 0.85f);
            }
            if (breathStatusText != null)
            {
                breathStatusText.text = hyper ? "과호흡!" : holding ? "숨참기 집중" : "숨참기";
            }
        }

        private void HandleWeaponStateChanged(string weaponName, int ammo, int magSize, bool cycling)
        {
            // Detailed ammo event supersedes text when active; keep fallback simple
        }

        private void HandleAmmoDetailedChanged(string weaponName, int ammo, int magSize, int reserve, bool isReloading, float progress)
        {
            string pips = BuildAmmoPips(ammo, magSize);
            string info = $"{weaponName}  {pips}  {ammo}/{reserve}";
            if (weaponBadgeText != null) weaponBadgeText.text = isReloading ? $"{weaponName}  [재장전 {progress * 100f:F0}%]" : info;
            if (scopeWeaponStatusText != null) scopeWeaponStatusText.text = isReloading ? $"[재장전 {progress * 100f:F0}%]" : info;

            if (reloadBarRoot != null) reloadBarRoot.SetActive(isReloading);
            if (isReloading)
            {
                if (reloadBarFill != null) reloadBarFill.fillAmount = Mathf.Clamp01(progress);
                if (reloadBarText != null) reloadBarText.text = $"재장전 중... {progress * 100f:F0}%";
            }
        }

        private static string BuildAmmoPips(int ammo, int magSize)
        {
            int capped = Mathf.Clamp(magSize, 1, 10);
            var sb = new System.Text.StringBuilder(capped);
            for (int i = 0; i < capped; i++) sb.Append(i < ammo ? '▮' : '▯');
            return sb.ToString();
        }

        private void HandleStanceChanged(PlayerStance stance)
        {
            if (crouchButtonText != null)
                crouchButtonText.text = stance == PlayerStance.Crouching ? "일어서기" : "웅크리기";
            if (proneButtonText != null)
                proneButtonText.text = stance == PlayerStance.Prone ? "포복 해제" : "포복";

            if (crouchButton != null && crouchButton.targetGraphic is Image ci)
                ci.color = stance == PlayerStance.Crouching ? new Color(0.84f, 0.64f, 0.22f, 0.96f) : new Color(0.20f, 0.28f, 0.24f, 0.92f);
            if (proneButton != null && proneButton.targetGraphic is Image pi)
                pi.color = stance == PlayerStance.Prone ? new Color(0.26f, 0.68f, 0.34f, 0.96f) : new Color(0.18f, 0.26f, 0.20f, 0.92f);

            if (postureText != null && stance == PlayerStance.Prone)
            {
                postureText.text = "═ 포복 은폐";
                postureText.color = new Color(0.38f, 0.96f, 0.56f);
            }
        }

        private void HandleSoundMaskingChanged(bool active, float remainingSec)
        {
            if (maskBannerRoot != null) maskBannerRoot.SetActive(active);
            if (maskBannerText != null && active)
                maskBannerText.text = $"✈ 폭격기 굉음 마스킹! ({remainingSec:F1}초 · 무소음 사격)";
            if (scopeMaskBadgeRoot != null) scopeMaskBadgeRoot.SetActive(active);
            if (scopeMaskBadgeText != null && active)
                scopeMaskBadgeText.text = $"무소음 기회 {remainingSec:F1}s";
        }

        private void HandleBandageCountChanged(int remaining, int max)
        {
            if (bandageButtonText != null) bandageButtonText.text = $"붕대 {remaining}";
        }

        private void HandleStoneCooldownChanged(float cooldown01)
        {
            if (stoneButtonText != null)
                stoneButtonText.text = cooldown01 > 0.01f ? $"유인 {(cooldown01 * 100f):F0}%" : "돌멩이";
        }

        private void HandleBallisticDropUpdated(bool visible, Vector2 vpOffset)
        {
            if (dropDiamondRt == null) return;
            dropDiamondRt.gameObject.SetActive(visible);
            if (visible && scopeLensRt != null)
            {
                Rect r = scopeLensRt.rect;
                dropDiamondRt.anchoredPosition = new Vector2(vpOffset.x * r.width, vpOffset.y * r.height);
            }
        }

        private void HandleCameraPresetChanged(bool isWide)
        {
            if (camPresetButtonText != null) camPresetButtonText.text = isWide ? "와이드" : "표준";
        }

        private void HandleContextActionChanged(bool available, string prompt)
        {
            if (contextActionButton == null) return;
            contextActionButton.gameObject.SetActive(available);
            if (contextActionText != null && available) contextActionText.text = prompt;
        }

        private void HandleSupportedAimChanged(bool supported)
        {
            if (supportedAimBadgeRoot != null) supportedAimBadgeRoot.SetActive(supported);
        }

        private void HandleBulletCamStateChanged(bool active, string callout)
        {
            if (bulletCamCalloutText != null)
            {
                bulletCamCalloutText.text = active ? callout : string.Empty;
            }
        }

        private void ShowToast(string message)
        {
            if (feedbackToastText == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            feedbackToastText.text = message;
            yield return new WaitForSecondsRealtime(2.4f);
            feedbackToastText.text = string.Empty;
        }
    }
}
