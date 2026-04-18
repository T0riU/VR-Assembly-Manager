using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central state machine that owns the current <see cref="EAppMode"/>.
///
/// RESPONSIBILITIES
///   • Switch between Menu / Edit / Assembly.
///   • On entering each mode: notify the managers that belong to that mode.
///   • On leaving each mode: force-exit any active sub-modes cleanly.
///
/// OTHER MANAGERS MUST NOT switch modes themselves — they call methods here.
///
/// TYPICAL CALL SITES
///   AppModeManager.Instance.EnterMenu()     — back to main UI
///   AppModeManager.Instance.EnterEdit()     — start editing a loaded assembly
///   AppModeManager.Instance.EnterAssembly() — start playing a loaded assembly
/// </summary>
public class AppModeManager : MonoBehaviour
{
    public static AppModeManager Instance { get; private set; }

    // ── Current mode (read-only from outside) ─────────────────────────────────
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

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // Boot into Menu mode. All other managers should be initialised by now.
        ForceMode(EAppMode.Menu);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Public API
    // ═════════════════════════════════════════════════════════════════════════

    public void EnterMenu() => SwitchTo(EAppMode.Menu);
    public void EnterEdit() => SwitchTo(EAppMode.Edit);
    public void EnterAssembly() => SwitchTo(EAppMode.Assembly);

    // ─────────────────────────────────────────────────────────────────────────
    private void SwitchTo(EAppMode next)
    {
        if (next == CurrentMode) return;

        Debug.Log($"[AppModeManager] {CurrentMode} → {next}");

        ExitCurrentMode();
        CurrentMode = next;
        EnterNextMode(next);
    }
    private void ForceMode(EAppMode mode)
    {
        CurrentMode = mode;
        EnterNextMode(mode);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Exit current mode — clean up everything the old mode owns
    // ═════════════════════════════════════════════════════════════════════════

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

    // ═════════════════════════════════════════════════════════════════════════
    // Enter next mode — set up everything the new mode needs
    // ═════════════════════════════════════════════════════════════════════════

    private void EnterNextMode(EAppMode mode)
    {

        switch (mode)
        {
            // ── Menu ──────────────────────────────────────────────────────────
            case EAppMode.Menu:
                // Show the navigator's current screen (returns to MainMenu if no history)
                UINavigator.Instance?.ShowCurrent();

                // Make sure edit inputs are blocked
                ModeManager.Instance?.SetEditModeEnabled(false);

                XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyMenu);
                break;

            // ── Edit ──────────────────────────────────────────────────────────
            case EAppMode.Edit:

                // Unlock edit inputs (Freeze, Parameters, etc.)
                ModeManager.Instance?.SetEditModeEnabled(true);

                XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyNone);
                break;

            // ── Assembly ──────────────────────────────────────────────────────
            case EAppMode.Assembly:
                // Parts start non-interactable; AssemblyModeManager turns on
                // individual parts as Socket/Plug pairs become active.
                ModeManager.Instance?.SetEditModeEnabled(false);
                XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyAssembly);
                AssemblyModeManager.Instance?.EnterAssemblyMode();
                break;
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Helpers
    // ═════════════════════════════════════════════════════════════════════════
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