using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(PlinkoBoard))]
internal sealed class PlinkoBoardInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "bottom");
        serializedObject.ApplyModifiedProperties();

        var board = (PlinkoBoard)target;
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            int size = EditorGUILayout.IntSlider("Bottom Row", board.Bottom, 3, 20);
            if (size == board.Bottom) return;
            Undo.SetCurrentGroupName("Resize Plinko board");
            board.Rebuild(size, recordUndo: true);
            EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
        }
    }
}
