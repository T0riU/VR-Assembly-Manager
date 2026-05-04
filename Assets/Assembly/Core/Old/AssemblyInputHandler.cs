using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Обрабатывает ввод через Unity Input System (ActionMap).
/// Кнопка 1 — зависить деталь / показать AttachPoints.
/// Кнопка 2 — разобрать конструкцию.
/// Подключается к ActionMap «Assembly».
/// </summary>
public class AssemblyInputHandler : MonoBehaviour
{
    [Header("Input Actions")]
    [Tooltip("Action для зависания детали (например: Primary Button на контроллере)")]
    public InputActionReference suspendAction;

    [Tooltip("Action для разборки конструкции (например: Secondary Button)")]
    public InputActionReference disassembleAction;

    // ─────────────────────────────────────────────────────────
    // Unity Lifecycle
    // ─────────────────────────────────────────────────────────

    private void OnEnable()
    {
        if (suspendAction != null)
        {
            suspendAction.action.Enable();
            suspendAction.action.performed += OnSuspendPerformed;
        }

        if (disassembleAction != null)
        {
            disassembleAction.action.Enable();
            disassembleAction.action.performed += OnDisassemblePerformed;
        }
    }

    private void OnDisable()
    {
        if (suspendAction != null)
        {
            suspendAction.action.performed -= OnSuspendPerformed;
            suspendAction.action.Disable();
        }

        if (disassembleAction != null)
        {
            disassembleAction.action.performed -= OnDisassemblePerformed;
            disassembleAction.action.Disable();
        }
    }

    // ─────────────────────────────────────────────────────────
    // Callbacks
    // ─────────────────────────────────────────────────────────

    private void OnSuspendPerformed(InputAction.CallbackContext ctx)
    {
        if (AssemblyManager.Instance != null)
            AssemblyManager.Instance.OnSuspendButtonPressed();
        if (AssemblyModeManager.Instance != null)
            AssemblyModeManager.Instance?.OnSuspendButtonPressed();
    }

    private void OnDisassemblePerformed(InputAction.CallbackContext ctx)
    {
        if (AssemblyManager.Instance != null)
            AssemblyManager.Instance.OnDisassembleButtonPressed();
        if (AssemblyModeManager.Instance != null)
            AssemblyModeManager.Instance.OnDisassembleButtonPressed();
    }
}