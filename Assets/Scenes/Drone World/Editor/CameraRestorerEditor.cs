using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CameraRestorer))]
public class CameraRestorerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        CameraRestorer restorer = (CameraRestorer)target;

        GUILayout.Space(10);
        if (GUILayout.Button("Reset Camera to Scene Position"))
        {
            restorer.ResetCameraToScenePosition();
        }
    }
}
