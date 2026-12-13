using UnityEngine;

namespace Jigoku.Level3
{
    /// <summary>
    /// Anything the player can press E on (doors, levers, buttons).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Called when the player presses the interact key while looking at this.</summary>
        void Interact(GameObject interactor);

        /// <summary>Text shown on screen while the player looks at this, e.g. "Open door".</summary>
        string GetPrompt(GameObject interactor);
    }
}
