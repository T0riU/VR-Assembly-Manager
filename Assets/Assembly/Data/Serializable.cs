using System;
using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────────────────────
// Serializable data containers
// These are pure data classes — no Unity lifecycle, no MonoBehaviour.
// ─────────────────────────────────────────────────────────────────────────────

[Serializable]
public class SnapPointSaveData
{
    public string label;
    public SerializableVector3 localPosition;
    public SerializableQuaternion localRotation;
    // Empty relatedSnapLabel means no relation
    public int relatedPartListIndex;
    public string relatedSnapLabel;
}

[Serializable]
public class PartSaveData
{
    public string prefabName;
    public int orderIndex;
    public bool hasAtLeastOneRelation;
    public List<SnapPointSaveData> snapPoints = new();
}

[Serializable]
public class AssemblySaveData
{
    public string assemblyName;
    public string createdAt;                    // ISO-8601 UTC

    /// <summary>False when any part has zero relations. Set during save.</summary>
    public bool isAssemblyBuildable = true;

    /// <summary>Best completion time in seconds. 0 = never assembled.</summary>
    public float bestAssemblyTime;

    /// <summary>Most-recent completion time in seconds. 0 = never assembled.</summary>
    public float lastAssemblyTime;

    /// <summary>PNG thumbnail, Base64-encoded. Captured at save time.</summary>
    public string thumbnailBase64;

    public List<PartSaveData> parts = new();
}

// ── Tiny serialization helpers ────────────────────────────────────────────────
[Serializable]
public struct SerializableVector3
{
    public float x, y, z;
    public SerializableVector3(Vector3 v) { x = v.x; y = v.y; z = v.z; }
    public Vector3 ToVector3() => new(x, y, z);
}

[Serializable]
public struct SerializableQuaternion
{
    public float x, y, z, w;
    public SerializableQuaternion(Quaternion q) { x = q.x; y = q.y; z = q.z; w = q.w; }
    public Quaternion ToQuaternion() => new(x, y, z, w);
}