using System.Collections.Generic;
using UnityEngine;
public class AppModeManager : MonoBehaviour
{
    public static AppModeManager Instance { get; private set; }
    public EAppMode CurrentMode { get; private set; } = EAppMode.Menu;
    public enum EAppMode
    {
        /// <summary>UI-only. All part interaction is disabled. Default on startup.</summary>
        Menu,

        /// <summary>
        /// Part editing: Freeze / Parameters / Delete / SnapEdit are available.
        /// Parts are already spawned in the scene.
        /// </summary>
        Edit,

        /// <summary>
        /// Assembly play mode: Freeze / Parameters / Delete are BLOCKED.
        /// Parts are spawned, Socket/Plug pairs are active.
        /// The menu button opens the Assembly Menu, not the spawn menu.
        /// </summary>
        Assembly
    }
    public bool IsMenu => CurrentMode == EAppMode.Menu;
    public bool IsEdit => CurrentMode == EAppMode.Edit;
    public bool IsAssembly => CurrentMode == EAppMode.Assembly;
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        ForceMode(EAppMode.Menu);
    }

    public void EnterMenu() => SwitchTo(EAppMode.Menu);
    public void EnterEdit() => SwitchTo(EAppMode.Edit);
    public void EnterAssembly() => SwitchTo(EAppMode.Assembly);
    private void SwitchTo(EAppMode next)
    {
        if (next == CurrentMode) return;
        //Debug.Log($"[AppModeManager] {CurrentMode} → {next}");
        ExitCurrentMode();
        CurrentMode = next;
        EnterNextMode(next);
    }
    private void ForceMode(EAppMode mode)
    {
        CurrentMode = mode;
        EnterNextMode(mode);
    }

    private void ExitCurrentMode()
    {
        switch (CurrentMode)
        {
            // ── Leaving Menu ──────────────────────────────────────────────────
            case EAppMode.Menu:
                // Close all UI screens; the navigator hides them
                UINavigator.Instance?.HideAll();
                break;

            // ── Leaving Edit ──────────────────────────────────────────────────
            case EAppMode.Edit:
                // Force-exit any active sub-mode (Freeze, Parameters, SnapEdit)
                var activePart = ModeManager.Instance?.ActivePart;
                if (activePart != null)
                    ModeManager.Instance.ForceRelease(activePart);

                // Turn off Delete mode if it was on
                if (DeleteModeManager.Instance?.IsDeleteModeActive == true)
                    DeleteModeManager.Instance.ToggleDeleteMode();

                // Close the spawn/edit menu if open
                DeleteModeManager.Instance?.CloseMenu();

                // Disable edit inputs
                ModeManager.Instance?.SetEditModeEnabled(false);
                // Delete all parts
                DestroyAllParts();
                break;
            // ── Leaving Assembly ──────────────────────────────────────────────
            case EAppMode.Assembly:
                AssemblyModeManager.Instance?.ExitAssemblyMode();
                break;
        }
    }
    private void EnterNextMode(EAppMode mode)
    {

        switch (mode)
        {
            // ── Menu ──────────────────────────────────────────────────────────
            case EAppMode.Menu:
                UINavigator.Instance?.ShowCurrent();
                ModeManager.Instance?.SetEditModeEnabled(false);
                XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyMenu);
                break;

            // ── Edit ──────────────────────────────────────────────────────────
            case EAppMode.Edit:
                ModeManager.Instance?.SetEditModeEnabled(true);
                XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyNone);
                break;

            // ── Assembly ──────────────────────────────────────────────────────
            case EAppMode.Assembly:
                ModeManager.Instance?.SetEditModeEnabled(false);
                XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyAssembly);
                AssemblyModeManager.Instance?.EnterAssemblyMode();
                break;
        }
    }
    private static void DestroyAllParts()
    {
        if (PartRegistry.Instance == null) return;

        var parts = PartRegistry.Instance.GetOrderedParts();
        foreach (var p in parts)
        {
            var mono = p as MonoBehaviour;
            if (mono != null && mono.gameObject != null)
                Destroy(mono.gameObject);
        }
        Debug.Log($"[AppModeManager] DestroyAllParts — destroyed {parts.Count} parts.");
    }
}