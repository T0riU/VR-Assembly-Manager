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

        if (deleteModeButton != null)
            deleteModeButton.onClick.RemoveListener(ToggleDeleteMode);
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
    private void OnDeleteModeCloseButtonPressed()
    {
        if (!IsDeleteModeActive) return;
        Debug.Log("[DeleteModeManager] Delete Mode closed by controller button.");
        ToggleDeleteMode();
    }
    private void OnMenuPressed()
    {
        var active = ModeManager.Instance?.ActivePart;
        if (active != null &&
            (active.CurrentMode == VRPartBehaviour.PartMode.Frozen ||
             active.CurrentMode == VRPartBehaviour.PartMode.Parameters))
        {
            Debug.LogWarning($"[DeleteModeManager] OnMenuPressed blocked part in {active.CurrentMode} mode.");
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
        RebuildOrder();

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
    // Order rebuild
    // ─────────────────────────────────────────────────────────────────────────
    private static void RebuildOrder()
    {
        var parts = PartRegistry.Instance.GetOrderedParts(); // already sorted by OrderIndex
        for (int i = 0; i < parts.Count; i++)
            parts[i].OrderIndex = i;

        Debug.Log($"[DeleteModeManager] RebuildOrder — {parts.Count} parts renumbered.");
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
    public void CloseMenu()
    {
        if (!IsMenuOpen) return;
        IsMenuOpen = false;
        if (spawnMenuRoot != null)
            spawnMenuRoot.SetActive(false);
        Debug.Log("[DeleteModeManager] Menu closed by mode change.");
    }
}