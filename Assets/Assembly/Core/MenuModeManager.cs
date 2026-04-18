using UnityEngine;

/// <summary>
/// Manages the Menu application mode (GlobalAppMode.Menu).
///
/// In Menu mode:
///   • A world-space (or screen-space) menu canvas is shown.
///   • All part interaction is disabled (XRGrabInteractable layers set to 0).
///   • Freeze / Parameters / Delete / Assembly inputs are ignored.
///
/// Activate via AppModeManager.Instance.EnterMenu().
/// </summary>
public class MenuModeManager : MonoBehaviour
{
    public static MenuModeManager Instance { get; private set; }
    public AssemblySettings _settings;
    [Header("UI")]
    [Tooltip("Root GameObject of the main menu canvas / panel.")]
    public GameObject menuRoot;
    public bool IsActive { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // Menu is the default mode — show immediately
        SetMenuModeActive(true);
    }

    // ─────────────────────────────────────────────────────────────────────────

    public void SetMenuModeActive(bool active)
    {
        IsActive = active;

        if (menuRoot != null)
        {
            if (active)
                PlaceMenuInFrontOfPlayer();

            menuRoot.SetActive(active);
        }

        // Disable / re-enable all part grabbing
        SetAllPartsInteractable(!active);

        Debug.Log($"[MenuModeManager] Menu mode → {active}");
    }
    private void PlaceMenuInFrontOfPlayer()
    {
        if (menuRoot == null) return;

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[MenuModeManager] PlaceMenuInFrontOfPlayer — Camera.main not found.");
            return;
        }

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 targetPos = cam.transform.position + forward * _settings.menuSpawnDistance;
        targetPos.y = cam.transform.position.y;

        menuRoot.transform.position = targetPos;

        Vector3 lookDir = targetPos - cam.transform.position;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
            menuRoot.transform.rotation = Quaternion.LookRotation(lookDir);

        Debug.Log($"[MenuModeManager] Menu placed at {targetPos} (distance={_settings.menuSpawnDistance})");
    }

    // ─────────────────────────────────────────────────────────────────────────

    private static void SetAllPartsInteractable(bool value)
    {
        if (PartRegistry.Instance == null) return;
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null) continue;
            var grab = vrPart.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            if (grab == null) continue;

            grab.interactionLayers = value
                ? vrPart.OriginalInteractionLayers
                : 0;
        }
    }
}