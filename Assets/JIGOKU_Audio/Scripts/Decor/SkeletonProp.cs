using UnityEngine;

// A warning skeleton built from simple shapes: the remains of someone the trap already got.
// Lying on its back along +Z (skull at the +Z end). Optional: charred black (flame jets),
// one arm reaching forward (lava), a scorch mark underneath.
public static class SkeletonProp
{
    public static Transform Spawn(Transform parent, Vector3 localPos, float localYaw, bool charred, bool reach, bool scorch)
    {
        var root = new GameObject("Warning skeleton").transform;
        root.SetParent(parent, false);
        root.localPosition = localPos;
        root.localRotation = Quaternion.Euler(0, localYaw, 0);
        // keep real size even if the trap is scaled
        Vector3 ls = parent.lossyScale;
        root.localScale = new Vector3(1f / Mathf.Max(0.001f, ls.x), 1f / Mathf.Max(0.001f, ls.y), 1f / Mathf.Max(0.001f, ls.z));

        var bone = charred ? JigokuMats.Get(new Color(0.09f, 0.08f, 0.07f), 0.15f)
                           : JigokuMats.Get(new Color(0.82f, 0.78f, 0.66f), 0.35f);
        var dark = JigokuMats.Get(new Color(0.02f, 0.015f, 0.01f), 0.1f);
        var C = PrimitiveType.Capsule; var S = PrimitiveType.Sphere; var Y = PrimitiveType.Cylinder; var B = PrimitiveType.Cube;

        if (scorch)
            JigokuMats.Part(Y, root, new Vector3(0, 0.005f, 0.2f), new Vector3(1.6f, 0.005f, 2.0f), JigokuMats.Get(new Color(0.03f, 0.025f, 0.02f), 0.05f), null, false, "Scorch mark");

        // skull, slightly turned to the side
        var skull = JigokuMats.Pivot(root, new Vector3(0, 0.1f, 0.8f), "Skull");
        skull.localRotation = Quaternion.Euler(-20f, Random.Range(-35f, 35f), Random.Range(-20f, 20f));
        JigokuMats.Part(S, skull, Vector3.zero, new Vector3(0.19f, 0.17f, 0.22f), bone);
        JigokuMats.Part(S, skull, new Vector3(-0.045f, 0.06f, 0.07f), Vector3.one * 0.055f, dark, null, false, "Eye socket");
        JigokuMats.Part(S, skull, new Vector3(0.045f, 0.06f, 0.07f), Vector3.one * 0.055f, dark, null, false, "Eye socket");
        JigokuMats.Part(S, skull, new Vector3(0, 0.07f, 0.0f), new Vector3(0.025f, 0.03f, 0.02f), dark, new Vector3(0, 0, 0), false, "Nose hole");
        JigokuMats.Part(B, skull, new Vector3(0, 0.02f, -0.1f), new Vector3(0.12f, 0.035f, 0.06f), bone, new Vector3(25, 0, 0), false, "Jaw");
        JigokuMats.Part(B, skull, new Vector3(0, 0.035f, -0.085f), new Vector3(0.1f, 0.012f, 0.02f), dark, new Vector3(25, 0, 0), false, "Teeth gap");

        // spine
        for (int i = 0; i < 7; i++)
            JigokuMats.Part(Y, root, new Vector3(0, 0.05f, 0.08f + i * 0.08f), new Vector3(0.045f, 0.025f, 0.045f), bone, new Vector3(90, 0, 0), false, "Vertebra");
        // ribs: pairs of curved-ish bones around the spine
        for (int i = 0; i < 4; i++)
        {
            float z = 0.36f + i * 0.07f;
            foreach (float side in new[] { -1f, 1f })
            {
                JigokuMats.Part(C, root, new Vector3(side * 0.09f, 0.08f, z), new Vector3(0.025f, 0.08f, 0.025f), bone, new Vector3(0, 0, side * 70f), false, "Rib");
                JigokuMats.Part(C, root, new Vector3(side * 0.16f, 0.05f, z), new Vector3(0.022f, 0.05f, 0.022f), bone, new Vector3(0, 0, side * 140f), false, "Rib end");
            }
        }
        // pelvis
        JigokuMats.Part(S, root, new Vector3(0, 0.06f, 0f), new Vector3(0.24f, 0.07f, 0.13f), bone, null, false, "Pelvis");
        // legs (one bent)
        JigokuMats.Part(C, root, new Vector3(-0.09f, 0.04f, -0.24f), new Vector3(0.045f, 0.22f, 0.045f), bone, new Vector3(90, 5, 0), false, "Thigh");
        JigokuMats.Part(C, root, new Vector3(-0.11f, 0.04f, -0.66f), new Vector3(0.04f, 0.2f, 0.04f), bone, new Vector3(90, -3, 0), false, "Shin");
        JigokuMats.Part(C, root, new Vector3(0.12f, 0.04f, -0.22f), new Vector3(0.045f, 0.22f, 0.045f), bone, new Vector3(90, -20, 0), false, "Thigh");
        JigokuMats.Part(C, root, new Vector3(0.3f, 0.04f, -0.55f), new Vector3(0.04f, 0.2f, 0.04f), bone, new Vector3(90, 40, 0), false, "Shin");
        // arms
        JigokuMats.Part(C, root, new Vector3(-0.24f, 0.04f, 0.5f), new Vector3(0.035f, 0.15f, 0.035f), bone, new Vector3(90, 30, 0), false, "Upper arm");
        JigokuMats.Part(C, root, new Vector3(-0.36f, 0.04f, 0.3f), new Vector3(0.03f, 0.13f, 0.03f), bone, new Vector3(90, -10, 0), false, "Forearm");
        if (reach)
        {
            // right arm stretched past the head, toward whatever killed it
            JigokuMats.Part(C, root, new Vector3(0.18f, 0.04f, 0.78f), new Vector3(0.035f, 0.15f, 0.035f), bone, new Vector3(90, 10, 0), false, "Upper arm");
            JigokuMats.Part(C, root, new Vector3(0.22f, 0.04f, 1.06f), new Vector3(0.03f, 0.13f, 0.03f), bone, new Vector3(90, 5, 0), false, "Forearm");
            for (int f = 0; f < 4; f++)
                JigokuMats.Part(C, root, new Vector3(0.18f + f * 0.025f, 0.03f, 1.24f), new Vector3(0.012f, 0.04f, 0.012f), bone, new Vector3(90, -10 + f * 7, 0), false, "Finger");
        }
        else
        {
            JigokuMats.Part(C, root, new Vector3(0.24f, 0.04f, 0.5f), new Vector3(0.035f, 0.15f, 0.035f), bone, new Vector3(90, -30, 0), false, "Upper arm");
            JigokuMats.Part(C, root, new Vector3(0.33f, 0.04f, 0.25f), new Vector3(0.03f, 0.13f, 0.03f), bone, new Vector3(90, 20, 0), false, "Forearm");
        }
        return root;
    }
}
