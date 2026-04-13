using UnityEngine;

/// <summary>
/// Lightweight component placed on every spawned part instance.
/// Stores the name of the prefab it was instantiated from so that
/// AssemblySaveSystem can identify the prefab when saving.
///
/// Add this component to every spawnable part prefab, OR let
/// AssemblySaveSystem.SetPrefabName() add it automatically at spawn time.
/// </summary>
public class PartPrefabTracker : MonoBehaviour
{
    [Tooltip("Name that matches PrefabItem.prefabName in PrefabRegistry.")]
    public string PrefabName;
}