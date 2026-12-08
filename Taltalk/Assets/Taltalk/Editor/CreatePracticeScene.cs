using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Taltalk.Editor
{
    public static class CreatePracticeScene
    {
        [MenuItem("Taltalk/Open Practice Scene")]
        public static void Open()
        {
            const string directory = "Assets/Taltalk/Scenes";
            const string path = directory + "/FreePractice.unity";
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            {
                EditorSceneManager.OpenScene(path);
                return;
            }
            if (!AssetDatabase.IsValidFolder(directory))
                AssetDatabase.CreateFolder("Assets/Taltalk", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Free Practice", typeof(PracticeApp));
            if (!EditorSceneManager.SaveScene(scene, path)) return;
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(x => x.path == path))
            {
                scenes.Add(new EditorBuildSettingsScene(path, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
