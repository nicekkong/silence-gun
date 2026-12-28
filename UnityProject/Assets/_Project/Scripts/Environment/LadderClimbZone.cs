using UnityEngine;
using SilenceGun.Core;

namespace SilenceGun.Environment
{
    public class LadderClimbZone : MonoBehaviour, IContextInteractable
    {
        [SerializeField] private Vector3 bottomPointLocal = Vector3.zero;
        [SerializeField] private Vector3 topPointLocal = new Vector3(0f, 6.32f, 0f);
        [SerializeField] private float triggerRadius = 2.4f;
        [SerializeField] private bool isTopExit;

        public string InteractionPrompt => isTopExit ? "[하강] 망루 사다리 내려가기" : "[등반] 망루 사다리 오르기";
        public int InteractionPriority => 70;

        public void Configure(Vector3 worldBottom, Vector3 worldTop, bool topExit, float radius = 2.4f)
        {
            bottomPointLocal = transform.InverseTransformPoint(worldBottom);
            topPointLocal = transform.InverseTransformPoint(worldTop);
            isTopExit = topExit;
            triggerRadius = radius;
        }

        public bool CanInteract(Transform actor)
        {
            if (actor == null) return false;
            Vector3 anchor = isTopExit ? transform.TransformPoint(topPointLocal) : transform.TransformPoint(bottomPointLocal);
            return Vector3.Distance(actor.position, anchor) <= triggerRadius;
        }

        public void Interact(Transform actor)
        {
            ILadderClimber climber = actor != null ? actor.GetComponent<ILadderClimber>() : null;
            if (climber == null) return;
            Vector3 bot = transform.TransformPoint(bottomPointLocal);
            Vector3 top = transform.TransformPoint(topPointLocal);
            climber.BeginLadderClimb(bot, top, climbUp: !isTopExit, transform.forward);
        }
    }
}
