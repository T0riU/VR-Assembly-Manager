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

    public event Action OnDeletePartPressed;
    public event Action OnDeleteModeCloseButtonPressed;
    public event Action OnMenuPressed;

    //public event Action OnSuspendPressed;
    //public event Action OnDisassemblePressed;
    public Vector2 ParametersAxis { get; private set; }
    public Vector2 SnapEditAxis { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        //Debug.Log($"[XRIInputHandler] Awake — settings={(settings != null ? settings.name : "NULL")}");
    }

    private void OnEnable()
    {
        //Debug.Log("[XRIInputHandler] OnEnable called.");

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
        Bind(settings.deletePartAction, () => FireEvent("OnDeletePartPressed", ref OnDeletePartPressed));
        Bind(settings.deleteModeClose, () => FireEvent("OnDeleteModeCloseButtonPressed", ref OnDeleteModeCloseButtonPressed));
        Bind(settings.enterMenuMode, () => FireEvent("OnMenuPressed", ref OnMenuPressed));

        Bind(settings.suspendAction, () => {
            //FireEvent("OnSuspendPressed", ref OnSuspendPressed);
            AssemblyModeManager.Instance?.OnSuspendButtonPressed();
        });
        Bind(settings.disassembleAction, () => {
            //FireEvent("OnDisassemblePressed", ref OnDisassemblePressed);
            AssemblyModeManager.Instance?.OnDisassembleButtonPressed();
        });

        EnableValueAction(settings.parametersNavigateAction, "parametersNavigateAction");
        EnableValueAction(settings.snapEditNavigateAction, "snapEditNavigateAction");

        //Debug.Log("[XRIInputHandler] OnEnable complete — all bindings attempted.");
    }
    private void OnDisable()
    {
        //Debug.Log("[XRIInputHandler] OnDisable — unbinding all actions.");

        if (settings == null) return;

        Unbind(settings.freezeAction);
        Unbind(settings.snapEditAction);
        Unbind(settings.parametersAction);
        Unbind(settings.startAssemblyAction);
        Unbind(settings.confirmAction);
        Unbind(settings.addSnapPointAction);
        Unbind(settings.deleteSnapPointAction);
        Unbind(settings.deletePartAction);
        Unbind(settings.deleteModeClose);
        Unbind(settings.enterMenuMode);
        Unbind(settings.suspendAction);
        Unbind(settings.disassembleAction);

        settings.parametersNavigateAction?.action.Disable();
        settings.snapEditNavigateAction?.action.Disable();
    }
    private void Update()
    {
        if (settings == null) return;
        if (settings.parametersNavigateAction != null)
            ParametersAxis = settings.parametersNavigateAction.action.ReadValue<Vector2>();
        if (settings.snapEditNavigateAction != null)
            SnapEditAxis = settings.snapEditNavigateAction.action.ReadValue<Vector2>();
    }
    private void EnableValueAction(InputActionReference r, string name)
    {
        if (r == null) { Debug.LogWarning($"[XRIInputHandler] {name} is NULL."); return; }
        if (r.action == null) { Debug.LogWarning($"[XRIInputHandler] {name}.action is NULL."); return; }
        if (r.action.type != InputActionType.Value)
            Debug.LogError($"[XRIInputHandler] {name} must be type 'Value' (Vector2).");
        r.action.Enable();
        //Debug.Log($"[XRIInputHandler] {name} '{r.action.name}' enabled.");
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Event fire helper
    // ─────────────────────────────────────────────────────────────────────────
    private static void FireEvent(string eventName, ref Action evt)
    {
        int count = evt?.GetInvocationList().Length ?? 0;
        //Debug.Log($"[XRIInputHandler] '{eventName}' fired — subscriber count: {count}");

        if (count == 0)
            Debug.LogWarning($"[XRIInputHandler] '{eventName}' has NO subscribers.");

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
            Debug.LogWarning($"[XRIInputHandler] Bind — r.action is NULL for reference '{r.name}'.");
            return;
        }

        if (_bindings.ContainsKey(r))
        {
            Debug.LogWarning($"[XRIInputHandler] Bind — '{r.action.name}' is already bound, skipping duplicate.");
            return;
        }

        void Handler(InputAction.CallbackContext ctx)
        {
            //Debug.Log($"[XRIInputHandler] Raw InputAction fired: name='{r.action.name}' phase={ctx.phase} time={ctx.time:F3}");
            callback();
        }

        _bindings[r] = Handler;
        r.action.performed += Handler;
        r.action.Enable();

        //Debug.Log($"[XRIInputHandler] Bound '{r.action.name}' (enabled={r.action.enabled}, bindings={r.action.bindings.Count})");

        //foreach (var b in r.action.bindings)
        //    Debug.Log($"[XRIInputHandler]   binding path: '{b.effectivePath}' overridePath: '{b.overridePath}'");
    }
    private void Unbind(InputActionReference r)
    {
        if (r == null) return;
        if (!_bindings.TryGetValue(r, out var handler)) return;

        r.action.performed -= handler;
        r.action.Disable();
        _bindings.Remove(r);

        //Debug.Log($"[XRIInputHandler] Unbound '{r.action?.name}'.");
    }
}