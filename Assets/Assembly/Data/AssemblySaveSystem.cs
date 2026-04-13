using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Saves and loads assemblies as JSON files in Application.persistentDataPath/Assemblies/.
///
/// SAVE  — reads the current scene state (all registered parts + their snap points)
///         and writes a JSON file.
/// LOAD  — clears the scene, then re-spawns every part from the JSON, restores
///         snap-point poses and relations.
/// </summary>
public class AssemblySaveSystem : MonoBehaviour
{
    public static AssemblySaveSystem Instance { get; private set; }

    [Tooltip("Tag on the parent GameObject under which parts are spawned/loaded.")]
    public string partsParentTag = "Parts";

    private string SaveDirectory => Path.Combine(Application.persistentDataPath, "Assemblies");

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Directory.CreateDirectory(SaveDirectory);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Saves the current scene state under <paramref name="assemblyName"/>.
    /// Overwrites any existing file with the same name.
    /// Returns true on success.
    /// </summary>
    public bool SaveAssembly(string assemblyName)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            Debug.LogError("[AssemblySaveSystem] Assembly name is empty.");
            return false;
        }

        var data = BuildSaveData(assemblyName);
        string json = JsonUtility.ToJson(data, prettyPrint: true);
        string path = GetFilePath(assemblyName);

        try
        {
            File.WriteAllText(path, json);
            Debug.Log($"[AssemblySaveSystem] Saved '{assemblyName}' → {path}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[AssemblySaveSystem] Failed to save: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Clears the current scene and loads the assembly with <paramref name="assemblyName"/>.
    /// Returns true on success.
    /// </summary>
    public bool LoadAssembly(string assemblyName)
    {
        string path = GetFilePath(assemblyName);
        if (!File.Exists(path))
        {
            Debug.LogError($"[AssemblySaveSystem] File not found: {path}");
            return false;
        }

        try
        {
            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<AssemblySaveData>(json);
            ClearScene();
            ApplySaveData(data);
            Debug.Log($"[AssemblySaveSystem] Loaded '{assemblyName}'.");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[AssemblySaveSystem] Failed to load: {e.Message}");
            return false;
        }
    }

    /// <summary>Deletes the saved file for <paramref name="assemblyName"/>.</summary>
    public bool DeleteAssembly(string assemblyName)
    {
        string path = GetFilePath(assemblyName);
        if (!File.Exists(path))
        {
            Debug.LogWarning($"[AssemblySaveSystem] Nothing to delete at: {path}");
            return false;
        }
        File.Delete(path);
        Debug.Log($"[AssemblySaveSystem] Deleted '{assemblyName}'.");
        return true;
    }

    /// <summary>Returns all saved assembly names (without extension).</summary>
    public List<string> GetSavedAssemblyNames()
    {
        var names = new List<string>();
        foreach (var file in Directory.GetFiles(SaveDirectory, "*.json"))
            names.Add(Path.GetFileNameWithoutExtension(file));
        return names;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Save — build data from scene
    // ─────────────────────────────────────────────────────────────────────────

    private AssemblySaveData BuildSaveData(string assemblyName)
    {
        var data = new AssemblySaveData
        {
            assemblyName = assemblyName,
            createdAt = DateTime.UtcNow.ToString("o")
        };

        var parts = PartRegistry.Instance.GetOrderedParts();

        // We need a way to identify each part's prefab name.
        // VRPartBehaviour stores the prefab name via the PartPrefabTracker component
        // (or we fall back to the GameObject name stripped of the "P{n}" prefix).
        foreach (var part in parts)
        {
            var vrPart = part as VRPartBehaviour;
            if (vrPart == null) continue;

            var partData = new PartSaveData
            {
                prefabName = GetPrefabName(vrPart),
                orderIndex = part.OrderIndex
            };

            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            if (snapSetup != null)
            {
                // Save gizmo poses back to snap-point transforms first.
                snapSetup.SaveGizmoPoses();

                foreach (var sp in snapSetup.GetSnapPoints())
                {
                    var spData = new SnapPointSaveData
                    {
                        label = sp.label,
                        localPosition = new SerializableVector3(
                            vrPart.transform.InverseTransformPoint(sp.snapTransform.position)),
                        localRotation = new SerializableQuaternion(
                            Quaternion.Inverse(vrPart.transform.rotation) * sp.snapTransform.rotation)
                    };

                    // Encode relation
                    if (sp.relatedPoint != null)
                    {
                        // Find which part owns the related snap point
                        foreach (var otherPart in parts)
                        {
                            var otherVR = otherPart as VRPartBehaviour;
                            var otherSetup = otherVR?.GetComponent<SnapPointSetup>();
                            if (otherSetup == null) continue;

                            foreach (var osp in otherSetup.GetSnapPoints())
                            {
                                if (osp != sp.relatedPoint) continue;
                                spData.relatedPartPrefabName = GetPrefabName(otherVR);
                                spData.relatedPartListIndex = parts.IndexOf(otherPart);
                                spData.relatedSnapLabel = osp.label;
                                goto nextSnap;
                            }
                        }
                    }
                nextSnap:
                    partData.snapPoints.Add(spData);
                }
            }

            data.parts.Add(partData);
        }

        return data;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Load — apply saved data to scene
    // ─────────────────────────────────────────────────────────────────────────

    private void ApplySaveData(AssemblySaveData data)
    {
        Transform parent = GetPartsParent();

        // ── Phase 1: Spawn all parts ──────────────────────────────────────────
        var spawnedParts = new List<VRPartBehaviour>(data.parts.Count);
        var registry = PrefabRegistry.Instance;

        foreach (var partData in data.parts)
        {
            var prefab = registry?.GetPrefabByName(partData.prefabName);
            if (prefab == null)
            {
                Debug.LogError($"[AssemblySaveSystem] Prefab '{partData.prefabName}' not found — skipping part.");
                spawnedParts.Add(null);
                continue;
            }

            // Spawn in front of camera (position is not persisted)
            Vector3 spawnPos = GetSpawnPosition(spawnedParts.Count);
            var go = Instantiate(prefab, spawnPos, Quaternion.identity, parent);
            var vrPart = go.GetComponent<VRPartBehaviour>();

            if (vrPart == null)
            {
                Debug.LogError($"[AssemblySaveSystem] Prefab '{partData.prefabName}' has no VRPartBehaviour.");
                Destroy(go);
                spawnedParts.Add(null);
                continue;
            }

            // Store prefab name for future saves
            SetPrefabName(vrPart, partData.prefabName);

            spawnedParts.Add(vrPart);
        }

        // ── Phase 2: Apply order indices ──────────────────────────────────────
        for (int i = 0; i < data.parts.Count; i++)
        {
            if (spawnedParts[i] == null) continue;
            spawnedParts[i].OrderIndex = data.parts[i].orderIndex;
        }

        // ── Phase 3: Restore snap-point poses and relations ───────────────────
        // We need one full pass to restore poses, then a second to wire relations
        // (both sides of a relation must already exist).

        for (int i = 0; i < data.parts.Count; i++)
        {
            var vrPart = spawnedParts[i];
            var partData = data.parts[i];
            if (vrPart == null) continue;

            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            if (snapSetup == null) continue;

            RestoreSnapPointPoses(vrPart, snapSetup, partData);
        }

        // Relations pass — after all snap points exist
        for (int i = 0; i < data.parts.Count; i++)
        {
            var vrPart = spawnedParts[i];
            var partData = data.parts[i];
            if (vrPart == null) continue;

            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            if (snapSetup == null) continue;

            RestoreSnapPointRelations(snapSetup, partData, spawnedParts, data.parts);
        }
    }

    private void RestoreSnapPointPoses(VRPartBehaviour vrPart, SnapPointSetup snapSetup, PartSaveData partData)
    {
        var existingPoints = snapSetup.GetSnapPoints();

        for (int j = 0; j < partData.snapPoints.Count; j++)
        {
            var spData = partData.snapPoints[j];

            if (j < existingPoints.Count)
            {
                // Update existing snap point
                var sp = existingPoints[j];
                sp.snapTransform.position = vrPart.transform.TransformPoint(spData.localPosition.ToVector3());
                sp.snapTransform.rotation = vrPart.transform.rotation * spData.localRotation.ToQuaternion();
            }
            else
            {
                // Add missing snap points
                snapSetup.AddSnapPoint();
                // After add, the last point is the new one — set its pose
                var pts = snapSetup.GetSnapPoints();
                var sp = pts[pts.Count - 1];
                sp.snapTransform.position = vrPart.transform.TransformPoint(spData.localPosition.ToVector3());
                sp.snapTransform.rotation = vrPart.transform.rotation * spData.localRotation.ToQuaternion();
            }
        }
    }

    private void RestoreSnapPointRelations(
        SnapPointSetup snapSetup,
        PartSaveData partData,
        List<VRPartBehaviour> spawnedParts,
        List<PartSaveData> allPartData)
    {
        var points = snapSetup.GetSnapPoints();

        for (int j = 0; j < partData.snapPoints.Count && j < points.Count; j++)
        {
            var spData = partData.snapPoints[j];
            if (string.IsNullOrEmpty(spData.relatedSnapLabel)) continue;

            int partnerIdx = spData.relatedPartListIndex;
            if (partnerIdx < 0 || partnerIdx >= spawnedParts.Count) continue;
            var partnerPart = spawnedParts[partnerIdx];
            if (partnerPart == null) continue;

            var partnerSetup = partnerPart.GetComponent<SnapPointSetup>();
            if (partnerSetup == null) continue;

            // Find the partner snap point by label
            SnapPointData targetData = null;
            foreach (var osp in partnerSetup.GetSnapPoints())
            {
                if (osp.label == spData.relatedSnapLabel) { targetData = osp; break; }
            }

            if (targetData == null)
            {
                Debug.LogWarning($"[AssemblySaveSystem] Relation target '{spData.relatedSnapLabel}' not found on partner.");
                continue;
            }

            snapSetup.SetRelation(j, targetData);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Clear scene
    // ─────────────────────────────────────────────────────────────────────────

    private void ClearScene()
    {
        // Copy list — deleting parts modifies PartRegistry during iteration
        var parts = new List<IPartBehaviour>(PartRegistry.Instance.GetOrderedParts());

        foreach (var part in parts)
        {
            var vrPart = part as VRPartBehaviour;
            if (vrPart == null) continue;

            // Use DeleteModeManager logic to clean up properly
            if (vrPart.CurrentMode == VRPartBehaviour.PartMode.Frozen) vrPart.ExitFreeze();
            if (vrPart.CurrentMode == VRPartBehaviour.PartMode.Parameters) vrPart.ExitParameters();

            // Clear snap relations before destroying
            ClearAllSnapRelations(vrPart);

            ModeManager.Instance?.ForceRelease(vrPart);
            PartLabelManager.Instance?.RemoveLabelForPart(vrPart);
            UnityEngine.Object.Destroy(vrPart.gameObject);
        }

        Debug.Log("[AssemblySaveSystem] Scene cleared.");
    }

    private static void ClearAllSnapRelations(VRPartBehaviour part)
    {
        var snap = part.GetComponent<SnapPointSetup>();
        if (snap == null) return;
        foreach (var sp in snap.GetSnapPoints())
        {
            if (sp.relatedPoint == null) continue;
            sp.relatedPoint.relatedPoint = null;
            sp.relatedPoint = null;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private Transform GetPartsParent()
    {
        var go = GameObject.FindWithTag(partsParentTag);
        return go != null ? go.transform : null;
    }

    private string GetFilePath(string assemblyName)
        => Path.Combine(SaveDirectory, SanitizeFileName(assemblyName) + ".json");

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c, '_');
        return name;
    }

    /// <summary>
    /// Reads prefab name stored by PartPrefabTracker, or falls back to the
    /// PrefabRegistry lookup by GameObject name.
    /// </summary>
    private static string GetPrefabName(VRPartBehaviour vrPart)
    {
        var tracker = vrPart.GetComponent<PartPrefabTracker>();
        if (tracker != null && !string.IsNullOrEmpty(tracker.PrefabName))
            return tracker.PrefabName;

        // Fallback: match by original prefab name from PrefabRegistry
        Debug.LogWarning($"[AssemblySaveSystem] PartPrefabTracker missing on '{vrPart.name}' — name may be unreliable.");
        return vrPart.name;
    }

    private static void SetPrefabName(VRPartBehaviour vrPart, string prefabName)
    {
        var tracker = vrPart.GetComponent<PartPrefabTracker>();
        if (tracker == null) tracker = vrPart.gameObject.AddComponent<PartPrefabTracker>();
        tracker.PrefabName = prefabName;
    }

    private static Vector3 GetSpawnPosition(int index)
    {
        Camera cam = Camera.main;
        if (cam == null) return new Vector3(index * 0.3f, 0f, 1f);

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        return cam.transform.position
             + forward * 1.5f
             + cam.transform.right * (index * 0.4f - 0.6f);
    }
}