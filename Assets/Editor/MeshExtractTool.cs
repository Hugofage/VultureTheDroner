using UnityEngine;
using UnityEditor;
using System.IO;

public class MeshExtractorTool
{
    [MenuItem("Assets/Extract Mesh from FBX", true)]
    private static bool ValidateExtractMesh()
    {
        return Selection.activeObject is GameObject;
    }

    [MenuItem("Assets/Extract Mesh from FBX")]
    private static void ExtractMesh()
    {
        GameObject selectedFBX = Selection.activeObject as GameObject;

        if (selectedFBX == null)
        {
            Debug.LogError("Please select an FBX prefab in the Project window.");
            return;
        }

        MeshFilter meshFilter = selectedFBX.GetComponentInChildren<MeshFilter>();

        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            Debug.LogError("No MeshFilter with mesh found in selected FBX prefab.");
            return;
        }

        Mesh sourceMesh = meshFilter.sharedMesh;

        // Create output folder if it doesn't exist
        string folderPath = "Assets/ExtractedMeshes";
        if (!AssetDatabase.IsValidFolder(folderPath))
            AssetDatabase.CreateFolder("Assets", "ExtractedMeshes");

        // Save the mesh
        string assetPath = $"{folderPath}/{sourceMesh.name}_EXTRACTED.asset";
        AssetDatabase.CreateAsset(Object.Instantiate(sourceMesh), assetPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"✅ Mesh '{sourceMesh.name}' extracted and saved to: {assetPath}");
    }
}
