using UnityEngine;

namespace SilenceGun.Environment
{
    public class SlowRotator : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 26f;

        private void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
