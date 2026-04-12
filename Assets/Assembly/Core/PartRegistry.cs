using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Place on one empty GameObject called "PartRegistry" in the scene.
/// Every VRPartBehaviour self-registers here in Awake.
/// AssemblyController reads the list to determine part existence and order.
/// </summary>
public class PartRegistry : MonoBehaviour
{
    public static PartRegistry Instance { get; private set; }

    [Header("Default settings used by all parts")]
    public AssemblySettings defaultSettings;

    private readonly List<IPartBehaviour> _parts = new();

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    public AssemblySettings GetDefaultSettings()
    {
        if (defaultSettings == null)
            Debug.LogError("[PartRegistry] defaultSettings is null — assign AssemblySettings in Inspector.");
        return defaultSettings;
    }

    /// <summary>Called by VRPartBehaviour.Awake().</summary>
    public void Register(IPartBehaviour part)
    {
        if (!_parts.Contains(part))
            _parts.Add(part);
    }

    /// <summary>Called by VRPartBehaviour.OnDestroy().</summary>
    public void Unregister(IPartBehaviour part) => _parts.Remove(part);

    /// <summary>Returns a snapshot of parts sorted by OrderIndex — this is the assembly sequence.</summary>
    public List<IPartBehaviour> GetOrderedParts()
    {
        var sorted = new List<IPartBehaviour>(_parts);
        sorted.Sort((a, b) => a.OrderIndex.CompareTo(b.OrderIndex));
        return sorted;
    }

    /// <summary>Assigns sequential OrderIndex values from the provided list. Used by the Order Editor UI.</summary>
    public void SetOrder(List<IPartBehaviour> reorderedList)
    {
        for (int i = 0; i < reorderedList.Count; i++)
            reorderedList[i].OrderIndex = i;
    }
}