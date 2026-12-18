using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(PlinkoPhysicsBoard))]
public sealed class TrackInspector : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var physics = (PlinkoPhysicsBoard)target;
        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Пересчитать треки"))
            {
                Undo.RecordObject(physics, "Пересчитать треки");
                physics.Prepare(true);
                EditorSceneManager.MarkSceneDirty(physics.gameObject.scene);
            }
        }
        if (physics.Bank?.groups?.Length > 0)
            EditorGUILayout.HelpBox(physics.Bank.Report, MessageType.Info);
    }
}
