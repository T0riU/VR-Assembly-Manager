using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

public class LocomotionBlocker : MonoBehaviour
{
    public static LocomotionBlocker Instance { get; private set; }

    // Список компонентов движения которые надо блокировать
    private ContinuousMoveProvider[] _moveProviders;
    private bool _blocked;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        var settings = PartRegistry.Instance?.GetDefaultSettings();
        string tag = settings?.locomotionTag ?? "Player";

        var playerGO = GameObject.FindWithTag(tag);
        if (playerGO == null)
        {
            Debug.LogError($"[LocomotionBlocker] GameObject with tag '{tag}' not found.");
            return;
        }

        _moveProviders = playerGO.GetComponentsInChildren<ContinuousMoveProvider>(includeInactive: true);

        if (_moveProviders.Length == 0)
            Debug.LogWarning("[LocomotionBlocker] No ContinuousMoveProvider found on player.");
        else
            Debug.Log($"[LocomotionBlocker] Found {_moveProviders.Length} ContinuousMoveProvider(s).");
    }

    public void BlockMovement()
    {
        if (_blocked) return;
        _blocked = true;
        SetMovement(false);
        Debug.Log("[LocomotionBlocker] Movement BLOCKED.");
    }

    public void UnblockMovement()
    {
        if (!_blocked) return;
        _blocked = false;
        SetMovement(true);
        Debug.Log("[LocomotionBlocker] Movement UNBLOCKED.");
    }

    private void SetMovement(bool state)
    {
        if (_moveProviders == null) return;
        foreach (var p in _moveProviders)
            if (p != null) p.enabled = state;
    }
}