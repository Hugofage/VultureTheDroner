using System;
using System.Linq;
using UnityEngine;

public static class KillRegistry
{
    public static bool DebugLogs = true;

    private static readonly Type[] EnemyBehaviourTypes = new Type[]
    {
        typeof(BillboardEnemyMovement),
        typeof(BillboardEnemyFiring),
        typeof(BillboardEnemyAnimated) // keep if present in your project
    };

    /// <summary>
    /// Returns true if the given GO (or its root) looks like an enemy.
    /// </summary>
    public static bool IsEnemy(GameObject go)
    {
        if (go == null) return false;
        var root = go.transform.root.gameObject;

        if (root.GetComponentInChildren<EnemyBounty>(true) != null) return true;
        foreach (var t in EnemyBehaviourTypes)
            if (root.GetComponentInChildren(t, true) != null) return true;

        if (root.CompareTag("Enemy")) return true;
        foreach (Transform child in root.transform)
            if (child.CompareTag("Enemy")) return true;

        return false;
    }

    /// <summary>
    /// Find the nearest ancestor that represents a single enemy "unit", not an entire squad parent.
    /// Looks for EnemyBounty / BillboardEnemyMovement / BillboardEnemyFiring or tag "Enemy".
    /// Falls back to transform.root if nothing is found (defensive).
    /// </summary>
    private static GameObject GetUnitContainer(Transform leaf)
    {
        Transform p = leaf;
        while (p != null)
        {
            // Check components that define a per-enemy object
            if (p.GetComponent<EnemyBounty>() ||
                p.GetComponent<BillboardEnemyMovement>() ||
                p.GetComponent<BillboardEnemyFiring>() ||
                p.CompareTag("Enemy"))
            {
                return p.gameObject;
            }
            p = p.parent;
        }
        return leaf.root.gameObject; // last resort
    }

    /// <summary>
    /// "Kill" a single enemy unit: disable behaviours under that unit, apply death visuals,
    /// choose one collider for loot click, and freeze rigidbodies. Returns the generated loot code.
    /// </summary>
    public static string KillEnemy(GameObject anyPartOfEnemy)
    {
        if (anyPartOfEnemy == null) return null;

        // 🔑 OLD behavior grabbed transform.root (often the whole squad).
        // NEW: restrict to the *unit* container so we don't nuke siblings.
        var container = GetUnitContainer(anyPartOfEnemy.transform);
        // -------- Move corpse out of squad hierarchy --------
        var corpseParent = GameObject.Find("Corpses");
        if (!corpseParent)
        {
            corpseParent = new GameObject("Corpses");
        }
        container.transform.SetParent(corpseParent.transform, true);

        if (!IsEnemy(container))
        {
            if (DebugLogs) Debug.Log($"[KillRegistry] '{container.name}' not recognized as enemy.");
            return null;
        }

        // -------- Bounty --------
        int bounty = 10000;
        var eb = container.GetComponentInChildren<EnemyBounty>(true);
        if (eb) bounty = Mathf.Max(0, eb.bounty);
        if (DebugLogs) Debug.Log($"[KillRegistry] Kill '{container.name}'  bounty={bounty}");

        // -------- Code --------
        string code = CodeBank.Instance.GenerateUniqueCode();
        CodeBank.Instance.RegisterBounty(code, bounty);
        if (DebugLogs) Debug.Log($"[KillRegistry] Generated code={code}");

        // -------- Disable behaviours (only under this enemy) --------
        int disabledCount = 0;
        foreach (var t in EnemyBehaviourTypes)
        {
            var comps = container.GetComponentsInChildren(t, true);
            foreach (var c in comps)
            {
                if (c is Behaviour b && b.enabled)
                {
                    b.enabled = false;
                    disabledCount++;
                }
            }
        }
        if (DebugLogs) Debug.Log($"[KillRegistry] Disabled enemy behaviours (this unit subtree): {disabledCount}");

        // -------- Dead look --------
        var visuals = container.GetComponentsInChildren<EnemyDeathVisual>(true);
        if (visuals != null && visuals.Length > 0)
        {
            foreach (var v in visuals) v.Apply();
        }
        else
        {
            var sr = container.GetComponentInChildren<SpriteRenderer>(true);
            if (sr != null) sr.color = new Color(0.6f, 0.6f, 0.6f, 1f);
        }

        // -------- Choose exactly one collider to keep (for clicking the corpse) --------
        Collider[] allCols = container.GetComponentsInChildren<Collider>(true);
        Collider keep = null;
        if (allCols != null && allCols.Length > 0)
        {
            keep = allCols
                .OrderByDescending(c => !c.isTrigger)
                .ThenBy(c => Vector3.SqrMagnitude(c.bounds.center - container.transform.position))
                .FirstOrDefault();
        }
        if (keep == null)
        {
            keep = container.AddComponent<BoxCollider>();
            (keep as BoxCollider).isTrigger = false;
        }
        foreach (var c in allCols) if (c != keep) c.enabled = false;
        keep.enabled = true;

        // -------- Place click component on kept collider (show code; auto-despawn next day) --------
        var clickHost = keep.gameObject;
        var click = clickHost.GetComponent<LootCodeInteractable>();
        if (!click) click = clickHost.AddComponent<LootCodeInteractable>();
        click.SetCode(code);
        click.persistUntilNextDay = true;
        click.timeManagerTag = "TimeManager";
        click.dayIndexBase = 1;

        // -------- Freeze RBs so the corpse stops acting alive --------
        // -------- Freeze RBs so the corpse stops acting alive --------
        var rbs = container.GetComponentsInChildren<Rigidbody>(true);
        foreach (var rb in rbs)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        // -------- Notify the spawner --------
        // (This sets st.isDead = true in the spawner's state)
        EnemySpawner.NotifyUnitKilled(container);

        return code;

    }
}
