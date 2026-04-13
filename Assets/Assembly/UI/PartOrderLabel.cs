using UnityEngine;
using TMPro;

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

    // Whether this instance is managed by PartLabelManager.
    // If true, PartLabelManager owns position/rotation updates — we do nothing in LateUpdate.
    // If false (standalone, placed directly on a part child), we handle our own positioning.
    private bool _isManagedExternally;

    private void Awake()
    {
        _canvas = GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        var t = transform.parent;
        while (t != null)
        {
            if (t.GetComponent<PartLabelManager>() != null)
            {
                _isManagedExternally = true;
                break;
            }
            t = t.parent;
        }

        if (!_isManagedExternally)
        {
            _partRoot = transform.parent;
        }
    }

    private void Start()
    {
        _camera = Camera.main;
    }

    private void LateUpdate()
    {
        if (_isManagedExternally) return;

        // Standalone mode: update position ourselves.
        if (_partRoot == null)
        {
            Debug.LogWarning($"[PartOrderLabel] LateUpdate '{gameObject.name}' — _partRoot is NULL, cannot position.");
            return;
        }

        transform.position = _partRoot.position + Vector3.up * heightOffset;

        if (_camera == null) _camera = Camera.main;
        if (_camera != null)
        {
            Vector3 lookDir = transform.position - _camera.transform.position;
            if (lookDir.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }
    public void Show(int orderIndex)
    {
        if (orderText != null)
            orderText.text = $"O{orderIndex}";

        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}