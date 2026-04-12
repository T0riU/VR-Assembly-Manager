using UnityEngine;
using System.Collections.Generic;

public class PrefabGridUI : MonoBehaviour
{
    public Transform content;
    public GameObject itemPrefab;

    public List<PrefabItem> items = new();

    void Start()
    {
        Populate();
    }

    public void Populate()
    {
        foreach (Transform child in content)
            Destroy(child.gameObject);

        for (int i = 0; i < items.Count; i++)
        {
            var go = Instantiate(itemPrefab, content);

            var ui = go.GetComponent<PrefabGridItemUI>();
            ui.Init(items[i], i); // передаём ID
        }
    }
}