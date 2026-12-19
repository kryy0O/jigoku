using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Jigoku.Level3;

// Tools > JIGOKU > Build Zombie From Mixamo
// Turns a Mixamo character + its zombie animations into a working zombie for Level 3:
//   1. puts the files in Assets/JIGOKU_Zombie/ (character FBX "with skin" + animation FBXs "without skin")
//   2. sets them all to Humanoid, loops idle/walk/run
//   3. builds an Animator Controller with the parameters the team's ZombieAI already drives (Speed, Attack, Die)
//   4. copies the team's zombie prefab, swaps the body for the new model, and adds it to every ZombieSpawner
// Animation files are found by name: idle, walk, run, attack/punch/bite, death/dying/die.
public static class JigokuZombieBuilder
{
    const string Folder = "Assets/JIGOKU_Zombie";

    [MenuItem("Tools/JIGOKU/Build Zombie From Mixamo")]
    static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
        {
            AssetDatabase.CreateFolder("Assets", "JIGOKU_Zombie");
            EditorUtility.DisplayDialog("JIGOKU zombie builder",
                "I made the folder Assets/JIGOKU_Zombie.\n\nPut your Mixamo files in it:\n• the zombie character (FBX for Unity, With Skin)\n• animations Without Skin: Zombie Idle, Zombie Walk, Zombie Running, Zombie Attack, Zombie Death\n\nThen run this menu again.", "OK");
            EditorUtility.RevealInFinder(Folder);
            return;
        }

        var fbxs = AssetDatabase.FindAssets("t:Model", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath)
                                .Where(p => p.ToLowerInvariant().EndsWith(".fbx")).ToList();
        if (fbxs.Count == 0) { EditorUtility.DisplayDialog("JIGOKU zombie builder", "No .fbx files in " + Folder + " yet.", "OK"); return; }

        // character = the FBX with the most mesh
        string character = fbxs.OrderByDescending(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<Mesh>().Sum(m => m.vertexCount)).First();
        if (AssetDatabase.LoadAllAssetsAtPath(character).OfType<Mesh>().Count() == 0)
        { EditorUtility.DisplayDialog("JIGOKU zombie builder", "None of the FBX files has a body. Download the character once 'With Skin'.", "OK"); return; }

        // 1) rig: Humanoid everywhere, animations use the character's avatar
        var ci = (ModelImporter)AssetImporter.GetAtPath(character);
        if (ci.animationType != ModelImporterAnimationType.Human || ci.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            ci.animationType = ModelImporterAnimationType.Human;
            ci.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            ci.SaveAndReimport();
        }
        var avatar = AssetDatabase.LoadAllAssetsAtPath(character).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isHuman)
        { EditorUtility.DisplayDialog("JIGOKU zombie builder", "Unity couldn't make a Humanoid avatar for " + Path.GetFileName(character) + ". Re-download it from Mixamo as 'FBX for Unity', T-pose.", "OK"); return; }

        var clips = new Dictionary<string, AnimationClip>();
        foreach (var p in fbxs)
        {
            string kind = Kind(Path.GetFileNameWithoutExtension(p));
            if (kind == null) continue;
            var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            if (p != character)
            {
                mi.animationType = ModelImporterAnimationType.Human;
                mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                mi.sourceAvatar = avatar;
            }
            var defs = mi.defaultClipAnimations;
            if (defs.Length > 0)
            {
                bool loop = kind == "idle" || kind == "walk" || kind == "run";
                foreach (var d in defs)
                {
                    d.loopTime = loop;
                    d.lockRootRotation = true; d.keepOriginalOrientation = true;
                    d.lockRootHeightY = true; d.keepOriginalPositionY = true;
                    d.lockRootPositionXZ = loop; d.keepOriginalPositionXZ = true;
                }
                mi.clipAnimations = defs;
            }
            mi.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip != null && !clips.ContainsKey(kind)) clips[kind] = clip;
        }
        if (!clips.ContainsKey("walk") && !clips.ContainsKey("run"))
        { EditorUtility.DisplayDialog("JIGOKU zombie builder", "I need at least a walk or run animation (file name containing 'walk' or 'run').", "OK"); return; }

        // 2) animator controller with Speed / Attack / Die
        string ctrlPath = Folder + "/Zombie_Animator.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var locoState = ctrl.CreateBlendTreeInController("Move", out BlendTree tree, 0);
        tree.blendParameter = "Speed";
        tree.blendType = BlendTreeType.Simple1D;
        tree.useAutomaticThresholds = false;
        var walk = clips.ContainsKey("walk") ? clips["walk"] : clips["run"];
        var run = clips.ContainsKey("run") ? clips["run"] : clips["walk"];
        tree.AddChild(clips.ContainsKey("idle") ? clips["idle"] : walk, 0f);
        tree.AddChild(walk, 0.9f);
        tree.AddChild(run, 3.5f);
        sm.defaultState = locoState;

        if (clips.TryGetValue("attack", out var atk))
        {
            var a = sm.AddState("Attack"); a.motion = atk;
            var to = sm.AddAnyStateTransition(a); to.AddCondition(AnimatorConditionMode.If, 0, "Attack"); to.duration = 0.1f; to.canTransitionToSelf = false;
            var back = a.AddTransition(locoState); back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.15f;
        }
        if (clips.TryGetValue("death", out var die))
        {
            var d = sm.AddState("Death"); d.motion = die;
            var to = sm.AddAnyStateTransition(d); to.AddCondition(AnimatorConditionMode.If, 0, "Die"); to.duration = 0.1f; to.canTransitionToSelf = false;
        }
        AssetDatabase.SaveAssets();

        // 3) prefab: copy of the team's zombie with the new body
        var spawner = Object.FindFirstObjectByType<ZombieSpawner>(FindObjectsInactive.Include);
        GameObject basePrefab = spawner != null ? spawner.zombiePrefab : null;
        if (basePrefab == null)
        {
            var g = AssetDatabase.FindAssets("Whiteclown Infected t:Prefab").FirstOrDefault();
            if (g != null) basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
        }
        if (basePrefab == null) { EditorUtility.DisplayDialog("JIGOKU zombie builder", "Couldn't find the team's zombie prefab (open lvl123 first).", "OK"); return; }

        string name = Path.GetFileNameWithoutExtension(character);
        string prefabPath = Folder + "/Zombie_" + name + ".prefab";
        AssetDatabase.DeleteAsset(prefabPath);
        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(basePrefab), prefabPath);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            // remove the old body (everything except sound objects) and its walk scripts
            foreach (Transform child in root.transform.Cast<Transform>().ToList())
                if (child.GetComponentInChildren<AudioSource>(true) == null) Object.DestroyImmediate(child.gameObject);
            foreach (var mb in root.GetComponents<MonoBehaviour>())
                if (mb != null && !(mb is ZombieAI)) Object.DestroyImmediate(mb);
            foreach (var an in root.GetComponents<Animator>()) Object.DestroyImmediate(an);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(character), root.transform);
            model.name = "Body";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            // scale to ~1.85 m tall
            var rs = model.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f) model.transform.localScale *= 1.85f / b.size.y;
            }
            var animator = model.GetComponent<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            var ai = root.GetComponent<ZombieAI>();
            if (ai != null) ai.animator = animator;
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        var newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

        // 4) add it to every spawner in the open scene
        int n = 0;
        foreach (var sp in Object.FindObjectsByType<ZombieSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var list = (sp.variants ?? new GameObject[0]).Where(v => v != null).ToList();
            if (list.Contains(newPrefab)) continue;
            Undo.RecordObject(sp, "Add zombie variant");
            list.Add(newPrefab);
            sp.variants = list.ToArray();
            EditorUtility.SetDirty(sp);
            if (PrefabUtility.IsPartOfPrefabInstance(sp)) PrefabUtility.RecordPrefabInstancePropertyModifications(sp);
            n++;
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
        Selection.activeObject = newPrefab;
        EditorGUIUtility.PingObject(newPrefab);
        EditorUtility.DisplayDialog("JIGOKU zombie builder",
            "New zombie: " + prefabPath + "\nAnimations: " + string.Join(", ", clips.Keys) + "\nAdded to " + n + " spawner(s): it now spawns alternating with the clown zombie.\n\nSave the scene (Ctrl/Cmd+S) and press Play.", "Nice");
    }

    static bool W(string n, string w) => System.Text.RegularExpressions.Regex.IsMatch(n, @"\b" + w);

    static string Kind(string fileName)
    {
        string n = fileName.ToLowerInvariant().Replace('_', ' ').Replace('-', ' ');
        if (W(n, "death") || W(n, "dying") || W(n, "die\\b") || W(n, "dead")) return "death";
        if (W(n, "attack") || W(n, "punch") || W(n, "bite") || W(n, "biting") || W(n, "scratch")) return "attack";
        if (W(n, "run") || W(n, "sprint")) return "run";
        if (W(n, "walk")) return "walk";
        if (W(n, "idle")) return "idle";
        return null;
    }
}
