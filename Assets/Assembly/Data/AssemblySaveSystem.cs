using System;
using System.Collections;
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
    [Header("Thumbnail")]
    public int thumbnailWidth = 1080;
    public int thumbnailHeight = 720;
    [Tooltip("Dedicated thumbnail camera. Falls back to Camera.main when null.")]
    public Camera thumbnailCamera;

    [Header("Spawn arc")]
    [Tooltip("Forward distance from camera to the centre of the spawn arc.")]
    public float spawnForwardDistance = 1.8f;
    [Tooltip("Radius of the semicircle on which parts are placed.")]
    public float spawnArcRadius = 0.55f;
    [Tooltip("Total angular spread of the arc in degrees.")]
    public float spawnArcAngle = 140f;
    [Tooltip("Vertical offset relative to camera position.")]
    public float spawnHeightOffset = -0.25f;
    private string SaveDirectory => Path.Combine(Path.GetDirectoryName(Application.dataPath), "AssembliesыRoot");
    public string GetAssemblyFilePath(string name) => GetFilePath(name);
    public void ClearScenePublic() => ClearScene();
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Directory.CreateDirectory(SaveDirectory);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────────

    public void SaveAssembly(string assemblyName, Action<bool> onComplete = null)
    {
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            onComplete?.Invoke(false);
            return;
        }
        StartCoroutine(SaveCoroutine(assemblyName, onComplete));
    }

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
            SpawnAllPartsInArc(data);
            Debug.Log($"[AssemblySaveSystem] Loaded '{assemblyName}'.");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[AssemblySaveSystem] Failed to load: {e.Message}");
            return false;
        }
    }
    public bool DeleteAssembly(string assemblyName)
    {
        string path = GetFilePath(assemblyName);
        if (!File.Exists(path)) return false;
        File.Delete(path);
        Debug.Log($"[AssemblySaveSystem] Deleted '{assemblyName}'.");
        return true;
    }
    public List<string> GetSavedAssemblyNames()
    {
        var list = new List<string>();
        foreach (var f in Directory.GetFiles(SaveDirectory, "*.json"))
            list.Add(Path.GetFileNameWithoutExtension(f));
        return list;
    }
    public Sprite LoadThumbnail(string assemblyName)
    {
        string path = GetFilePath(assemblyName);
        if (!File.Exists(path)) return null;
        try
        {
            var data = JsonUtility.FromJson<AssemblySaveData>(File.ReadAllText(path));
            if (string.IsNullOrEmpty(data.thumbnailBase64)) return null;
            byte[] bytes = Convert.FromBase64String(data.thumbnailBase64);
            var tex = new Texture2D(2, 2);
            tex.LoadImage(bytes);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f);
        }
        catch { return null; }
    }
    public void UpdateAssemblyStats(string assemblyName, float completionTime)
    {
        string path = GetFilePath(assemblyName);
        if (!File.Exists(path)) return;
        try
        {
            var data = JsonUtility.FromJson<AssemblySaveData>(File.ReadAllText(path));
            data.lastAssemblyTime = completionTime;
            if (data.bestAssemblyTime <= 0f || completionTime < data.bestAssemblyTime)
                data.bestAssemblyTime = completionTime;
            File.WriteAllText(path, JsonUtility.ToJson(data, prettyPrint: true));
        }
        catch (Exception e) { Debug.LogError($"[AssemblySaveSystem] UpdateStats failed: {e.Message}"); }
    }
    private IEnumerator SaveCoroutine(string assemblyName, Action<bool> onComplete)
    {
        yield return new WaitForEndOfFrame();

        string thumbnail = CaptureThumbnailBase64();
        var data = BuildSaveData(assemblyName, thumbnail);

        var missingRelations = new System.Text.StringBuilder();
        foreach (var p in data.parts)
            if (!p.hasAtLeastOneRelation)
                missingRelations.AppendLine($"  • {p.prefabName} (order {p.orderIndex})");

        if (missingRelations.Length > 0)
        {
            ErrorPlate.Instance?.Show(
                $"Assembly saved but NOT buildable.\nParts with no snap relations:\n{missingRelations}",
                new Color(1f, 0.6f, 0.1f));
        }

        string json = JsonUtility.ToJson(data, prettyPrint: true);
        string path = GetFilePath(assemblyName);

        bool ok = false;
        try
        {
            File.WriteAllText(path, json);
            Debug.Log($"[AssemblySaveSystem] Saved '{assemblyName}' → {path}");
            ok = true;
        }
        catch (Exception e) { Debug.LogError($"[AssemblySaveSystem] Save failed: {e.Message}"); }

        onComplete?.Invoke(ok);
    }


    private AssemblySaveData BuildSaveData(string assemblyName, string thumbnailBase64)
    {
        var data = new AssemblySaveData
        {
            assemblyName = assemblyName,
            createdAt = DateTime.UtcNow.ToString("o"),
            thumbnailBase64 = thumbnailBase64,
        };

        var parts = PartRegistry.Instance.GetOrderedParts();
        bool allBuildable = true;
        foreach (var part in parts)
        {
            var vrPart = part as VRPartBehaviour;
            if (vrPart == null) continue;
            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            snapSetup?.SaveGizmoPoses();
            var partData = new PartSaveData
            {
                prefabName = GetPrefabName(vrPart),
                orderIndex = part.OrderIndex,
            };

            bool hasRelation = false;
            if (snapSetup != null)
            {
                foreach (var sp in snapSetup.GetSnapPoints())
                {
                    var spData = new SnapPointSaveData
                    {
                        label = sp.label,
                        localPosition = new SerializableVector3(
                            vrPart.transform.InverseTransformPoint(sp.snapTransform.position)),
                        localRotation = new SerializableQuaternion(
                            Quaternion.Inverse(vrPart.transform.rotation) * sp.snapTransform.rotation),
                    };

                    if (sp.relatedPoint != null)
                    {
                        hasRelation = true;
                        // Find partner part index
                        for (int pi = 0; pi < parts.Count; pi++)
                        {
                            var otherVR = parts[pi] as VRPartBehaviour;
                            var otherSetup = otherVR?.GetComponent<SnapPointSetup>();
                            if (otherSetup == null) continue;
                            bool found = false;
                            foreach (var osp in otherSetup.GetSnapPoints())
                            {
                                if (osp != sp.relatedPoint) continue;
                                spData.relatedPartListIndex = pi;
                                spData.relatedSnapLabel = osp.label;
                                found = true;
                                break;
                            }
                            if (found) break;
                        }
                    }
                    partData.snapPoints.Add(spData);
                }
            }

            partData.hasAtLeastOneRelation = hasRelation;
            if (!hasRelation) allBuildable = false;

            data.parts.Add(partData);
        }

        data.isAssemblyBuildable = allBuildable;
        return data;
}

    // ─────────────────────────────────────────────────────────────────────────
    // Load — apply saved data to scene
    // ─────────────────────────────────────────────────────────────────────────

    private void SpawnAllPartsInArc(AssemblySaveData data)
    {
        Transform parent = GetPartsParent();
        var registry = PrefabRegistry.Instance;
        var spawnedParts = new List<VRPartBehaviour>(data.parts.Count);

        // ── Phase 1: Spawn ──────────────────────────────────────────
        var positions = ComputeArcPositions(data.parts.Count);

        for (int i = 0; i < data.parts.Count; i++)
        {
            var partData = data.parts[i];
            var prefab = registry?.GetPrefabByName(partData.prefabName);
            if (prefab == null)
            {
                Debug.LogError($"[AssemblySaveSystem] Prefab '{partData.prefabName}' not found — skipping.");
                spawnedParts.Add(null);
                continue;
            }

            var go = Instantiate(prefab, positions[i], Quaternion.identity, parent);
            var vrPart = go.GetComponent<VRPartBehaviour>();
            if (vrPart == null)
            {
                Debug.LogError($"[AssemblySaveSystem] No VRPartBehaviour on '{partData.prefabName}'.");
                Destroy(go);
                spawnedParts.Add(null);
                continue;
            }

            SetPrefabName(vrPart, partData.prefabName);
            spawnedParts.Add(vrPart);
        }

        // ── Phase 2: order indices ──────────────────────────────────────
        for (int i = 0; i < data.parts.Count; i++)
            if (spawnedParts[i] != null)
                spawnedParts[i].OrderIndex = data.parts[i].orderIndex;


        // ── Phase 3: Restore snap-point poses and relations ───────────────────
        for (int i = 0; i < data.parts.Count; i++)
        {
            var vrPart = spawnedParts[i];
            var partData = data.parts[i];
            if (vrPart == null) continue;

            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            if (snapSetup == null) continue;

            RestoreSnapPoses(vrPart, snapSetup, partData);
        }
        // ── Phase 4: relations (both sides must exist first) ──────────────────
        for (int i = 0; i < data.parts.Count; i++)
        {
            var vrPart = spawnedParts[i];
            var partData = data.parts[i];
            if (vrPart == null) continue;

            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            if (snapSetup == null) continue;

            RestoreSnapRelations(snapSetup, partData, spawnedParts);
        }
    }
    private List<Vector3> ComputeArcPositions(int count)
    {
        var positions = new List<Vector3>(count);
        if (count == 0) return positions;

        Camera cam = Camera.main;
        Vector3 origin = cam != null ? cam.transform.position : Vector3.zero;
        Vector3 fwd = cam != null ? cam.transform.forward : Vector3.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        fwd.Normalize();

        Vector3 centre = origin + fwd * spawnForwardDistance;
        centre.y = origin.y + spawnHeightOffset;

        if (count == 1)
        {
            positions.Add(centre);
            return positions;
        }

        float halfAngle = spawnArcAngle * 0.5f;

        for (int i = 0; i < count; i++)
        {
            // Angle goes from -halfAngle to +halfAngle
            float t = (float)i / (count - 1);           // 0 … 1
            float angle = Mathf.Lerp(-halfAngle, halfAngle, t);

            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * fwd;
            positions.Add(centre + dir * spawnArcRadius);
        }

        return positions;
    }

    private static void RestoreSnapPoses(
        VRPartBehaviour vrPart, SnapPointSetup snapSetup, PartSaveData partData)
    {
        var existing = snapSetup.GetSnapPoints();

        for (int j = 0; j < partData.snapPoints.Count; j++)
        {
            var spData = partData.snapPoints[j];

            if (j < existing.Count)
            {
                existing[j].snapTransform.position =
                    vrPart.transform.TransformPoint(spData.localPosition.ToVector3());
                existing[j].snapTransform.rotation =
                    vrPart.transform.rotation * spData.localRotation.ToQuaternion();
            }
            else
            {
                snapSetup.AddSnapPoint();
                var pts = snapSetup.GetSnapPoints();
                var sp = pts[pts.Count - 1];
                sp.snapTransform.position =
                    vrPart.transform.TransformPoint(spData.localPosition.ToVector3());
                sp.snapTransform.rotation =
                    vrPart.transform.rotation * spData.localRotation.ToQuaternion();
            }
        }
    }
    private static void RestoreSnapRelations(
        SnapPointSetup snapSetup, PartSaveData partData,
        List<VRPartBehaviour> spawnedParts)

    {
        var points = snapSetup.GetSnapPoints();

        for (int j = 0; j < partData.snapPoints.Count && j < points.Count; j++)
        {
            var spData = partData.snapPoints[j];
            if (string.IsNullOrEmpty(spData.relatedSnapLabel)) continue;

            int pIdx = spData.relatedPartListIndex;
            if (pIdx < 0 || pIdx >= spawnedParts.Count || spawnedParts[pIdx] == null) continue;

            var partnerSetup = spawnedParts[pIdx].GetComponent<SnapPointSetup>();
            if (partnerSetup == null) continue;

            SnapPointData target = null;
            foreach (var osp in partnerSetup.GetSnapPoints())
                if (osp.label == spData.relatedSnapLabel) { target = osp; break; }

            if (target != null)
                snapSetup.SetRelation(j, target);
        }
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Clear scene
    // ─────────────────────────────────────────────────────────────────────────

    private void ClearScene()
    {
        var parts = new List<IPartBehaviour>(PartRegistry.Instance.GetOrderedParts());

        foreach (var part in parts)
        {
            var vrPart = part as VRPartBehaviour;
            if (vrPart == null) continue;

            if (vrPart.CurrentMode == VRPartBehaviour.PartMode.Frozen) vrPart.ExitFreeze();
            if (vrPart.CurrentMode == VRPartBehaviour.PartMode.Parameters) vrPart.ExitParameters();

            var setup = vrPart.GetComponent<SnapPointSetup>();
            if (setup == null) return;

            var snapPoints = setup.GetSnapPoints();
            if (snapPoints == null) return;

            foreach (var sp in snapPoints)
            {
                if (sp.relatedPoint != null)
                {
                    sp.relatedPoint.relatedPoint = null;
                    sp.relatedPoint = null;
                }
            }

            ModeManager.Instance?.ForceRelease(vrPart);
            PartLabelManager.Instance?.RemoveLabelForPart(vrPart);
            Destroy(vrPart.gameObject);
        }

        Debug.Log("[AssemblySaveSystem] Scene cleared.");
    }

    private string CaptureThumbnailBase64()
    {
        Camera cam = thumbnailCamera != null ? thumbnailCamera : Camera.main;
        if (cam == null) return string.Empty;

        var rt = new RenderTexture(thumbnailWidth, thumbnailHeight, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(thumbnailWidth, thumbnailHeight, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, thumbnailWidth, thumbnailHeight), 0, 0);
        tex.Apply();

        cam.targetTexture = prev;
        RenderTexture.active = null;
        Destroy(rt);

        byte[] bytes = tex.EncodeToPNG();
        Destroy(tex);
        return Convert.ToBase64String(bytes);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────────

    private Transform GetPartsParent()
    {
        var go = GameObject.FindWithTag(partsParentTag);
        return go != null ? go.transform : null;
    }

    private string GetFilePath(string name) =>
        Path.Combine(SaveDirectory, SanitizeFileName(name) + ".json");

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name;
    }

    private static string GetPrefabName(VRPartBehaviour vrPart)
    {
        var t = vrPart.GetComponent<PartPrefabTracker>();
        if (t != null && !string.IsNullOrEmpty(t.PrefabName)) return t.PrefabName;
        Debug.LogWarning($"[AssemblySaveSystem] No PartPrefabTracker on '{vrPart.name}'.");
        return vrPart.name;
    }
    private static void SetPrefabName(VRPartBehaviour vrPart, string name)
    {
        var t = vrPart.GetComponent<PartPrefabTracker>() ?? vrPart.gameObject.AddComponent<PartPrefabTracker>();
        t.PrefabName = name;
    }
}