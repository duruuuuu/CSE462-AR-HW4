using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(RayCaster))]
public class RayCasterEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        RayCaster rayCaster = (RayCaster)target;

        GUILayout.Space(10);

        if (GUILayout.Button("Render Scene", GUILayout.Height(40)))
        {
            rayCaster.RenderScene();
        }
    }
}