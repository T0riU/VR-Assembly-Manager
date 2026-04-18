using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

/// <summary>
/// Minimal test panel for Save / Load / Delete operations.
/// Does NOT contain any Assembly-mode controls — those live in AssemblyPlayUI.
///
/// Wire in Inspector:
///   assemblyNameInput  — TMP_InputField for typing the assembly name
///   saveButton         — calls SaveAssembly
///   loadButton         — calls LoadAssembly on the selected dropdown entry
///   deleteButton       — deletes the selected dropdown entry
///   assemblyDropdown   — TMP_Dropdown listing all saved assemblies
///   statusLabel        — optional TMP_Text feedback label
/// </summary>
public class SaveLoadUI : MonoBehaviour
{

    [Header("Buttons")]
    public Button saveButton;
    public Button loadButton;
    public Button deleteButton;

    [Header("Dropdown")]
    public TMP_Dropdown assemblyDropdown;

    [Header("Feedback")]
    public TMP_Text statusLabel;

    // ─────────────────────────────────────────────────────────────────────────

    private void Start()
    {
        saveButton?.onClick.AddListener(OnSave);
        loadButton?.onClick.AddListener(OnLoad);
        deleteButton?.onClick.AddListener(OnDelete);
        assemblyDropdown?.onValueChanged.AddListener(_ => { });

        RefreshDropdown();
        ShowStatus(string.Empty);
    }

    private void OnDestroy()
    {
        saveButton?.onClick.RemoveListener(OnSave);
        loadButton?.onClick.RemoveListener(OnLoad);
        deleteButton?.onClick.RemoveListener(OnDelete);
    }

    // ─────────────────────────────────────────────────────────────────────────

    private void OnSave()
    {
        string name = GenerateAssemblyName();

        AssemblySaveSystem.Instance?.SaveAssembly(name, ok =>
        {
            if (ok) { ShowStatus($"[OK] Saved \"{name}\"."); RefreshDropdown(); SelectDropdown(name); }
            else ShowStatus("[FAIL] Save failed — see console.", error: true);
        });

    }
    private static string GenerateAssemblyName()
    {
        return "Assembly_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
    }
    private void OnLoad()
    {
        string name = GetDropdownName();
        if (string.IsNullOrEmpty(name)) { ShowStatus("[WARN] Select an assembly.", error: true); return; }

        bool ok = AssemblySaveSystem.Instance?.LoadAssembly(name) ?? false;
        ShowStatus(ok ? $"[OK] Loaded \"{name}\"." : "[FAIL] Load failed.", !ok);
    }

    private void OnDelete()
    {
        string name = GetDropdownName();
        if (string.IsNullOrEmpty(name)) { ShowStatus("[WARN] Select an assembly.", error: true); return; }

        bool ok = AssemblySaveSystem.Instance?.DeleteAssembly(name) ?? false;
        if (ok) { ShowStatus($"[OK] Deleted \"{name}\"."); RefreshDropdown(); }
        else ShowStatus("[FAIL] Delete failed.", error: true);
    }

    // ─────────────────────────────────────────────────────────────────────────

    public void RefreshDropdown()
    {
        if (assemblyDropdown == null) return;

        var names = AssemblySaveSystem.Instance != null
            ? AssemblySaveSystem.Instance.GetSavedAssemblyNames()
            : new List<string>();

        assemblyDropdown.ClearOptions();

        bool hasSaves = names.Count > 0;
        assemblyDropdown.AddOptions(hasSaves ? names : new List<string> { "— No saves —" });
        SetLoadDeleteInteractable(hasSaves);
        assemblyDropdown.RefreshShownValue();
    }

    private void SelectDropdown(string name)
    {
        if (assemblyDropdown == null) return;
        for (int i = 0; i < assemblyDropdown.options.Count; i++)
            if (assemblyDropdown.options[i].text == name)
            { assemblyDropdown.value = i; assemblyDropdown.RefreshShownValue(); return; }
    }

    private string GetDropdownName()
    {
        if (assemblyDropdown == null || assemblyDropdown.options.Count == 0) return string.Empty;
        string t = assemblyDropdown.options[assemblyDropdown.value].text;
        return t == "— No saves —" ? string.Empty : t;
    }

    private void SetLoadDeleteInteractable(bool v)
    {
        if (loadButton) loadButton.interactable = v;
        if (deleteButton) deleteButton.interactable = v;
    }

    private void ShowStatus(string msg, bool error = false)
    {
        if (statusLabel == null) return;
        statusLabel.text = msg;
        statusLabel.color = error ? new Color(1f, 0.35f, 0.35f) : new Color(0.4f, 1f, 0.55f);
    }
}