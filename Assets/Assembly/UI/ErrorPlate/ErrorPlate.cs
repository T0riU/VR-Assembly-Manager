using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Canvas))]
public class ErrorPlate : MonoBehaviour
{
    public static ErrorPlate Instance { get; private set; }

    [Header("References")]
    public TMP_Text messageLabel;
    [Tooltip("TMP label showing countdown e.g. '2.5s'")]
    public TMP_Text countdownLabel;
    [Tooltip("Button that hides the plate immediately")]
    public Button closeButton;

    [Header("Placement")]
    public float forwardDistance = 1f;
    public float heightOffset = 0f;
    public bool faceCamera = true;

    [Header("Defaults")]
    public float defaultDuration = 3f;
    public Color defaultColor = new Color(0.2f, 1f, 0.4f);

    private Canvas _canvas;
    private Coroutine _hideCoroutine;
    private float _remainingTime;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        _canvas = GetComponent<Canvas>();
        _canvas.enabled = false;

        if (closeButton != null)
            closeButton.onClick.AddListener(HideImmediate);
    }

    private void Update()
    {
        if (!_canvas.enabled) return;
        if (_remainingTime <= 0f) return;

        _remainingTime -= Time.deltaTime;

        if (countdownLabel != null)
            countdownLabel.text = Mathf.Max(0f, _remainingTime).ToString("F1") + "s";
    }

    public void Show(string message)
    {
        float dur = ResolveSettings()?.notificationDuration ?? defaultDuration;
        ShowInternal(message, defaultColor, dur);
    }

    public void Show(string message, Color color, float duration = -1f)
    {
        float dur = duration > 0f
            ? duration
            : (ResolveSettings()?.notificationDuration ?? defaultDuration);
        ShowInternal(message, color, dur);
    }

    public void ShowStats(AssemblyStats stats, float duration = 15f)
    {
        if (stats == null) return;

        string text = stats.GetSummary();
        Color color = stats.ScoreFinal >= 0.8f
            ? new Color(0.2f, 1f, 0.4f)   // green — good result
            : stats.ScoreFinal >= 0.6f
                ? new Color(1f, 0.85f, 0f) // yellow — ok
                : new Color(1f, 0.3f, 0.3f); // red — poor

        ShowInternal(text, color, duration);
        Debug.Log("[ErrorPlate] ShowStats called.");
    }

    public void HideImmediate()
    {
        if (_hideCoroutine != null) { StopCoroutine(_hideCoroutine); _hideCoroutine = null; }
        _canvas.enabled = false;
        _remainingTime = 0f;

        if (countdownLabel != null) countdownLabel.text = "";
        Debug.Log("[ErrorPlate] Hidden immediately.");
    }

 
    private void ShowInternal(string message, Color color, float duration)
    {
        if (_hideCoroutine != null) { StopCoroutine(_hideCoroutine); _hideCoroutine = null; }

        if (messageLabel != null)
        {
            messageLabel.text = message;
            messageLabel.color = color;
        }

        _remainingTime = duration;

        if (countdownLabel != null)
            countdownLabel.text = duration.ToString("F1") + "s";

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
        _remainingTime = 0f;
        _hideCoroutine = null;

        if (countdownLabel != null) countdownLabel.text = "";
        Debug.Log("[ErrorPlate] Hidden by timer.");
    }

    private static AssemblySettings ResolveSettings() =>
        PartRegistry.Instance != null ? PartRegistry.Instance.GetDefaultSettings() : null;
}