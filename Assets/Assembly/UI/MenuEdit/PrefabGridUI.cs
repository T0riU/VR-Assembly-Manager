using System.Collections.Generic;
using UnityEngine;

public class PrefabGridUI : MonoBehaviour
{
    [Header("Grid layout")]
    public Transform content;
    public GameObject itemPrefab;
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
            Instantiate(itemPrefab, content).GetComponent<PrefabGridItemUI>()?.Init(source[i], i);
        }
    }
}