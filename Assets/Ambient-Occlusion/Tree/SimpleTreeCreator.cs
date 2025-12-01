using UnityEngine;

public class SimpleTreeCreator : MonoBehaviour
{
    public string treeName = "SimpleTree"; // Name for the new tree prefab
    public Material verticalMaterial; // Material for the vertical Quads (sides)
    public Material horizontalMaterial; // Material for the horizontal Quads (top and bottom)

    void Start()
    {
        CreateTree(); // Call CreateTree when the scene starts
    }

    public void CreateTree()
    {
        // Create a new GameObject for the tree
        GameObject newTree = new GameObject(treeName);

        // Create two vertical Quads
        for (int i = 0; i < 2; i++)
        {
            GameObject verticalQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            verticalQuad.transform.SetParent(newTree.transform);
            verticalQuad.transform.localScale = new Vector3(1f, 1f, 1f); // Scale the quad
            verticalQuad.transform.localPosition = Vector3.zero; // Position at the center

            // Set the rotation for each vertical quad
            if (i == 0) // First vertical quad (front)
            {
                verticalQuad.transform.localRotation = Quaternion.Euler(0, 0, 0);
            }
            else // Second vertical quad (back)
            {
                verticalQuad.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }

            // Assign the vertical material to the vertical quad
            if (verticalMaterial != null)
            {
                Renderer renderer = verticalQuad.GetComponent<Renderer>();
                renderer.material = verticalMaterial; // Use the vertical material
            }
        }

        // Create two horizontal Quads
        for (int i = 0; i < 2; i++)
        {
            GameObject horizontalQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            horizontalQuad.transform.SetParent(newTree.transform);
            horizontalQuad.transform.localScale = new Vector3(1f, 1f, 1f); // Scale the horizontal quad
            horizontalQuad.transform.localPosition = Vector3.zero; // Position at the center

            // Set the rotation for each horizontal quad
            if (i == 0) // First horizontal quad (top)
            {
                horizontalQuad.transform.localRotation = Quaternion.Euler(90, 0, 0);
                horizontalQuad.transform.localPosition = new Vector3(0, 0.5f, 0); // Position above the center
            }
            else // Second horizontal quad (bottom)
            {
                horizontalQuad.transform.localRotation = Quaternion.Euler(90, 0, 0);
                horizontalQuad.transform.localPosition = new Vector3(0, -0.5f, 0); // Position below the center
            }

            // Assign the horizontal material to the horizontal quad
            if (horizontalMaterial != null)
            {
                Renderer renderer = horizontalQuad.GetComponent<Renderer>();
                renderer.material = horizontalMaterial; // Use the horizontal material
            }
        }

        // Reset position of the new tree
        newTree.transform.position = Vector3.zero;

#if UNITY_EDITOR
        // Optionally, save as prefab if you want
        string prefabPath = "Assets/" + treeName + ".prefab";
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(newTree, prefabPath);
#endif

        Debug.Log("Tree prefab created: " + treeName);
    }
}