using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BullSpineTest))]
public class BullSpineTestEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var bullTest = (BullSpineTest)target;
        using (new EditorGUI.DisabledScope(!bullTest.CanPlay))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Play Idle")) bullTest.PlayIdle();
            if (GUILayout.Button("Play Trigger")) bullTest.PlayTrigger();
            if (GUILayout.Button("Stop")) bullTest.Stop();
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to test the Bull clips.", MessageType.Info);
        }
        else if (!bullTest.CanPlay)
        {
            EditorGUILayout.HelpBox("Assign an active Bull SkeletonGraphic with valid skeleton data.", MessageType.Warning);
        }
    }
}
