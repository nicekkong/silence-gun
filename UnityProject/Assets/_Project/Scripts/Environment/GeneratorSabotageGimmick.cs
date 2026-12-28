using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class GeneratorSabotageGimmick : MonoBehaviour, ISabotageTarget, IDamageable, IContextInteractable
    {
        [Header("Sabotage")]
        [SerializeField] private float maskingDuration = 15f;
        [SerializeField] private float interactRange = 2.6f;
        [SerializeField] private Renderer lampRenderer;
        [SerializeField] private Transform smokeAnchor;
        [SerializeField] private AlarmBoxGimmick linkedAlarmBox;

        private bool _sabotaged;

        public bool IsAlive => !_sabotaged;
        public bool IsCriticalTarget => false;
        public string TargetDisplayName => "무전 발전기";
        public string DisplayLabel => _sabotaged
            ? "무전 발전기 (과부하 가동 중)"
            : "무전 발전기 [사보타주 · 15초 소음 마스킹]";

        public string InteractionPrompt => "[사보타주] 발전기 과부하";
        public int InteractionPriority => 80;

        public void Configure(Renderer lamp, Transform smokePt, AlarmBoxGimmick alarmBox = null)
        {
            lampRenderer = lamp;
            smokeAnchor = smokePt;
            linkedAlarmBox = alarmBox;
        }

        public bool CanInteract(Transform actor)
        {
            if (_sabotaged || actor == null) return false;
            return Vector3.Distance(actor.position, transform.position) <= interactRange;
        }

        public void Interact(Transform actor)
        {
            TriggerSabotage(silentHand: true);
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var res = new DamageResult { Applied = false, Zone = HitZone.Gimmick, TargetName = TargetDisplayName };
            if (_sabotaged) return res;
            TriggerSabotage(silentHand: false);
            res.Applied = true;
            res.Killed = true;
            return res;
        }

        private void TriggerSabotage(bool silentHand)
        {
            if (_sabotaged) return;
            _sabotaged = true;

            Vector3 pt = smokeAnchor != null ? smokeAnchor.position : transform.position + Vector3.up * 0.9f;
            ImpactVfxSpawner.Instance.SpawnSpark(pt, Vector3.up);
            ImpactVfxSpawner.Instance.SpawnDust(pt, Vector3.up);
            ImpactVfxSpawner.Instance.SpawnPersistentFireSmoke(smokeAnchor != null ? smokeAnchor : transform, maskingDuration, withFlame: false);

            if (lampRenderer != null)
            {
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(0.95f, 0.25f, 0.12f, 1f));
                mpb.SetColor("_Color", new Color(0.95f, 0.25f, 0.12f, 1f));
                lampRenderer.SetPropertyBlock(mpb);
            }

            if (linkedAlarmBox != null && !linkedAlarmBox.IsDisabled)
            {
                linkedAlarmBox.ApplyDamage(new DamageInfo { Amount = 999f, Zone = HitZone.Gimmick, Cause = KillCause.Accident, HitPoint = linkedAlarmBox.Position, HitNormal = Vector3.up });
            }

            GameEvents.RaisePlaySfx("generator_overload", true);
            SoundMaskingManager.Instance?.TriggerManualMasking(maskingDuration, silentHand ? "발전기 근접 사보타주" : "발전기 과부하");
            MissionStageManager.Instance?.NotifySubObjectiveProgress("Generator");
            GameEvents.RaiseSabotageTriggered("무전 발전기", true);
        }
    }
}
