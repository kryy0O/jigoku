using UnityEngine;
using Jigoku.Level3;

// Makes the Level 3 doors and gates sound heavier: an extra metal-gate rattle (sliding) or
// big wooden creak (swinging) on top of the door's own sound, plus a puff of dust.
public class DoorSFX : MonoBehaviour
{
    Door door;
    bool wasOpen;

    void Start()
    {
        door = GetComponent<Door>();
        if (door == null) { enabled = false; return; }
        wasOpen = door.IsOpen;
    }

    void Update()
    {
        if (door.IsOpen == wasOpen) return;
        wasOpen = door.IsOpen;
        var sm = SoundManager.Instance;
        if (sm == null) return;
        bool slide = door.motion == Door.MotionType.Slide;
        sm.PlayAt(slide ? sm.doorMetalGate : sm.doorWoodHeavy, transform.position, wasOpen ? 1f : 0.7f, 28f);
        if (wasOpen) BurstFX.Dust(transform.position, 0.7f);
    }
}
