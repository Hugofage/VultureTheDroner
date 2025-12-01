using UnityEngine;
using UnityEngine.AI;

public class RoadFollowerAI : MonoBehaviour
{
    public Transform target;           // The GameObject to follow
    public float stoppingDistance = 2f; // How close to get before stopping

    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            Debug.LogError("No NavMeshAgent component found on this GameObject!");
        }

        if (target == null)
        {
            Debug.LogError("No target assigned! Please assign a target GameObject.");
        }
    }

    void Update()
    {
        if (agent == null || target == null)
            return;

        // Calculate distance to target
        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > stoppingDistance)
        {
            // Move towards the target position
            agent.SetDestination(target.position);
        }
        else
        {
            // Close enough — stop moving
            agent.ResetPath();
        }
    }
}
