#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(BooleanManager3D))]
public class BooleanManager3DEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var manager = (BooleanManager3D)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Edit Mode Boolean", EditorStyles.boldLabel);

        using (new EditorGUI.DisabledScope(
                   manager.MesheA == null || manager.MesheB == null))
        {
            if (GUILayout.Button("Generate Union"))
            {
                manager.ExecuteInEditor(BooleanManager3D.BooleanOperation3D.Union);
            }

            if (GUILayout.Button("Generate Intersection"))
            {
                manager.ExecuteInEditor(BooleanManager3D.BooleanOperation3D.Intersection);
            }

            if (GUILayout.Button("Generate Difference A - B"))
            {
                manager.ExecuteInEditor(BooleanManager3D.BooleanOperation3D.Difference);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Save MeshData3D Asset", EditorStyles.boldLabel);

            if (GUILayout.Button("Save Union MeshData3D"))
            {
                manager.SaveInEditor(BooleanManager3D.BooleanOperation3D.Union);
            }

            if (GUILayout.Button("Save Intersection MeshData3D"))
            {
                manager.SaveInEditor(BooleanManager3D.BooleanOperation3D.Intersection);
            }

            if (GUILayout.Button("Save Difference MeshData3D"))
            {
                manager.SaveInEditor(BooleanManager3D.BooleanOperation3D.Difference);
            }

            if (GUILayout.Button("Generate Debug Mesh A / B"))
            {
                manager.ExecuteDebugInEditor();
            }
        }
    }
}

#endif
