using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

public class SnapPointSetup : MonoBehaviour, ISnapPointProvider
{
    // ── State ─────────────────────────────────────────────────────────────────
    private AssemblySettings _settings;
    private readonly List<SnapPointData> _snapPoints = new();
    private readonly List<GameObject> _gizmos = new();
    private int _activeIndex;
    private int _heldGizmoIndex = -1;
    private int _hoveredGizmoIndex = -1;
    public bool IsInSnapEditMode { get; private set; }
    public int SnapPointCount => _snapPoints.Count;
    public int ActiveIndex => _activeIndex;
    public Transform SnapTransform => _snapPoints.Count > 0
                                         ? _snapPoints[_activeIndex].snapTransform
                                         : transform;
    public int PartIndex { get; set; } = 0;
    public IReadOnlyList<GameObject> GetGizmos() => _gizmos;
    public bool IsHoldingGizmo => _heldGizmoIndex >= 0;
    public bool IsHoveringGizmo => _hoveredGizmoIndex >= 0;

    // ─────────────────────────────────────────────────────────────────────────
    // Unity lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (_snapPoints.Count == 0) CreateSnapPoint("G0");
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
        foreach (var g in _gizmos) if (g) Destroy(g);
        _gizmos.Clear();
        RebuildGizmos();
        SetGizmosVisible(false);
    }

    public bool TryEnterSnapEditViaHeldGizmo()
    {
        int idx = _heldGizmoIndex >= 0 ? _heldGizmoIndex : _hoveredGizmoIndex;
        if (idx < 0 || IsInSnapEditMode) return false;
        _activeIndex = idx;
        Debug.Log($"[SnapPointSetup] SnapEdit via gizmo index={idx}.");
        return true;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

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
            _gizmos[i].SetActive(visible);
            if (visible)
                SetGizmoAlpha(_gizmos[i], 1f);
        }

        // Always refresh label text when becoming visible so relation strings
        // reflect the current state (they may have changed while gizmos were hidden).
        if (visible)
            RefreshAllGizmoLabels();

        Debug.Log($"[SnapPointSetup] SetGizmosVisible={visible} on '{gameObject.name}'.");
    }
    public void SetGizmosVisibleNoPhysics(bool visible)
    {
        for (int i = 0; i < _gizmos.Count; i++)
        {
            if (!_gizmos[i]) continue;
            _gizmos[i].SetActive(visible);

            if (visible)
            {
                SetGizmoAlpha(_gizmos[i], 1f);

                var grab = _gizmos[i].GetComponent<XRGrabInteractable>();
                if (grab != null) grab.enabled = false;

                foreach (var col in _gizmos[i].GetComponentsInChildren<Collider>())
                    col.enabled = false;

                var rb = _gizmos[i].GetComponent<Rigidbody>();
                if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
            }
            else
            {
                // Restore physics for Freeze mode
                var grab = _gizmos[i].GetComponent<XRGrabInteractable>();
                if (grab != null) grab.enabled = true;

                foreach (var col in _gizmos[i].GetComponentsInChildren<Collider>())
                    col.enabled = true;

                var rb = _gizmos[i].GetComponent<Rigidbody>();
                if (rb != null) { rb.isKinematic = true; rb.useGravity = false; }
            }
        }

        if (visible)
            RefreshAllGizmoLabels();

        Debug.Log($"[SnapPointSetup] SetGizmosVisibleNoPhysics={visible} on '{gameObject.name}'.");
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

    public void ExitSnapEditMode(int confirmedIndex)
    {
        if (!IsInSnapEditMode) return;

        _activeIndex = Mathf.Clamp(confirmedIndex, 0, _snapPoints.Count - 1);
        IsInSnapEditMode = false;

        Debug.Log($"[SnapPointSetup] Exited SnapEdit, activeIndex={_activeIndex} on '{gameObject.name}'.");
        RebuildGizmos();
        SetGizmosVisible(true);
    }

    public void SaveGizmoPoses()
    {
        for (int i = 0; i < _snapPoints.Count && i < _gizmos.Count; i++)
            SyncGizmoPoseToSnapPoint(i);
        Debug.Log($"[SnapPointSetup] SaveGizmoPoses on '{gameObject.name}'.");
    }

    // ── CRUD ──────────────────────────────────────────────────────────────────
    public void AddSnapPoint()
    {
        string label = GenerateGizmoLabel();
        var go = new GameObject(label);
        go.transform.SetParent(transform, worldPositionStays: false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        _snapPoints.Add(new SnapPointData(go.transform, label)
        {
            Owner = this
        });
        Debug.Log($"[SnapPointSetup] Added '{label}', total={_snapPoints.Count}.");
        RebuildGizmos();
        SetGizmosVisible(true);
    }

    /// <summary>
    /// Deletes only the currently hovered or held gizmo.
    /// Other gizmos keep their indices, positions and materials exactly as they are —
    /// NO rebuild is triggered for the survivors.
    /// Minimum 1 snap point is enforced.
    /// </summary>
    public void DeleteActiveSnapPoint()
    {
        if (_snapPoints.Count <= 1)
        {
            Debug.Log("[SnapPointSetup] Cannot delete — minimum 1.");
            return;
        }

        int deleteIndex = _heldGizmoIndex >= 0 ? _heldGizmoIndex : _hoveredGizmoIndex;

        if (deleteIndex < 0 || deleteIndex >= _snapPoints.Count)
        {
            Debug.LogWarning($"[SnapPointSetup] Delete blocked — no gizmo held or hovered " +
                             $"(held={_heldGizmoIndex} hovered={_hoveredGizmoIndex}).");
            return;
        }

        // Save pose of the targeted gizmo so snapTransform is up-to-date before removal.
        SyncGizmoPoseToSnapPoint(deleteIndex);

        var deletedData = _snapPoints[deleteIndex];
        string label = deletedData.label;

        // ── 1. Clear bidirectional relation of the deleted snap point ──────────
        // Save the partner BEFORE clearing so we can refresh its labels afterwards.
        SnapPointSetup partnerSetup = null;
        if (deletedData.relatedPoint != null)
        {
            // Find which SnapPointSetup owns the partner so we can refresh its gizmo labels.
            foreach (var p in PartRegistry.Instance.GetOrderedParts())
            {
                var candidate = (p as VRPartBehaviour)?.GetComponent<SnapPointSetup>();
                if (candidate == null || candidate == this) continue;
                foreach (var sp in candidate.GetSnapPoints())
                {
                    if (sp == deletedData.relatedPoint) { partnerSetup = candidate; break; }
                }
                if (partnerSetup != null) break;
            }

            deletedData.relatedPoint.relatedPoint = null;
            deletedData.relatedPoint = null;
            Debug.Log($"[SnapPointSetup] Cleared relation on deleted point '{label}'.");
        }

        // Clear any remaining stale pointers from ALL parts pointing to this data.
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var other = (p as VRPartBehaviour)?.GetComponent<SnapPointSetup>();
            if (other == null) continue;
            foreach (var sp in other.GetSnapPoints())
                if (sp.relatedPoint == deletedData) sp.relatedPoint = null;
        }

        // ── 2. Destroy the snapTransform GameObject (the invisible transform holder) ──
        if (deletedData.snapTransform != null)
            Destroy(deletedData.snapTransform.gameObject);
        deletedData.Owner = null;
        _snapPoints.RemoveAt(deleteIndex);

        // ── 3. Destroy ONLY the gizmo prefab instance for this index ──────────
        //     Do NOT call RebuildGizmos — survivors stay exactly where they are.
        if (deleteIndex < _gizmos.Count)
        {
            var toDestroy = _gizmos[deleteIndex];
            _gizmos.RemoveAt(deleteIndex);
            if (toDestroy != null) Destroy(toDestroy);
            Debug.Log($"[SnapPointSetup] Destroyed gizmo prefab for '{label}'.");
        }

        // ── 4. Reset interaction trackers (indices are now invalid) ───────────
        _heldGizmoIndex = -1;
        _hoveredGizmoIndex = -1;
        _activeIndex = Mathf.Clamp(_activeIndex, 0, _snapPoints.Count - 1);

        // ── 5. Re-wire interaction callbacks on the remaining gizmos ──────────
        //     Their positions/materials/labels are untouched.
        //     We only need to refresh the closure-captured index in their listeners
        //     because the list shifted: the gizmo that was at index N+1 is now at N.
        //     The simplest safe approach: re-attach listeners for indices >= deleteIndex.
        RewireListenersFrom(deleteIndex);

        // Refresh THIS part's gizmo labels (relation text may have changed).
        RefreshAllGizmoLabels();

        // Refresh the PARTNER part's gizmo labels so it no longer shows
        // a relation to the now-deleted point.
        partnerSetup?.RefreshAllGizmoLabels();

        Debug.Log($"[SnapPointSetup] Deleted '{label}', remaining={_snapPoints.Count}.");
    }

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
        for (int i = 0; i < _gizmos.Count && i < _snapPoints.Count; i++)
            SyncGizmoPoseToSnapPoint(i);

        foreach (var g in _gizmos) if (g) Destroy(g);
        _gizmos.Clear();

        _heldGizmoIndex = -1;
        _hoveredGizmoIndex = -1;

        if (_settings?.snapGizmoPrefab == null) return;

        for (int i = 0; i < _snapPoints.Count; i++)
        {
            var sp = _snapPoints[i];
            if (!sp.snapTransform) continue;

            var gizmo = Instantiate(
                _settings.snapGizmoPrefab,
                sp.snapTransform.position,
                sp.snapTransform.rotation,
                transform);

            ConfigureGizmoPhysics(gizmo, i);
            ApplyGizmoMaterial(gizmo, i);
            SetGizmoLabelText(gizmo, i);
            SetGizmoAlpha(gizmo, 1f);
            _gizmos.Add(gizmo);
        }

        Debug.Log($"[SnapPointSetup] Rebuilt {_gizmos.Count} gizmos.");
    }

    /// <summary>
    /// Re-attaches XRGrabInteractable listeners for gizmos at indices >= startIndex.
    /// Called after a deletion so closure-captured indices remain correct.
    /// Positions, materials, and labels are NOT modified.
    /// </summary>
    private void RewireListenersFrom(int startIndex)
    {
        for (int i = startIndex; i < _gizmos.Count; i++)
        {
            var gizmo = _gizmos[i];
            if (gizmo == null) continue;

            var grab = gizmo.GetComponent<XRGrabInteractable>();
            if (grab == null) continue;

            grab.selectEntered.RemoveAllListeners();
            grab.selectExited.RemoveAllListeners();
            grab.hoverEntered.RemoveAllListeners();
            grab.hoverExited.RemoveAllListeners();

            int captured = i;

            grab.selectEntered.AddListener(_ =>
            {
                _heldGizmoIndex = captured;
                _hoveredGizmoIndex = captured;
                Debug.Log($"[SnapPointSetup] G{captured} grabbed.");
            });

            grab.selectExited.AddListener(_ =>
            {
                _heldGizmoIndex = -1;
                Debug.Log($"[SnapPointSetup] G{captured} released. hover={_hoveredGizmoIndex}");
            });

            grab.hoverEntered.AddListener(_ =>
            {
                _hoveredGizmoIndex = captured;
                Debug.Log($"[SnapPointSetup] G{captured} hovered.");
            });

            grab.hoverExited.AddListener(_ =>
            {
                if (_hoveredGizmoIndex == captured)
                    _hoveredGizmoIndex = -1;
                Debug.Log($"[SnapPointSetup] G{captured} hover exit.");
            });
        }
    }

    private void ConfigureGizmoPhysics(GameObject gizmo, int index)
    {
        Rigidbody rb = gizmo.GetComponent<Rigidbody>();
        if (rb == null) rb = gizmo.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        if (IsInSnapEditMode)
        {
            var grab = gizmo.GetComponent<XRGrabInteractable>();
            if (grab != null) grab.enabled = false;
            foreach (var col in gizmo.GetComponentsInChildren<Collider>())
                col.enabled = false;
            return;
        }

        EnsureCollider(gizmo);

        var g = gizmo.GetComponent<XRGrabInteractable>() ?? gizmo.AddComponent<XRGrabInteractable>();
        g.movementType = XRBaseInteractable.MovementType.Kinematic;
        g.trackPosition = true;
        g.trackRotation = true;
        g.throwOnDetach = false;
        g.enabled = true;

        int captured = index;

        g.selectEntered.RemoveAllListeners();
        g.selectExited.RemoveAllListeners();
        g.hoverEntered.RemoveAllListeners();
        g.hoverExited.RemoveAllListeners();

        g.selectEntered.AddListener(_ =>
        {
            _heldGizmoIndex = captured;
            _hoveredGizmoIndex = captured;
            Debug.Log($"[SnapPointSetup] G{captured} grabbed.");
        });

        g.selectExited.AddListener(_ =>
        {
            _heldGizmoIndex = -1;
            Debug.Log($"[SnapPointSetup] G{captured} released. hover={_hoveredGizmoIndex}");
        });

        g.hoverEntered.AddListener(_ =>
        {
            _hoveredGizmoIndex = captured;
            Debug.Log($"[SnapPointSetup] G{captured} hovered.");
        });

        g.hoverExited.AddListener(_ =>
        {
            if (_hoveredGizmoIndex == captured)
                _hoveredGizmoIndex = -1;
            Debug.Log($"[SnapPointSetup] G{captured} hover exit.");
        });

        foreach (var col in gizmo.GetComponentsInChildren<Collider>())
            col.enabled = true;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Gizmo label text
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the display string for a gizmo:
    ///   - No relation  → "G1"
    ///   - Has relation → "G1 [P2O2G1]"
    /// </summary>
    private string BuildGizmoLabelText(int index)
    {
        if (index < 0 || index >= _snapPoints.Count) return "?";

        var sp = _snapPoints[index];
        string baseLabel = sp.label;

        if (sp.relatedPoint == null)
            return baseLabel;

        // Find which part owns the related point so we can build "P{x}O{y}".
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null) continue;
            var setup = vrPart.GetComponent<SnapPointSetup>();
            if (setup == null) continue;

            foreach (var other in setup.GetSnapPoints())
            {
                if (other != sp.relatedPoint) continue;
                return $"{baseLabel} [P{setup.PartIndex}O{p.OrderIndex}{other.label}]";
            }
        }

        // Fallback: related point exists but owner not found in registry.
        return $"{baseLabel} [?]";
    }

    private void SetGizmoLabelText(GameObject gizmo, int index)
    {
        var tmp = gizmo.GetComponentInChildren<TextMeshPro>();
        if (tmp) tmp.text = BuildGizmoLabelText(index);
    }

    /// <summary>Refreshes label text on all existing gizmos without rebuilding them.</summary>
    public void RefreshAllGizmoLabels()
    {
        for (int i = 0; i < _gizmos.Count; i++)
            if (_gizmos[i] != null)
                SetGizmoLabelText(_gizmos[i], i);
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

    private void ApplyGizmoMaterial(GameObject gizmo, int index)
    {
        var mats = _settings.snapPointMaterials;
        if (mats == null || mats.Length == 0) { Debug.LogWarning("[SnapPointSetup] snapPointMaterials empty."); return; }

        var mat = mats[index % mats.Length];
        if (!mat) return;

        foreach (var r in gizmo.GetComponentsInChildren<Renderer>())
        {
            if (r.GetComponentInParent<TMPro.TextMeshPro>() != null) continue;
            if (r.GetComponent<TMPro.TextMeshPro>() != null) continue;
            r.material = mat;
        }
    }

    private static void SetGizmoAlpha(GameObject gizmo, float alpha)
    {
        foreach (var r in gizmo.GetComponentsInChildren<Renderer>())
        {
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
        _snapPoints.Add(new SnapPointData(go.transform, label)
        {
            Owner = this
        });
    }

    private string GenerateGizmoLabel()
    {
        var existing = new HashSet<string>();
        foreach (var sp in _snapPoints) existing.Add(sp.label);

        int i = 0;
        string candidate;
        do { candidate = $"G{i++}"; }
        while (existing.Contains(candidate));
        return candidate;
    }

    // ── Relation API ──────────────────────────────────────────────────────────
    public void RemoveRelationsTo(HashSet<GameObject> gizmosToRemove)
    {
        bool anyChanged = false;

        foreach (var sp in _snapPoints)
        {
            if (sp.relatedPoint == null) continue;
            if (sp.relatedPoint.snapTransform == null) continue;

            bool belongs = false;

            if (gizmosToRemove.Contains(sp.relatedPoint.snapTransform.gameObject))
            {
                belongs = true;
            }
            else
            {
                var parent = sp.relatedPoint.snapTransform.parent;
                while (parent != null)
                {
                    if (gizmosToRemove.Contains(parent.gameObject)) { belongs = true; break; }
                    parent = parent.parent;
                }
            }

            if (!belongs) continue;
            if (sp.relatedPoint.relatedPoint == sp)
                sp.relatedPoint.relatedPoint = null;

            sp.relatedPoint = null;
            anyChanged = true;

            Debug.Log($"[SnapPointSetup] RemoveRelationsTo — очищена связь '{sp.label}' на '{gameObject.name}'.");
        }

        if (anyChanged)
            RefreshAllGizmoLabels();
    }
    /// <summary>
    /// Устанавливает отношение source → target по принципу иерархии:
    ///   • Деталь не может ссылаться сама на себя.
    ///   • У каждой детали только один родитель.
    ///   • Нет циклов (A→B→A или A→B→C→A).
    ///   • При конфликте старое отношение удаляется.
    /// </summary>
    public void SetRelation(int sourceIndex, SnapPointData targetData)
    {
        if (sourceIndex < 0 || sourceIndex >= _snapPoints.Count) return;
        var source = _snapPoints[sourceIndex];

        if (targetData == null)
        {
            ClearRelation(source);
            RefreshBothSides(null);
            return;
        }
        SnapPointSetup targetSetup = FindOwnerSetup(targetData);
        if (targetSetup == this)
        {
            Debug.LogWarning("[SnapPointSetup] SetRelation: a part cannot reference itself.");
            return;
        }

        if (WouldCreateCycle(targetSetup))
        {
            Debug.LogWarning("[SnapPointSetup] SetRelation: creating this relation would cause a cycle — rejected.");
            return;
        }

        ClearRelation(source);

        if (targetData.relatedPoint != null)
        {
            targetData.relatedPoint.relatedPoint = null;
            Debug.Log($"[SnapPointSetup] Cleared previous relation on '{targetData.label}'.");
        }

        foreach (var osp in targetSetup.GetSnapPoints())
        {
            if (osp == targetData) continue;
            if (osp.relatedPoint != null && FindOwnerSetup(osp.relatedPoint) == this)
            {
                Debug.Log($"[SnapPointSetup] Clearing duplicate relation on '{osp.label}' → this.");
                osp.relatedPoint.relatedPoint = null;
                osp.relatedPoint = null;
            }
        }
        foreach (var sp in _snapPoints)
        {
            if (sp == source) continue;
            if (sp.relatedPoint != null && FindOwnerSetup(sp.relatedPoint) == targetSetup)
            {
                Debug.Log($"[SnapPointSetup] Clearing duplicate relation '{sp.label}' → targetSetup.");
                sp.relatedPoint.relatedPoint = null;
                sp.relatedPoint = null;
            }
        }
        source.relatedPoint = targetData;
        targetData.relatedPoint = source;
        Debug.Log($"[SnapPointSetup] Relation: '{source.label}' ↔ '{targetData.label}'.");

        RefreshBothSides(targetSetup);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private void ClearRelation(SnapPointData sp)
    {
        if (sp.relatedPoint == null) return;
        sp.relatedPoint.relatedPoint = null;
        sp.relatedPoint = null;
    }

    /// <summary>Находит SnapPointSetup которому принадлежит данный SnapPointData.</summary>
    private static SnapPointSetup FindOwnerSetup(SnapPointData data)
    {
        return data?.Owner;
    }

    /// <summary>
    /// Проверяет: если мы установим source → targetSetup,
    /// не образуется ли цикл (targetSetup → ... → this).
    /// </summary>
    private bool WouldCreateCycle(SnapPointSetup targetSetup)
    {
        if (targetSetup == null) return false;

        // Идём по цепочке родителей от targetSetup вверх
        var visited = new HashSet<SnapPointSetup>();
        var current = targetSetup;

        while (current != null)
        {
            if (current == this) return true; // цикл найден
            if (!visited.Add(current)) break; // уже были здесь — защита

            // Найти родителя current: кто-то чей relatedPoint принадлежит current
            SnapPointSetup parent = null;
            foreach (var p in PartRegistry.Instance.GetOrderedParts())
            {
                var setup = (p as VRPartBehaviour)?.GetComponent<SnapPointSetup>();
                if (setup == null || setup == current) continue;
                foreach (var sp in setup.GetSnapPoints())
                {
                    if (sp.relatedPoint != null && FindOwnerSetup(sp.relatedPoint) == current)
                    {
                        parent = setup;
                        break;
                    }
                }
                if (parent != null) break;
            }
            current = parent;
        }
        return false;
    }

    private void RefreshBothSides(SnapPointSetup other)
    {
        RefreshAllGizmoLabels();
        other?.RefreshAllGizmoLabels();
    }
    public List<SnapPointData> GetSnapPoints() => _snapPoints;

    public List<string> GetRelationLabels(out List<SnapPointData> outDataList)
    {
        var labels = new List<string> { "-" };
        var dataList = new List<SnapPointData> { null };

        foreach (var part in PartRegistry.Instance.GetOrderedParts())
        {
            var vrPart = part as VRPartBehaviour;
            if (vrPart == null) continue;
            var setup = vrPart.GetComponent<SnapPointSetup>();
            if (setup == null || setup == this) continue;

            int partIdx = setup.PartIndex;
            int orderIdx = part.OrderIndex;

            foreach (var sp in setup.GetSnapPoints())
            {
                labels.Add($"P{partIdx}O{orderIdx}{sp.label}");
                dataList.Add(sp);
            }
        }

        outDataList = dataList;
        return labels;
    }

    public int GetCurrentRelationIndex(List<SnapPointData> dataList)
    {
        if (_activeIndex < 0 || _activeIndex >= _snapPoints.Count) return 0;
        var current = _snapPoints[_activeIndex].relatedPoint;
        if (current == null) return 0;
        for (int i = 1; i < dataList.Count; i++)
            if (dataList[i] == current) return i;
        return 0;
    }
}
