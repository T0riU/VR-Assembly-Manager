using UnityEngine;
using TMPro;

/// <summary>
/// Attach to a child GameObject of each VRPart.
/// Shows a world-space floating label above the part displaying its assembly order.
/// Visible only while the part is in Parameters mode.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class PartOrderLabel : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The TextMeshProUGUI child that displays the order number.")]
    public TextMeshProUGUI orderText;

    [Header("Layout")]
    [Tooltip("Height above the part's pivot in world units.")]
    public float heightOffset = 0.3f;

    private Canvas _canvas;
    private Transform _partRoot;
    private Camera _camera;

    private void Awake()
    {
        _canvas = GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _partRoot = transform.parent;

        // Detach from part hierarchy so position is set in world space manually.
        // This prevents the label from inheriting the part's rotation/scale.
        transform.SetParent(null, worldPositionStays: true);

        gameObject.SetActive(false);
    }

    private void Start()
    {
        _camera = Camera.main;
    }

    private void LateUpdate()
    {
        if (_partRoot == null) return;

        // Float above the part's world position.
        transform.position = _partRoot.position + Vector3.up * heightOffset;

        // Always face the player camera (billboard).
        if (_camera != null)
            transform.rotation = Quaternion.LookRotation(
                transform.position - _camera.transform.position);
    }

    /// <summary>Show the label with the given 1-based order step.</summary>
    public void Show(int orderIndex)
    {
        if (orderText != null)
            orderText.text = $"Step {orderIndex + 1}";
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        // Clean up the detached GameObject if the part is destroyed.
        if (gameObject != null)
            Destroy(gameObject);
    }
}