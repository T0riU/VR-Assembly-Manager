using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class AssemblySocket : MonoBehaviour
{
    public string acceptedAttachId;
    public AssemblyPart ownerPart;

    private Renderer[] _renderers;
    private Collider _collider;
    private bool _used = false;

    private HashSet<AssemblyPart> _partsInRange = new HashSet<AssemblyPart>();

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _collider = GetComponent<Collider>();
        if (_collider != null) _collider.isTrigger = true;
    }
    public void TriggerAttach()
    {
        AssemblyPart closest = null;
        float minDist = float.MaxValue;

        foreach (var part in _partsInRange)
        {
            if (!IsCompatible(part)) continue;
            float d = Vector3.Distance(part.transform.position, transform.position);
            if (d < minDist) { minDist = d; closest = part; }
        }

        if (closest == null) return;

        var ap = closest.GetAttachPoint(acceptedAttachId);
        if (ap == null) return;

        foreach (var p in new List<AssemblyPart>(_partsInRange))
        {
            var g = p.GetComponent<XRGrabInteractable>();
            if (g != null) g.selectExited.RemoveListener(OnPartReleased);
        }
        _partsInRange.Clear();
        AssemblyManager.Instance?.OnPartAttached(closest, acceptedAttachId, this, ap);
    }

    private void OnPartReleased(SelectExitEventArgs args)
    {
        Debug.Log($"[Socket:{acceptedAttachId}] OnPartReleased. Деталей в зоне: {_partsInRange.Count}");
        AssemblyPart closest = null;
        float minDist = float.MaxValue;

        foreach (var part in _partsInRange)
        {
            if (!IsCompatible(part)) continue;
            float d = Vector3.Distance(part.transform.position, transform.position);
            if (d < minDist) { minDist = d; closest = part; }
        }

        if (closest == null) return;

        var ap = closest.GetAttachPoint(acceptedAttachId);
        if (ap == null) return;

        foreach (var p in new List<AssemblyPart>(_partsInRange))
        {
            var g = p.GetComponent<XRGrabInteractable>();
            if (g != null) g.selectExited.RemoveListener(OnPartReleased);
        }
        _partsInRange.Clear();

        AssemblyManager.Instance?.OnPartAttached(closest, acceptedAttachId, this, ap);
        Debug.Log($"[Socket:{acceptedAttachId}] Closest: {(closest?.name ?? "NULL")}, AP: {(ap != null ? "OK" : "NULL")}");
    }
    private void OnTriggerEnter(Collider other)
    {
        if (_used) return;

        var part = other.GetComponentInParent<AssemblyPart>();
        if (!IsCompatible(part)) return;

        var ap = part.GetAttachPoint(acceptedAttachId);
        if (ap == null) return;

        _used = true;

        Debug.Log($"[Socket:{acceptedAttachId}] Деталь вошла: {part.name} → присоединяем");

        ForceReleaseFromHand(part);

        AssemblyManager.Instance?.OnPartAttached(part, acceptedAttachId, this, ap);
    }
    private void OnTriggerExit(Collider other)
    {
        var part = other.GetComponentInParent<AssemblyPart>();
        if (part == null) return;
        _partsInRange.Remove(part);
        Debug.Log($"[Socket:{acceptedAttachId}] Вышла из зоны: {part.name}");

        var grab = part.GetComponent<XRGrabInteractable>();
        if (grab != null)
            grab.selectExited.RemoveListener(OnPartReleased);
    }
    private bool IsCompatible(AssemblyPart part)
    {
        if (part == null) return false;
        if (part == ownerPart) return false;
        if (part.State == AssemblyPart.PartState.Attached) return false;
        return part.GetAttachPoint(acceptedAttachId) != null;
    }
    private void ForceReleaseFromHand(AssemblyPart part)
    {
        var grab = part.GetComponent<XRGrabInteractable>();
        if (grab == null || !grab.isSelected) return;

        var interactors = new List<IXRSelectInteractor>(grab.interactorsSelecting);
        foreach (var i in interactors)
            grab.interactionManager.SelectExit(i, grab);

        Debug.Log($"[Socket] Деталь {part.name} принудительно отпущена из рук");
    }

    public void SetVisible(bool visible)
    {
        foreach (var r in _renderers)
            if (r != null) r.enabled = visible;
        if (_collider != null) _collider.enabled = visible;
    }

    public void SetColor(Color color)
    {
        foreach (var r in _renderers)
            if (r != null) r.material.color = color;
    }
}