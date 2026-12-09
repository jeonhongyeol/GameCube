using UnityEditor;
using UnityEditor.SceneManagement;

namespace Taltalk.Editor
{
    public static class CreatePracticeScene
    {
        internal const string Path = "Assets/Taltalk/Scenes/Game.unity";

        [MenuItem("Taltalk/Open Game Scene")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Path);
        }
    }
}
