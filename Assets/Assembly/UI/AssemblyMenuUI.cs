using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;
public class AssemblyPlayUI : MonoBehaviour
{
    [Header("Action buttons")]
    public Button startButton;
    public Button reloadButton;
    public Button exitButton;

    [Header("Toggle buttons")]
    public Button toggleTipsButton;
    public Button toggleGizmosButton;
    public Button toggleLabelsButton;

    [Header("Timer display")]
    public TMPro.TMP_Text timerLabel;
    public TMPro.TMP_Text bestTimeLabel;
    // ── Toggle state ──────────────────────────────────────────────────────────
    private bool _tipsOn = true;
    private bool _gizmosOn = true;
    private bool _labelsOn = true;

    // ─────────────────────────────────────────────────────────────────────────

    private void Start()
    {
        startButton?.onClick.AddListener(OnStart);
        reloadButton?.onClick.AddListener(OnReload);
        exitButton?.onClick.AddListener(OnExit);

        toggleTipsButton?.onClick.AddListener(OnToggleTips);
        toggleGizmosButton?.onClick.AddListener(OnToggleGizmos);
        toggleLabelsButton?.onClick.AddListener(OnToggleLabels);
        if (AssemblyStats.Instance != null && timerLabel != null)
            AssemblyStats.Instance.SetTimerLabel(timerLabel);
        if (AssemblyStats.Instance != null)
            AssemblyStats.Instance.OnTimerStopped += OnAssemblyComplete;
        UpdateBestTimeLabel();
    }
    private void OnDestroy()
    {
        startButton?.onClick.RemoveListener(OnStart);
        reloadButton?.onClick.RemoveListener(OnReload);
        exitButton?.onClick.RemoveListener(OnExit);

        toggleTipsButton?.onClick.RemoveListener(OnToggleTips);
        toggleGizmosButton?.onClick.RemoveListener(OnToggleGizmos);
        toggleLabelsButton?.onClick.RemoveListener(OnToggleLabels);

        if (AssemblyStats.Instance != null)
            AssemblyStats.Instance.OnTimerStopped -= OnAssemblyComplete;
    }
    private void OnStart()
    {
        AssemblyModeManager.Instance?.StartAssembly();
    }

    private void OnReload()
    {
        AssemblyModeManager.Instance?.ReloadAssembly();
    }

    private void OnExit()
    {
        AssemblyModeManager.Instance?.ExitAssemblyMode();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Toggle handlers
    // ─────────────────────────────────────────────────────────────────────────

    private void OnToggleTips()
    {
        _tipsOn = !_tipsOn;
        AssemblyModeManager.Instance?.ToggleTips();
    }

    private void OnToggleGizmos()
    {
        _gizmosOn = !_gizmosOn;
        AssemblyModeManager.Instance?.ToggleGizmos();
    }

    private void OnToggleLabels()
    {
        _labelsOn = !_labelsOn;
        AssemblyModeManager.Instance?.ToggleLabels();
    }


    // ─────────────────────────────────────────────────────────────────────────
    private void OnAssemblyComplete(float elapsed)
    {
        string name = AssemblyModeManager.Instance?.currentAssemblyName;
        if (!string.IsNullOrEmpty(name))
            AssemblySaveSystem.Instance?.UpdateAssemblyStats(name, elapsed);

        UpdateBestTimeLabel();
    }
    private void UpdateBestTimeLabel()
    {
        if (bestTimeLabel == null) return;
        string name = AssemblyModeManager.Instance?.currentAssemblyName;
        if (string.IsNullOrEmpty(name)) { bestTimeLabel.text = "Best: —"; return; }

        string path = AssemblySaveSystem.Instance?.GetAssemblyFilePath(name);
        if (path == null || !File.Exists(path)) { bestTimeLabel.text = "Best: —"; return; }
        try
        {
            var data = JsonUtility.FromJson<AssemblySaveData>(File.ReadAllText(path));
            bestTimeLabel.text = data.bestAssemblyTime > 0f
                ? $"Best: {AssemblyStats.FormatTime(data.bestAssemblyTime)}"
                : "Best: —";
        }
        catch { bestTimeLabel.text = "Best: —"; }
    }
}