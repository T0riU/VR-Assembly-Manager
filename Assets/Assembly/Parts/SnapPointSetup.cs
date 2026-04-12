using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

/// <summary>
/// Manages snap points and their gizmo representations.
///
/// FREEZE MODE  (SetGizmosVisible true, IsInSnapEditMode false):
///   The active gizmo has XRGrabInteractable enabled.
///   Player physically picks it up and repositions it.
///   Pose saved back to snap point on SaveGizmoPoses() (called on ExitFreeze).
///
/// SNAP-EDIT MODE (IsInSnapEditMode true):
///   ALL gizmos are static — kinematic, no grab, colliders off.
///   Player uses joystick to scroll between snap points and confirm to select.
///   On exit, the confirmed selection becomes the active (movable) gizmo in Freeze mode.
///   Add / Delete work here. No gizmo moves.
///
/// All gizmos are children of the part's Transform.
/// Material is applied only to non-Label renderers (Label child keeps its own look).
/// </summary>
public class SnapPointSetup : MonoBehaviour, ISnapPointProvider
{
    // ── State ─────────────────────────────────────────────────────────────────
    private AssemblySettings _settings;
    private readonly List<SnapPointData> _snapPoints = new();
    private readonly List<GameObject> _gizmos = new();
    private int _activeIndex;

    public bool IsInSnapEditMode { get; private set; }
    public int SnapPointCount => _snapPoints.Count;
    public int ActiveIndex => _activeIndex;
    public Transform SnapTransform => _snapPoints.Count > 0
                                         ? _snapPoints[_activeIndex].snapTransform
                                         : transform;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (_snapPoints.Count == 0) CreateSnapPoint("SP_0");
        // Do NOT call RebuildGizmos here — _settings is null until Start()
    }
    private void Start()
    {
        var part = GetComponent<VRPartBehaviour>();
        if (part?.settings == null)
        {
            Debug.LogError($"[SnapPointSetup] Missing settings on '{gameObject.name}'.");
            return;
        }
        _settings = part.settings;
        // Destroy any gizmos that may have been built before settings were ready
        foreach (var g in _gizmos) if (g) Destroy(g);
        _gizmos.Clear();
        RebuildGizmos();
        SetGizmosVisible(false);   // Always hidden until Freeze mode
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>Called by VRPartBehaviour.Reset() before Start() runs.</summary>
    public void InitializeSnapPoint(Transform parent)
    {
        if (_snapPoints.Count > 0) return;
        var go = new GameObject("SnapPoint_0");
        go.transform.SetParent(parent, worldPositionStays: false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        _snapPoints.Add(new SnapPointData(go.transform, "SP_0"));
    }

    // ── Freeze-mode visibility ────────────────────────────────────────────────
    public void SetGizmosVisible(bool visible)
    {
        for (int i = 0; i < _gizmos.Count; i++)
        {
            if (!_gizmos[i]) continue;

            if (!visible)
            {
                _gizmos[i].SetActive(false);
            }
            else
            {
                // Both Freeze and SnapEdit: all gizmos visible.
                // Active one = fully opaque, inactive ones = faded.
                _gizmos[i].SetActive(true);
                SetGizmoAlpha(_gizmos[i], i == _activeIndex ? 1f : _settings.inactiveSnapAlpha);
            }
        }

        Debug.Log($"[SnapPointSetup] SetGizmosVisible={visible}, SnapEditMode={IsInSnapEditMode}, activeIndex={_activeIndex} on '{gameObject.name}'.");
    }

    // ── SnapEdit mode ─────────────────────────────────────────────────────────

    public void EnterSnapEditMode()
    {
        if (IsInSnapEditMode) return;

        SyncGizmoPoseToSnapPoint(_activeIndex);
        DisableAllGrabs();
        IsInSnapEditMode = true;

        Debug.Log($"[SnapPointSetup] Entered SnapEdit on '{gameObject.name}'.");
        RebuildGizmos();
        SetGizmosVisible(true);
    }

    /// <summary>
    /// Exits SnapEdit. The index that was confirmed/scrolled to in the widget
    /// is passed in so the correct gizmo becomes active (grabable) in Freeze mode.
    /// </summary>
    public void ExitSnapEditMode(int confirmedIndex)
    {
        if (!IsInSnapEditMode) return;

        // Apply the selection the player made while in SnapEdit.
        _activeIndex = Mathf.Clamp(confirmedIndex, 0, _snapPoints.Count - 1);
        IsInSnapEditMode = false;

        Debug.Log($"[SnapPointSetup] Exited SnapEdit, activeIndex={_activeIndex} on '{gameObject.name}'.");

        // Rebuild so the newly-active gizmo gets its grab component back.
        RebuildGizmos();
        SetGizmosVisible(true);
    }

    /// <summary>Saves all gizmo world poses back to snap point transforms. Call on ExitFreeze.</summary>
    public void SaveGizmoPoses()
    {
        for (int i = 0; i < _snapPoints.Count && i < _gizmos.Count; i++)
            SyncGizmoPoseToSnapPoint(i);
        Debug.Log($"[SnapPointSetup] SaveGizmoPoses on '{gameObject.name}'.");
    }

    // ── CRUD ──────────────────────────────────────────────────────────────────

    public void AddSnapPoint()
    {
        string label = GenerateUniqueLabel();
        var go = new GameObject(label);
        go.transform.SetParent(transform, worldPositionStays: false);
        go.transform.localPosition = Vector3.zero;
        _snapPoints.Add(new SnapPointData(go.transform, label));
        _activeIndex = _snapPoints.Count - 1;
        Debug.Log($"[SnapPointSetup] Added '{label}', total={_snapPoints.Count}.");
        RebuildGizmos();
        SetGizmosVisible(true);
    }
    private string GenerateUniqueLabel()
    {
        var existing = new HashSet<string>();
        foreach (var sp in _snapPoints) existing.Add(sp.label);

        int i = 0;
        string candidate;
        do { candidate = $"SP_{i++}"; }
        while (existing.Contains(candidate));
        return candidate;
    }

    public void DeleteActiveSnapPoint()
    {
        if (_snapPoints.Count <= 1) { Debug.Log("[SnapPointSetup] Cannot delete — minimum 1."); return; }
        Destroy(_snapPoints[_activeIndex].snapTransform.gameObject);
        _snapPoints.RemoveAt(_activeIndex);
        _activeIndex = Mathf.Clamp(_activeIndex, 0, _snapPoints.Count - 1);
        Debug.Log($"[SnapPointSetup] Deleted, remaining={_snapPoints.Count}.");
        RebuildGizmos();
        SetGizmosVisible(true);
    }

    /// <summary>Visual-only index update used by SnapPointUI while scrolling.</summary>
    public void SetActiveIndex(int index)
    {
        _activeIndex = Mathf.Clamp(index, 0, _snapPoints.Count - 1);
        RefreshGizmoAlphas();
        Debug.Log($"[SnapPointSetup] Preview index → {_activeIndex}.");
    }

    public List<string> GetSnapPointLabels()
    {
        var labels = new List<string>(_snapPoints.Count);
        foreach (var sp in _snapPoints) labels.Add(sp.label);
        return labels;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Gizmo construction
    // ─────────────────────────────────────────────────────────────────────────

    private void RebuildGizmos()
    {
        foreach (var g in _gizmos) if (g) Destroy(g);
        _gizmos.Clear();

        if (_settings?.snapGizmoPrefab == null)
        {
            Debug.LogError("[SnapPointSetup] snapGizmoPrefab is null in AssemblySettings.");
            return;
        }

        for (int i = 0; i < _snapPoints.Count; i++)
        {
            var sp = _snapPoints[i];
            if (!sp.snapTransform) { Debug.LogError($"[SnapPointSetup] Null snapTransform at {i}."); continue; }

            var gizmo = Instantiate(
                _settings.snapGizmoPrefab,
                sp.snapTransform.position,
                sp.snapTransform.rotation,
                transform);                 // child of the part

            ConfigureGizmoPhysics(gizmo, i);
            ApplyGizmoMaterial(gizmo, i);
            SetGizmoLabel(gizmo, sp.label);
            SetGizmoAlpha(gizmo, i == _activeIndex ? 1f : _settings.inactiveSnapAlpha);
            _gizmos.Add(gizmo);
        }

        Debug.Log($"[SnapPointSetup] Rebuilt {_gizmos.Count} gizmo(s) on '{gameObject.name}' (activeIndex={_activeIndex}).");
    }

    private void ConfigureGizmoPhysics(GameObject gizmo, int index)
    {
        // Ensure Rigidbody exists — always kinematic, never physics-simulated.
        Rigidbody rb = gizmo.GetComponent<Rigidbody>();
        if (rb == null) rb = gizmo.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        bool makeGrabbable = (index == _activeIndex) && !IsInSnapEditMode;

        if (makeGrabbable)
        {
            EnsureCollider(gizmo);

            XRGrabInteractable grab = gizmo.GetComponent<XRGrabInteractable>();
            if (grab == null) grab = gizmo.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.trackPosition = true;
            grab.trackRotation = true;
            grab.throwOnDetach = false;
            grab.enabled = true;

            foreach (var col in gizmo.GetComponentsInChildren<Collider>())
                col.enabled = true;
        }
        else
        {
            var grab = gizmo.GetComponent<XRGrabInteractable>();
            if (grab != null) Destroy(grab);

            foreach (var col in gizmo.GetComponentsInChildren<Collider>())
                col.enabled = false;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private void SyncGizmoPoseToSnapPoint(int i)
    {
        if (i >= _gizmos.Count || !_gizmos[i]) return;
        _snapPoints[i].snapTransform.SetPositionAndRotation(
            _gizmos[i].transform.position,
            _gizmos[i].transform.rotation);
    }

    private void DisableAllGrabs()
    {
        foreach (var g in _gizmos)
        {
            if (!g) continue;
            var grab = g.GetComponent<XRGrabInteractable>();
            if (grab) grab.enabled = false;
        }
    }

    private void SetGrabEnabled(int index, bool enabled)
    {
        if (index < 0 || index >= _gizmos.Count || !_gizmos[index]) return;
        var grab = _gizmos[index].GetComponent<XRGrabInteractable>();
        if (grab) grab.enabled = enabled;
    }

    private void RefreshGizmoAlphas()
    {
        for (int i = 0; i < _gizmos.Count; i++)
            if (_gizmos[i]) SetGizmoAlpha(_gizmos[i], i == _activeIndex ? 1f : _settings.inactiveSnapAlpha);
    }

    private static void EnsureCollider(GameObject gizmo)
    {
        if (gizmo.GetComponentInChildren<Collider>()) return;
        var sc = gizmo.AddComponent<SphereCollider>();
        sc.radius = 0.05f;
        Debug.Log($"[SnapPointSetup] Added fallback SphereCollider to '{gizmo.name}'.");
    }

    /// <summary>
    /// Applies snap-point material to all renderers EXCEPT those that have a
    /// TextMeshPro component in their hierarchy (label child keeps its own material).
    /// </summary>
    private void ApplyGizmoMaterial(GameObject gizmo, int index)
    {
        var mats = _settings.snapPointMaterials;
        if (mats == null || mats.Length == 0) { Debug.LogWarning("[SnapPointSetup] snapPointMaterials empty."); return; }
        var mat = mats[Mathf.Min(index, mats.Length - 1)];
        if (!mat) return;

        foreach (var r in gizmo.GetComponentsInChildren<Renderer>())
        {
            // Skip any renderer that lives on or under a TextMeshPro object.
            if (r.GetComponentInParent<TMPro.TextMeshPro>() != null) continue;
            if (r.GetComponent<TMPro.TextMeshPro>() != null) continue;
            r.material = mat;
        }
    }

    private static void SetGizmoLabel(GameObject gizmo, string label)
    {
        var tmp = gizmo.GetComponentInChildren<TextMeshPro>();
        if (tmp) tmp.text = label;
    }
    private static void SetGizmoAlpha(GameObject gizmo, float alpha)
    {
        foreach (var r in gizmo.GetComponentsInChildren<Renderer>())
        {
            // Skip label renderers so TMP keeps its own look.
            if (r.GetComponentInParent<TMPro.TextMeshPro>() != null) continue;
            if (r.GetComponent<TMPro.TextMeshPro>() != null) continue;

            var mat = r.material;
            var c = mat.color;
            c.a = alpha;
            mat.color = c;
        }
    }
    private void CreateSnapPoint(string label)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, worldPositionStays: false);
        go.transform.localPosition = new Vector3(0f, 0f, 0.05f);
        _snapPoints.Add(new SnapPointData(go.transform, label));
        Debug.Log($"[SnapPointSetup] Created '{label}' on '{gameObject.name}'.");
    }
}