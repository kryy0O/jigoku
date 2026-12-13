using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Jigoku.Level3
{
    /// <summary>
    /// Put this on the Player. Holds key IDs like "RedKey" picked up with KeyPickup.
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        public UnityEvent<string> onKeyAdded;

        readonly HashSet<string> keys = new HashSet<string>();

        public bool HasKey(string keyId) => !string.IsNullOrEmpty(keyId) && keys.Contains(keyId);

        public void AddKey(string keyId, string displayName = null)
        {
            if (string.IsNullOrEmpty(keyId)) return;
            if (keys.Add(keyId))
            {
                onKeyAdded?.Invoke(keyId);

                if (GameManager.Instance != null)
                    GameManager.Instance.ShowHint($"Picked up {(string.IsNullOrEmpty(displayName) ? keyId : displayName)}", 2.5f);
            }
        }

        public void RemoveKey(string keyId)
        {
            keys.Remove(keyId);
            if (GameManager.Instance != null) GameManager.Instance.ClearHint();
        }

        public void ClearKeys() => keys.Clear();
    }
}