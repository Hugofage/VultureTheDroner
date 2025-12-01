using System.Collections.Generic;
using UnityEngine;

public class ExplosionBehavior : MonoBehaviour
{
    [Header("Push")]
    public float pushRadius = 5f;
    public float pushForce = 12f;
    public LayerMask affectedLayers = ~0;
    public bool ignoreTriggers = true;

    [Header("Lifetime")]
    public float lifetime = 2f;

    [Header("Debug")]
    public bool debugLogs = true;

    void Start()
    {
        PushThings();
        if (lifetime > 0f) Destroy(gameObject, lifetime);
    }

    private void PushThings()
    {
        var hits = Physics.OverlapSphere(
            transform.position,
            pushRadius,
            affectedLayers,
            ignoreTriggers ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide
        );

        if (debugLogs) Debug.Log($"[ExplosionBehavior] Push @ {transform.position} radius={pushRadius} hits={hits.Length}");

        var seen = new HashSet<Rigidbody>();
        int pushed = 0;
        foreach (var h in hits)
        {
            if (!h) continue;

            var rb = h.attachedRigidbody;
            if (!rb || seen.Contains(rb)) continue;
            seen.Add(rb);

            var dir = (rb.worldCenterOfMass - transform.position);
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;

            if (!rb.isKinematic)
            {
                rb.AddForce(dir * pushForce, ForceMode.VelocityChange);
                pushed++;
                if (debugLogs) Debug.Log($"[ExplosionBehavior] Pushed '{rb.name}' force={pushForce}");
            }
        }

        if (debugLogs) Debug.Log($"[ExplosionBehavior] Unique Rigidbodies pushed={pushed}");
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0f, 0.25f);
        Gizmos.DrawSphere(transform.position, pushRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pushRadius);
    }
#endif
}
