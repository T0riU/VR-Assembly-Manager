using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.IO;

/// <summary>
/// Assembly shop screen. Shows saved assemblies as scrollable grid cards.
/// Each card is an AssemblyGridItemUI instance spawned into the ScrollView content.
/// </summary>
public class AssemblyShopScreen : UIScreen
{
    [Header("Navigation")]
    public Button backButton;
    public Button createNewButton;

    [Header("Grid")]
    public Transform gridContent;
    public GameObject assemblyItemPrefab; // AssemblyGridItemUI prefab

    [Header("Default thumbnail (shown for new/missing thumbnails)")]
    public Sprite defaultThumbnail;

    private void Start()
    {
        backButton?.onClick.AddListener(OnBack);
        createNewButton?.onClick.AddListener(OnCreateNew);
    }

    private void OnDestroy()
    {
        backButton?.onClick.RemoveListener(OnBack);
        createNewButton?.onClick.RemoveListener(OnCreateNew);
    }

    public override void OnShow() => Populate();

    // ── Populate ──────────────────────────────────────────────────────────────

    public void Populate()
    {
        foreach (Transform child in gridContent)
            Destroy(child.gameObject);

        var names = AssemblySaveSystem.Instance != null
            ? AssemblySaveSystem.Instance.GetSavedAssemblyNames()
            : new List<string>();

        foreach (string name in names)
        {
            var go = Instantiate(assemblyItemPrefab, gridContent);
            var item = go.GetComponent<AssemblyGridItemUI>();
            if (item == null) continue;

            Sprite thumb = AssemblySaveSystem.Instance?.LoadThumbnail(name) ?? defaultThumbnail;
            var data = LoadDataForPreview(name);
            string info = data != null
                ? $"Parts: {data.parts.Count}   Best: {(data.bestAssemblyTime > 0f ? AssemblyStats.FormatTime(data.bestAssemblyTime) : "—")}"
                : string.Empty;

            item.Init(name, thumb, info, onEdit: OnEdit, onPlay: OnPlay, onDelete: () =>
            {
                AssemblySaveSystem.Instance?.DeleteAssembly(name);
                Populate();
            });
        }
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    private void OnBack() => UINavigator.Instance?.GoBack();

    private void OnCreateNew()
    {
        // Enter edit mode with a blank scene (no assembly loaded)
        AssemblySaveSystem.Instance?.ClearScenePublic();
        UINavigator.Instance?.HideAll();
        AppModeManager.Instance?.EnterEdit();
    }

    private void OnEdit(string name)
    {
        bool ok = AssemblySaveSystem.Instance?.LoadAssembly(name) ?? false;
        if (!ok) { ErrorPlate.Instance?.Show("Failed to load assembly."); return; }

        if (AssemblyModeManager.Instance != null)
            AssemblyModeManager.Instance.currentAssemblyName = name;

        AppModeManager.Instance?.EnterEdit();
    }

    private void OnPlay(string name)
    {
        var data = LoadDataForPreview(name);
        if (data != null && !data.isAssemblyBuildable)
        {
            ErrorPlate.Instance?.Show(
                "Assembly is not fully configured (missing relations).",
                new Color(1f, 0.6f, 0.1f));
            return;
        }

        bool ok = AssemblySaveSystem.Instance?.LoadAssembly(name) ?? false;
        if (!ok) { ErrorPlate.Instance?.Show("Failed to load assembly."); return; }

        if (AssemblyModeManager.Instance != null)
            AssemblyModeManager.Instance.currentAssemblyName = name;

        AppModeManager.Instance?.EnterAssembly();
    }
    // ── Helpers ───────────────────────────────────────────────────────────────

    private static AssemblySaveData LoadDataForPreview(string name)
    {
        string path = AssemblySaveSystem.Instance?.GetAssemblyFilePath(name);
        if (path == null || !File.Exists(path)) return null;
        try { return JsonUtility.FromJson<AssemblySaveData>(File.ReadAllText(path)); }
        catch { return null; }
    }


}