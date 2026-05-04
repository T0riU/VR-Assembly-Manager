using UnityEngine;
public class AssemblySettingsSaver : MonoBehaviour
{

    public static AssemblySettingsSaver Instance { get; private set; }

    [Header("─── Settings Asset ──────────────────────────────────────────────")]
    [Tooltip("The single AssemblySettings asset.\n" +
             "Leave blank to auto-load from Resources/AssemblySettings.")]
    public AssemblySettings settings;

    [Header("─── Options ────────────────────────────────────────────────────")]
    [Tooltip("If true, this GameObject survives scene loads (recommended for a bootstrap scene).")]
    public bool dontDestroyOnLoad = true;

    [Tooltip("If true, logs a warning when the app quits with unsaved in-flight changes.\n" +
             "Changes are always saved on quit regardless of this flag.")]
    public bool logOnQuit = true;


    private void Awake()
    {
        // ── Singleton guard ───────────────────────────────────────────────────
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[AssemblySettingsSaver] Duplicate instance destroyed. " +
                             "Only one loader should exist in the scene.");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dontDestroyOnLoad)
            DontDestroyOnLoad(gameObject);

        // ── Resolve settings asset ────────────────────────────────────────────
        if (settings == null)
        {
            Debug.LogError("[AssemblySettingsSaver] Settings is NULL! Assign it in Inspector.");
            return;
        }

        // ── Load saved preferences over the asset defaults ────────────────────
        AssemblySettingsPersistence.Load(settings);
    }

    private void OnApplicationQuit()
    {
        if (settings == null)
        {
            Debug.LogWarning("[AssemblySettingsSaver] OnApplicationQuit — settings is null, nothing saved.");
            return;
        }

        if (logOnQuit)
            Debug.Log("[AssemblySettingsSaver] Application quitting — saving settings.");

        AssemblySettingsPersistence.Save(settings);
    }

    /// <summary>
    /// Saves current settings immediately (e.g. called by a "Save" button in the UI).
    /// </summary>
    public void SaveNow()
    {
        if (settings == null)
        {
            Debug.LogWarning("[AssemblySettingsSaver] SaveNow — settings is null.");
            return;
        }
        AssemblySettingsPersistence.Save(settings);
    }

    /// <summary>
    /// Resets all PlayerPrefs keys to asset defaults and reloads values.
    /// Call this from a "Reset to Defaults" button in the Settings UI.
    /// </summary>
    public void ResetToDefaults()
    {
        if (settings == null)
        {
            Debug.LogWarning("[AssemblySettingsSaver] ResetToDefaults — settings is null.");
            return;
        }

        AssemblySettingsPersistence.DeleteAll();
        Debug.Log("[AssemblySettingsSaver] Settings reset to asset defaults.");
    }
}