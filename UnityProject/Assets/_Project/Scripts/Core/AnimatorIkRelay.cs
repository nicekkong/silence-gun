using UnityEngine;

namespace SilenceGun.Core
{
    /// <summary>
    /// Attached directly to the child Animator GameObject so Unity invokes OnAnimatorIK
    /// and forwards it to the parent HumanoidRifleAnimator controller.
    /// Extracted to its own script file so Unity serializes a proper asset MonoScript GUID
    /// instead of an inline scene MonoScript (preventing missing-script warnings in builds).
    /// </summary>
    public class AnimatorIkRelay : MonoBehaviour
    {
        [SerializeField] private HumanoidRifleAnimator target;

        public void Bind(HumanoidRifleAnimator owner)
        {
            target = owner;
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (target != null)
                target.HandleAnimatorIK(layerIndex);
        }
    }
}
