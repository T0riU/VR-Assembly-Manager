using UnityEngine;

// Place on ONE GameObject in the scene.
// Drag this component into the uiProvider field on every VRPartBehaviour
// (or wire it via a Prefab default / auto-find at startup).
// Single source of truth for all UI references.
public class UIProvider : MonoBehaviour
{
    public static UIProvider Instance { get; private set; }

    [Header("Drag scene instances here — set once for all parts")]
    public ControllerUI controllerUI;
    public OrderUI orderUI;
    public SnapPointUI snapUI;
    [Header("Prefabs — instantiated per part automatically")]
    public PartOrderLabel orderLabelPrefab;
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
    /// <summary>
    /// Instantiates an order label for the given part and detaches it to world space.
    /// Called once per part during Start().
    /// </summary>
    public PartOrderLabel CreateOrderLabel(Transform partRoot)
    {
        if (orderLabelPrefab == null)
        {
            Debug.LogError("[UIProvider] orderLabelPrefab is not assigned.");
            return null;
        }

        // Instantiate as child first so Unity places it at the part's position,
        // then PartOrderLabel.Awake() detaches it to world space automatically.
        var label = Instantiate(orderLabelPrefab, partRoot.position, Quaternion.identity, partRoot);
        return label;
    }
}