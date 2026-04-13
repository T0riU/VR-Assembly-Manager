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
    // Local-space pose relative to the part's Transform.
    public SerializableVector3 localPosition;
    public SerializableQuaternion localRotation;
    // Relation — null / empty string means no relation.
    // Format: "partPrefabName|snapLabel"
    // Resolved at load time via the part list.
    public string relatedPartPrefabName;   // prefab name of the PARTNER part
    public int relatedPartListIndex;    // index inside the saved part list
    public string relatedSnapLabel;        // label of the partner snap point
}

[Serializable]
public class PartSaveData
{
    public string prefabName;   // matches PrefabItem.prefabName in PrefabRegistry
    public int orderIndex;
    public List<SnapPointSaveData> snapPoints = new();
}

[Serializable]
public class AssemblySaveData
{
    public string assemblyName;
    public string createdAt;          // ISO-8601 timestamp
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