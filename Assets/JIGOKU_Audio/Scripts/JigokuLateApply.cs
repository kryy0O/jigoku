using UnityEngine;

// Applies the horror walls once more after every other script has started
// (in case something else set materials during start-up).
public class JigokuLateApply : MonoBehaviour
{
    void Start() { Invoke(nameof(Again), 0.5f); }
    void Again() { JigokuWalls.Apply(); }
}
