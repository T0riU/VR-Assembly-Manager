using UnityEngine;

/// <summary>Runtime data for one snap point.</summary>
[System.Serializable]
public class SnapPointData
{
    public Transform snapTransform;
    public string label;

    /// <summary>The gizmo from another part this snap point is paired with. Null = unrelated.</summary>
    public SnapPointData relatedPoint;
    public SnapPointData(Transform t, string lbl)
    {
        snapTransform = t;
        label = lbl;
        relatedPoint = null;
    }
    public SnapPointSetup Owner;
}