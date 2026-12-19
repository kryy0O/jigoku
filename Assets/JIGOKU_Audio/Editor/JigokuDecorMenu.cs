using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > JIGOKU > Traps & Dolls
//   Place in scene (auto): puts the automatic traps & dolls INTO the scene so you can move / delete them.
//                          (If you don't, they still appear automatically when you press Play.)
//   Add one ... : adds a single trap / doll where the Scene view is looking.
//   Remove all : deletes the placed ones (Play will auto-place them again unless you turn that off).
public static class JigokuDecorMenu
{
    const string M = "Tools/JIGOKU/Traps & Dolls/";

    [MenuItem(M + "Place in scene (auto)", false, 1)]
    static void PlaceAll()
    {
        if (GameObject.Find(JigokuDecor.RootName) != null)
        { EditorUtility.DisplayDialog("JIGOKU", "Already placed (\"" + JigokuDecor.RootName + "\" is in the Hierarchy). Remove it first to place again.", "OK"); return; }
        var root = JigokuDecor.Place();
        Undo.RegisterCreatedObjectUndo(root, "Place traps & dolls");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeObject = root;
        EditorUtility.DisplayDialog("JIGOKU", "Placed " + root.transform.childCount + " traps & dolls.\nThey're under \"" + JigokuDecor.RootName + "\" in the Hierarchy: move, rotate or delete any of them.\n\nSave the scene (Ctrl/Cmd+S).", "OK");
    }

    [MenuItem(M + "Remove all", false, 2)]
    static void RemoveAll()
    {
        var root = GameObject.Find(JigokuDecor.RootName);
        if (root != null) { Undo.DestroyObjectImmediate(root); EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene()); }
    }

    [MenuItem(M + "Turn OFF auto-placing at Play", false, 3)]
    static void AutoOff()
    {
        if (GameObject.Find(JigokuDecor.RootName) == null)
        {
            var empty = new GameObject(JigokuDecor.RootName);
            Undo.RegisterCreatedObjectUndo(empty, "No traps");
            EditorSceneManager.MarkSceneDirty(empty.scene);
        }
        EditorUtility.DisplayDialog("JIGOKU", "Done: an (empty) \"" + JigokuDecor.RootName + "\" object tells the game not to auto-place. Delete it to turn auto-placing back on. Save the scene.", "OK");
    }

    [MenuItem(M + "Add one/Cymbal Monkey", false, 20)] static void Monkey() => AddAtView("Cymbal Monkey", go => go.AddComponent<SoundDoll>().kind = SoundDoll.Kind.CymbalMonkey, false);
    [MenuItem(M + "Add one/Toy Dino", false, 21)] static void Dino() => AddAtView("Toy Dino", go => go.AddComponent<SoundDoll>().kind = SoundDoll.Kind.ToyDino, false);
    [MenuItem(M + "Add one/Lava Jump", false, 22)] static void Lava() => AddAtView("Lava Jump", go => go.AddComponent<LavaJumpTrap>(), false);
    [MenuItem(M + "Add one/Spike Wall (look at a wall)", false, 23)] static void Spike() => AddAtView("Spike Wall", go => go.AddComponent<SpikeWallTrap>(), true);
    [MenuItem(M + "Add one/Flame Jet (look at a wall)", false, 24)] static void Flame() => AddAtView("Flame Jet", go => go.AddComponent<FlameJetTrap>(), true);

    static void AddAtView(string name, System.Action<GameObject> setup, bool onWall)
    {
        var view = SceneView.lastActiveSceneView;
        if (view == null) { EditorUtility.DisplayDialog("JIGOKU", "Open the Scene view first.", "OK"); return; }
        Physics.SyncTransforms();
        var cam = view.camera.transform;
        var go = new GameObject(name);
        if (Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (onWall && Mathf.Abs(hit.normal.y) < 0.5f)
            {
                Vector3 n = hit.normal; n.y = 0; n.Normalize();
                Vector3 floor = Physics.Raycast(hit.point + n * 0.3f, Vector3.down, out RaycastHit f, 10f, ~0, QueryTriggerInteraction.Ignore) ? f.point : hit.point;
                go.transform.position = new Vector3(hit.point.x, floor.y, hit.point.z) + n * 0.02f;
                go.transform.rotation = Quaternion.LookRotation(n, Vector3.up);
            }
            else
            {
                go.transform.position = hit.point;
                Vector3 f = -cam.forward; f.y = 0;
                go.transform.rotation = f.sqrMagnitude > 0.01f ? Quaternion.LookRotation(f.normalized) : Quaternion.identity;
            }
        }
        else go.transform.position = view.pivot;

        var parent = GameObject.Find(JigokuDecor.RootName);
        if (parent == null) { parent = new GameObject(JigokuDecor.RootName); Undo.RegisterCreatedObjectUndo(parent, "Traps root"); }
        go.transform.SetParent(parent.transform, true);
        setup(go);
        Undo.RegisterCreatedObjectUndo(go, "Add " + name);
        Selection.activeObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }
}
