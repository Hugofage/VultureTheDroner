using UnityEngine;

public class MeshCombiner : MonoBehaviour
{
    void Start()
    {
        CombineMeshes();
    }

    void CombineMeshes()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        MeshRenderer[] meshRenderers = GetComponentsInChildren<MeshRenderer>();

        if (meshFilters.Length == 0 || meshRenderers.Length == 0)
        {
            Debug.LogWarning("No MeshFilters or MeshRenderers found.");
            return;
        }

        // Create a list of materials to use for the combined mesh
        Material[] materials = new Material[meshRenderers.Length];
        for (int i = 0; i < meshRenderers.Length; i++)
        {
            materials[i] = meshRenderers[i].sharedMaterial;
        }

        // Create CombineInstances
        CombineInstance[] combine = new CombineInstance[meshFilters.Length];
        int materialIndex = 0;

        for (int i = 0; i < meshFilters.Length; i++)
        {
            combine[i].mesh = meshFilters[i].sharedMesh;
            combine[i].transform = meshFilters[i].transform.localToWorldMatrix;

            // Check if the material is different from the previous one
            if (i > 0 && materials[i] != materials[i - 1])
            {
                materialIndex++;
            }
        }

        // Create a new mesh and combine the meshes
        Mesh combinedMesh = new Mesh();
        combinedMesh.CombineMeshes(combine, false, true);

        // Assign the combined mesh to the parent object
        MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.mesh = combinedMesh;

        MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.materials = materials;

        // Optionally, destroy the original child objects
        foreach (var filter in meshFilters)
        {
            Destroy(filter.gameObject);
        }

        // Log to check if combined mesh is created correctly
        Debug.Log($"Combined Mesh created with {combinedMesh.subMeshCount} sub-meshes.");
    }
}