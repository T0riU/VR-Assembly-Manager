using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central registry of all spawnable part prefabs.
/// Assign every prefab once in the Inspector; all other systems look up prefabs here.
/// PrefabGridUI reads from this registry to populate its grid.
/// </summary>
public class PrefabRegistry : MonoBehaviour
{
    public static PrefabRegistry Instance { get; private set; }

    [Tooltip("All part prefabs available to spawn. Each must have a unique name.")]
    public List<PrefabItem> items = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    /// <summary>Find a prefab by its name. Returns null if not found.</summary>
    public GameObject GetPrefabByName(string prefabName)
    {
        foreach (var item in items)
            if (item.displayName == prefabName && item.prefab != null)
                return item.prefab;

        Debug.LogWarning($"[PrefabRegistry] Prefab '{prefabName}' not found.");
        return null;
    }

    /// <summary>Get all registered items (read-only view).</summary>
    public IReadOnlyList<PrefabItem> GetItems() => items;
}