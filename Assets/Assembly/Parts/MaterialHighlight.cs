using System.Collections;
using UnityEngine;

/// <summary>
/// Implements IHighlightable via material colour manipulation.
/// To swap to a shader-outline highlight: write OutlineHighlight : MonoBehaviour, IHighlightable
/// and replace this component on the prefab — no other code needs to change.
/// </summary>
public class MaterialHighlight : MonoBehaviour, IHighlightable
{
    private AssemblySettings _settings;
    private Renderer[] _renderers;
    private Color _originalColor;
    private bool _pulsing;
    private Coroutine _errorRoutine;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _originalColor = _renderers.Length > 0 ? _renderers[0].material.color : Color.white;
    }

    private void Start()
    {
        var part = GetComponent<VRPartBehaviour>();
        if (part == null)
        {
            Debug.LogError($"[MaterialHighlight] No VRPartBehaviour on '{gameObject.name}'.");
            return;
        }

        if (part.settings == null)
        {
            Debug.LogError($"[MaterialHighlight] VRPartBehaviour.settings is null on '{gameObject.name}' — assign AssemblySettings in Inspector.");
            return;
        }

        _settings = part.settings;
    }

    private void Update()
    {
        if (!_pulsing || _settings == null) return;

        float t = (Mathf.Sin(Time.time * _settings.pulseSpeed) + 1f) * 0.5f;
        ApplyColor(Color.Lerp(_originalColor, _settings.highlightColor, t));
    }

    // ─────────────────────────────────────────────────────────────────────────
    // IHighlightable
    // ─────────────────────────────────────────────────────────────────────────

    public void SetHighlight(bool on)
    {
        _pulsing = on;
        if (!on) ApplyColor(_originalColor);
    }

    public void FlashError()
    {
        if (_errorRoutine != null) StopCoroutine(_errorRoutine);
        _errorRoutine = StartCoroutine(ErrorFlashRoutine());
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Private helpers
    // ─────────────────────────────────────────────────────────────────────────

    private IEnumerator ErrorFlashRoutine()
    {
        for (int i = 0; i < 3; i++)
        {
            ApplyColor(_settings.errorColor);
            yield return new WaitForSeconds(0.1f);
            ApplyColor(_originalColor);
            yield return new WaitForSeconds(0.1f);
        }
        _errorRoutine = null;
    }

    private void ApplyColor(Color c)
    {
        foreach (var r in _renderers)
            r.material.color = c;
    }
}