using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class ModeManager : MonoBehaviour
{
    public static ModeManager Instance { get; private set; }

    public XRIInputHandler Input { get; private set; }
    public VRPartBehaviour ActivePart { get; private set; }

    [Header("Aim targeting")]
    public Transform raycastOrigin;
    public float raycastDistance = 10f;
    public LayerMask raycastMask = ~0;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }
    private void Start()
    {
        Input = FindAnyObjectByType<XRIInputHandler>();
        if (Input == null)
        {
            Debug.LogError("[ModeManager] XRIInputHandler not found.");
            return;
        }

        Input.OnFreezePressed += OnFreezePressed;
        Input.OnSnapEditPressed += OnSnapEditPressed;
        Input.OnParametersPressed += OnParametersPressed;
        Input.OnJoystickClick += OnJoystickClick;
        Input.OnAddSnapPoint += OnAddSnapPoint;
        Input.OnDeleteSnapPoint += OnDeleteSnapPoint;

        Debug.Log("[ModeManager] Start — subscribed to all input events.");
    }
    private void OnDestroy()
    {
        if (Input == null) return;
        Input.OnFreezePressed -= OnFreezePressed;
        Input.OnSnapEditPressed -= OnSnapEditPressed;
        Input.OnParametersPressed -= OnParametersPressed;
        Input.OnJoystickClick -= OnJoystickClick;
        Input.OnAddSnapPoint -= OnAddSnapPoint;
        Input.OnDeleteSnapPoint -= OnDeleteSnapPoint;
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Input handlers
    // ─────────────────────────────────────────────────────────────────────────
    private void OnFreezePressed()
    {
        Debug.Log($"[ModeManager] OnFreezePressed — ActivePart={ActivePartName()}");

        // Already frozen → unfreeze.
        if (ActivePart != null && ActivePart.CurrentMode == VRPartBehaviour.PartMode.Frozen)
        {
            Release(ActivePart);
            return;
        }

        if (ActivePart != null)
        {
            Debug.LogWarning($"[ModeManager] OnFreezePressed ignored — '{ActivePart.name}' is in mode {ActivePart.CurrentMode}.");
            return;
        }

        var target = GetTargetPart();
        if (target == null)
        {
            Debug.LogWarning("[ModeManager] OnFreezePressed — no held or aimed part found.");
            return;
        }

        if (target.IsPlaced) return;

        Acquire(target);
        target.EnterFreeze();
    }
    private void OnSnapEditPressed()
    {
        Debug.Log($"[ModeManager] OnSnapEditPressed — ActivePart={ActivePartName()}");

        if (ActivePart == null || ActivePart.CurrentMode != VRPartBehaviour.PartMode.Frozen)
        {
            Debug.LogWarning("[ModeManager] OnSnapEditPressed ignored — must be in Freeze mode.");
            return;
        }

        ActivePart.ToggleSnapEdit();
    }
    private void OnParametersPressed()
    {
        Debug.Log($"[ModeManager] OnParametersPressed — ActivePart={ActivePartName()}");

        // Already in Parameters → exit.
        if (ActivePart != null && ActivePart.CurrentMode == VRPartBehaviour.PartMode.Parameters)
        {
            Release(ActivePart);
            return;
        }

        if (ActivePart != null)
        {
            Debug.LogWarning($"[ModeManager] OnParametersPressed ignored — '{ActivePart.name}' is in mode {ActivePart.CurrentMode}.");
            return;
        }

        var target = GetTargetPart();
        if (target == null)
        {
            Debug.LogWarning("[ModeManager] OnParametersPressed — no held or aimed part found.");
            return;
        }

        if (target.IsPlaced) return;

        Acquire(target);
        target.EnterParameters();
    }
    private void OnJoystickClick()
    {
        ActivePart?.ConfirmJoystick();
    }
    private void OnAddSnapPoint()
    {
        Debug.Log($"[ModeManager] OnAddSnapPoint — ActivePart={ActivePartName()}");
        ActivePart?.AddSnapPoint();
    }
    private void OnDeleteSnapPoint()
    {
        Debug.Log($"[ModeManager] OnDeleteSnapPoint — ActivePart={ActivePartName()}");
        ActivePart?.DeleteSnapPoint();
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Target resolution — held OR aimed
    // ─────────────────────────────────────────────────────────────────────────
    private VRPartBehaviour GetTargetPart()
    {
        // 1. Physically held — highest priority
        var held = FindHeldPart();
        if (held != null)
        {
            Debug.Log($"[ModeManager] GetTargetPart → held: '{held.name}'.");
            return held;
        }

        // 2. XR hover — controller is already tracking this part via XRI
        //    This fires when the controller highlights a part ready to grab
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            if (p is VRPartBehaviour b && b.IsBeingAimedAt() && !b.IsPlaced)
            {
                Debug.Log($"[ModeManager] GetTargetPart → hovered: '{b.name}'.");
                return b;
            }
        }

        // 3. Manual SphereCast fallback (for cases where XRI hover isn't active)
        if (raycastOrigin == null) return null;

        var ray = new Ray(raycastOrigin.position, raycastOrigin.forward);
        var hits = Physics.SphereCastAll(ray, 0.05f, raycastDistance, raycastMask,
                                         QueryTriggerInteraction.Ignore);

        float closest = float.MaxValue;
        VRPartBehaviour target = null;

        foreach (var hit in hits)
        {
            // Skip gizmo colliders
            if (hit.collider.GetComponentInParent<SnapPointSetup>() != null &&
                hit.collider.GetComponentInParent<VRPartBehaviour>() == null) continue;

            var part = hit.collider.GetComponentInParent<VRPartBehaviour>();
            if (part == null || part.IsPlaced) continue;
            if (hit.distance >= closest) continue;

            closest = hit.distance;
            target = part;
        }

        if (target != null)
            Debug.Log($"[ModeManager] GetTargetPart → spherecast: '{target.name}' dist={closest:F2}.");

        return target;
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Public API called by VRPartBehaviour
    // ─────────────────────────────────────────────────────────────────────────
    public void ForceRelease(VRPartBehaviour part)
    {
        if (!ReferenceEquals(ActivePart, part)) return;
        ActivePart = null;
        RestoreAllLayers();
    }
    public static void SetPartOrder(VRPartBehaviour part, int newIndex)
    {
        var parts = PartRegistry.Instance.GetOrderedParts();
        newIndex = Mathf.Clamp(newIndex, 0, parts.Count - 1);
        if (newIndex == part.OrderIndex) return;

        int displaced = part.OrderIndex;
        foreach (var p in parts)
        {
            var b = p as VRPartBehaviour;
            if (b == null || (Object)b == (Object)part) continue;
            if (b.OrderIndex == newIndex)
            {
                b.OrderIndex = displaced;
                break;
            }
        }
        part.OrderIndex = newIndex;
        Debug.Log($"[ModeManager] SetPartOrder — '{part.name}' → {newIndex}.");
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Acquire / Release
    // ─────────────────────────────────────────────────────────────────────────
    private void Acquire(VRPartBehaviour part)
    {
        if (ActivePart != null && (Object)ActivePart != (Object)part)
        {
            var stale = ActivePart;
            ActivePart = null;
            RestoreAllLayers();
            switch (stale.CurrentMode)
            {
                case VRPartBehaviour.PartMode.Frozen: stale.ExitFreeze(); break;
                case VRPartBehaviour.PartMode.Parameters: stale.ExitParameters(); break;
            }
        }

        ActivePart = part;
        LockAllExcept(part);
        Debug.Log($"[ModeManager] Acquired '{part.name}'.");
    }
    private void Release(VRPartBehaviour part)
    {
        ActivePart = null;
        RestoreAllLayers();

        switch (part.CurrentMode)
        {
            case VRPartBehaviour.PartMode.Frozen: part.ExitFreeze(); break;
            case VRPartBehaviour.PartMode.Parameters: part.ExitParameters(); break;
            default:
                Debug.LogWarning($"[ModeManager] Release — '{part.name}' was in mode {part.CurrentMode}.");
                break;
        }

        Debug.Log($"[ModeManager] Released '{part.name}'.");
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Interaction layer helpers
    // ─────────────────────────────────────────────────────────────────────────
    private static void LockAllExcept(VRPartBehaviour except)
    {
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var b = p as VRPartBehaviour;
            if (b == null || (Object)b == (Object)except) continue;
            var g = b.GetComponent<XRGrabInteractable>();
            if (g != null) g.interactionLayers = 0;
        }
    }
    private static void RestoreAllLayers()
    {
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var b = p as VRPartBehaviour;
            if (b == null) continue;
            var g = b.GetComponent<XRGrabInteractable>();
            if (g != null && b.OriginalInteractionLayers != 0)
                g.interactionLayers = b.OriginalInteractionLayers;
        }
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Find held part
    // ─────────────────────────────────────────────────────────────────────────
    private static VRPartBehaviour FindHeldPart()
    {
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            if (p is VRPartBehaviour b && b.IsBeingHeld())
                return b;
        }
        return null;
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Debug helpers
    // ─────────────────────────────────────────────────────────────────────────

    private string ActivePartName() => ActivePart != null ? ActivePart.name : "null";
    private string ActivePartMode() => ActivePart != null ? ActivePart.CurrentMode.ToString() : "—";
}