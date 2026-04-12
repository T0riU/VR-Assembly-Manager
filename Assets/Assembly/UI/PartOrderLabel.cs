using UnityEngine;
using TMPro;

/// <summary>
/// Attach to a child GameObject of each VRPart — OR use via PartLabelManager prefab.
///
/// IMPORTANT: This component no longer calls SetParent(null).
/// The old version detached itself to the scene root in Awake(), which caused
/// PartLabelManager to lose track of its children.
/// Position is now set externally by PartLabelManager every LateUpdate,
/// or internally if this component is used standalone (not via PartLabelManager).
/// </summary>
[RequireComponent(typeof(Canvas))]
public class PartOrderLabel : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The TextMeshProUGUI child that displays the order number.")]
    public TextMeshProUGUI orderText;

    [Header("Layout")]
    [Tooltip("Height above the part's pivot in world units.")]
    public float heightOffset = 0.3f;

    private Canvas _canvas;
    private Transform _partRoot;
    private Camera _camera;

    // Whether this instance is managed by PartLabelManager.
    // If true, PartLabelManager owns position/rotation updates — we do nothing in LateUpdate.
    // If false (standalone, placed directly on a part child), we handle our own positioning.
    private bool _isManagedExternally;

    private void Awake()
    {
        _canvas = GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;

        Debug.LogWarning($"[PartOrderLabel] Awake on '{gameObject.name}'. " +
                         $"parent='{(transform.parent ? transform.parent.name : "SCENE ROOT")}' " +
                         $"worldPos={transform.position}");

        // Detect whether we are inside a PartLabelManager hierarchy.
        // Walk up to check — if a PartLabelManager ancestor exists, we are managed.
        var t = transform.parent;
        while (t != null)
        {
            if (t.GetComponent<PartLabelManager>() != null)
            {
                _isManagedExternally = true;
                Debug.LogWarning($"[PartOrderLabel] '{gameObject.name}' is inside PartLabelManager '{t.name}'. " +
                                 "LateUpdate position updates disabled — PartLabelManager owns positioning.");
                break;
            }
            t = t.parent;
        }

        if (!_isManagedExternally)
        {
            // Standalone mode: the part root is our immediate parent.
            _partRoot = transform.parent;
            Debug.LogWarning($"[PartOrderLabel] '{gameObject.name}' is standalone. " +
                             $"partRoot='{(_partRoot ? _partRoot.name : "NULL")}'");

            // ── OLD CODE THAT CAUSED THE BUG ──────────────────────────────────
            // transform.SetParent(null, worldPositionStays: true);
            // This line moved the label to the scene root every time it was
            // instantiated, breaking PartLabelManager's child hierarchy.
            // It has been REMOVED. Do NOT add it back.
            // ──────────────────────────────────────────────────────────────────
        }

        gameObject.SetActive(false);
    }

    private void Start()
    {
        _camera = Camera.main;
        Debug.LogWarning($"[PartOrderLabel] Start on '{gameObject.name}'. " +
                         $"managedExternally={_isManagedExternally} " +
                         $"parent='{(transform.parent ? transform.parent.name : "SCENE ROOT")}' " +
                         $"worldPos={transform.position}");
    }

    private void LateUpdate()
    {
        // If PartLabelManager is handling us, skip — it writes position in its own LateUpdate.
        if (_isManagedExternally) return;

        // Standalone mode: update position ourselves.
        if (_partRoot == null)
        {
            Debug.LogWarning($"[PartOrderLabel] LateUpdate '{gameObject.name}' — _partRoot is NULL, cannot position.");
            return;
        }

        transform.position = _partRoot.position + Vector3.up * heightOffset;

        if (_camera == null) _camera = Camera.main;
        if (_camera != null)
        {
            Vector3 lookDir = transform.position - _camera.transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    /// <summary>Show the label with the given order index.</summary>
    public void Show(int orderIndex)
    {
        if (orderText != null)
            orderText.text = $"O{orderIndex}";

        gameObject.SetActive(true);

        Debug.LogWarning($"[PartOrderLabel] Show({orderIndex}) on '{gameObject.name}'. " +
                         $"parent='{(transform.parent ? transform.parent.name : "SCENE ROOT")}' " +
                         $"worldPos={transform.position}");
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        Debug.LogWarning($"[PartOrderLabel] Hide on '{gameObject.name}'.");
    }

    private void OnDestroy()
    {
        Debug.LogWarning($"[PartOrderLabel] OnDestroy on '{gameObject.name}'.");
    }

    private void OnTransformParentChanged()
    {
        // Fires whenever the parent changes — this is the key diagnostic event.
        Debug.LogWarning($"[PartOrderLabel] OnTransformParentChanged on '{gameObject.name}'! " +
                         $"NEW parent='{(transform.parent ? transform.parent.name : "SCENE ROOT")}' " +
                         $"worldPos={transform.position} " +
                         $"Stack: {System.Environment.StackTrace}");
    }
}