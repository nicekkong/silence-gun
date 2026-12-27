using System.Collections.Generic;
using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.AI
{
    public class StealthAlertManager : MonoBehaviour
    {
        private static StealthAlertManager _instance;
        private readonly List<EnemyStealthAgent> _agents = new List<EnemyStealthAgent>(16);
        private AlertStage _globalStage = AlertStage.Patrol;
        private float _checkTimer;

        public static StealthAlertManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<StealthAlertManager>();
                }
                return _instance;
            }
        }

        public AlertStage GlobalStage => _globalStage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public void Register(EnemyStealthAgent agent)
        {
            if (agent != null && !_agents.Contains(agent))
            {
                _agents.Add(agent);
            }
        }

        public void Unregister(EnemyStealthAgent agent)
        {
            _agents.Remove(agent);
        }

        public void TriggerGlobalAlert(Vector3 lastKnownPlayerPos)
        {
            for (int i = 0; i < _agents.Count; i++)
            {
                if (_agents[i] != null && _agents[i].IsAlive)
                {
                    _agents[i].ForceEnterAlert(lastKnownPlayerPos);
                }
            }
            SetGlobalStage(AlertStage.Alert);
        }

        public void BroadcastSearchNear(Vector3 point, float radius)
        {
            float rSq = radius * radius;
            for (int i = 0; i < _agents.Count; i++)
            {
                EnemyStealthAgent a = _agents[i];
                if (a == null || !a.IsAlive) continue;
                if ((a.transform.position - point).sqrMagnitude <= rSq)
                {
                    a.NotifyCorpseOrSquadAlert(point);
                }
            }
        }

        private void Update()
        {
            _checkTimer += Time.deltaTime;
            if (_checkTimer < 0.25f) return;
            _checkTimer = 0f;

            AlertStage highest = AlertStage.Patrol;
            for (int i = 0; i < _agents.Count; i++)
            {
                EnemyStealthAgent a = _agents[i];
                if (a == null || !a.IsAlive) continue;
                if ((int)a.CurrentStage > (int)highest)
                {
                    highest = a.CurrentStage;
                }
            }

            SetGlobalStage(highest);
        }

        private void SetGlobalStage(AlertStage stage)
        {
            if (_globalStage == stage) return;
            _globalStage = stage;
            GameEvents.RaiseGlobalAlertStageChanged(_globalStage);
        }
    }
}
