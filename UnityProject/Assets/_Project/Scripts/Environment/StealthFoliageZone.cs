using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    [RequireComponent(typeof(Collider))]
    public class StealthFoliageZone : MonoBehaviour
    {
        [Range(0.1f, 1f)]
        [SerializeField] private float visibilityMultiplier = 0.35f;

        private Transform[] _shrubChildren;
        private Quaternion[] _baseRotations;
        private Vector3 _currentBendAxis = Vector3.right;
        private float _currentBendAngle;
        private float _targetBendAngle;
        private float _rustleCooldown;

        public float VisibilityMultiplier => visibilityMultiplier;

        private void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            int count = transform.childCount;
            _shrubChildren = new Transform[count];
            _baseRotations = new Quaternion[count];
            for (int i = 0; i < count; i++)
            {
                _shrubChildren[i] = transform.GetChild(i);
                _baseRotations[i] = _shrubChildren[i].localRotation;
            }
        }

        private void Update()
        {
            if (_rustleCooldown > 0f) _rustleCooldown -= Time.deltaTime;

            if (Mathf.Abs(_currentBendAngle) > 0.05f || Mathf.Abs(_targetBendAngle) > 0.05f)
            {
                _currentBendAngle = Mathf.Lerp(_currentBendAngle, _targetBendAngle, Time.deltaTime * 6.5f);
                _targetBendAngle = Mathf.Lerp(_targetBendAngle, 0f, Time.deltaTime * 3.8f);

                if (_shrubChildren != null)
                {
                    Quaternion bendRot = Quaternion.AngleAxis(_currentBendAngle, _currentBendAxis);
                    for (int i = 0; i < _shrubChildren.Length; i++)
                    {
                        if (_shrubChildren[i] == null) continue;
                        _shrubChildren[i].localRotation = bendRot * _baseRotations[i];
                    }
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            TriggerBend(other.transform, strong: true);
        }

        private void OnTriggerStay(Collider other)
        {
            if (_rustleCooldown > 0f) return;
            TriggerBend(other.transform, strong: false);
        }

        private void TriggerBend(Transform actor, bool strong)
        {
            if (actor == null) return;
            if (!strong && actor.gameObject.layer != 12 && actor.gameObject.layer != 9) return;

            Vector3 push = actor.forward;
            push.y = 0f;
            if (push.sqrMagnitude < 0.01f) push = transform.forward;
            push.Normalize();

            _currentBendAxis = Vector3.Cross(Vector3.up, push).normalized;
            _targetBendAngle = strong ? 18f : 11f;

            if (_rustleCooldown <= 0f)
            {
                _rustleCooldown = strong ? 0.45f : 0.65f;
                ImpactVfxSpawner.Instance.SpawnFoliageRustle(actor.position);
                if (actor.gameObject.layer == 12)
                {
                    GameEvents.RaisePlaySfx("bush_rustle", false);
                }
            }
        }
    }
}
