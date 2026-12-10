using UnityEditor;
using UnityEditor.SceneManagement;

internal static class PlinkoPlayScene
{
    [InitializeOnLoadMethod]
    private static void ConfigurePlayScene()
    {
        EditorApplication.delayCall += () =>
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Plinko.unity");
            if (scene != null)
                EditorSceneManager.playModeStartScene = scene;
        };
    }
}
