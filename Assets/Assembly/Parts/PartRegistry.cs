using System.Collections.Generic;
using UnityEngine;

public class PartRegistry : MonoBehaviour
{
    public static PartRegistry Instance { get; private set; }

    [Header("Default settings used by all parts")]
    public AssemblySettings defaultSettings;

    private readonly List<IPartBehaviour> _parts = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public AssemblySettings GetDefaultSettings()
    {
        if (defaultSettings == null)
            Debug.LogError("[PartRegistry] defaultSettings is null — assign AssemblySettings in Inspector.");
        return defaultSettings;
    }
    public void Register(IPartBehaviour part)
    {
        if (!_parts.Contains(part))
            _parts.Add(part);
    }
    public void Unregister(IPartBehaviour part) => _parts.Remove(part);

    public List<IPartBehaviour> GetOrderedParts()
    {
        var sorted = new List<IPartBehaviour>(_parts);
        sorted.Sort((a, b) => a.OrderIndex.CompareTo(b.OrderIndex));
        return sorted;
    }
    public void SetOrder(List<IPartBehaviour> reorderedList)
    {
        for (int i = 0; i < reorderedList.Count; i++)
            reorderedList[i].OrderIndex = i;
    }
}