using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class XRIInputHandler : MonoBehaviour, IInputHandler
{
    [Header("Config")]
    public AssemblySettings settings;

    public event Action OnFreezePressed;
    public event Action OnSnapEditPressed;
    public event Action OnParametersPressed;
    public event Action OnStartAssemblyPressed;
    public event Action OnJoystickClick;
    public event Action OnAddSnapPoint;
    public event Action OnDeleteSnapPoint;

    public Vector2 JoystickAxis { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        Debug.Log($"[XRIInputHandler] Awake — settings={(settings != null ? settings.name : "NULL")}");
    }

    private void OnEnable()
    {
        Debug.Log("[XRIInputHandler] OnEnable called.");

        if (settings == null)
        {
            Debug.LogError("[XRIInputHandler] settings is NULL — assign AssemblySettings in Inspector. No actions will bind.");
            return;
        }

        Bind(settings.freezeAction, () => FireEvent("OnFreezePressed", ref OnFreezePressed));
        Bind(settings.snapEditAction, () => FireEvent("OnSnapEditPressed", ref OnSnapEditPressed));
        Bind(settings.parametersAction, () => FireEvent("OnParametersPressed", ref OnParametersPressed));
        Bind(settings.startAssemblyAction, () => FireEvent("OnStartAssembly", ref OnStartAssemblyPressed));
        Bind(settings.confirmAction, () => FireEvent("OnJoystickClick", ref OnJoystickClick));
        Bind(settings.addSnapPointAction, () => FireEvent("OnAddSnapPoint", ref OnAddSnapPoint));
        Bind(settings.deleteSnapPointAction, () => FireEvent("OnDeleteSnapPoint", ref OnDeleteSnapPoint));

        EnableNavigateAction();

        Debug.Log("[XRIInputHandler] OnEnable complete — all bindings attempted.");
    }

    private void OnDisable()
    {
        Debug.Log("[XRIInputHandler] OnDisable — unbinding all actions.");

        if (settings == null) return;

        Unbind(settings.freezeAction);
        Unbind(settings.snapEditAction);
        Unbind(settings.parametersAction);
        Unbind(settings.startAssemblyAction);
        Unbind(settings.confirmAction);
        Unbind(settings.addSnapPointAction);
        Unbind(settings.deleteSnapPointAction);

        settings.navigateAction?.action.Disable();
    }

    private void Update()
    {
        if (settings?.navigateAction != null)
            JoystickAxis = settings.navigateAction.action.ReadValue<Vector2>();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Event fire helper — logs subscriber count so you know if ModeManager
    // has subscribed before the first button press
    // ─────────────────────────────────────────────────────────────────────────

    private static void FireEvent(string eventName, ref Action evt)
    {
        int count = evt?.GetInvocationList().Length ?? 0;
        Debug.Log($"[XRIInputHandler] '{eventName}' fired — subscriber count: {count}");

        if (count == 0)
            Debug.LogWarning($"[XRIInputHandler] '{eventName}' has NO subscribers. ModeManager may not have called Start yet, or is missing from the scene.");

        evt?.Invoke();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Binding helpers
    // ─────────────────────────────────────────────────────────────────────────

    private readonly System.Collections.Generic.Dictionary<InputActionReference, Action<InputAction.CallbackContext>>
        _bindings = new();

    private void Bind(InputActionReference r, Action callback)
    {
        if (r == null)
        {
            Debug.LogWarning("[XRIInputHandler] Bind — InputActionReference is NULL. Assign it in AssemblySettings.");
            return;
        }

        if (r.action == null)
        {
            Debug.LogWarning($"[XRIInputHandler] Bind — r.action is NULL for reference '{r.name}'. Check your Input Action Asset.");
            return;
        }

        // Guard: don't double-bind the same reference.
        if (_bindings.ContainsKey(r))
        {
            Debug.LogWarning($"[XRIInputHandler] Bind — '{r.action.name}' is already bound, skipping duplicate.");
            return;
        }

        void Handler(InputAction.CallbackContext ctx)
        {
            Debug.Log($"[XRIInputHandler] Raw InputAction fired: name='{r.action.name}' phase={ctx.phase} time={ctx.time:F3}");
            callback();
        }

        _bindings[r] = Handler;
        r.action.performed += Handler;
        r.action.Enable();

        Debug.Log($"[XRIInputHandler] Bound '{r.action.name}' (enabled={r.action.enabled}, bindings={r.action.bindings.Count})");

        // Log each binding path so you can verify the correct device/button is wired.
        foreach (var b in r.action.bindings)
            Debug.Log($"[XRIInputHandler]   binding path: '{b.effectivePath}' overridePath: '{b.overridePath}'");
    }

    private void Unbind(InputActionReference r)
    {
        if (r == null) return;
        if (!_bindings.TryGetValue(r, out var handler)) return;

        r.action.performed -= handler;
        r.action.Disable();
        _bindings.Remove(r);

        Debug.Log($"[XRIInputHandler] Unbound '{r.action?.name}'.");
    }

    private void EnableNavigateAction()
    {
        var r = settings.navigateAction;
        if (r == null)
        {
            Debug.LogWarning("[XRIInputHandler] navigateAction is NULL in AssemblySettings.");
            return;
        }

        var action = r.action;
        if (action == null)
        {
            Debug.LogWarning("[XRIInputHandler] navigateAction.action is NULL — check Input Action Asset.");
            return;
        }

        if (action.type != InputActionType.Value)
        {
            Debug.LogError(
                $"[XRIInputHandler] navigateAction '{action.name}' is type '{action.type}' — " +
                "must be type 'Value' with a Vector2 binding (e.g. Primary2DAxis). " +
                "Change the action type in your Input Action Asset.");
        }

        action.Enable();
        Debug.Log($"[XRIInputHandler] navigateAction '{action.name}' enabled (type={action.type}).");
    }
}