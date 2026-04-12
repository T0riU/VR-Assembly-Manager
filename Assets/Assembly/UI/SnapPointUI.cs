using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shown in SnapEdit sub-mode (inside Freeze).
/// Player scrolls to select a snap point; on close the selection is committed
/// and that gizmo becomes the active (movable) one back in Freeze mode.
/// </summary>
public class SnapPointUI : MonoBehaviour
{
    public SelectionWidget widget;

    private SnapPointSetup _setup;
    private ControllerUI _controllerUI;

    public void Open(SnapPointSetup setup, ControllerUI controllerUI)
    {
        _setup = setup;
        _controllerUI = controllerUI;
        var labels = setup.GetSnapPointLabels();

        // Always show widget so the player sees the current snap point
        widget.gameObject.SetActive(true);
        widget.OnConfirm -= OnConfirmed;   // Prevent duplicate subscriptions
        widget.OnConfirm += OnConfirmed;
        widget.Populate(labels, setup.ActiveIndex);

        controllerUI.Show(gameObject);
        Debug.Log($"[SnapPointUI] Opened. points={setup.SnapPointCount}, activeIndex={setup.ActiveIndex}.");
    }


    /// <summary>
    /// Closes the UI and commits whatever index is currently selected in the widget.
    /// SnapPointSetup.ExitSnapEditMode receives the index so it activates
    /// the correct gizmo for grabbing in Freeze mode.
    /// </summary>
    public void Close()
    {
        int committed = widget.CurrentIndex;
        widget.OnConfirm -= OnConfirmed;
        _controllerUI?.Hide(gameObject);

        // Pass the committed index into ExitSnapEditMode so the right gizmo becomes active.
        _setup?.ExitSnapEditMode(committed);

        _setup = null;
        _controllerUI = null;
        Debug.Log($"[SnapPointUI] Closed, committed index={committed}.");
    }
    /// <summary>Called every frame by VRPartBehaviour.Update while open.</summary>
    public void Tick(Vector2 joystick, bool confirmPressed)
    {
        widget.HandleJoystick(joystick);

        // Sync scroll position to setup on every tick so delete/add always
        // operate on whichever entry the player is currently looking at.
        if (_setup != null)
            _setup.SetActiveIndex(widget.CurrentIndex);

        if (confirmPressed) widget.HandleConfirm();
    }
    public void Repopulate(SnapPointSetup setup)
    {
        _setup = setup;
        widget.gameObject.SetActive(true);
        widget.Populate(setup.GetSnapPointLabels(), setup.ActiveIndex);
    }
    private void OnConfirmed(int index)
    {
        if (_setup == null) return;
        _setup.SetActiveIndex(index);
        Debug.Log($"[SnapPointUI] Confirmed index={index}.");
    }
}