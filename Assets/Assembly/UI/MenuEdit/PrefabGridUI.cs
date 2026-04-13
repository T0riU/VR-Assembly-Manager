using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Renders the clickable prefab grid in the spawn menu.
/// Reads prefabs from PrefabRegistry (single source of truth) instead of
/// maintaining its own duplicate list.
/// </summary>
public class PrefabGridUI : MonoBehaviour
{
    [Header("Grid layout")]
    public Transform content;
    public GameObject itemPrefab;

    // ── Legacy: kept for scenes that still assign items directly in Inspector.
    // If PrefabRegistry.Instance exists those items take priority.
    [Tooltip("Fallback list — used only when PrefabRegistry is absent from the scene.")]
    public List<PrefabItem> items = new();

    private void Start() => Populate();

    public void Populate()
    {
        foreach (Transform child in content)
            Destroy(child.gameObject);

        IReadOnlyList<PrefabItem> source = PrefabRegistry.Instance != null
            ? PrefabRegistry.Instance.GetItems()
            : items;

        for (int i = 0; i < source.Count; i++)
        {
            var go = Instantiate(itemPrefab, content);
            go.GetComponent<PrefabGridItemUI>()?.Init(source[i], i);
        }
    }
}