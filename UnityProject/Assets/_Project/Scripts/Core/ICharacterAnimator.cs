using UnityEngine;

namespace SilenceGun.Core
{
    public interface ICharacterAnimator
    {
        void SetExternalState(float moveSpeed, bool crouching, bool inCover, bool alerted);
        void TriggerAssassinationLunge();
        void SetAlive(bool alive, Vector3 impactDirection);
    }
}
