using UnityEngine;
using UnityEditor;

public class RaiseTerrainCeilingPreserve : EditorWindow
{
    public Terrain[] terrains;
    public float newMaxHeight = 2000f; // set your new ceiling here

    [MenuItem("Tools/Terrain/Raise Ceiling (Preserve Heights)")]
    static void Open() => GetWindow<RaiseTerrainCeilingPreserve>("Raise Terrain Ceiling");

    void OnGUI()
    {
        EditorGUILayout.LabelField("Select one or more Terrains, or drag them below.", EditorStyles.wordWrappedLabel);
        if (GUILayout.Button("Use Selected Terrains"))
        {
            terrains = Selection.GetFiltered<Terrain>(SelectionMode.Editable | SelectionMode.ExcludePrefab);
        }
        SerializedObject so = new SerializedObject(this);
        EditorGUILayout.PropertyField(so.FindProperty("terrains"), true);
        so.ApplyModifiedProperties();

        newMaxHeight = EditorGUILayout.FloatField("New Max Height (size.y)", newMaxHeight);

        using (new EditorGUI.DisabledScope(terrains == null || terrains.Length == 0 || newMaxHeight <= 0f))
        {
            if (GUILayout.Button("Apply"))
            {
                Apply();
            }
        }

        EditorGUILayout.HelpBox(
            "This raises TerrainData.size.y but rescales the heightmap so the terrain looks identical.\n" +
            "After this, use Raise/Lower to sculpt higher only where you want.",
            MessageType.Info);
    }

    void Apply()
    {
        if (terrains == null || terrains.Length == 0)
        {
            Debug.LogError("No terrains assigned.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();

        foreach (var t in terrains)
        {
            if (!t) continue;
            var td = t.terrainData;
            if (!td) continue;

            Undo.RegisterCompleteObjectUndo(td, "Raise Terrain Ceiling (Preserve)");

            Vector3 size = td.size;
            float oldMaxY = size.y;
            float targetMaxY = newMaxHeight;
            if (Mathf.Approximately(oldMaxY, targetMaxY))
                continue;

            // 1) Read heights (normalized 0..1)
            int res = td.heightmapResolution;
            float[,] h = td.GetHeights(0, 0, res, res);

            // 2) Change ceiling
            td.size = new Vector3(size.x, targetMaxY, size.z);

            // 3) Rescale heights so world-space stays the same:
            // worldY_old = h * oldMaxY  --> want worldY_new = worldY_old
            // so h_new = worldY_old / newMaxY = h * (oldMaxY / newMaxY)
            float scale = oldMaxY / targetMaxY;
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    h[y, x] = Mathf.Clamp01(h[y, x] * scale);
                }
            }

            td.SetHeights(0, 0, h);
            Debug.Log($"Adjusted {t.name}: size.y {oldMaxY} → {targetMaxY} (visual height preserved).");
        }

        Undo.CollapseUndoOperations(group);
        EditorUtility.DisplayDialog("Done", "Ceiling raised. Terrain look preserved.\nYou can now sculpt higher where needed.", "OK");
    }
}
