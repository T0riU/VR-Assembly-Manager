using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class DeleteModeManager : MonoBehaviour
{
    public static DeleteModeManager Instance { get; private set; }

    [Header("UI")]
    [Tooltip("The toggle button that activates / deactivates Delete Mode. " +
             "Its Image.fillCenter will be set to true when active, false when inactive.")]
    public Button deleteModeButton;
    [Header("Edit Mode Menu Buttons")]
    [Tooltip("Saves the assembly and returns to Main Menu (Edit Mode only).")]
    public Button saveAndExitButton;

    [Tooltip("Saves the assembly and immediately enters Assembly (play) Mode.")]
    public Button saveAndStartAssemblyButton;

    // ─── State ───────────────────────────────────────────────────────────────
    public bool IsDeleteModeActive { get; private set; }
    public GameObject spawnMenuRoot;
    private VRPartBehaviour _highlightedPart;
    private AssemblySettings _settings;
    private Image _buttonImage;
    public bool IsMenuOpen { get; private set; }
    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }
    private void Start()
    {
        // Grab settings from PartRegistry (shared singleton).
        _settings = PartRegistry.Instance?.GetDefaultSettings();
        if (_settings == null)
            Debug.LogError("[DeleteModeManager] Could not retrieve AssemblySettings from PartRegistry.");

        // Wire the toggle button.
        if (deleteModeButton != null)
        {
            _buttonImage = deleteModeButton.GetComponent<Image>();
            deleteModeButton.onClick.AddListener(ToggleDeleteMode);
            RefreshButtonVisual();
        }
        else
        {
            Debug.LogWarning("[DeleteModeManager] deleteModeButton is not assigned.");
        }
        // ── Edit Mode action buttons ──────────────────────────────────────────
        if (saveAndExitButton != null)
            saveAndExitButton.onClick.AddListener(OnSaveAndExit);
        else
            Debug.LogWarning("[DeleteModeManager] saveAndExitButton is not assigned.");

        if (saveAndStartAssemblyButton != null)
            saveAndStartAssemblyButton.onClick.AddListener(OnSaveAndStartAssembly);
        else
            Debug.LogWarning("[DeleteModeManager] saveAndStartAssemblyButton is not assigned.");

        // EditMode spawn menu is hidden at startup; only the Assembly menu stays visible
        if (spawnMenuRoot != null)
            spawnMenuRoot.SetActive(false);
        // Subscribe to input.
        var input = ModeManager.Instance?.Input;
        if (input != null)
        {
            input.OnDeletePartPressed += OnDeletePartPressed;
            input.OnDeleteModeCloseButtonPressed += OnDeleteModeCloseButtonPressed;
            input.OnMenuPressed += OnMenuPressed;
        }
        else
        {
            Debug.LogError("[DeleteModeManager] ModeManager.Input is null — ensure ModeManager.Start() runs before DeleteModeManager.Start().");
        }
    }
    private void OnDestroy()
    {
        var input = ModeManager.Instance?.Input;
        if (input != null)
        {
            input.OnDeletePartPressed -= OnDeletePartPressed;
            input.OnDeleteModeCloseButtonPressed -= OnDeleteModeCloseButtonPressed;
            input.OnMenuPressed -= OnMenuPressed;
        }

        deleteModeButton?.onClick.RemoveListener(ToggleDeleteMode);
        saveAndExitButton?.onClick.RemoveListener(OnSaveAndExit);
        saveAndStartAssemblyButton?.onClick.RemoveListener(OnSaveAndStartAssembly);
    }
    private void Update()
    {
        if (!IsDeleteModeActive) return;
        UpdateDeleteHighlight();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Toggle
    // ─────────────────────────────────────────────────────────────────────────
    public void ToggleDeleteMode()
    {
        IsDeleteModeActive = !IsDeleteModeActive;
        Debug.Log($"[DeleteModeManager] Delete Mode → {IsDeleteModeActive}");

        if (!IsDeleteModeActive)
        {
            ClearHighlight();
            XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyNone);
        }
        else
        {
            XRCalloutManager.Instance?.ShowAllWithKey(AssemblySettings.CalloutKeyDelete);
        }
        RefreshButtonVisual();
    }
    private void OnSaveAndExit()
    {
        TrySaveCurrentAssembly(success =>
        {
            if (!success) return;

            CloseMenu();
            AppModeManager.Instance?.EnterMenu();

            Debug.Log("[DeleteModeManager] Save & Exit → MainMenu.");
        });
    }
    private void OnSaveAndStartAssembly()
    {
        TrySaveCurrentAssembly(success =>
        {
            if (!success) return;

            // Resolve the assembly name that was just saved
            string name = ResolveAssemblyName();

            // Store name in AssemblyModeManager
            if (AssemblyModeManager.Instance != null)
                AssemblyModeManager.Instance.currentAssemblyName = name;

            // Check saved file
            string path = AssemblySaveSystem.Instance?.GetAssemblyFilePath(name);
            if (!string.IsNullOrEmpty(path) && System.IO.File.Exists(path))
            {
                try
                {
                    var data = JsonUtility.FromJson<AssemblySaveData>(
                        System.IO.File.ReadAllText(path));

                    if (data != null && !data.isAssemblyBuildable)
                    {
                        ErrorPlate.Instance?.Show(
                            "Assembly is not fully configured (missing relations).",
                            new Color(1f, 0.6f, 0.1f));
                        return;
                    }
                }
                catch { }
            }

            CloseMenu();
            AppModeManager.Instance?.EnterAssembly();

            Debug.Log($"[DeleteModeManager] Save & Start Assembly → '{name}'.");
        });
    }
    private void TrySaveCurrentAssembly(Action<bool> result)
    {
        if (AssemblySaveSystem.Instance == null)
        {
            ErrorPlate.Instance?.Show("Save system not available.", Color.red);
            result(false);
            return;
        }

        string name = ResolveAssemblyName();

        if (string.IsNullOrWhiteSpace(name))
        {
            ErrorPlate.Instance?.Show("Please enter an assembly name.", new Color(1f, 0.6f, 0.1f));
            result(false);
            return;
        }

        AssemblySaveSystem.Instance.SaveAssembly(name, ok =>
        {
            if (!ok)
            {
                ErrorPlate.Instance?.Show("Failed to save assembly.", Color.red);
            }

            result(ok);
        });
    }
    public void CloseMenu()
    {
        if (!IsMenuOpen) return;
        IsMenuOpen = false;
        if (spawnMenuRoot != null)
            spawnMenuRoot.SetActive(false);
        Debug.Log("[DeleteModeManager] Menu closed by mode change.");
    }
    private string ResolveAssemblyName()
    {
        if (!string.IsNullOrEmpty(AssemblyModeManager.Instance?.currentAssemblyName))
            return AssemblyModeManager.Instance.currentAssemblyName;
        string generated = $"Assembly_{System.DateTime.Now:yyyyMMdd_HHmmss}";
        if (AssemblyModeManager.Instance != null)
            AssemblyModeManager.Instance.currentAssemblyName = generated;
        return generated;
    }
    private void OnDeleteModeCloseButtonPressed()
    {
        if (!IsDeleteModeActive) return;
        Debug.Log("[DeleteModeManager] Delete Mode closed by controller button.");
        ToggleDeleteMode();
    }
    private void OnMenuPressed()
    {
        if (AppModeManager.Instance?.IsAssembly == true)
        {
            AssemblyModeManager.Instance?.ToggleAssemblyMenu();
            return;
        }

        if (AppModeManager.Instance?.IsEdit != true) return;

        var active = ModeManager.Instance?.ActivePart;
        if (active != null &&
            (active.CurrentMode == VRPartBehaviour.PartMode.Frozen ||
             active.CurrentMode == VRPartBehaviour.PartMode.Parameters))
        {
            Debug.LogWarning($"[DeleteModeManager] OnMenuPressed blocked — part in {active.CurrentMode}.");
            return;
        }

        ToggleMenu();
    }
    public void ToggleMenu()
    {
        if (spawnMenuRoot == null)
        {
            Debug.LogWarning("[DeleteModeManager] spawnMenuRoot not assigned.");
            return;
        }

        IsMenuOpen = !IsMenuOpen;

        if (IsMenuOpen)
        {
            PlaceMenuInFrontOfPlayer();
        }

        spawnMenuRoot.SetActive(IsMenuOpen);
        Debug.Log($"[DeleteModeManager] Menu → {IsMenuOpen}");
    }
    private void PlaceMenuInFrontOfPlayer()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[DeleteModeManager] PlaceMenuInFrontOfPlayer — Camera.main not found.");
            return;
        }

        float distance = _settings != null ? _settings.menuSpawnDistance : 1.5f;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;      
        forward.Normalize();

        Vector3 targetPos = cam.transform.position + forward * distance;

        targetPos.y = cam.transform.position.y;

        spawnMenuRoot.transform.position = targetPos;

        Vector3 lookDir = targetPos - cam.transform.position;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
            spawnMenuRoot.transform.rotation = Quaternion.LookRotation(lookDir);

        Debug.Log($"[DeleteModeManager] Menu placed at {targetPos} (distance={distance})");
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Highlight tracking
    // ─────────────────────────────────────────────────────────────────────────
    private void UpdateDeleteHighlight()
    {
        var target = GetTargetPart();

        if (target == _highlightedPart) return;
        ClearHighlight();
        if (target != null)
        {
            _highlightedPart = target;
            _highlightedPart.GetComponent<IHighlightable>()?.SetDeleteHighlight(true);
        }
    }
    private void ClearHighlight()
    {
        if (_highlightedPart == null) return;
        _highlightedPart.GetComponent<IHighlightable>()?.SetDeleteHighlight(false);
        _highlightedPart = null;
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Delete
    // ─────────────────────────────────────────────────────────────────────────
    private void OnDeletePartPressed()
    {
        if (!IsDeleteModeActive) return;

        var target = GetTargetPart();
        if (target == null)
        {
            Debug.LogWarning("[DeleteModeManager] OnDeletePartPressed — no target part.");
            return;
        }

        DeletePart(target);
    }

    private void DeletePart(VRPartBehaviour part)
    {
        Debug.Log($"[DeleteModeManager] Deleting part '{part.name}'.");

        // 1. Make sure the part is not in any active mode.
        if (part.CurrentMode == VRPartBehaviour.PartMode.Frozen) part.ExitFreeze();
        if (part.CurrentMode == VRPartBehaviour.PartMode.Parameters) part.ExitParameters();

        // 2. Remove all snap relations that reference this part's snap points.
        CleanupSnapRelations(part);

        // 3. Clear highlight state so we don't hold a dangling reference.
        if (_highlightedPart == part)
        {
            _highlightedPart = null; // object is about to be destroyed
        }

        // 4. Unregister from ModeManager if it's the active part.
        ModeManager.Instance?.ForceRelease(part);
        //4.5 Delete Order Label
        PartLabelManager.Instance?.RemoveLabelForPart(part);
        // 5. Destroy the GameObject (VRPartBehaviour.OnDestroy unregisters from PartRegistry).
        Destroy(part.gameObject);

        // 6. Rebuild OrderIndex sequence so there are no gaps.
        PartLabelManager.Instance?.RebuildOrder();

        Debug.Log("[DeleteModeManager] Part deleted and order rebuilt.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Snap relation cleanup
    // ─────────────────────────────────────────────────────────────────────────
    private static void CleanupSnapRelations(VRPartBehaviour deletedPart)
    {
        var deletedSnap = deletedPart.GetComponent<SnapPointSetup>();
        if (deletedSnap == null) return;
        var deletedPoints = new HashSet<SnapPointData>();
        foreach (var sp in deletedSnap.GetSnapPoints())
            if (sp != null) deletedPoints.Add(sp);

        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            if (ReferenceEquals(p, deletedPart)) continue;
            var snap = (p as VRPartBehaviour)?.GetComponent<SnapPointSetup>();
            if (snap == null) continue;

            bool anyChanged = false;
            foreach (var sp in snap.GetSnapPoints())
            {
                if (sp.relatedPoint == null) continue;
                if (!deletedPoints.Contains(sp.relatedPoint)) continue;

                sp.relatedPoint.relatedPoint = null;
                sp.relatedPoint = null;
                anyChanged = true;
                Debug.Log($"[DeleteModeManager] Cleared relation on '{(p as MonoBehaviour)?.name}'.");
            }

            if (anyChanged)
                snap.RefreshAllGizmoLabels();
        }
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Target resolution (mirrors ModeManager logic)
    // ─────────────────────────────────────────────────────────────────────────
    private static VRPartBehaviour GetTargetPart()
    {
        // 1. Held part.
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
            if (p is VRPartBehaviour b && b.IsBeingHeld() && !b.IsPlaced) return b;

        // 2. Hovered / aimed-at part.
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
            if (p is VRPartBehaviour b && b.IsBeingAimedAt() && !b.IsPlaced) return b;

        return null;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Button visual
    // ─────────────────────────────────────────────────────────────────────────
    private void RefreshButtonVisual()
    {
        if (_buttonImage == null) return;
        _buttonImage.fillCenter = IsDeleteModeActive;
    } 
}