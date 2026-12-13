using UnityEngine;

namespace Jigoku.Level3
{
    public sealed class MachineFire : MonoBehaviour
    {
        public Transform[] tongues;
        public Light glow;
        Vector3[] resting;

        void Awake()
        {
            resting = new Vector3[tongues.Length];
            for (int i = 0; i < tongues.Length; i++) resting[i] = tongues[i].localScale;
        }

        void Update()
        {
            float t = Time.time + transform.position.x;
            for (int i = 0; i < tongues.Length; i++)
            {
                float pulse = Mathf.PerlinNoise(i * 3.71f, t * 6);
                tongues[i].localScale = Vector3.Scale(resting[i], new Vector3(1.12f - .3f*pulse,.55f + .95f*pulse,1));
                tongues[i].localRotation = Quaternion.Euler(0,i*47, Mathf.Sin(t*6+i)*12);
            }
            glow.intensity = .7f + Mathf.PerlinNoise(0,t*7)*1.15f;
        }
    }
}