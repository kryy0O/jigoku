using UnityEngine;
using UnityEngine.UI;

// Full-screen colour flash (red when hurt, gold at checkpoints).
// You don't need to add this to the scene: it creates itself the first time it's used.
// Call from anywhere: ScreenFlash.Flash(Color.red, 0.5f);
public class ScreenFlash : MonoBehaviour
{
    static ScreenFlash inst;
    Image img;
    Color color;
    float duration, t = 1f;

    public static void Flash(Color c, float seconds)
    {
        if (inst == null)
        {
            var go = new GameObject("ScreenFlash");
            inst = go.AddComponent<ScreenFlash>();
            inst.Build();
        }
        inst.color = c;
        inst.duration = Mathf.Max(0.05f, seconds);
        inst.t = 0f;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        var imgGo = new GameObject("Flash");
        imgGo.transform.SetParent(transform, false);
        img = imgGo.AddComponent<Image>();
        img.raycastTarget = false;           // never blocks buttons
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        img.color = Color.clear;
    }

    void Update()
    {
        if (img == null || t >= 1f) return;
        t += Time.unscaledDeltaTime / duration;
        var c = color;
        c.a = color.a * (1f - Mathf.Clamp01(t));
        img.color = c;
    }
}
