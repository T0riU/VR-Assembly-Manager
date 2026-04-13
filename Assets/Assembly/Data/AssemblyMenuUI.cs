using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Test UI panel for the assembly save/load system.
///
/// Attach to a Canvas GameObject.  Wire up the fields in the Inspector:
///   • assemblyNameInput  — TMP_InputField where the player types the name
///   • saveButton         — saves current scene under that name
///   • loadButton         — loads the selected entry from the dropdown
///   • deleteButton       — deletes the selected entry from the dropdown
///   • assemblyDropdown   — TMP_Dropdown populated with all saved assemblies
///   • statusLabel        — (optional) TMP_Text that shows feedback messages
/// </summary>
public class AssemblyMenuUI : MonoBehaviour
{

    [Header("Buttons")]
    public Button saveButton;
    public Button loadButton;
    public Button deleteButton;

    [Header("Dropdown")]
    public TMP_Dropdown assemblyDropdown;

    [Header("Feedback")]
    [Tooltip("Optional label to show operation results.")]
    public TMP_Text statusLabel;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Start()
    {
        if (saveButton != null) saveButton.onClick.AddListener(OnSaveClicked);
        if (loadButton != null) loadButton.onClick.AddListener(OnLoadClicked);
        if (deleteButton != null) deleteButton.onClick.AddListener(OnDeleteClicked);

        RefreshDropdown();
        ShowStatus(string.Empty);
    }

    private void OnDestroy()
    {
        if (saveButton != null) saveButton.onClick.RemoveListener(OnSaveClicked);
        if (loadButton != null) loadButton.onClick.RemoveListener(OnLoadClicked);
        if (deleteButton != null) deleteButton.onClick.RemoveListener(OnDeleteClicked);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Button handlers
    // ─────────────────────────────────────────────────────────────────────────

    private void OnSaveClicked()
    {
        string name = GetAssemblyName();
        bool ok = AssemblySaveSystem.Instance.SaveAssembly(name);
        if (ok)
        {
            ShowStatus($"✓ Saved \"{name}\".");
            RefreshDropdown();
            // Select the just-saved entry in the dropdown
            SelectDropdownEntry(name);
        }
        else
        {
            ShowStatus("✗ Save failed — check console.", error: true);
        }
    }

    private void OnLoadClicked()
    {
        string name = GetSelectedDropdownName();
        if (string.IsNullOrEmpty(name))
        {
            ShowStatus("⚠ No assembly selected.", error: true);
            return;
        }

        bool ok = AssemblySaveSystem.Instance.LoadAssembly(name);
        ShowStatus(ok ? $"✓ Loaded \"{name}\"." : "✗ Load failed — check console.", !ok);
    }

    private void OnDeleteClicked()
    {
        string name = GetSelectedDropdownName();
        if (string.IsNullOrEmpty(name))
        {
            ShowStatus("⚠ No assembly selected.", error: true);
            return;
        }

        bool ok = AssemblySaveSystem.Instance.DeleteAssembly(name);
        if (ok)
        {
            ShowStatus($"✓ Deleted \"{name}\".");
            RefreshDropdown();
        }
        else
        {
            ShowStatus("✗ Delete failed — check console.", error: true);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Dropdown helpers
    // ─────────────────────────────────────────────────────────────────────────

    public void RefreshDropdown()
    {
        if (assemblyDropdown == null) return;

        List<string> names = AssemblySaveSystem.Instance != null
            ? AssemblySaveSystem.Instance.GetSavedAssemblyNames()
            : new List<string>();

        assemblyDropdown.ClearOptions();

        if (names.Count == 0)
        {
            assemblyDropdown.AddOptions(new List<string> { "— No saves —" });
            SetLoadDeleteInteractable(false);
        }
        else
        {
            assemblyDropdown.AddOptions(names);
            SetLoadDeleteInteractable(true);
        }

        assemblyDropdown.RefreshShownValue();
    }

    private void SelectDropdownEntry(string name)
    {
        if (assemblyDropdown == null) return;
        for (int i = 0; i < assemblyDropdown.options.Count; i++)
        {
            if (assemblyDropdown.options[i].text == name)
            {
                assemblyDropdown.value = i;
                assemblyDropdown.RefreshShownValue();
                return;
            }
        }
    }

    private string GetSelectedDropdownName()
    {
        if (assemblyDropdown == null) return string.Empty;
        if (assemblyDropdown.options.Count == 0) return string.Empty;
        string text = assemblyDropdown.options[assemblyDropdown.value].text;
        return text == "— No saves —" ? string.Empty : text;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Misc helpers
    // ─────────────────────────────────────────────────────────────────────────

    private string GetAssemblyName()
    {
        string baseName = "Assembly";
        int index = 1;

        var existing = AssemblySaveSystem.Instance.GetSavedAssemblyNames();

        string newName;
        do
        {
            newName = $"{baseName}_{index}";
            index++;
        }
        while (existing.Contains(newName));

        return newName;
    }

    private void SetLoadDeleteInteractable(bool value)
    {
        if (loadButton != null) loadButton.interactable = value;
        if (deleteButton != null) deleteButton.interactable = value;
    }

    private void ShowStatus(string message, bool error = false)
    {
        if (statusLabel == null) return;
        statusLabel.text = message;
        statusLabel.color = error ? new Color(1f, 0.35f, 0.35f) : new Color(0.4f, 1f, 0.55f);
    }
}