using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshSurface))]
public class CreateNavMeshSurface : MonoBehaviour
{
    private NavMeshSurface navMeshSurface;

    void Start()
    {
        navMeshSurface = GetComponent<NavMeshSurface>();
        CreateNavMesh();
    }

    void CreateNavMesh()
    {
        // Clear existing data
        navMeshSurface.RemoveData();

        // Set the layer mask to include only the road layer
        navMeshSurface.layerMask = LayerMask.GetMask("Road"); // Ensure "Road" is the correct layer name

        // Set the NavMesh Surface to use the road's mesh and its children
        navMeshSurface.collectObjects = CollectObjects.Children; // Include child objects
        navMeshSurface.useGeometry = NavMeshCollectGeometry.RenderMeshes; // Use the rendered meshes

        // Bake the NavMesh
        navMeshSurface.BuildNavMesh();
    }
}