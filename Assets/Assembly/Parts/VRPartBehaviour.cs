using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(MeshCollider))]
[RequireComponent(typeof(XRGrabInteractable))]
[RequireComponent(typeof(MaterialHighlight))]
[RequireComponent(typeof(SnapPointSetup))]
public class VRPartBehaviour : MonoBehaviour, IPartBehaviour
{
    [Header("Config")]
    public AssemblySettings settings;

    // ── IPartBehaviour ────────────────────────────────────────────────────────
    public int OrderIndex { get; set; }
    public int PartIndex { get; private set; }
    public bool IsPlaced { get; private set; }

    // ── Mode ──────────────────────────────────────────────────────────────────
    public enum PartMode { None, Frozen, Parameters }
    public PartMode CurrentMode { get; private set; } = PartMode.None;

    // Saved after ConfigureGrab — used by ModeManager to restore layers.
    public int OriginalInteractionLayers { get; private set; }

    // ── IsBeingHeld tracking ──────────────────────────────────────────────────
    // _grab.interactorsSelecting is empty once the grab component is disabled
    // (which happens during Freeze). We track the held state manually so
    // ModeManager.FindHeldPart() works at the moment the button is pressed
    // regardless of grab-component state.
    private bool _isBeingHeld;
    private bool _isBeingAimedAt;

    // ── Components ────────────────────────────────────────────────────────────
    private Rigidbody _rb;
    private XRGrabInteractable _grab;
    private IHighlightable _highlight;
    private SnapPointSetup _snapSetup;

    // ── UI ────────────────────────────────────────────────────────────────────
    private ControllerUI _controllerUI;
    private OrderUI _orderUI;
    private SnapPointUI _snapUI;

    // ── Freeze internals ──────────────────────────────────────────────────────
    private bool _freezeCoroutinePending;

    // ─────────────────────────────────────────────────────────────────────────
    // Lifecycle
    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _grab = GetComponent<XRGrabInteractable>();
        _highlight = GetComponent<IHighlightable>();
        _snapSetup = GetComponent<SnapPointSetup>();

        if (settings == null)
            settings = PartRegistry.Instance.GetDefaultSettings();

        if (settings == null)
        {
            Debug.LogError($"[VRPartBehaviour] settings is null on '{gameObject.name}'.");
            return;
        }
        var existing = PartRegistry.Instance.GetOrderedParts();
        var usedIndices = new HashSet<int>();
        foreach (var p in existing)
        {
            if (p is VRPartBehaviour vrp)
                usedIndices.Add(vrp.PartIndex);
        }
        int nextIndex = 0;
        while (usedIndices.Contains(nextIndex)) nextIndex++;

        OrderIndex = nextIndex;
        PartIndex = nextIndex;

        if (!System.Text.RegularExpressions.Regex.IsMatch(gameObject.name, @"^P\d+$"))
            gameObject.name = $"P{nextIndex}";

        PartRegistry.Instance.Register(this);

        _grab.selectEntered.AddListener(OnGrabbed);
        _grab.selectExited.AddListener(OnReleased);
        _grab.hoverEntered.AddListener(OnHoverEntered);
        _grab.hoverExited.AddListener(OnHoverExited);
    }
    private void Start()
    {
        if (settings == null) return;

        ConfigureGrab(_grab);
        OriginalInteractionLayers = _grab.interactionLayers.value;

        var ui = UIProvider.Instance;
        if (ui == null) { Debug.LogError($"[VRPartBehaviour] UIProvider null on '{gameObject.name}'."); return; }
        _controllerUI = ui.controllerUI;
        _orderUI = ui.orderUI;
        _snapUI = ui.snapUI;
        _snapSetup.PartIndex = PartRegistry.Instance.GetOrderedParts().IndexOf(this);
        var lm = PartLabelManager.Instance;
        if (lm != null && lm.IsInitialized)
            lm.CreateLabelForPart(this);
    }
    private void OnDestroy()
    {
        PartRegistry.Instance.Unregister(this);
        if (CurrentMode != PartMode.None)
            ModeManager.Instance?.ForceRelease(this);
    }
    private void Update()
    {
        var input = ModeManager.Instance?.Input;
        if (input == null) return;

        if (CurrentMode == PartMode.Parameters)
            _orderUI?.Tick(input.ParametersAxis, false);

        if (_snapSetup != null && _snapSetup.IsInSnapEditMode)
            _snapUI?.Tick(input.SnapEditAxis, false);
    }
    // ─────────────────────────────────────────────────────────────────────────
    // IPartBehaviour
    // ─────────────────────────────────────────────────────────────────────────
    public void SnapTo(Transform target)
    {
        IsPlaced = true;
        _grab.enabled = false;
        _rb.isKinematic = true;
        transform.SetPositionAndRotation(target.position, target.rotation);
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Mode entry / exit — called ONLY by ModeManager
    // ─────────────────────────────────────────────────────────────────────────
    public void EnterFreeze()
    {
        if (IsPlaced || CurrentMode != PartMode.None) return;

        CurrentMode = PartMode.Frozen;
        Debug.Log($"[VRPartBehaviour] EnterFreeze on '{gameObject.name}'.");

        _grab.throwOnDetach = false;
        _grab.movementType = XRBaseInteractable.MovementType.Instantaneous;

        var mgr = _grab.interactionManager;
        if (mgr != null && _grab.interactorsSelecting.Count > 0)
            mgr.SelectExit(_grab.interactorsSelecting[0], _grab);

        _freezeCoroutinePending = true;
        StartCoroutine(FreezeNextFrame());
    }
    public void ExitFreeze()
    {
        if (CurrentMode != PartMode.Frozen) return;
        Debug.Log($"[VRPartBehaviour] ExitFreeze on '{gameObject.name}'.");

        if (_snapSetup != null && _snapSetup.IsInSnapEditMode)
        {
            //_snapSetup.ExitSnapEditMode();
            _snapUI?.Close();
        }

        _snapSetup?.SaveGizmoPoses();
        _snapSetup?.SetGizmosVisible(false);

        CurrentMode = PartMode.None;

        if (!_freezeCoroutinePending)
        {
            _grab.enabled = true;
            SetCollidersEnabled(true);
        }

        RestorePhysics();
        _grab.movementType = settings.movementType;
        _grab.throwOnDetach = settings.throwOnDetachScale > 0f;
        SetPartAlpha(1f);
    }
    public void EnterParameters()
    {
        if (IsPlaced || CurrentMode != PartMode.None) return;
        CurrentMode = PartMode.Parameters;

        PartLabelManager.Instance?.ShowAll();

        if (_orderUI != null && _controllerUI != null)
            _orderUI.Open(this, _controllerUI);
        else
            Debug.LogError("[VRPartBehaviour] _orderUI or _controllerUI null.");

        Debug.Log($"[VRPartBehaviour] EnterParameters on '{gameObject.name}'.");
        LocomotionBlocker.Instance?.BlockMovement();
    }
    public void ExitParameters()
    {
        if (CurrentMode != PartMode.Parameters) return;
        CurrentMode = PartMode.None;

        PartLabelManager.Instance?.HideAll();
        _orderUI?.Close();

        Debug.Log($"[VRPartBehaviour] ExitParameters on '{gameObject.name}'.");
        LocomotionBlocker.Instance?.UnblockMovement();
    }
    public void ToggleSnapEdit()
    {
        if (CurrentMode != PartMode.Frozen || _snapSetup == null) return;

        if (_snapSetup.IsInSnapEditMode)
        {
            Debug.Log($"[VRPartBehaviour] ToggleSnapEdit → closing SnapEdit on '{gameObject.name}'.");
            _snapUI?.Close();
            LocomotionBlocker.Instance?.UnblockMovement();
            return;
        }

        // Only enter SnapEdit if the player is physically holding a gizmo.
        if (_snapSetup.TryEnterSnapEditViaHeldGizmo())
        {
            _snapSetup.EnterSnapEditMode();
            if (_snapUI != null && _controllerUI != null)
                _snapUI.Open(_snapSetup, _controllerUI);
            LocomotionBlocker.Instance?.BlockMovement();
        }
        else
        {
            Debug.Log($"[VRPartBehaviour] ToggleSnapEdit — no gizmo held, SnapEdit not entered.");
        }
    }
    public void ConfirmJoystick()
    {
        if (CurrentMode == PartMode.Parameters)
            _orderUI?.Tick(Vector2.zero, true);
        else if (_snapSetup != null && _snapSetup.IsInSnapEditMode)
            _snapUI?.Tick(Vector2.zero, true);
    }
    public void AddSnapPoint()
    {
        if (_snapSetup == null) return;
        if (CurrentMode != PartMode.Frozen) return;
        if (_snapSetup.IsInSnapEditMode) return;
        _snapSetup.AddSnapPoint();
    }
    public void DeleteSnapPoint()
    {
        if (_snapSetup == null) return;
        if (CurrentMode != PartMode.Frozen) return;
        if (_snapSetup.IsInSnapEditMode) return;
        if (!_snapSetup.IsHoldingGizmo) return;
        _snapSetup.DeleteActiveSnapPoint();
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Grab callbacks
    // ─────────────────────────────────────────────────────────────────────────
    private void OnGrabbed(SelectEnterEventArgs args)
    {
        var activePart = ModeManager.Instance?.ActivePart;
        if (activePart != null && (Object)activePart != (Object)this)
        {
            args.manager.SelectExit(args.interactorObject, _grab);
            _highlight?.FlashError();
            return;
        }

        _isBeingHeld = true;
        _highlight?.SetHighlight(false);
        Debug.Log($"[VRPartBehaviour] Grabbed '{gameObject.name}'.");
    }
    private void OnReleased(SelectExitEventArgs args)
    {
        _isBeingHeld = false;
        // _isBeingAimedAt stays — controller may still hover after release
        Debug.Log($"[VRPartBehaviour] Released '{gameObject.name}'. Mode={CurrentMode}");

        if (CurrentMode != PartMode.Frozen && !IsPlaced)
            RestorePhysics();

        if (IsPlaced || CurrentMode == PartMode.Frozen) return;
        if (AssemblyController.Instance == null || !AssemblyController.Instance.IsRunning) return;
        if (settings == null || _snapSetup == null) return;

        float dist = Vector3.Distance(transform.position, _snapSetup.SnapTransform.position);
        float ang = Quaternion.Angle(transform.rotation, _snapSetup.SnapTransform.rotation);

        bool posOk = dist <= settings.snapDistance;
        bool rotOk = settings.snapAngle <= 0f || ang <= settings.snapAngle;

        if (posOk && rotOk) AssemblyController.Instance.TrySnap(this);
        else AssemblyController.Instance.ReportError(this);
    }
    private void OnHoverEntered(HoverEnterEventArgs args)
    {
        _isBeingAimedAt = true;
        Debug.Log($"[VRPartBehaviour] Hover entered '{gameObject.name}'.");
    }
    private void OnHoverExited(HoverExitEventArgs args)
    {
        _isBeingAimedAt = false;
        Debug.Log($"[VRPartBehaviour] Hover exited '{gameObject.name}'.");
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Freeze coroutine
    // ─────────────────────────────────────────────────────────────────────────
    private IEnumerator FreezeNextFrame()
    {
        yield return null;
        _freezeCoroutinePending = false;

        if (CurrentMode != PartMode.Frozen) yield break;

        _rb.isKinematic = true;
        _rb.useGravity = false;
        _grab.enabled = false;
        SetCollidersEnabled(false);

        _snapSetup?.SetGizmosVisible(true);
        SetPartAlpha(settings.frozenPartAlpha);

        Debug.Log($"[VRPartBehaviour] Freeze complete on '{gameObject.name}'. Active gizmo is grabbable.");
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Public query
    // ─────────────────────────────────────────────────────────────────────────
    public bool IsBeingHeld() => _isBeingHeld;
    public bool IsBeingAimedAt() => _isBeingAimedAt;
    // ─────────────────────────────────────────────────────────────────────────
    // Utilities
    // ─────────────────────────────────────────────────────────────────────────
    private void RestorePhysics()
    {
        _rb.isKinematic = false;
        _rb.useGravity = true;
        _rb.WakeUp();
    }
    private void SetCollidersEnabled(bool enabled)
    {
        foreach (var col in GetComponentsInChildren<Collider>())
        {
            if (IsGizmoCollider(col)) continue;
            col.enabled = enabled;
        }
    }
    private bool IsGizmoCollider(Collider col) =>
        col.GetComponentInParent<SnapPointSetup>() != null &&
        col.GetComponentInParent<VRPartBehaviour>() == null;
    public void ConfigureGrab(XRGrabInteractable grab)
    {
        if (settings == null) return;

        if (!string.IsNullOrEmpty(settings.interactionManagerTag))
        {
            var go = GameObject.FindWithTag(settings.interactionManagerTag);
            if (go != null)
                grab.interactionManager = go.GetComponent<XRInteractionManager>();
            else
                Debug.LogWarning($"[VRPartBehaviour] Tag '{settings.interactionManagerTag}' not found.");
        }

        grab.movementType = settings.movementType;
        grab.throwOnDetach = settings.throwOnDetachScale > 0f;
        grab.throwVelocityScale = settings.throwOnDetachScale;
        grab.trackPosition = settings.trackPosition;
        grab.trackRotation = settings.trackRotation;
        RestorePhysics();
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Material alpha (URP + Standard)
    // ─────────────────────────────────────────────────────────────────────────
    private void SetPartAlpha(float alpha)
    {
        bool transparent = alpha < 1f;
        var gizmoRoots = new HashSet<GameObject>();
        if (_snapSetup != null)
            foreach (var g in _snapSetup.GetGizmos())
                if (g) gizmoRoots.Add(g);

        foreach (var r in GetComponentsInChildren<Renderer>(includeInactive: true))
        {
            // Walk up to see if this renderer is inside a gizmo root
            bool isGizmo = false;
            var t = r.transform;
            while (t != null && t != transform)
            {
                if (gizmoRoots.Contains(t.gameObject)) { isGizmo = true; break; }
                t = t.parent;
            }
            if (isGizmo) continue;

            foreach (var mat in r.materials)
                ApplyAlphaToMaterial(mat, alpha, transparent);
        }
    }
    private static void ApplyAlphaToMaterial(Material mat, float alpha, bool transparent)
    {
        if (mat.HasProperty("_BaseColor")) ApplyUrpAlpha(mat, alpha, transparent);
        else if (mat.HasProperty("_Color")) ApplyStandardAlpha(mat, alpha, transparent);
    }
    private static void ApplyUrpAlpha(Material mat, float alpha, bool transparent)
    {
        mat.SetFloat("_Surface", transparent ? 1f : 0f);
        mat.SetFloat("_ZWrite", transparent ? 0f : 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_AlphaClip", 0f);
        if (transparent)
        {
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        else
        {
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.renderQueue = -1;
        }
        var c = mat.GetColor("_BaseColor"); c.a = alpha; mat.SetColor("_BaseColor", c);
    }
    private static void ApplyStandardAlpha(Material mat, float alpha, bool transparent)
    {
        if (transparent)
        {
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        else
        {
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
            mat.SetInt("_ZWrite", 1);
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = -1;
        }
        var c = mat.GetColor("_Color"); c.a = alpha; mat.SetColor("_Color", c);
    }
    // ─────────────────────────────────────────────────────────────────────────
    // Editor helper
    // ─────────────────────────────────────────────────────────────────────────
    private void Reset()
    {
        var rb = gameObject.GetOrAddComponent<Rigidbody>();
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.sleepThreshold = 0.005f;
        gameObject.GetOrAddComponent<MeshCollider>().convex = true;
        gameObject.GetOrAddComponent<XRGrabInteractable>();
        gameObject.GetOrAddComponent<MaterialHighlight>();
        gameObject.GetOrAddComponent<SnapPointSetup>().InitializeSnapPoint(transform);
    }
}

public static class GameObjectExtensions
{
    public static T GetOrAddComponent<T>(this GameObject go) where T : Component
        => go.GetComponent<T>() ?? go.AddComponent<T>();
}