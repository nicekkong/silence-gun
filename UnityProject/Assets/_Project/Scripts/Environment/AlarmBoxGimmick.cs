using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class AlarmBoxGimmick : MonoBehaviour, ISabotageTarget, IDamageable, IAlarmNode
    {
        [Header("Visuals")]
        [SerializeField] private Renderer statusLampRenderer;
        [SerializeField] private Color activeColor = new Color(0.25f, 0.92f, 0.35f);
        [SerializeField] private Color disabledColor = new Color(0.45f, 0.12f, 0.10f);

        private bool _isDisabled;
        private MaterialPropertyBlock _mpb;

        public bool IsDisabled => _isDisabled;
        public bool IsAlive => !_isDisabled;
        public bool IsCriticalTarget => false;
        public Vector3 Position => transform.position;
        public string TargetDisplayName => "경보기 배전반";
        public string DisplayLabel => _isDisabled ? "경보기 (무력화됨)" : "경보기 배전반 [차단]";

        public void Configure(Renderer lampRenderer)
        {
            statusLampRenderer = lampRenderer;
            ApplyLampColor(activeColor);
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            ApplyLampColor(_isDisabled ? disabledColor : activeColor);
        }

        public DamageResult ApplyDamage(DamageInfo info)
        {
            var result = new DamageResult { Applied = false, Zone = HitZone.Gimmick, TargetName = TargetDisplayName };
            if (_isDisabled) return result;

            _isDisabled = true;
            result.Applied = true;
            result.Killed = true;

            ApplyLampColor(disabledColor);
            ImpactVfxSpawner.Instance.SpawnSpark(info.HitPoint, info.HitNormal);
            GameEvents.RaiseSabotageTriggered("경보기 배전반", true);
            GameEvents.RaiseHitFeedback("경보기 배전반 무력화! (구역 경보 사이렌 차단)");
            return result;
        }

        public bool TryTriggerAlarm()
        {
            if (_isDisabled)
            {
                GameEvents.RaiseHitFeedback("적군이 파괴된 경보기를 확인함 (경보 불발!)");
                return false;
            }

            GameEvents.RaiseHitFeedback("경보 사이렌 발령! — 적 병력 전투 돌입");
            return true;
        }

        private void ApplyLampColor(Color col)
        {
            if (statusLampRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_Color", col);
            statusLampRenderer.SetPropertyBlock(_mpb);
        }
    }
}
