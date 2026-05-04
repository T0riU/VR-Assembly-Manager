using UnityEngine;

public static class AssemblySettingsPersistence
{
    private const string P = "AS_";
    public static void Load(AssemblySettings s)
    {
        if (s == null)
        {
            Debug.LogError("[AssemblySettingsPersistence] Load called with null settings reference.");
            return;
        }

        // ── Freeze ────────────────────────────────────────────────────────────
        s.frozenPartAlpha = GetFloat(nameof(s.frozenPartAlpha), s.frozenPartAlpha);

        // ── Highlight / Pulse ─────────────────────────────────────────────────
        s.pulseSpeed = GetFloat(nameof(s.pulseSpeed), s.pulseSpeed);

        // ── Colors ────────────────────────────────────────────────────────────
        s.highlightColor = LoadColor(nameof(s.highlightColor), s.highlightColor);
        s.errorColor = LoadColor(nameof(s.errorColor), s.errorColor);
        s.deleteHighlightColor = LoadColor(nameof(s.deleteHighlightColor), s.deleteHighlightColor);

        // ── Order Label ───────────────────────────────────────────────────────
        s.orderLabelHeightOffset = GetFloat(nameof(s.orderLabelHeightOffset), s.orderLabelHeightOffset);

        // ── Part Spawning ─────────────────────────────────────────────────────
        s.spawnDistance = GetFloat(nameof(s.spawnDistance), s.spawnDistance);
        s.spawnHorizontalSpread = GetFloat(nameof(s.spawnHorizontalSpread), s.spawnHorizontalSpread);
        s.spawnVerticalSpread = GetFloat(nameof(s.spawnVerticalSpread), s.spawnVerticalSpread);

        // ── Spawn Menu ────────────────────────────────────────────────────────
        s.menuSpawnDistance = GetFloat(nameof(s.menuSpawnDistance), s.menuSpawnDistance);

        // ── Notifications ─────────────────────────────────────────────────────
        s.notificationDuration = GetFloat(nameof(s.notificationDuration), s.notificationDuration);

        // ── Disassemble Physics ───────────────────────────────────────────────
        s.explosionForce = GetFloat(nameof(s.explosionForce), s.explosionForce);
        s.explosionRadius = GetFloat(nameof(s.explosionRadius), s.explosionRadius);
        s.explosionUpward = GetFloat(nameof(s.explosionUpward), s.explosionUpward);

        Debug.Log("[AssemblySettingsPersistence] Settings loaded from PlayerPrefs.");
    }

    /// <summary>
    /// Writes all runtime-editable values from <paramref name="s"/> to PlayerPrefs
    /// and calls PlayerPrefs.Save() to flush to disk immediately.
    /// </summary>
    public static void Save(AssemblySettings s)
    {
        if (s == null)
        {
            Debug.LogError("[AssemblySettingsPersistence] Save called with null settings reference.");
            return;
        }

        // ── Freeze ────────────────────────────────────────────────────────────
        SetFloat(nameof(s.frozenPartAlpha), s.frozenPartAlpha);

        // ── Highlight / Pulse ─────────────────────────────────────────────────
        SetFloat(nameof(s.pulseSpeed), s.pulseSpeed);

        // ── Colors ────────────────────────────────────────────────────────────
        SaveColor(nameof(s.highlightColor), s.highlightColor);
        SaveColor(nameof(s.errorColor), s.errorColor);
        SaveColor(nameof(s.deleteHighlightColor), s.deleteHighlightColor);

        // ── Order Label ───────────────────────────────────────────────────────
        SetFloat(nameof(s.orderLabelHeightOffset), s.orderLabelHeightOffset);

        // ── Part Spawning ─────────────────────────────────────────────────────
        SetFloat(nameof(s.spawnDistance), s.spawnDistance);
        SetFloat(nameof(s.spawnHorizontalSpread), s.spawnHorizontalSpread);
        SetFloat(nameof(s.spawnVerticalSpread), s.spawnVerticalSpread);

        // ── Spawn Menu ────────────────────────────────────────────────────────
        SetFloat(nameof(s.menuSpawnDistance), s.menuSpawnDistance);

        // ── Notifications ─────────────────────────────────────────────────────
        SetFloat(nameof(s.notificationDuration), s.notificationDuration);

        // ── Disassemble Physics ───────────────────────────────────────────────
        SetFloat(nameof(s.explosionForce), s.explosionForce);
        SetFloat(nameof(s.explosionRadius), s.explosionRadius);
        SetFloat(nameof(s.explosionUpward), s.explosionUpward);

        PlayerPrefs.Save();   // flush to disk
        Debug.Log("[AssemblySettingsPersistence] Settings saved to PlayerPrefs.");
    }

    /// <summary>
    /// Deletes every PlayerPrefs key written by this class.
    /// After calling this, a subsequent Load() will return the asset's designer defaults.
    /// Does NOT reload the asset — call Load() again if you want values refreshed immediately.
    /// </summary>
    public static void DeleteAll()
    {
        // Float fields
        string[] floatFields =
        {
            "frozenPartAlpha",
            "pulseSpeed",
            "orderLabelHeightOffset",
            "spawnDistance",
            "spawnHorizontalSpread",
            "spawnVerticalSpread",
            "menuSpawnDistance",
            "notificationDuration",
            "explosionForce",
            "explosionRadius",
            "explosionUpward",
        };

        foreach (var f in floatFields)
            PlayerPrefs.DeleteKey(P + f);

        // Color fields (3 components each)
        string[] colorFields = { "highlightColor", "errorColor", "deleteHighlightColor" };
        foreach (var c in colorFields)
        {
            PlayerPrefs.DeleteKey(P + c + "_r");
            PlayerPrefs.DeleteKey(P + c + "_g");
            PlayerPrefs.DeleteKey(P + c + "_b");
        }

        PlayerPrefs.Save();
        Debug.Log("[AssemblySettingsPersistence] All keys deleted. Asset defaults will be used on next Load().");
    }

    /// <summary>
    /// Returns true if at least one Assembly setting has ever been saved to PlayerPrefs.
    /// Useful for first-run detection.
    /// </summary>
    public static bool HasSavedData()
        => PlayerPrefs.HasKey(P + "frozenPartAlpha");

    private static float GetFloat(string fieldName, float fallback)
        => PlayerPrefs.GetFloat(P + fieldName, fallback);

    private static void SetFloat(string fieldName, float value)
        => PlayerPrefs.SetFloat(P + fieldName, value);

    // ── Color ─────────────────────────────────────────────────────────────────

    private static void SaveColor(string fieldName, Color c)
    {
        PlayerPrefs.SetFloat(P + fieldName + "_r", c.r);
        PlayerPrefs.SetFloat(P + fieldName + "_g", c.g);
        PlayerPrefs.SetFloat(P + fieldName + "_b", c.b);
    }

    private static Color LoadColor(string fieldName, Color fallback)
    {
        if (!PlayerPrefs.HasKey(P + fieldName + "_r")) return fallback;
        return new Color(
            PlayerPrefs.GetFloat(P + fieldName + "_r"),
            PlayerPrefs.GetFloat(P + fieldName + "_g"),
            PlayerPrefs.GetFloat(P + fieldName + "_b"),
            1f
        );
    }
}