using System.Collections.Generic;
using UnityEngine;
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
    public GameObject GetPrefabByName(string prefabName)
    {
        foreach (var item in items)
            if (item.displayName == prefabName && item.prefab != null)
                return item.prefab;

        Debug.LogWarning($"[PrefabRegistry] Prefab '{prefabName}' not found.");
        return null;
    }
    public IReadOnlyList<PrefabItem> GetItems() => items;
}