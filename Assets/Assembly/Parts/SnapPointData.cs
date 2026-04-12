using UnityEngine;

/// <summary>Runtime data for one snap point.</summary>
[System.Serializable]
public class SnapPointData
{
    public Transform snapTransform;
    public string label;

    public SnapPointData(Transform t, string lbl)
    {
        snapTransform = t;
        label = lbl;
    }
}