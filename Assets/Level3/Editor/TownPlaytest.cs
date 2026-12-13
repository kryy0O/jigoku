using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Jigoku.Level3.Editor
{
    [InitializeOnLoad]
    public static class TownPlaytest
    {
        const string Previous = "Ashford.PreviousStartScene";

        const string SharedScene = "Assets/Level1/Scenes/Level1.unity";
        const string StartLevel = "Ashford.TestStartLevel";

        static TownPlaytest()
        {
            SceneManager.sceneLoaded += PlaceTestPlayer;
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseInt(StartLevel);
                string path = SessionState.GetString(Previous, "<unused>");
                if (path == "<unused>") return;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                SessionState.EraseString(Previous);
            };
        }

        // sceneLoaded runs before Start, so the controller records this as its restart point.
        static void PlaceTestPlayer(Scene scene, LoadSceneMode mode)
        {
            int level = SessionState.GetInt(StartLevel, 0);
            if (scene.path != SharedScene || level == 0) return;
            SessionState.EraseInt(StartLevel);
            var player = GameObject.FindGameObjectWithTag("Player");
            if (!player || !player.TryGetComponent(out CharacterController controller)) return;
            Physics.SyncTransforms();

            Vector3 position;
            if (level == 3)
            {
                var town = Object.FindFirstObjectByType<Level3Encounter>();
                if (!town) return;
                position = town.arrival.position;
                player.transform.rotation = town.arrival.rotation;
            }
            else
            {
                var floor = GameObject.Find("FinalPlatform").GetComponent<BoxCollider>().bounds;
                position = floor.center;
                position.y = floor.max.y;
            }
            position.y += player.transform.position.y - controller.bounds.min.y + controller.skinWidth;
            controller.enabled = false;
            player.transform.position = position;
            controller.enabled = true;
            Physics.SyncTransforms();
        }

        [MenuItem("Tools/Play From Level 2")]
        public static void PlayLevelTwo() => PlayScene(2);

        [MenuItem("Tools/Play From Level 3")]
        public static void PlayTown() => PlayScene(3);

        static void PlayScene(int level)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SharedScene);
            if (scene == null) return;
            SessionState.SetInt(StartLevel, level);
            SessionState.SetString(Previous, AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = scene;
            EditorApplication.EnterPlaymode();
        }
    }
}

