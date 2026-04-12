using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

public class AssemblyController : MonoBehaviour, IAssemblyController
{
    public static AssemblyController Instance { get; private set; }

    [Header("Dependencies")]
    public AssemblySettings settings;
    public XRIInputHandler inputHandler;
    public StatsService statsService;

    public bool IsRunning => _assemblyRunning;

    private int _currentStep;
    private float _assemblyTimer;
    private bool _assemblyRunning;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (inputHandler == null)
        {
            Debug.LogError("[AssemblyController] inputHandler not assigned.");
            return;
        }

        // Assembly start is intentionally disabled.
        // Subscribe to the event so button presses are consumed, but only log.
        inputHandler.OnStartAssemblyPressed += OnStartAssemblyBlocked;

        Debug.Log("[AssemblyController] Assembly start is DISABLED. Button press will be blocked.");
        statsService?.Reset();
    }

    private void OnDestroy()
    {
        if (inputHandler != null)
            inputHandler.OnStartAssemblyPressed -= OnStartAssemblyBlocked;
    }

    private void Update()
    {
        if (!_assemblyRunning || settings.assemblyTimeLimit <= 0f) return;
        _assemblyTimer -= Time.deltaTime;
        if (_assemblyTimer <= 0f)
            FinishAssembly(timedOut: true);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Blocked start handler
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Replaces StartAssembly. Assembly start is disabled — pressing the button
    /// only writes a debug message and does nothing else.
    /// </summary>
    private void OnStartAssemblyBlocked()
    {
        Debug.Log("[AssemblyController] BLOCKED — assembly start is disabled.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Disabled. Calling this does nothing; it only logs a warning.
    /// Remove the BLOCKED guard and call the internal logic directly if re-enabling.
    /// </summary>
    public void StartAssembly()
    {
        Debug.LogWarning("[AssemblyController] StartAssembly() called directly but assembly is DISABLED.");
    }

    public void TrySnap(IPartBehaviour part)
    {
        if (part.OrderIndex != _currentStep) { ReportError(part); return; }

        var snap = (part as MonoBehaviour)?.GetComponent<ISnapPointProvider>();
        if (snap == null) { ReportError(part); return; }

        // Snap the part into place first.
        part.SnapTo(snap.SnapTransform);
        statsService?.RecordSuccess();
        SendHaptic(settings.snapHapticAmplitude, settings.snapHapticDuration);

        // Advance to next step BEFORE activating highlight on the next part,
        // so the highlight fires exactly once on the correct part.
        _currentStep++;
        ActivateStep(_currentStep);
    }

    public void ReportError(IPartBehaviour part)
    {
        statsService?.RecordError();
        (part as MonoBehaviour)?.GetComponent<IHighlightable>()?.FlashError();
        SendHaptic(settings.errorHapticAmplitude, settings.errorHapticDuration);
    }

    public void SetAssemblyOrder(List<IPartBehaviour> ordered) =>
        PartRegistry.Instance.SetOrder(ordered);

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private void ActivateStep(int index)
    {
        var parts = PartRegistry.Instance.GetOrderedParts();
        if (index >= parts.Count) { FinishAssembly(timedOut: false); return; }

        var nextPart = parts[index] as MonoBehaviour;
        nextPart?.GetComponent<IHighlightable>()?.SetHighlight(true);
    }

    private void FinishAssembly(bool timedOut)
    {
        _assemblyRunning = false;
        statsService?.Finish();
        Debug.Log(timedOut
            ? $"[AssemblyController] Timed out. Time={statsService?.TotalTime:F1}s Errors={statsService?.Errors}"
            : $"[AssemblyController] Complete!  Time={statsService?.TotalTime:F1}s Errors={statsService?.Errors}");
    }

    private static void SendHaptic(float amplitude, float duration)
    {
        InputDevices.GetDeviceAtXRNode(XRNode.LeftHand).SendHapticImpulse(0, amplitude, duration);
        InputDevices.GetDeviceAtXRNode(XRNode.RightHand).SendHapticImpulse(0, amplitude, duration);
    }
}