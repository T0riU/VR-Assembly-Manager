using UnityEngine;
using UnityEngine.UI;


public class SettingsMenuScreen : UIScreen
{
    [Header("Navigation")]
    public Button backButton;

    // ── Extend: add your settings controls here ───────────────────────────────
    // public Slider volumeSlider;
    // public Toggle  hapticToggle;

    private void Start() => backButton?.onClick.AddListener(OnBack);
    private void OnDestroy() => backButton?.onClick.RemoveListener(OnBack);
    private void OnBack() => UINavigator.Instance?.GoBack();
}
