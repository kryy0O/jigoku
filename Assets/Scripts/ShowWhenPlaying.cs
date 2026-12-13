using UnityEngine;

// The sign is hidden on the Title, Game Over and Win screens and only shown while the game is being played
[RequireComponent(typeof(Canvas))]
public class ShowWhenPlaying : MonoBehaviour
{
    Canvas canvas;

    void Awake() => canvas = GetComponent<Canvas>();

    void Update()
    {
        var gm = GameManager.Instance;
        canvas.enabled = gm == null || gm.state == GameManager.State.Playing;
    }
}
