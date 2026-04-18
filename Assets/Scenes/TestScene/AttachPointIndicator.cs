using UnityEngine;

/// <summary>
/// Визуальный индикатор точки крепления.
/// Пульсирует и вращается, чтобы игрок легко находил нужное место.
/// Размещается как prefab — инстанцируется AssemblyManager.
/// </summary>
public class AttachPointIndicator : MonoBehaviour
{
    [Header("Анимация")]
    public float pulseSpeed = 2f;
    public float pulseAmplitude = 0.15f;
    public float rotationSpeed = 90f;

    [Header("Цвет")]
    public Renderer indicatorRenderer;
    [Tooltip("Базовый цвет — перезаписывается из AssemblyManager по тегу")]
    public Color baseColor = Color.yellow;

    private Vector3 _baseScale;

    private void Awake()
    {
        _baseScale = transform.localScale;
    }
    private void Start()
    {
        ApplyColor();
    }
    private void Update()
    {
        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmplitude;
        transform.localScale = _baseScale * pulse;
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
    }
    public void SetColor(Color color)
    {
        baseColor = color;
        if (indicatorRenderer != null)
            indicatorRenderer.material.color = color;
    }
    private void ApplyColor()
    {
        AssemblyPart parentPart = GetComponentInParent<AssemblyPart>();
        if (parentPart != null && AssemblyManager.Instance != null)
        {
            Color c = AssemblyManager.Instance.GetColorForTag(parentPart.gameObject.tag);
            SetColor(c);
        }
        else if (indicatorRenderer != null)
        {
            indicatorRenderer.material.color = baseColor;
        }
    }
}