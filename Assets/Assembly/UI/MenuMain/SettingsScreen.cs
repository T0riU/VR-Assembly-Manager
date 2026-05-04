using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class SettingsMenuScreen : UIScreen
{

    [Header("─── Navigation ─────────────────────────────────────────────────")]
    public Button backButton;
    public Button saveButton;
    public Button resetButton;


    [Header("─── Freeze ──────────────────────────────────────────────────────")]
    [Tooltip("Slider: frozenPartAlpha  [0 – 1]")]
    public Slider frozenPartAlphaSlider;
    public TextMeshProUGUI frozenPartAlphaLabel;

    [Header("─── Highlight ───────────────────────────────────────────────────")]
    [Tooltip("Slider: pulseSpeed  [1 – 15]")]
    public Slider pulseSpeedSlider;
    public TextMeshProUGUI pulseSpeedLabel;

    [Header("─── Order Label ─────────────────────────────────────────────────")]
    [Tooltip("Slider: orderLabelHeightOffset  [0 – 2]")]
    public Slider orderLabelHeightOffsetSlider;
    public TextMeshProUGUI orderLabelHeightOffsetLabel;

    [Header("─── Part Spawning ───────────────────────────────────────────────")]
    [Tooltip("Slider: spawnDistance  [0.5 – 15]")]
    public Slider spawnDistanceSlider;
    public TextMeshProUGUI spawnDistanceLabel;

    [Tooltip("Slider: spawnHorizontalSpread  [0 – 1]")]
    public Slider spawnHorizontalSpreadSlider;
    public TextMeshProUGUI spawnHorizontalSpreadLabel;

    [Tooltip("Slider: spawnVerticalSpread  [0 – 1]")]
    public Slider spawnVerticalSpreadSlider;
    public TextMeshProUGUI spawnVerticalSpreadLabel;

    [Header("─── Spawn Menu ──────────────────────────────────────────────────")]
    [Tooltip("Slider: menuSpawnDistance  [0.5 – 15]")]
    public Slider menuSpawnDistanceSlider;
    public TextMeshProUGUI menuSpawnDistanceLabel;

    [Header("─── Notifications ───────────────────────────────────────────────")]
    [Tooltip("Slider: notificationDuration  [1 – 50]")]
    public Slider notificationDurationSlider;
    public TextMeshProUGUI notificationDurationLabel;

    [Header("─── Disassemble Physics ─────────────────────────────────────────")]
    [Tooltip("Slider: explosionForce  [0 – 10]")]
    public Slider explosionForceSlider;
    public TextMeshProUGUI explosionForceLabel;

    [Tooltip("Slider: explosionRadius  [0 – 10]")]
    public Slider explosionRadiusSlider;
    public TextMeshProUGUI explosionRadiusLabel;

    [Tooltip("Slider: explosionUpward  [0 – 10]")]
    public Slider explosionUpwardSlider;
    public TextMeshProUGUI explosionUpwardLabel;


    // ──────────────────────────────────────────────────────────────────────────
    //  COLOR PICKERS
    //  Each group: 5 preset Buttons (button.image.color = the colour it applies)
    //              + an Image that previews the currently active colour.
    // ──────────────────────────────────────────────────────────────────────────

    [Header("─── Color Pickers ───────────────────────────────────────────────")]

    [Tooltip("5 preset colour buttons for highlightColor.")]
    public List<Button> highlightColorButtons;

    [Tooltip("5 preset colour buttons for errorColor.")]
    public List<Button> errorColorButtons;

    [Tooltip("5 preset colour buttons for deleteHighlightColor.")]
    public List<Button> deleteColorButtons;
    private AssemblySettings S => AssemblySettingsSaver.Instance?.settings;
    [System.Serializable]
    public class SceneObjectToggle
    {
        public Button button;
        public GameObject target;
    }
    [Header("─── Scene Visibility ─────────────────────────────────────────────")]
    public List<SceneObjectToggle> sceneObjects;
    private void SetupSceneToggles()
    {
        if (sceneObjects == null || sceneObjects.Count == 0) return;

        SceneObjectToggle selected = null;

        foreach (var obj in sceneObjects)
        {
            if (obj == null || obj.button == null) continue;

            var o = obj;

            o.button.onClick.RemoveAllListeners();

            o.button.onClick.AddListener(() =>
            {
                if (selected != null && selected.button != null)
                    selected.button.transform.localScale = Vector3.one;
                o.button.transform.localScale = Vector3.one * 0.7f;
                selected = o;
                foreach (var item in sceneObjects)
                {
                    if (item != null && item.target != null)
                        item.target.SetActive(false);
                }
                if (o.target != null)
                    o.target.SetActive(true);
            });
        }
    }
    private void Start()
    {
        if (S == null)
        {
            Debug.LogError("[SettingsMenuScreen] AssemblySettingsSaver.Instance or its settings " +
                           "is null. Make sure AssemblySettingsSaver exists in the scene.");
            return;
        }

        SetupSliders();
        SetupColorButtons();
        SetupSceneToggles();
        PopulateFromSettings();

        backButton?.onClick.AddListener(OnBack);
        saveButton?.onClick.AddListener(OnSave);
        resetButton?.onClick.AddListener(OnReset);
    }

    private void OnDestroy()
    {
        backButton?.onClick.RemoveListener(OnBack);
        saveButton?.onClick.RemoveListener(OnSave);
        resetButton?.onClick.RemoveListener(OnReset);

        RemoveSliderListeners();
        RemoveColorListeners();
    }

    private void SetupSliders()
    {
        // Configure min/max to match [Range(...)] in AssemblySettings
        ConfigureSlider(frozenPartAlphaSlider, 0f, 1f);
        ConfigureSlider(pulseSpeedSlider, 1f, 15f);
        ConfigureSlider(orderLabelHeightOffsetSlider, 0f, 2f);
        ConfigureSlider(spawnDistanceSlider, 0.5f, 15f);
        ConfigureSlider(spawnHorizontalSpreadSlider, 0f, 1f);
        ConfigureSlider(spawnVerticalSpreadSlider, 0f, 1f);
        ConfigureSlider(menuSpawnDistanceSlider, 0.5f, 15f);
        ConfigureSlider(notificationDurationSlider, 1f, 50f);
        ConfigureSlider(explosionForceSlider, 0f, 10f);
        ConfigureSlider(explosionRadiusSlider, 0f, 10f);
        ConfigureSlider(explosionUpwardSlider, 0f, 10f);

        // Callbacks — write directly to the ScriptableObject so all systems see changes immediately
        frozenPartAlphaSlider?.onValueChanged.AddListener(v => { S.frozenPartAlpha = v; UpdateLabel(frozenPartAlphaLabel, v, "F2"); });
        pulseSpeedSlider?.onValueChanged.AddListener(v => { S.pulseSpeed = v; UpdateLabel(pulseSpeedLabel, v, "F1"); });
        orderLabelHeightOffsetSlider?.onValueChanged.AddListener(v => { S.orderLabelHeightOffset = v; UpdateLabel(orderLabelHeightOffsetLabel, v, "F2"); });
        spawnDistanceSlider?.onValueChanged.AddListener(v => { S.spawnDistance = v; UpdateLabel(spawnDistanceLabel, v, "F2"); });
        spawnHorizontalSpreadSlider?.onValueChanged.AddListener(v => { S.spawnHorizontalSpread = v; UpdateLabel(spawnHorizontalSpreadLabel, v, "F2"); });
        spawnVerticalSpreadSlider?.onValueChanged.AddListener(v => { S.spawnVerticalSpread = v; UpdateLabel(spawnVerticalSpreadLabel, v, "F2"); });
        menuSpawnDistanceSlider?.onValueChanged.AddListener(v => { S.menuSpawnDistance = v; UpdateLabel(menuSpawnDistanceLabel, v, "F2"); });
        notificationDurationSlider?.onValueChanged.AddListener(v => { S.notificationDuration = v; UpdateLabel(notificationDurationLabel, v, "F1"); });
        explosionForceSlider?.onValueChanged.AddListener(v => { S.explosionForce = v; UpdateLabel(explosionForceLabel, v, "F1"); });
        explosionRadiusSlider?.onValueChanged.AddListener(v => { S.explosionRadius = v; UpdateLabel(explosionRadiusLabel, v, "F1"); });
        explosionUpwardSlider?.onValueChanged.AddListener(v => { S.explosionUpward = v; UpdateLabel(explosionUpwardLabel, v, "F2"); });
    }

    private void RemoveSliderListeners()
    {
        frozenPartAlphaSlider?.onValueChanged.RemoveAllListeners();
        pulseSpeedSlider?.onValueChanged.RemoveAllListeners();
        orderLabelHeightOffsetSlider?.onValueChanged.RemoveAllListeners();
        spawnDistanceSlider?.onValueChanged.RemoveAllListeners();
        spawnHorizontalSpreadSlider?.onValueChanged.RemoveAllListeners();
        spawnVerticalSpreadSlider?.onValueChanged.RemoveAllListeners();
        menuSpawnDistanceSlider?.onValueChanged.RemoveAllListeners();
        notificationDurationSlider?.onValueChanged.RemoveAllListeners();
        explosionForceSlider?.onValueChanged.RemoveAllListeners();
        explosionRadiusSlider?.onValueChanged.RemoveAllListeners();
        explosionUpwardSlider?.onValueChanged.RemoveAllListeners();
    }

    private static void ConfigureSlider(Slider s, float min, float max)
    {
        if (s == null) return;
        s.minValue = min;
        s.maxValue = max;
        s.wholeNumbers = false;
    }

    private static void UpdateLabel(TextMeshProUGUI lbl, float value, string fmt)
    {
        if (lbl != null) lbl.text = value.ToString(fmt);
    }

    private void SetupColorButtons()
    {
        RegisterColorGroup(highlightColorButtons, c => S.highlightColor = c);
        RegisterColorGroup(errorColorButtons, c => S.errorColor = c);
        RegisterColorGroup(deleteColorButtons, c => S.deleteHighlightColor = c);
    }

    private static void RegisterColorGroup(List<Button> buttons, System.Action<Color> apply)
    {
        if (buttons == null) return;
        Button selected = null;

        foreach (var btn in buttons)
        {
            if (btn == null) continue;
            var b = btn;
            btn.onClick.AddListener(() =>
            {
                if (selected != null)
                    selected.transform.localScale = Vector3.one;
                b.transform.localScale = Vector3.one * 0.7f;
                selected = b;

                apply(b.image.color);
            });
        }
    }

    private static void RemoveColorGroupListeners(List<Button> buttons)
    {
        if (buttons == null) return;
        foreach (var btn in buttons)
            btn?.onClick.RemoveAllListeners();
    }

    private void RemoveColorListeners()
    {
        RemoveColorGroupListeners(highlightColorButtons);
        RemoveColorGroupListeners(errorColorButtons);
        RemoveColorGroupListeners(deleteColorButtons);
    }

    private void PopulateFromSettings()
    {
        if (S == null) return;

        SetSlider(frozenPartAlphaSlider, frozenPartAlphaLabel, S.frozenPartAlpha, "F2");
        SetSlider(pulseSpeedSlider, pulseSpeedLabel, S.pulseSpeed, "F1");
        SetSlider(orderLabelHeightOffsetSlider, orderLabelHeightOffsetLabel, S.orderLabelHeightOffset, "F2");
        SetSlider(spawnDistanceSlider, spawnDistanceLabel, S.spawnDistance, "F2");
        SetSlider(spawnHorizontalSpreadSlider, spawnHorizontalSpreadLabel, S.spawnHorizontalSpread, "F2");
        SetSlider(spawnVerticalSpreadSlider, spawnVerticalSpreadLabel, S.spawnVerticalSpread, "F2");
        SetSlider(menuSpawnDistanceSlider, menuSpawnDistanceLabel, S.menuSpawnDistance, "F2");
        SetSlider(notificationDurationSlider, notificationDurationLabel, S.notificationDuration, "F1");
        SetSlider(explosionForceSlider, explosionForceLabel, S.explosionForce, "F1");
        SetSlider(explosionRadiusSlider, explosionRadiusLabel, S.explosionRadius, "F1");
        SetSlider(explosionUpwardSlider, explosionUpwardLabel, S.explosionUpward, "F2");
    }

    private static void SetSlider(Slider slider, TextMeshProUGUI lbl, float value, string fmt)
    {
        if (slider == null) return;
        slider.SetValueWithoutNotify(value);
        UpdateLabel(lbl, value, fmt);
    }

    private void OnBack()
    {
        AssemblySettingsSaver.Instance?.SaveNow();
        UINavigator.Instance?.GoBack();
    }

    private void OnSave()
    {
        AssemblySettingsSaver.Instance?.SaveNow();
    }

    private void OnReset()
    {
        AssemblySettingsSaver.Instance?.ResetToDefaults();
        PopulateFromSettings();
    }
}