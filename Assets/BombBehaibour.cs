
using System.Collections.Generic;
using UnityEngine;

public class BombBehavior : MonoBehaviour
{
    [Header("VFX")]
    public GameObject explosionEffectPrefab;
    public float vfxLifetime = 5f;

    [Header("Kill Settings")]
    public float killRadius = 8f;
    public LayerMask hitMask = ~0; // everything by default
    public bool ignoreTriggers = false; // include triggers by default (safer)

    [Header("Debug")]
    public bool debugLogs = true;
    public bool debugExplodeOnKey = false;
    public KeyCode debugKey = KeyCode.K;

    private bool hasExploded = false;

    void Update()
    {
        if (debugExplodeOnKey && !hasExploded && Input.GetKeyDown(debugKey))
            Explode();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (debugLogs) Debug.Log($"[Bomb] OnCollisionEnter with '{collision.collider.name}' (isTrigger={collision.collider.isTrigger}) RB?={(GetComponent<Rigidbody>() != null)}");
        if (!hasExploded) Explode();
    }

    void OnTriggerEnter(Collider other)
    {
        // Safety net if your bomb collider is trigger
        if (debugLogs) Debug.Log($"[Bomb] OnTriggerEnter with '{other.name}' (isTrigger={other.isTrigger}) RB?={(GetComponent<Rigidbody>() != null)}");
        if (!hasExploded) Explode();
    }

    private void Explode()
    {
        hasExploded = true;

        if (debugLogs)
        {
            var rb = GetComponent<Rigidbody>();
            var col = GetComponent<Collider>();
            Debug.Log($"[Bomb] Explode @ {transform.position}  radius={killRadius}  ignoreTriggers={ignoreTriggers}  hitMask={hitMask.value}  RB?={(rb != null)}  Col?={(col != null)}  ColIsTrigger?={(col ? col.isTrigger : false)}");
        }

        // Spawn VFX
        if (explosionEffectPrefab != null)
        {
            var vfx = Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
            if (vfxLifetime > 0f) Destroy(vfx, vfxLifetime);
            if (debugLogs) Debug.Log("[Bomb] Spawned explosion VFX");
        }

        // Collect victims in radius
        var hits = Physics.OverlapSphere(
            transform.position,
            killRadius,
            hitMask,
            ignoreTriggers ? QueryTriggerInteraction.Ignore : QueryTriggerInteraction.Collide
        );

        if (debugLogs) Debug.Log($"[Bomb] Overlap hits={hits.Length}");

        // Log every collider we saw
        if (debugLogs)
        {
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                var rb = h.attachedRigidbody;
                var go = rb ? rb.gameObject : h.gameObject;
                var root = go.transform.root.gameObject;
                Debug.Log($"[Bomb]  hit[{i}] collider='{h.name}' isTrigger={h.isTrigger} layer={LayerMask.LayerToName(h.gameObject.layer)} root='{root.name}'");
            }
        }

        // De-dupe by root object
        var processed = new HashSet<GameObject>();
        int enemiesHit = 0;
        foreach (var h in hits)
        {
            if (!h) continue;

            var go = h.attachedRigidbody ? h.attachedRigidbody.gameObject : h.gameObject;
            if (!go) continue;

            var root = go.transform.root.gameObject;
            if (processed.Contains(root)) continue;
            if (root == this.gameObject) continue; // skip the bomb itself
            processed.Add(root);

            if (KillRegistry.IsEnemy(root))
            {
                enemiesHit++;
                string code = KillRegistry.KillEnemy(root);
                if (debugLogs) Debug.Log($"[Bomb] KILLED enemy root='{root.name}'  code={code}");
            }
            else
            {
                if (debugLogs) Debug.Log($"[Bomb] Non-enemy root='{root.name}' (ignored for kill).");
            }
        }

        if (debugLogs) Debug.Log($"[Bomb] Processed roots={processed.Count}  enemiesKilled={enemiesHit}");

        // Destroy bomb last
        Destroy(gameObject);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.35f);
        Gizmos.DrawSphere(transform.position, killRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, killRadius);
    }
#endif
}
