using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Manages floating order-index labels for all VRParts.
///
/// Each label prefab instance is a child of THIS GameObject in the hierarchy.
/// It is NEVER reparented — not to the part, not to the scene root.
/// World-space position is written every LateUpdate so each label
/// floats above its own part's world position.
///
/// KNOWN ISSUE TO WATCH: if the label prefab contains a PartOrderLabel component
/// its Awake() calls transform.SetParent(null) which immediately moves the object
/// to the scene root. Remove PartOrderLabel from the prefab, or strip the
/// SetParent(null) call from it.
/// </summary>
[DefaultExecutionOrder(-90)]
public class PartLabelManager : MonoBehaviour
{
    public static PartLabelManager Instance { get; private set; }

    [Header("Prefab: Canvas(WorldSpace) + TextMeshProUGUI child")]
    public GameObject labelPrefab;

    private class LabelEntry
    {
        public GameObject root;
        public TextMeshProUGUI text;
        public VRPartBehaviour part;
    }

    private readonly List<LabelEntry> _entries = new();
    private Camera _camera;
    private bool _initialized = false;
    public bool IsInitialized => _initialized;
    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[PartLabelManager] Duplicate instance destroyed.");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _camera = Camera.main;
    }

    private void Start()
    {
        _camera = Camera.main;
    }
    private void LateUpdate()
    {
        if (_camera == null) _camera = Camera.main;

        foreach (var e in _entries)
        {
            if (e.part == null) continue;
            if (!e.root.activeSelf) continue;

            float h = e.part.settings?.orderLabelHeightOffset ?? 0.3f;
            Vector3 worldPos = e.part.transform.position + Vector3.up * h;

            // ── DIAGNOSTIC: warn if the label was reparented away from us ──
            if (e.root.transform.parent != transform)
            {
                Debug.LogWarning($"[PartLabelManager] REPARENT DETECTED on label for '{e.part.name}'! " +
                                 $"Expected parent='{gameObject.name}' " +
                                 $"actual parent='{(e.root.transform.parent ? e.root.transform.parent.name : "SCENE ROOT")}'");
            }

            // Always write world-space position (not localPosition).
            e.root.transform.position = worldPos;

            if (_camera != null)
            {
                Vector3 lookDir = worldPos - _camera.transform.position;
                if (lookDir.sqrMagnitude > 0.0001f)
                    e.root.transform.rotation = Quaternion.LookRotation(lookDir);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    public void BuildAllLabels()
    {
        if (labelPrefab == null)
        {
            Debug.LogError("[PartLabelManager] BuildAllLabels — labelPrefab NOT assigned! Assign it in the Inspector.");
            return;
        }

        var parts = PartRegistry.Instance.GetOrderedParts();

        foreach (var p in parts)
        {
            var part = p as VRPartBehaviour;
            if (part == null)
            {
                Debug.LogWarning($"[PartLabelManager] BuildAllLabels — part '{(p as MonoBehaviour)?.name}' is not VRPartBehaviour, skipped.");
                continue;
            }
            if (_entries.Exists(e => (Object)e.part == (Object)part))
            {
                Debug.LogWarning($"[PartLabelManager] BuildAllLabels — label for '{part.name}' already exists, skipped.");
                continue;
            }
            CreateLabelForPart(part);
        }
    }

    public void CreateLabelForPart(VRPartBehaviour part)
    {
        if (labelPrefab == null)
        {
            Debug.LogError($"[PartLabelManager] CreateLabelForPart('{part.name}') — labelPrefab is NULL.");
            return;
        }

        if (_entries.Exists(e => (Object)e.part == (Object)part))
        {
            Debug.LogWarning($"[PartLabelManager] CreateLabelForPart — label for '{part.name}' already exists, skipped.");
            return;
        }
        var root = Instantiate(labelPrefab, transform);
        if (root.transform.parent != transform)
            root.transform.SetParent(transform, worldPositionStays: true);

        float h = part.settings?.orderLabelHeightOffset ?? 0.3f;
        Vector3 worldPos = part.transform.position + Vector3.up * h;
        root.transform.position = worldPos;

        var tmp = root.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp == null)
        {
            Debug.LogError($"[PartLabelManager] labelPrefab has no TextMeshProUGUI child!");
            Destroy(root);
            return;
        }
        root.SetActive(false);

        _entries.Add(new LabelEntry { root = root, text = tmp, part = part });
    }
    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        BuildAllLabels();
    }
    public void ShowLabelForPart(VRPartBehaviour part)
    {
        if (part == null) return;
        var label = part.GetComponentInChildren<PartOrderLabel>(includeInactive: true);
        label?.Show(part.OrderIndex);
    }
    public void HideLabelForPart(VRPartBehaviour part)
    {
        if (part == null) return;
        var label = part.GetComponentInChildren<PartOrderLabel>(includeInactive: true);
        label?.Hide();
    }
    public void ShowAll()
    {
        if (_camera == null) _camera = Camera.main;

        EnsureInitialized();

        foreach (var e in _entries)
        {
            if (e.part == null) continue;

            if (e.root.transform.parent != transform)
                e.root.transform.SetParent(transform, worldPositionStays: true);

            float h = e.part.settings?.orderLabelHeightOffset ?? 0.3f;
            Vector3 worldPos = e.part.transform.position + Vector3.up * h;

            e.root.transform.position = worldPos;

            if (_camera != null)
            {
                Vector3 lookDir = worldPos - _camera.transform.position;
                if (lookDir.sqrMagnitude > 0.0001f)
                    e.root.transform.rotation = Quaternion.LookRotation(lookDir);
            }

            e.text.text = $"O{e.part.OrderIndex}";
            e.root.SetActive(true);
        }
    }

    public void HideAll()
    {
        foreach (var e in _entries)
            e.root.SetActive(false);
    }

    public void RefreshText()
    {
        foreach (var e in _entries)
        {
            if (e.part == null) continue;
            e.text.text = $"O{e.part.OrderIndex}";
        }
    }
    public void RemoveLabelForPart(VRPartBehaviour part)
    {
        int idx = _entries.FindIndex(e => (Object)e.part == (Object)part);
        if (idx < 0) return;

        var entry = _entries[idx];
        if (entry.root != null) Destroy(entry.root);
        _entries.RemoveAt(idx);
    }
    public void RebuildOrder()
    {
        var parts = PartRegistry.Instance.GetOrderedParts();
        for (int i = 0; i < parts.Count; i++)
            parts[i].OrderIndex = i;

        RefreshText();
        Debug.Log($"[PartLabelManager] RebuildOrder — {parts.Count} parts renumbered.");
    }
}