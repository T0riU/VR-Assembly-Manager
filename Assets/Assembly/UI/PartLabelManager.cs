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
        Debug.LogWarning($"[PartLabelManager] Awake. GameObject='{gameObject.name}' " +
                         $"worldPos={transform.position} parent='{(transform.parent ? transform.parent.name : "NONE")}'");
    }

    private void Start()
    {
        _camera = Camera.main;
        Debug.LogWarning($"[PartLabelManager] Start. Camera={(Camera.main ? Camera.main.name : "NULL")}");
        BuildAllLabels();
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
        Debug.LogWarning($"[PartLabelManager] BuildAllLabels — registry has {parts.Count} parts.");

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

        Debug.LogWarning($"[PartLabelManager] BuildAllLabels done — total entries={_entries.Count}.");
    }

    public void CreateLabelForPart(VRPartBehaviour part)
    {
        if (labelPrefab == null)
        {
            Debug.LogError($"[PartLabelManager] CreateLabelForPart('{part.name}') — labelPrefab is NULL.");
            return;
        }

        Debug.LogWarning($"[PartLabelManager] CreateLabelForPart '{part.name}' — " +
                         $"part.worldPos={part.transform.position}");

        // Instantiate as a child of THIS manager object.
        var root = Instantiate(labelPrefab, transform);

        Debug.LogWarning($"[PartLabelManager] After Instantiate — root.parent='{(root.transform.parent ? root.transform.parent.name : "SCENE ROOT")}' " +
                         $"(expected '{gameObject.name}'). " +
                         $"root.worldPos={root.transform.position}");

        // ── DIAGNOSTIC: check if a PartOrderLabel component reparented the object ──
        // PartOrderLabel.Awake() contains transform.SetParent(null) which would
        // immediately move this object to the scene root on Instantiate.
        var pol = root.GetComponentInChildren<PartOrderLabel>(includeInactive: true);
        if (pol != null)
        {
            Debug.LogWarning($"[PartLabelManager] WARNING — labelPrefab contains a PartOrderLabel component on '{pol.gameObject.name}'. " +
                             $"PartOrderLabel.Awake() calls SetParent(null) which moves the label to the scene root. " +
                             $"Remove PartOrderLabel from the prefab or remove its SetParent(null) call.");
        }

        // Forcibly restore parent in case something moved it during Instantiate/Awake.
        if (root.transform.parent != transform)
        {
            Debug.LogWarning($"[PartLabelManager] Restoring parent of label for '{part.name}' back to '{gameObject.name}'.");
            root.transform.SetParent(transform, worldPositionStays: true);
        }

        // Pre-position above the part in world space.
        float h = part.settings?.orderLabelHeightOffset ?? 0.3f;
        Vector3 worldPos = part.transform.position + Vector3.up * h;
        root.transform.position = worldPos;

        Debug.LogWarning($"[PartLabelManager] Label for '{part.name}' positioned at worldPos={worldPos} " +
                         $"(part at {part.transform.position}, offset={h}).");

        root.SetActive(false);

        var tmp = root.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp == null)
        {
            Debug.LogError($"[PartLabelManager] labelPrefab has no TextMeshProUGUI child! " +
                           $"The prefab needs a child with a TextMeshProUGUI component.");
            Destroy(root);
            return;
        }

        _entries.Add(new LabelEntry { root = root, text = tmp, part = part });
        Debug.LogWarning($"[PartLabelManager] Label created for '{part.name}'. Total entries={_entries.Count}.");
    }

    public void ShowAll()
    {
        if (_camera == null) _camera = Camera.main;

        Debug.LogWarning($"[PartLabelManager] ShowAll called — entries={_entries.Count} camera={(Camera.main ? Camera.main.name : "NULL")}");

        foreach (var e in _entries)
        {
            if (e.part == null)
            {
                Debug.LogWarning("[PartLabelManager] ShowAll — entry has null part, skipped.");
                continue;
            }

            // ── DIAGNOSTIC: check parent before doing anything ──
            if (e.root.transform.parent != transform)
            {
                Debug.LogWarning($"[PartLabelManager] ShowAll — label for '{e.part.name}' has wrong parent " +
                                 $"'{(e.root.transform.parent ? e.root.transform.parent.name : "SCENE ROOT")}', " +
                                 $"restoring to '{gameObject.name}'.");
                e.root.transform.SetParent(transform, worldPositionStays: true);
            }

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

            Debug.LogWarning($"[PartLabelManager] ShowAll — '{e.part.name}' label shown at worldPos={worldPos} " +
                             $"orderIndex={e.part.OrderIndex} " +
                             $"parent='{(e.root.transform.parent ? e.root.transform.parent.name : "SCENE ROOT")}'");
        }
    }

    public void HideAll()
    {
        Debug.LogWarning($"[PartLabelManager] HideAll called — entries={_entries.Count}");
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
}