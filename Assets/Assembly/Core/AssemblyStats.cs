using System;
using UnityEngine;
using TMPro;

/// <summary>
/// Tracks elapsed time for an assembly session.
/// Start / Stop / Reset are called by AssemblyModeManager.
/// Optionally drives a TMP label to show a live HH:MM:SS readout.
/// </summary>
public class AssemblyStats : MonoBehaviour
{
    public static AssemblyStats Instance { get; private set; }

    private TMP_Text timerLabel;
    public TMP_Text GetTimerLabel() => timerLabel;
    public void SetTimerLabel(TMP_Text value) => timerLabel = value;

    // ── State ─────────────────────────────────────────────────────────────────
    public bool IsRunning { get; private set; }
    public float ElapsedSeconds { get; private set; }

    /// <summary>Fired when the timer is stopped.</summary>
    public event Action<float> OnTimerStopped;

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        if (!IsRunning) return;
        ElapsedSeconds += Time.deltaTime;
        UpdateLabel();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    public void StartTimer()
    {
        IsRunning = true;
        Debug.Log("[AssemblyStats] Timer started.");
    }

    public void StopTimer()
    {
        if (!IsRunning) return;
        IsRunning = false;
        Debug.Log($"[AssemblyStats] Timer stopped at {FormatTime(ElapsedSeconds)}.");
        OnTimerStopped?.Invoke(ElapsedSeconds);
    }

    public void ResetTimer()
    {
        IsRunning = false;
        ElapsedSeconds = 0f;
        UpdateLabel();
        Debug.Log("[AssemblyStats] Timer reset.");
    }

    // ─────────────────────────────────────────────────────────────────────────

    private void UpdateLabel()
    {
        if (timerLabel != null)
            timerLabel.text = FormatTime(ElapsedSeconds);
    }

    public static string FormatTime(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)(seconds % 3600 / 60);
        int s = (int)(seconds % 60);
        return h > 0 ? $"{h:D2}:{m:D2}:{s:D2}" : $"{m:D2}:{s:D2}";
    }
}