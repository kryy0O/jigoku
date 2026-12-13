using UnityEngine;

namespace Jigoku.Level3
{
    public sealed class RotatingBeacon : MonoBehaviour
    {
        public float degreesPerSecond = 110f;

        void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.Self);
    }
}
