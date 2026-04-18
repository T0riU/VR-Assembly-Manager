using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu.  Buttons: Play → AssemblyShopMenu, Settings → SettingsMenu, Quit.
/// </summary>
public class MainMenuScreen : UIScreen
{
    [Header("Buttons")]
    public Button playButton;
    public Button settingsButton;
    public Button quitButton;

    private void Start()
    {
        playButton?.onClick.AddListener(OnPlay);
        settingsButton?.onClick.AddListener(OnSettings);
        quitButton?.onClick.AddListener(OnQuit);
    }

    private void OnDestroy()
    {
        playButton?.onClick.RemoveListener(OnPlay);
        settingsButton?.onClick.RemoveListener(OnSettings);
        quitButton?.onClick.RemoveListener(OnQuit);
    }

    public override void OnShow()
    {
        AppModeManager.Instance?.EnterMenu();
    }

    // ── Handlers ──────────────────────────────────────────────────────────────

    private void OnPlay() => UINavigator.Instance?.GoTo(UINavigator.Instance.assemblyShopMenu);
    private void OnSettings() => UINavigator.Instance?.GoTo(UINavigator.Instance.settingsMenu);

    private void OnQuit()
    {
        Debug.Log("[MainMenuScreen] Quit.");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}