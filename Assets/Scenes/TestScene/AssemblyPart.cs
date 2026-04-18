using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(XRGrabInteractable))]
public class AssemblyPart : MonoBehaviour
{
    [Header("Точки крепления")]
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

    // ── PUBLIC API ──────────────────────────────────────────

    public void SuspendInPlace()
    {
        ReleaseFromHand();
        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;

        State = PartState.Attached;
        _grabInteractable.enabled = false;
        SetAllAttachPointVisualsVisible(false);
        Debug.Log($"[AssemblyPart] Основа сборки: {name}");
        // parent не трогаем — деталь остаётся в своей иерархии
    }
    public void AttachToSocket(Transform socketTransform, AttachPointData myAp)
    {
        ReleaseFromHand();

        _rb.linearVelocity = Vector3.zero;
        _rb.angularVelocity = Vector3.zero;
        _rb.isKinematic = true;

        State = PartState.Attached;
        _grabInteractable.enabled = false;

        if (myAp?.point != null)
        {
            Quaternion rotationDiff = socketTransform.rotation * Quaternion.Euler(180, 0, 0) * Quaternion.Inverse(myAp.point.rotation);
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
        Debug.Log($"[AssemblyPart] Присоединена: {name}");
    }

    public void Detach()
    {
        State = PartState.Free;
        _rb.isKinematic = false;
        _grabInteractable.enabled = true;
        SetAllAttachPointVisualsVisible(false);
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
}

[System.Serializable]
public class AttachPointData
{
    [Tooltip("ID точки крепления — совпадающий ID у другой детали = совместимы")]
    public string attachId;
    [Tooltip("Transform точки крепления")]
    public Transform point;
    [Tooltip("Визуальный индикатор (сфера/стрелка)")]
    public GameObject visual;
}