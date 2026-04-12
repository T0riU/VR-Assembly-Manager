using UnityEngine;

/// <summary>
/// Attach to the controller GameObject (Left or Right hand).
/// Keeps a world-space canvas floating above the controller.
/// Other systems call Show() / Hide() to display panels.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class ControllerUI : MonoBehaviour
{
    [Header("Layout")]
    public Vector3 offsetFromController = new Vector3(0f, 0.12f, 0f);

    [HideInInspector] public Canvas canvas;

    private void Awake()
    {
        canvas = GetComponent<Canvas>();
    }

    /// <summary>Re-parents panel into this canvas and makes it visible.</summary>
    public void Show(GameObject panel)
    {
        if (!panel) return;
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.GetComponent<RectTransform>();
        if (rt)
        {
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }
        panel.SetActive(true);
    }

    public void Hide(GameObject panel)
    {
        if (panel) panel.SetActive(false);
    }
}