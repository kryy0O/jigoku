using UnityEngine;

namespace Jigoku.Level3
{
    [ExecuteAlways, RequireComponent(typeof(TextMesh))]
    public sealed class LabSign : MonoBehaviour
    {
        MaterialPropertyBlock properties;

        void OnEnable()
        {
            Font.textureRebuilt += BindAtlas;
            BindAtlas(GetComponent<TextMesh>().font);
        }

        void OnDisable() => Font.textureRebuilt -= BindAtlas;

        void BindAtlas(Font font)
        {
            if (font == null || font != GetComponent<TextMesh>().font) return;
            if (properties == null) properties = new MaterialPropertyBlock();
            properties.SetTexture("_MainTex", font.material.mainTexture ?? Texture2D.whiteTexture);
            GetComponent<MeshRenderer>().SetPropertyBlock(properties);
        }
    }
}
