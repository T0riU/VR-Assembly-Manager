using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Central authority for all mode transitions (Freeze, Parameters, SnapEdit).
///
/// WHY THIS EXISTS:
/// The original code subscribed every VRPartBehaviour to every input event.
/// Pressing any button fired that handler on ALL N parts simultaneously.
/// Each part ran its own IsBeingHeld() guard, but multiple parts could pass
/// in the same frame, leaving isKinematic, interaction layers, and CurrentMode
/// in permanently corrupt states that compounded with each press.
///
/// HOW IT WORKS NOW:
/// Only ModeManager subscribes to input events. It finds the one relevant part
/// and dispatches a single explicit call to it. Parts expose named methods
/// (EnterFreeze, ExitFreeze, etc.) instead of handling input themselves.
///
/// SCENE SETUP:
/// Add an empty GameObject to the scene, attach this component. No other wiring needed.
/// </summary>
public class ModeManager : MonoBehaviour
{
    public static ModeManager Instance { get; private set; }

    // Read by VRPartBehaviour.Update for joystick axis — avoids each part needing its own ref.
    public XRIInputHandler Input { get; private set; }

    // The single part that currently owns an active mode. Null = no active mode.
    public VRPartBehaviour ActivePart { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[ModeManager] Duplicate instance destroyed on '{gameObject.name}'.");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Debug.Log("[ModeManager] Awake — singleton initialized.");
    }

    private void Start()
    {
        Input = FindAnyObjectByType<XRIInputHandler>();
        if (Input == null)
        {
            Debug.LogError("[ModeManager] XRIInputHandler not found in scene. Add it to the scene.");
            return;
        }

        Input.OnFreezePressed += OnFreezePressed;
        Input.OnSnapEditPressed += OnSnapEditPressed;
        Input.OnParametersPressed += OnParametersPressed;
        Input.OnJoystickClick += OnJoystickClick;
        Input.OnAddSnapPoint += OnAddSnapPoint;
        Input.OnDeleteSnapPoint += OnDeleteSnapPoint;

        Debug.Log("[ModeManager] Start — all input events subscribed.");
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

        Debug.Log("[ModeManager] OnDestroy — all input events unsubscribed.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Input handlers
    // ─────────────────────────────────────────────────────────────────────────

    private void OnFreezePressed()
    {
        Debug.Log($"[ModeManager] OnFreezePressed — ActivePart={ActivePartName()}, ActiveMode={ActivePartMode()}");

        // Already frozen → unfreeze regardless of what is currently held.
        if (ActivePart != null && ActivePart.CurrentMode == VRPartBehaviour.PartMode.Frozen)
        {
            Debug.Log($"[ModeManager] Exiting Freeze on '{ActivePart.name}'.");
            Release(ActivePart);
            return;
        }

        // Block if another mode is already active on a different part.
        if (ActivePart != null)
        {
            Debug.LogWarning($"[ModeManager] OnFreezePressed ignored — ActivePart '{ActivePart.name}' is in mode {ActivePart.CurrentMode}. Exit that mode first.");
            return;
        }

        // BUG FIX: FindHeldPart can race with the controller release event.
        // We scan ALL parts — not just interactorsSelecting — and also accept
        // parts that were *just* released but still have a frozenByController ref.
        var held = FindHeldPart();
        if (held == null)
        {
            Debug.LogWarning("[ModeManager] OnFreezePressed — no held part found. Grab a part first.");
            return;
        }

        if (held.IsPlaced)
        {
            Debug.LogWarning($"[ModeManager] OnFreezePressed — part '{held.name}' is already placed, ignoring.");
            return;
        }

        Debug.Log($"[ModeManager] Acquiring '{held.name}' for Freeze.");
        Acquire(held);
        held.EnterFreeze();
        Debug.Log($"[ModeManager] EnterFreeze dispatched to '{held.name}'. ActivePart={ActivePartName()}");
    }

    private void OnSnapEditPressed()
    {
        Debug.Log($"[ModeManager] OnSnapEditPressed — ActivePart={ActivePartName()}, ActiveMode={ActivePartMode()}");

        if (ActivePart == null)
        {
            Debug.LogWarning("[ModeManager] OnSnapEditPressed ignored — no ActivePart (must be in Freeze mode).");
            return;
        }

        if (ActivePart.CurrentMode != VRPartBehaviour.PartMode.Frozen)
        {
            Debug.LogWarning($"[ModeManager] OnSnapEditPressed ignored — ActivePart '{ActivePart.name}' is in mode {ActivePart.CurrentMode}, not Frozen.");
            return;
        }

        Debug.Log($"[ModeManager] ToggleSnapEdit on '{ActivePart.name}'.");
        ActivePart.ToggleSnapEdit();
    }

    private void OnParametersPressed()
    {
        Debug.Log($"[ModeManager] OnParametersPressed — ActivePart={ActivePartName()}, ActiveMode={ActivePartMode()}");

        // Already in Parameters → exit (save) regardless of whether part is held.
        if (ActivePart != null && ActivePart.CurrentMode == VRPartBehaviour.PartMode.Parameters)
        {
            Debug.Log($"[ModeManager] Exiting Parameters on '{ActivePart.name}'.");
            Release(ActivePart);
            return;
        }

        // Block if another mode is already active on a different part.
        if (ActivePart != null)
        {
            Debug.LogWarning($"[ModeManager] OnParametersPressed ignored — ActivePart '{ActivePart.name}' is in mode {ActivePart.CurrentMode}. Exit that mode first.");
            return;
        }

        var held = FindHeldPart();
        if (held == null)
        {
            Debug.LogWarning("[ModeManager] OnParametersPressed — no held part found. Grab a part first.");
            return;
        }

        if (held.IsPlaced)
        {
            Debug.LogWarning($"[ModeManager] OnParametersPressed — part '{held.name}' is already placed, ignoring.");
            return;
        }

        Debug.Log($"[ModeManager] Acquiring '{held.name}' for Parameters.");
        Acquire(held);
        held.EnterParameters();
        Debug.Log($"[ModeManager] EnterParameters dispatched to '{held.name}'. ActivePart={ActivePartName()}");
    }

    private void OnJoystickClick()
    {
        Debug.Log($"[ModeManager] OnJoystickClick — ActivePart={ActivePartName()}");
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
    // Called by VRPartBehaviour
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Part was destroyed while owning a mode — force-clean everything.</summary>
    public void ForceRelease(VRPartBehaviour part)
    {
        if (!ReferenceEquals(ActivePart, part))
        {
            Debug.LogWarning($"[ModeManager] ForceRelease called for '{part?.name}' but ActivePart is '{ActivePartName()}' — ignored.");
            return;
        }

        Debug.Log($"[ModeManager] ForceRelease — clearing ActivePart '{part.name}' due to destroy.");
        ActivePart = null;
        RestoreAllLayers();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Order swap — call this from OrderUI when the player confirms a new index
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Moves <paramref name="part"/> to <paramref name="newIndex"/> and swaps
    /// whichever part previously occupied that slot to the displaced index.
    /// </summary>
    public static void SetPartOrder(VRPartBehaviour part, int newIndex)
    {
        var parts = PartRegistry.Instance.GetOrderedParts();
        newIndex = Mathf.Clamp(newIndex, 0, parts.Count - 1);

        if (newIndex == part.OrderIndex)
        {
            Debug.Log($"[ModeManager] SetPartOrder — '{part.name}' already at index {newIndex}, no change.");
            return;
        }

        int displaced = part.OrderIndex;

        // Cast to Object for Unity-safe reference comparison — avoids the
        // "possible unintended reference comparison" warning on interfaces.
        foreach (var p in parts)
        {
            var b = p as VRPartBehaviour;
            if (b == null || (Object)b == (Object)part) continue;
            if (b.OrderIndex == newIndex)
            {
                Debug.Log($"[ModeManager] SetPartOrder — swapping '{part.name}' ({displaced}→{newIndex}) with '{b.name}' ({newIndex}→{displaced}).");
                b.OrderIndex = displaced;
                break;
            }
        }

        part.OrderIndex = newIndex;
        Debug.Log($"[ModeManager] SetPartOrder — '{part.name}' OrderIndex set to {newIndex}.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Acquire / Release
    // ─────────────────────────────────────────────────────────────────────────

    private void Acquire(VRPartBehaviour part)
    {
        // BUG FIX: If somehow another part is still active (should not happen after guards above),
        // release it cleanly before acquiring the new one to avoid corrupt state.
        if (ActivePart != null && (Object)ActivePart != (Object)part)
        {
            Debug.LogWarning($"[ModeManager] Acquire — force-releasing stale ActivePart '{ActivePart.name}' before acquiring '{part.name}'.");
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
        Debug.Log($"[ModeManager] Acquire — ActivePart set to '{part.name}'. Locking all other parts.");
        LockAllExcept(part);
    }

    private void Release(VRPartBehaviour part)
    {
        Debug.Log($"[ModeManager] Release — clearing ActivePart '{part.name}' (mode={part.CurrentMode}). Restoring all layers.");
        ActivePart = null;
        RestoreAllLayers();

        // Dispatch exit to the part AFTER clearing ActivePart so that
        // OnGrabbed checks during exit don't see a stale ActivePart.
        switch (part.CurrentMode)
        {
            case VRPartBehaviour.PartMode.Frozen:
                Debug.Log($"[ModeManager] Release — dispatching ExitFreeze to '{part.name}'.");
                part.ExitFreeze();
                break;
            case VRPartBehaviour.PartMode.Parameters:
                Debug.Log($"[ModeManager] Release — dispatching ExitParameters to '{part.name}'.");
                part.ExitParameters();
                break;
            default:
                Debug.LogWarning($"[ModeManager] Release — part '{part.name}' was in mode {part.CurrentMode}, no exit needed.");
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Interaction layer helpers
    // ─────────────────────────────────────────────────────────────────────────

    private static void LockAllExcept(VRPartBehaviour except)
    {
        int lockedCount = 0;
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var b = p as VRPartBehaviour;
            if (b == null || (Object)b == (Object)except) continue;
            var g = b.GetComponent<XRGrabInteractable>();
            if (g != null)
            {
                g.interactionLayers = 0;
                lockedCount++;
            }
        }
        Debug.Log($"[ModeManager] LockAllExcept '{except.name}' — locked {lockedCount} other part(s).");
    }

    private static void RestoreAllLayers()
    {
        int restoredCount = 0;
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var b = p as VRPartBehaviour;
            if (b == null) continue;
            var g = b.GetComponent<XRGrabInteractable>();
            if (g != null)
            {
                // BUG FIX: Only restore if OriginalInteractionLayers is valid (non-zero).
                // Setting interactionLayers to 0 permanently breaks XRI on that part.
                if (b.OriginalInteractionLayers != 0)
                {
                    g.interactionLayers = b.OriginalInteractionLayers;
                    restoredCount++;
                }
                else
                {
                    Debug.LogWarning($"[ModeManager] RestoreAllLayers — '{b.name}' has OriginalInteractionLayers=0, skipping restore to avoid corrupt mask.");
                }
            }
        }
        Debug.Log($"[ModeManager] RestoreAllLayers — restored {restoredCount} part(s).");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Find the currently held part
    // ─────────────────────────────────────────────────────────────────────────

    private static VRPartBehaviour FindHeldPart()
    {
        var parts = PartRegistry.Instance.GetOrderedParts();
        Debug.Log($"[ModeManager] FindHeldPart — scanning {parts.Count} registered part(s)...");

        foreach (var p in parts)
        {
            // Explicit cast to VRPartBehaviour — IPartBehaviour cast can return
            // non-null even when the underlying type differs, silently breaking
            // IsBeingHeld() calls on the wrong object.
            if (p is VRPartBehaviour b)
            {
                bool held = b.IsBeingHeld();
                Debug.Log($"[ModeManager] FindHeldPart — checking '{b.name}': IsBeingHeld={held}, IsPlaced={b.IsPlaced}, CurrentMode={b.CurrentMode}");
                if (held) return b;
            }
        }

        Debug.LogWarning("[ModeManager] FindHeldPart — no held part found among all registered parts.");
        return null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Debug helpers
    // ─────────────────────────────────────────────────────────────────────────

    private string ActivePartName() => ActivePart != null ? ActivePart.name : "null";
    private string ActivePartMode() => ActivePart != null ? ActivePart.CurrentMode.ToString() : "—";
}