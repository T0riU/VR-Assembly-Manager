using UnityEngine;

public class UIProvider : MonoBehaviour
{
    public static UIProvider Instance { get; private set; }

    [Header("Scene UI instances")]
    public ControllerUI controllerUI;
    public OrderUI orderUI;
    public SnapPointUI snapUI;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
}