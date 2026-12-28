using System;
using UnityEngine;

namespace SilenceGun.Core
{
    public static class GameEvents
    {
        public static event Action<CameraMode> OnCameraModeChanged;
        public static event Action<StealthPosture> OnStealthPostureChanged;
        public static event Action<bool, string> OnAssassinationPromptChanged;
        public static event Action<float, float, float> OnScopeZoomChanged;
        public static event Action<bool, float, string> OnRangefinderUpdated;
        public static event Action<float, bool, bool> OnBreathUpdated;
        public static event Action<string, int, int, bool> OnWeaponStateChanged;
        public static event Action<bool, string> OnBulletCamStateChanged;
        public static event Action<string> OnHitFeedback;
        public static event Action<NoiseEvent> OnNoiseEmitted;
        public static event Action<AlertStage> OnGlobalAlertStageChanged;
        public static event Action<bool, string, float> OnRadioAlertWarning;
        public static event Action<string, bool> OnSabotageTriggered;
        public static event Action<string, bool, KillCause> OnEnemyEliminated;
        public static event Action<float, float> OnPlayerHealthChanged;
        public static event Action<string, string> OnMissionObjectiveUpdated;
        public static event Action<bool, int, string> OnMissionEnded;
        public static event Action<bool> OnBriefingStateChanged;
        public static event Action<HitZone, bool, bool> OnHitMarkerTriggered;
        public static event Action<Vector3, float> OnStealthThreatDetected;
        public static event Action<string, bool> OnPlaySfxRequested;
        public static event Action<float, bool> OnScopeAngleUpdated;
        public static event Action<PlayerStance> OnStanceChanged;
        public static event Action<string, int, int, int, bool, float> OnAmmoDetailedChanged;
        public static event Action<bool, float> OnSoundMaskingChanged;
        public static event Action<int, int> OnBandageCountChanged;
        public static event Action<float> OnStoneCooldownChanged;
        public static event Action<string, int> OnEnemyTagged;
        public static event Action<bool, Vector2> OnBallisticDropUpdated;
        public static event Action<bool> OnCameraPresetChanged;
        public static event Action<string> OnSubObjectivesUpdated;
        public static event Action<bool, string> OnContextActionChanged;
        public static event Action<bool> OnSupportedAimChanged;
        public static event Action<string, string> OnVehicleStateChanged;
        public static event Action<Vector3, float> OnExplosionShakeRequested;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents()
        {
            OnCameraModeChanged = null;
            OnStealthPostureChanged = null;
            OnAssassinationPromptChanged = null;
            OnScopeZoomChanged = null;
            OnRangefinderUpdated = null;
            OnBreathUpdated = null;
            OnWeaponStateChanged = null;
            OnBulletCamStateChanged = null;
            OnHitFeedback = null;
            OnNoiseEmitted = null;
            OnGlobalAlertStageChanged = null;
            OnRadioAlertWarning = null;
            OnSabotageTriggered = null;
            OnEnemyEliminated = null;
            OnPlayerHealthChanged = null;
            OnMissionObjectiveUpdated = null;
            OnMissionEnded = null;
            OnBriefingStateChanged = null;
            OnHitMarkerTriggered = null;
            OnStealthThreatDetected = null;
            OnPlaySfxRequested = null;
            OnScopeAngleUpdated = null;
            OnStanceChanged = null;
            OnAmmoDetailedChanged = null;
            OnSoundMaskingChanged = null;
            OnBandageCountChanged = null;
            OnStoneCooldownChanged = null;
            OnEnemyTagged = null;
            OnBallisticDropUpdated = null;
            OnCameraPresetChanged = null;
            OnSubObjectivesUpdated = null;
            OnContextActionChanged = null;
            OnSupportedAimChanged = null;
            OnVehicleStateChanged = null;
            OnExplosionShakeRequested = null;
        }

        public static void RaiseCameraModeChanged(CameraMode mode)
            => OnCameraModeChanged?.Invoke(mode);

        public static void RaiseStealthPostureChanged(StealthPosture posture)
            => OnStealthPostureChanged?.Invoke(posture);

        public static void RaiseAssassinationPromptChanged(bool available, string targetName)
            => OnAssassinationPromptChanged?.Invoke(available, targetName);

        public static void RaiseScopeZoomChanged(float currentZoom, float minZoom, float maxZoom)
            => OnScopeZoomChanged?.Invoke(currentZoom, minZoom, maxZoom);

        public static void RaiseRangefinderUpdated(bool hasTarget, float distanceMeters, string highlightLabel)
            => OnRangefinderUpdated?.Invoke(hasTarget, distanceMeters, highlightLabel);

        public static void RaiseBreathUpdated(float staminaNormalized, bool isHolding, bool isHyperventilating)
            => OnBreathUpdated?.Invoke(staminaNormalized, isHolding, isHyperventilating);

        public static void RaiseWeaponStateChanged(string weaponName, int ammoInMag, int magSize, bool isCyclingBolt)
            => OnWeaponStateChanged?.Invoke(weaponName, ammoInMag, magSize, isCyclingBolt);

        public static void RaiseBulletCamStateChanged(bool active, string calloutText)
            => OnBulletCamStateChanged?.Invoke(active, calloutText);

        public static void RaiseHitFeedback(string message)
            => OnHitFeedback?.Invoke(message);

        public static void RaiseNoiseEmitted(NoiseEvent noise)
            => OnNoiseEmitted?.Invoke(noise);

        public static void RaiseGlobalAlertStageChanged(AlertStage stage)
            => OnGlobalAlertStageChanged?.Invoke(stage);

        public static void RaiseRadioAlertWarning(bool active, string callerName, float remainingSeconds)
            => OnRadioAlertWarning?.Invoke(active, callerName, remainingSeconds);

        public static void RaiseSabotageTriggered(string gimmickName, bool isAlarmDisable)
            => OnSabotageTriggered?.Invoke(gimmickName, isAlarmDisable);

        public static void RaiseEnemyEliminated(string targetName, bool isCritical, KillCause cause)
            => OnEnemyEliminated?.Invoke(targetName, isCritical, cause);

        public static void RaisePlayerHealthChanged(float current, float max)
            => OnPlayerHealthChanged?.Invoke(current, max);

        public static void RaiseMissionObjectiveUpdated(string primaryText, string subHint)
            => OnMissionObjectiveUpdated?.Invoke(primaryText, subHint);

        public static void RaiseMissionEnded(bool victory, int stars, string summaryText)
            => OnMissionEnded?.Invoke(victory, stars, summaryText);

        public static void RaiseBriefingStateChanged(bool active)
            => OnBriefingStateChanged?.Invoke(active);

        public static void RaiseHitMarkerTriggered(HitZone zone, bool killed, bool helmetDeflected)
            => OnHitMarkerTriggered?.Invoke(zone, killed, helmetDeflected);

        public static void RaiseStealthThreatDetected(Vector3 threatWorldPos, float normalizedThreat)
            => OnStealthThreatDetected?.Invoke(threatWorldPos, normalizedThreat);

        public static void RaisePlaySfx(string sfxId, bool highPower = false)
            => OnPlaySfxRequested?.Invoke(sfxId, highPower);

        public static void RaiseScopeAngleUpdated(float yawNormalized, bool atLimit)
            => OnScopeAngleUpdated?.Invoke(yawNormalized, atLimit);

        public static void RaiseStanceChanged(PlayerStance stance)
            => OnStanceChanged?.Invoke(stance);

        public static void RaiseAmmoDetailedChanged(string weaponName, int ammoInMag, int magSize, int reserveAmmo, bool isReloading, float reloadProgress)
            => OnAmmoDetailedChanged?.Invoke(weaponName, ammoInMag, magSize, reserveAmmo, isReloading, reloadProgress);

        public static void RaiseSoundMaskingChanged(bool active, float remainingSec)
            => OnSoundMaskingChanged?.Invoke(active, remainingSec);

        public static void RaiseBandageCountChanged(int remaining, int max)
            => OnBandageCountChanged?.Invoke(remaining, max);

        public static void RaiseStoneCooldownChanged(float cooldownNormalized)
            => OnStoneCooldownChanged?.Invoke(cooldownNormalized);

        public static void RaiseEnemyTagged(string enemyName, int totalTagged)
            => OnEnemyTagged?.Invoke(enemyName, totalTagged);

        public static void RaiseBallisticDropUpdated(bool visible, Vector2 viewportOffset)
            => OnBallisticDropUpdated?.Invoke(visible, viewportOffset);

        public static void RaiseCameraPresetChanged(bool isWide)
            => OnCameraPresetChanged?.Invoke(isWide);

        public static void RaiseSubObjectivesUpdated(string checklistText)
            => OnSubObjectivesUpdated?.Invoke(checklistText);

        public static void RaiseContextActionChanged(bool available, string promptText)
            => OnContextActionChanged?.Invoke(available, promptText);

        public static void RaiseSupportedAimChanged(bool isSupported)
            => OnSupportedAimChanged?.Invoke(isSupported);

        public static void RaiseVehicleStateChanged(string vehicleName, string statusText)
            => OnVehicleStateChanged?.Invoke(vehicleName, statusText);

        public static void RaiseExplosionShakeRequested(Vector3 explosionPos, float strength)
            => OnExplosionShakeRequested?.Invoke(explosionPos, strength);
    }
}
