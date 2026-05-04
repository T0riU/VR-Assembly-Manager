using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class AssemblyPart : MonoBehaviour
{
    [Header("Attach Points")]
    public List<AttachPointData> attachPoints = new List<AttachPointData>();

    public enum PartState { Free, Held, Attached }
    public PartState State { get; private set; } = PartState.Free;
    public bool IsBeingHeld => State == PartState.Held;

    private Rigidbody _rb;
    private XRGrabInteractable _grabInteractable;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _grabInteractable = GetComponent<XRGrabInteractable>();
        _grabInteractable.selectEntered.AddListener(OnGrabbed);
        _grabInteractable.selectExited.AddListener(OnReleased);
    }

    private void OnDestroy()
    {
        if (_grabInteractable != null)
        {
            _grabInteractable.selectEntered.RemoveListener(OnGrabbed);
            _grabInteractable.selectExited.RemoveListener(OnReleased);
        }
    }
    private void OnGrabbed(SelectEnterEventArgs args)
    {
        if (State == PartState.Free)
            State = PartState.Held;
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        if (State == PartState.Held)
            State = PartState.Free;
    }
    public void SuspendInPlace()
    {
        ReleaseFromHand();

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;
        _rb.useGravity = false;

        State = PartState.Attached;
        _grabInteractable.enabled = false;
        SetAllAttachPointVisualsVisible(false);
        SetCollidersAsTrigger(true);

        var outline = GetComponent<Outline>();
        if (outline != null) outline.enabled = true;
    }

    public void AttachToSocket(Transform socketTransform, AttachPointData myAp)
    {
        ReleaseFromHand();

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;
        _rb.useGravity = false;

        State = PartState.Attached;
        _grabInteractable.enabled = false;

        if (myAp?.point != null)
        {
            Quaternion rotationDiff = socketTransform.rotation
                * Quaternion.Euler(180, 0, 0)
                * Quaternion.Inverse(myAp.point.rotation);
            transform.rotation = rotationDiff * transform.rotation;

            Vector3 positionDiff = socketTransform.position - myAp.point.position;
            transform.position = transform.position + positionDiff;
        }
        else
        {
            transform.position = socketTransform.position;
            transform.rotation = socketTransform.rotation;
        }

        SetAllAttachPointVisualsVisible(false);
        SetCollidersAsTrigger(true);

        var outline = GetComponent<Outline>();
        if (outline != null) outline.enabled = true;
    }
    public void Detach()
    {
        State = PartState.Free;

        _rb.isKinematic = false;
        _rb.useGravity = true;
        _rb.WakeUp();

        _grabInteractable.enabled = true;
        SetAllAttachPointVisualsVisible(false);

        SetCollidersAsTrigger(false);

        var outline = GetComponent<Outline>();
        if (outline != null) outline.enabled = false;

        Debug.Log($"[AssemblyPart] Detached: {name}");
    }
    public void Release()
    {
        State = PartState.Free;

        _rb.isKinematic = false;
        _rb.useGravity = true;
        _rb.WakeUp();

        _grabInteractable.enabled = true;
        SetAllAttachPointVisualsVisible(false);

        SetCollidersAsTrigger(false);
    }
    public void ShowAttachPointVisual(string attachId, bool visible)
    {
        foreach (var ap in attachPoints)
            if (ap.attachId == attachId && ap.visual != null)
                ap.visual.SetActive(visible);
    }

    public void SetAllAttachPointVisualsVisible(bool visible)
    {
        foreach (var ap in attachPoints)
            if (ap.visual != null)
                ap.visual.SetActive(visible);
    }

    public AttachPointData GetAttachPoint(string attachId)
    {
        foreach (var ap in attachPoints)
            if (ap.attachId == attachId) return ap;
        return null;
    }

    public List<string> GetAllAttachIds()
    {
        var ids = new List<string>();
        foreach (var ap in attachPoints)
            if (!string.IsNullOrEmpty(ap.attachId) && !ids.Contains(ap.attachId))
                ids.Add(ap.attachId);
        return ids;
    }

    public void RefreshTagColor() { }

    private void ReleaseFromHand()
    {
        var interactable = GetComponent<XRGrabInteractable>();
        if (interactable != null && interactable.isSelected)
        {
            var interactors = new List<IXRSelectInteractor>(interactable.interactorsSelecting);
            foreach (var i in interactors)
                interactable.interactionManager.SelectExit(i, interactable);
        }
    }
    private void SetCollidersAsTrigger(bool isTrigger)
    {
        foreach (var col in GetComponentsInChildren<Collider>())
        {
            if (col.GetComponent<AssemblySocket>() != null) continue;
            if (col.transform != transform && col.GetComponentInParent<AssemblyPart>() != this) continue;
            col.isTrigger = isTrigger;
        }
    }
}

[System.Serializable]
public class AttachPointData
{
    [Tooltip("Attachment point ID — matching ID on another part = compatible")]
    public string attachId;
    [Tooltip("Attachment point transform")]
    public Transform point;
    [Tooltip("Visual indicator (sphere/arrow)")]
    public GameObject visual;
}