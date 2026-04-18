using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Universal left/right selector widget used by OrderUI and SnapPointUI.
/// Joystick X-axis navigates. Joystick click (or confirm call) confirms selection.
/// Arrow objects are shown/hidden based on whether navigation is possible.
/// </summary>
public class SelectionWidget : MonoBehaviour
{
    [Header("UI refs — wire in prefab")]
    public TextMeshProUGUI label;
    public GameObject arrowLeft;
    public GameObject arrowRight;

    /// <summary>Fires with the confirmed index when the player commits a selection.</summary>
    public event Action<int> OnConfirm;

    public int CurrentIndex => _currentIndex;

    private List<string> _items = new();
    private int _currentIndex;
    private float _joystickCooldown;

    private const float COOLDOWN = 0.3f;

    // ─────────────────────────────────────────────────────────────────────────

    private void Update() => _joystickCooldown -= Time.deltaTime;

    /// <summary>Populate the widget and jump to startIndex.</summary>
    public void Populate(List<string> items, int startIndex = 0)
    {
        _items = items ?? new List<string>();
        _currentIndex = _items.Count > 0 ? Mathf.Clamp(startIndex, 0, _items.Count - 1) : 0;
        Refresh();
    }

    /// <summary>Called every frame by the owning UI while active.</summary>
    public void HandleJoystick(Vector2 axis)
    {
        if (_joystickCooldown > 0f || _items.Count == 0) return;

        if (axis.x > 0.5f) { Navigate(+1); _joystickCooldown = COOLDOWN; }
        else if (axis.x < -0.5f) { Navigate(-1); _joystickCooldown = COOLDOWN; }
    }

    public void HandleConfirm() => OnConfirm?.Invoke(_currentIndex);

    // ─────────────────────────────────────────────────────────────────────────

    private void Navigate(int dir)
    {
        _currentIndex = Mathf.Clamp(_currentIndex + dir, 0, _items.Count - 1);
        Refresh();
    }

    private void Refresh()
    {
        if (_items.Count == 0) { label.text = "—"; arrowLeft.SetActive(false); arrowRight.SetActive(false); return; }
        label.text = _items[_currentIndex];
        arrowLeft.SetActive(_currentIndex > 0);
        arrowRight.SetActive(_currentIndex < _items.Count - 1);
    }
}