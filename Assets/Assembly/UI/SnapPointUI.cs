using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shown when the player holds a gizmo for HoldDuration seconds (inside Freeze mode).
/// Displays all gizmos from OTHER parts so the player can assign a relation.
/// Index 0 = "-" (no relation). Closing commits the selection.
/// </summary>
public class SnapPointUI : MonoBehaviour
{
    public SelectionWidget widget;

    private SnapPointSetup _setup;
    private ControllerUI _controllerUI;
    private List<SnapPointData> _dataList;

    public void Open(SnapPointSetup setup, ControllerUI controllerUI)
    {
        _setup = setup;
        _controllerUI = controllerUI;

        var labels = setup.GetRelationLabels(out _dataList);
        widget.gameObject.SetActive(true);
        widget.OnConfirm -= OnConfirmed;
        widget.OnConfirm += OnConfirmed;

        int currentRelation = setup.GetCurrentRelationIndex(_dataList);
        widget.Populate(labels, currentRelation);

        controllerUI.Show(gameObject);
        Debug.Log($"[SnapPointUI] Opened relation picker. options={labels.Count}, current={currentRelation}.");
    }

    public void Close()
    {
        // Commit whatever the widget is currently on.
        int committed = widget.CurrentIndex;
        OnConfirmed(committed);

        widget.OnConfirm -= OnConfirmed;
        _controllerUI?.Hide(gameObject);
        _setup?.ExitSnapEditMode(_setup.ActiveIndex);
        _setup = null;
        _controllerUI = null;
        _dataList = null;
        Debug.Log($"[SnapPointUI] Closed, committed relation index={committed}.");
    }

    public void Tick(Vector2 joystick, bool confirmPressed)
    {
        widget.HandleJoystick(joystick);
        if (confirmPressed) widget.HandleConfirm();
    }

    public void Repopulate(SnapPointSetup setup)
    {
        _setup = setup;
        var labels = setup.GetRelationLabels(out _dataList);
        widget.gameObject.SetActive(true);
        widget.Populate(labels, setup.GetCurrentRelationIndex(_dataList));
    }

    private void OnConfirmed(int index)
    {
        if (_setup == null || _dataList == null) return;
        // index 0 = "-" (null relation), anything else is a real SnapPointData.
        _setup.SetRelation(_setup.ActiveIndex, index == 0 ? null : _dataList[index]);
        Debug.Log($"[SnapPointUI] Relation confirmed: index={index}.");
    }
}