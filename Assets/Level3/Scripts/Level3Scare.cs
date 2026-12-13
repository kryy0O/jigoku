using System.Collections;
using UnityEngine;

namespace Jigoku.Level3
{
    public sealed class Level3Scare : MonoBehaviour
    {
        public Light corridorLight;
        public AudioSource impact;
        public Transform specimen;
        public Vector3 lungeOffset = new Vector3(-0.8f, 0f, 0f);

        float normalIntensity;
        Vector3 specimenHome;

        void Awake()
        {
            normalIntensity = corridorLight.intensity;
            specimenHome = specimen.localPosition;
        }

        public void Play()
        {
            if (impact != null) impact.Play();
            StartCoroutine(Flicker());
        }

        IEnumerator Flicker()
        {
            specimen.localPosition = specimenHome + lungeOffset;

            for (int i = 0; i < 6; i++)
            {
                corridorLight.intensity = i % 2 == 0 ? 0.12f : normalIntensity * 1.25f;
                yield return new WaitForSeconds(0.075f);
            }

            corridorLight.intensity = normalIntensity;
        }

        public void Restore()
        {
            StopAllCoroutines();
            corridorLight.intensity = normalIntensity;
            specimen.localPosition = specimenHome;
        }
    }
}
