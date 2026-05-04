using UnityEngine;
[System.Serializable]
public class SnapPointData
{
    public Transform snapTransform;
    public string label;
    public SnapPointData relatedPoint;
    public SnapPointData(Transform t, string lbl)
    {
        snapTransform = t;
        label = lbl;
        relatedPoint = null;
    }
    public SnapPointSetup Owner;
}