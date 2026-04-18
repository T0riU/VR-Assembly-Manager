using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// Singleton notification plate.
/// Attach to the Canvas GameObject that already exists in the scene.
///
/// Call:  ErrorPlate.Instance.Show("Your message here");
///        ErrorPlate.Instance.Show("Custom message", color: Color.red, duration: 5f);
///
/// The canvas is positioned in front of the player camera, shown for
/// <see cref="AssemblySettings.notificationDuration"/> seconds, then hidden.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class ErrorPlate : MonoBehaviour
{
    public static ErrorPlate Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("References")]
    [Tooltip("TMP label that displays the message text.")]
    public TMP_Text messageLabel;

    [Header("Placement")]
    [Tooltip("Distance in front of the camera.")]
    public float forwardDistance = 1.5f;
    [Tooltip("Vertical offset relative to camera position.")]
    public float heightOffset = 0f;
    [Tooltip("The plate always faces the camera (billboard).")]
    public bool faceCamera = true;

    [Header("Defaults (overridden by AssemblySettings if available)")]
    [Tooltip("Seconds the plate stays visible when no duration is passed explicitly.")]
    public float defaultDuration = 3f;
    public Color defaultColor = new Color(0.2f, 1f, 0.4f); // green

    // ── Private ───────────────────────────────────────────────────────────────
    private Canvas _canvas;
    private Coroutine _hideCoroutine;

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _canvas = GetComponent<Canvas>();
        _canvas.enabled = false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Public API
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Shows the notification plate in front of the player with the given message.
    /// Uses duration from AssemblySettings if available, otherwise <see cref="defaultDuration"/>.
    /// </summary>
    public void Show(string message)
    {
        float dur = ResolveSettings()?.notificationDuration ?? defaultDuration;
        Color color = defaultColor;
        ShowInternal(message, color, dur);
    }

    /// <summary>Shows with explicit color and duration overrides.</summary>
    public void Show(string message, Color color, float duration = -1f)
    {
        float dur = duration > 0f
            ? duration
            : (ResolveSettings()?.notificationDuration ?? defaultDuration);
        ShowInternal(message, color, dur);
    }

    /// <summary>Hide immediately without waiting for the timer.</summary>
    public void HideImmediate()
    {
        if (_hideCoroutine != null) { StopCoroutine(_hideCoroutine); _hideCoroutine = null; }
        _canvas.enabled = false;
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Internal
    // ═════════════════════════════════════════════════════════════════════════

    private void ShowInternal(string message, Color color, float duration)
    {
        // Cancel any running hide timer
        if (_hideCoroutine != null) { StopCoroutine(_hideCoroutine); _hideCoroutine = null; }

        // Set text & colour
        if (messageLabel != null)
        {
            messageLabel.text = message;
            messageLabel.color = color;
        }

        // Position canvas in front of player
        PlaceInFrontOfPlayer();

        _canvas.enabled = true;
        _hideCoroutine = StartCoroutine(HideAfter(duration));

        Debug.Log($"[ErrorPlate] Show ({duration:F1}s): {message}");
    }

    private void PlaceInFrontOfPlayer()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        transform.position = cam.transform.position
                           + forward * forwardDistance
                           + Vector3.up * heightOffset;

        if (faceCamera)
        {
            Vector3 lookDir = transform.position - cam.transform.position;
            if (lookDir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    private IEnumerator HideAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        _canvas.enabled = false;
        _hideCoroutine = null;
        Debug.Log("[ErrorPlate] Hidden.");
    }

    private static AssemblySettings ResolveSettings() =>
        PartRegistry.Instance != null ? PartRegistry.Instance.GetDefaultSettings() : null;
}