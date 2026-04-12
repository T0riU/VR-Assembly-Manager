using System.Collections.Generic;
using UnityEngine;

// Shown in Parameters mode. Lets the player pick this part's assembly order index.
// Reuses SelectionWidget for navigation.

public class OrderUI : MonoBehaviour
{
    public SelectionWidget widget;

    private VRPartBehaviour _targetPart;
    private ControllerUI _cachedUI;
    private System.Action _onOrderChanged;
    public void Open(VRPartBehaviour part, ControllerUI controllerUI, System.Action onOrderChanged = null)
    {
        _targetPart = part;
        _cachedUI = controllerUI;
        _onOrderChanged = onOrderChanged;
        var parts = PartRegistry.Instance.GetOrderedParts();
        var labels = new List<string>(parts.Count);
        for (int i = 0; i < parts.Count; i++) labels.Add($"Step {i}");
        widget.Populate(labels, part.OrderIndex);
        widget.OnConfirm += OnConfirmed;
        controllerUI.Show(gameObject);
        Debug.Log($"[OrderUI] Opened for '{part.name}', currentIndex={part.OrderIndex}.");
    }
    public void Close()
    {
        // Persist whatever is currently highlighted before closing.
        // This means if the player scrolled to Step 3 but never pressed confirm,
        // closing still applies that selection.
        if (_targetPart != null)
            OnConfirmed(widget.CurrentIndex);

        widget.OnConfirm -= OnConfirmed;
        _cachedUI?.Hide(gameObject);
        _targetPart = null;
        _cachedUI = null;
        Debug.Log("[OrderUI] Closed.");
    }

    // Called every frame by AssemblyController while open
    public void Tick(Vector2 joystick, bool confirmPressed)
    {
        widget.HandleJoystick(joystick);
        if (confirmPressed) widget.HandleConfirm();
    }
    private void OnConfirmed(int newIndex)
    {
        if (_targetPart == null) return;
        int oldIndex = _targetPart.OrderIndex;
        if (oldIndex == newIndex)
        {
            Debug.Log($"[OrderUI] Same index {newIndex} — no change.");
            return;
        }

        // Swap with whoever currently holds newIndex.
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            if ((p as MonoBehaviour) == _targetPart) continue;
            if (p.OrderIndex != newIndex) continue;
            p.OrderIndex = oldIndex;
            // Refresh the swapped part's floating label if it happens to be visible.
            (p as MonoBehaviour)?.GetComponentInChildren<PartOrderLabel>(true)?.Show(oldIndex);
            Debug.Log($"[OrderUI] Swapped '{(p as MonoBehaviour)?.name}' → index {oldIndex}.");
            break;
        }

        _targetPart.OrderIndex = newIndex;
        PartLabelManager.Instance?.RefreshText();
        // Refresh the active part's own floating label immediately.
        _targetPart.GetComponentInChildren<PartOrderLabel>(true)?.Show(newIndex);

        _onOrderChanged?.Invoke();
        Debug.Log($"[OrderUI] '{_targetPart.name}' order: {oldIndex} → {newIndex}.");
    }
}