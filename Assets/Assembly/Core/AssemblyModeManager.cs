using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

public class AssemblyModeManager : MonoBehaviour
{
    public static AssemblyModeManager Instance { get; private set; }

    // Inspector
    [Header("Assembly Menu UI")]
    public GameObject assemblyMenuRoot;
    public AssemblySettings _settings;

    private bool _tipsEnabled = true;
    private bool _gizmosEnabled = false;
    private bool _labelsEnabled = false;
    private bool _timerStarted = false;
    private bool _assemblyInitialized = false;
    public string currentAssemblyName; 
    private readonly Dictionary<string, List<AssemblySocket>> _activeSockets
        = new Dictionary<string, List<AssemblySocket>>();
    private readonly HashSet<VRPartBehaviour> _assemblyParts = new HashSet<VRPartBehaviour>();
    private bool _assemblyBaseSet = false;

    private readonly Dictionary<string, Color> _attachIdColors = new Dictionary<string, Color>();
    // State
    public bool IsActive { get; private set; }
    public bool IsAssembling { get; private set; }

    private readonly List<ConnectionPair> _pairs = new();
    private readonly HashSet<int> _connectedIdx = new();
    private readonly List<GameObject> _spawnedSockets = new();
    private readonly List<GameObject> _spawnedPlugs = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
    // Mode entry / exit
    public void EnterAssemblyMode()
    {
        if (IsActive) return;
        IsActive = true;
        Debug.Log("[AssemblyModeManager] Enter Assembly Mode.");

        PartLabelManager.Instance?.ClearAll();

        if (assemblyMenuRoot != null)
        {
            PlaceMenuInFrontOfPlayer(assemblyMenuRoot);
            assemblyMenuRoot.SetActive(true);
        }
    }
    public void ExitAssemblyMode()
    {
        if (!IsActive) return;

        StopAllCoroutines();
        ClearAllHighlights();
        Cleanup();
        DestroyAllParts();

        PartLabelManager.Instance?.ClearAll();

        IsActive = false;
        IsAssembling = false;
        _assemblyInitialized = false;
        _timerStarted = false;

        if (assemblyMenuRoot != null) assemblyMenuRoot.SetActive(false);
        AppModeManager.Instance?.EnterMenu();
    }
    // Assembly flow
    public void StartAssembly()
    {
        if (!IsActive || IsAssembling) return;
        IsAssembling = true;
        _timerStarted = false;
        _assemblyInitialized = false;

        if (assemblyMenuRoot != null) assemblyMenuRoot.SetActive(false);

        Cleanup();
        BuildConnectionPairs();

        PartLabelManager.Instance?.ClearAll();
        PartLabelManager.Instance?.BuildAllLabels();

        StartCoroutine(InitAssemblyPartsNextFrame(() =>
        {
            RefreshHighlights();
        }));
    }
    private IEnumerator InitAssemblyPartsNextFrame(System.Action onComplete = null)
    {
        yield return null;
        InitAssemblyParts();
        _assemblyInitialized = true;
        onComplete?.Invoke();
    }
    public void ReloadAssembly()
    {
        if (!IsActive) return;
        StopAllCoroutines();
        ClearAllHighlights();
        Cleanup();
        IsAssembling = false;
        _assemblyInitialized = false;
        _timerStarted = false;

        if (!string.IsNullOrEmpty(currentAssemblyName))
        {
            bool ok = AssemblySaveSystem.Instance?.LoadAssembly(currentAssemblyName) ?? false;
            if (!ok)
            {
                Debug.LogError("[AssemblyModeManager] Reload failed.");
                ErrorPlate.Instance?.Show("Error with Assembly reload.", Color.red);
                return;
            }
        }

        AssemblyStats.Instance?.ResetTimer();
        StartAssembly();
    }
    private void InitAssemblyParts()
    {
        _assemblyParts.Clear();
        _activeSockets.Clear();
        _attachIdColors.Clear();
        _assemblyBaseSet = false;

        var parts = PartRegistry.Instance.GetOrderedParts();
        foreach (var p in parts)
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null) continue;

            var ap = vrPart.GetComponent<AssemblyPart>();
            if (ap == null) ap = vrPart.gameObject.AddComponent<AssemblyPart>();

            ap.attachPoints.Clear();
            var snapSetup = vrPart.GetComponent<SnapPointSetup>();
            if (snapSetup == null) continue;

            foreach (var sp in snapSetup.GetSnapPoints())
            {
                if (sp.relatedPoint == null) continue;

                string idA = sp.label;
                string idB = sp.relatedPoint.label;
                string pairId = string.Compare(idA, idB, System.StringComparison.Ordinal) <= 0
                    ? $"{idA}__{idB}"
                    : $"{idB}__{idA}";

                ap.attachPoints.Add(new AttachPointData
                {
                    attachId = pairId,
                    point = sp.snapTransform,
                    visual = snapSetup.GetGizmoForSnapPoint(sp)
                });

                if (!_attachIdColors.ContainsKey(pairId))
                    _attachIdColors[pairId] = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
            }

            ap.SetAllAttachPointVisualsVisible(false);
        }
        ComputeAndReportDifficulty();
    }
    private void ComputeAndReportDifficulty()
    {
        var parts = PartRegistry.Instance.GetOrderedParts();
        int partCount = parts.Count;

        var uniqueIds = new HashSet<string>();
        int totalSnapPoints = 0;

        foreach (var p in parts)
        {
            var vr = p as VRPartBehaviour;
            if (vr == null) continue;
            var ap = vr.GetComponent<AssemblyPart>();
            if (ap == null) continue;

            totalSnapPoints += ap.attachPoints.Count;
            foreach (var apData in ap.attachPoints)
                if (!string.IsNullOrEmpty(apData.attachId))
                    uniqueIds.Add(apData.attachId);
        }

        float avgSnap = partCount > 0 ? (float)totalSnapPoints / partCount : 0f;

        AssemblyStats.Instance?.ComputeAssemblyDifficulty(partCount, uniqueIds.Count, avgSnap);
    }
    public void OnSuspendButtonPressed()
    {
        if (!IsActive) return;

        if (!IsAssembling)
        {
            StartAssembly();
            return;
        }
        if (!_assemblyInitialized)
        {
            Debug.Log("[AssemblyModeManager] Initialization is not finished yet, please wait.");
            return;
        }

        if (_assemblyBaseSet) return;

        VRPartBehaviour heldVR = null;
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vr = p as VRPartBehaviour;
            if (vr != null && vr.IsBeingHeld()) { heldVR = vr; break; }
        }

        if (heldVR == null)
        {
            Debug.Log("[AssemblyModeManager] No part in hand.");
            return;
        }

        var ap = heldVR.GetComponent<AssemblyPart>();
        if (ap == null)
        {
            Debug.LogError($"[AssemblyModeManager] No AssemblyPart on {heldVR.name}!");
            return;
        }

        if (ap.attachPoints.Count == 0)
        {
            Debug.LogError($"[AssemblyModeManager] attachPoints are empty on {heldVR.name}! " +
               $"Check SnapPointSetup and relatedPoint.");
            return;
        }

        ap.SuspendInPlace();
        _assemblyParts.Add(heldVR);
        _assemblyBaseSet = true;

        OpenSocketsForPart(ap);
        RefreshFreePartVisuals();
        RefreshHighlights();

        if (!_timerStarted)
        {
            _timerStarted = true;
            AssemblyStats.Instance?.ResetTimer();
            AssemblyStats.Instance?.ResetOrder();
            AssemblyStats.Instance?.StartTimer();
            if (AssemblyStats.Instance != null)
                AssemblyStats.Instance.OnTimerStopped += OnAssemblyComplete;
        }

    }
    public void OnPartAttached(AssemblyPart part, string usedAttachId,
                           AssemblySocket socket, AttachPointData partAp)
    {
        var vrPart = part.GetComponent<VRPartBehaviour>();
        if (vrPart == null || _assemblyParts.Contains(vrPart)) return;

        part.AttachToSocket(socket.transform, partAp);
        _assemblyParts.Add(vrPart);

        bool isCorrectOrder = IsLowestOrderAmongFree(vrPart);
        AssemblyStats.Instance?.RecordPartAttached(vrPart.name, vrPart.OrderIndex, isCorrectOrder);

        DestroySocketInstance(socket);
        OpenSocketsForPart(part, excludeId: usedAttachId);
        RefreshFreePartVisuals();
        RefreshHighlights();

        if (_assemblyParts.Count >= PartRegistry.Instance.GetOrderedParts().Count)
            AssemblyStats.Instance?.StopTimer();
    }
    private bool IsLowestOrderAmongFree(VRPartBehaviour attached)
    {
        int minOrder = int.MaxValue;
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vr = p as VRPartBehaviour;
            if (vr == null || _assemblyParts.Contains(vr)) continue;
            if (vr == attached) continue;
            if (vr.OrderIndex < minOrder) minOrder = vr.OrderIndex;
        }
        return attached.OrderIndex <= minOrder;
    }
    public void OnDisassembleButtonPressed()
    {
        if (!IsAssembling) return;
        StartCoroutine(DisassembleRoutine());
    }
    private void OpenSocketsForPart(AssemblyPart part, string excludeId = null)
    {
        if (_settings.socketPrefab == null) return;

        foreach (var ap in part.attachPoints)
        {
            if (string.IsNullOrEmpty(ap.attachId)) continue;
            if (ap.attachId == excludeId) continue;
            if (ap.point == null) continue;

            var go = Instantiate(_settings.socketPrefab, ap.point);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var socket = go.GetComponent<AssemblySocket>();
            if (socket == null) { Destroy(go); continue; }

            socket.acceptedAttachId = ap.attachId;
            socket.ownerPart = part;
            socket.SetColor(GetColorForAttachId(ap.attachId));
            socket.SetVisible(true);

            if (!_activeSockets.ContainsKey(ap.attachId))
                _activeSockets[ap.attachId] = new List<AssemblySocket>();
            _activeSockets[ap.attachId].Add(socket);
        }
    }
    private void RefreshHighlights()
    {
        var parts = PartRegistry.Instance.GetOrderedParts();

        foreach (var p in parts)
            (p as VRPartBehaviour)?.GetComponent<MaterialHighlight>()?.SetHighlight(false);

        VRPartBehaviour target = null;
        int minOrder = int.MaxValue;

        if (!_assemblyBaseSet)
        {
            foreach (var p in parts)
            {
                var vr = p as VRPartBehaviour;
                if (vr == null) continue;
                if (vr.OrderIndex < minOrder)
                {
                    minOrder = vr.OrderIndex;
                    target = vr;
                }
            }
        }
        else
        {
            var openIds = GetOpenSocketIds();
            foreach (var p in parts)
            {
                var vr = p as VRPartBehaviour;
                if (vr == null || _assemblyParts.Contains(vr)) continue;

                var apComp = vr.GetComponent<AssemblyPart>();
                if (apComp == null) continue;

                bool compatible = false;
                foreach (var apData in apComp.attachPoints)
                    if (openIds.Contains(apData.attachId)) { compatible = true; break; }

                if (!compatible) continue;

                if (vr.OrderIndex < minOrder)
                {
                    minOrder = vr.OrderIndex;
                    target = vr;
                }
            }
        }

        if (target != null)
        {
            target.GetComponent<MaterialHighlight>()?.SetHighlight(true);
        }
    }
    private void RefreshFreePartVisuals()
    {
        var openIds = GetOpenSocketIds();
        var parts = PartRegistry.Instance.GetOrderedParts();

        foreach (var p in parts)
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null || _assemblyParts.Contains(vrPart)) continue;

            var ap = vrPart.GetComponent<AssemblyPart>();
            if (ap == null) continue;

            ap.SetAllAttachPointVisualsVisible(false);

            foreach (var apData in ap.attachPoints)
            {
                if (!openIds.Contains(apData.attachId)) continue;
                ap.ShowAttachPointVisual(apData.attachId, true);
                if (apData.visual != null)
                {
                    Color c = GetColorForAttachId(apData.attachId);
                    foreach (var r in apData.visual.GetComponentsInChildren<Renderer>())
                        r.material.color = c;
                }
            }
        }
    }
    private HashSet<string> GetOpenSocketIds()
    {
        var ids = new HashSet<string>();
        foreach (var kv in _activeSockets)
            if (kv.Value != null && kv.Value.Count > 0) ids.Add(kv.Key);
        return ids;
    }
    private void DestroySocketInstance(AssemblySocket socket)
    {
        foreach (var list in _activeSockets.Values)
        {
            if (list.Remove(socket))
            {
                Destroy(socket.gameObject);
                return;
            }
        }
    }
    private void DestroyAllSockets()
    {
        foreach (var list in _activeSockets.Values)
            foreach (var s in list)
                if (s != null) Destroy(s.gameObject);
        _activeSockets.Clear();
    }
    private Color GetColorForAttachId(string id)
    {
        if (_attachIdColors.TryGetValue(id, out var c)) return c;
        var newColor = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
        _attachIdColors[id] = newColor;
        return newColor;
    }
    private IEnumerator DisassembleRoutine()
    {
        DestroyAllSockets();

        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var a = (p as VRPartBehaviour)?.GetComponent<AssemblyPart>();
            a?.SetAllAttachPointVisualsVisible(false);
        }

        var list = new List<VRPartBehaviour>(_assemblyParts);
        Vector3 center = Vector3.zero;
        if (list.Count > 0)
        {
            foreach (var vr in list) center += vr.transform.position;
            center /= list.Count;
        }

        float force = _settings != null ? _settings.explosionForce : 5f;
        float radius = _settings != null ? _settings.explosionRadius : 2f;
        float upward = _settings != null ? _settings.explosionUpward : 1f;

        foreach (var vrPart in list)
        {
            if (vrPart == null) continue;
            var a = vrPart.GetComponent<AssemblyPart>();
            a?.Detach();
            yield return new WaitForSeconds(0.05f);
            var rb = vrPart.GetComponent<Rigidbody>();
            if (rb != null)
                rb.AddExplosionForce(force, center, radius, upward, ForceMode.Impulse);
        }

        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null || _assemblyParts.Contains(vrPart)) continue;
            var a = vrPart.GetComponent<AssemblyPart>();
            if (a != null && a.State != AssemblyPart.PartState.Free)
                a.Release();
        }

        _assemblyParts.Clear();
        ClearAllHighlights();
        _assemblyBaseSet = false; 
        Debug.Log("[AssemblyModeManager] Disassembled.");
    }
    private void ClearAllHighlights()
    {
        if (PartRegistry.Instance == null) return;
        foreach (var p in PartRegistry.Instance.GetOrderedParts())
            (p as VRPartBehaviour)?.GetComponent<MaterialHighlight>()?.SetHighlight(false);
    }
    private void BuildConnectionPairs()
    {
        _pairs.Clear();
        _connectedIdx.Clear();

        var parts = PartRegistry.Instance.GetOrderedParts();
        parts.Sort((a, b) => a.OrderIndex.CompareTo(b.OrderIndex));
        var assignedAsPlug = new HashSet<VRPartBehaviour>();
        for (int i = 0; i < parts.Count; i++)
        {
            var socketPart = parts[i] as VRPartBehaviour;
            if (socketPart == null) continue;
            if (assignedAsPlug.Contains(socketPart)) continue;

            var snapSetup = socketPart.GetComponent<SnapPointSetup>();
            if (snapSetup == null) continue;
            foreach (var sp in snapSetup.GetSnapPoints())
            {
                if (sp.relatedPoint == null) continue;
                VRPartBehaviour partnerVR = null;
                int partnerSPIdx = -1;

                for (int j = 0; j < parts.Count; j++)
                {
                    var candidate = parts[j] as VRPartBehaviour;
                    var candSetup = candidate?.GetComponent<SnapPointSetup>();
                    if (candSetup == null) continue;
                    var candPoints = candSetup.GetSnapPoints();
                    for (int k = 0; k < candPoints.Count; k++)
                    {
                        if (candPoints[k] != sp.relatedPoint) continue;
                        partnerVR = candidate;
                        partnerSPIdx = k;
                        break;
                    }
                    if (partnerVR != null) break;
                }

                if (partnerVR == null) continue;
                if (ReferenceEquals(partnerVR, socketPart)) continue;
                if (assignedAsPlug.Contains(partnerVR)) continue;
                if (socketPart.OrderIndex < partnerVR.OrderIndex)
                {
                    _pairs.Add(new ConnectionPair
                    {
                        socketPart = socketPart,
                        plugPart = partnerVR,
                        socketSnapIdx = snapSetup.GetSnapPoints().IndexOf(sp),
                        plugSnapIdx = partnerSPIdx
                    });
                    assignedAsPlug.Add(partnerVR);
                }
            }
        }

        //Debug.Log($"[AssemblyModeManager] Built {_pairs.Count} connection pairs.");
    }
    private void OnAssemblyComplete(float elapsed)
    {
        IsAssembling = false;
        ClearAllHighlights();

        if (AssemblyStats.Instance != null)
            AssemblyStats.Instance.OnTimerStopped -= OnAssemblyComplete;

        Debug.Log($"[AssemblyModeManager] Complete in {AssemblyStats.FormatTime(elapsed)}!");

        if (!string.IsNullOrEmpty(currentAssemblyName))
            AssemblySaveSystem.Instance?.UpdateAssemblyStats(currentAssemblyName, elapsed);

        ErrorPlate.Instance?.ShowStats(AssemblyStats.Instance, duration: 20f);

        if (assemblyMenuRoot != null)
        {
            PlaceMenuInFrontOfPlayer(assemblyMenuRoot);
            assemblyMenuRoot.SetActive(true);
        }
    }
    private void PlaceMenuInFrontOfPlayer(GameObject menuRoot)
    {
        if (menuRoot == null) return;

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[AssemblyModeManager] PlaceMenuInFrontOfPlayer — Camera.main not found.");
            return;
        }
        float distance = _settings.menuSpawnDistance;
        var settings = PartRegistry.Instance?.GetDefaultSettings();
        if (settings != null) distance = settings.menuSpawnDistance;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = cam.transform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 targetPos = cam.transform.position + forward * distance - right * 0.7f;
        targetPos.y = cam.transform.position.y;

        menuRoot.transform.position = targetPos;

        Vector3 lookDir = targetPos - cam.transform.position;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
            menuRoot.transform.rotation = Quaternion.LookRotation(lookDir);

        //Debug.Log($"[AssemblyModeManager] Menu placed at {targetPos} (distance={distance})");
    }
    public void ToggleTips()
    {
        _tipsEnabled = !_tipsEnabled;
        XRCalloutManager.Instance?.SetGlobal(_tipsEnabled);
        Debug.Log($"[AssemblyModeManager] Tips → {_tipsEnabled}");
    }
    public void ToggleGizmos()
    {
        _gizmosEnabled = !_gizmosEnabled;

        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null) continue;
            bool isConnected = IsPartFullyConnected(vrPart);
            if (!isConnected)
                vrPart.GetComponent<SnapPointSetup>()?.SetGizmosVisibleNoPhysics(_gizmosEnabled);
        }

        Debug.Log($"[AssemblyModeManager] Gizmos → {_gizmosEnabled}");
    }
    public void ToggleAssemblyMenu()
    {
        if (assemblyMenuRoot == null) return;
        bool next = !assemblyMenuRoot.activeSelf;
        if (next) PlaceMenuInFrontOfPlayer(assemblyMenuRoot);
        assemblyMenuRoot.SetActive(next);
    }
    public void ToggleLabels()
    {
        _labelsEnabled = !_labelsEnabled;

        if (_labelsEnabled)
            PartLabelManager.Instance?.ShowAll();
        else
            PartLabelManager.Instance?.HideAll();

        Debug.Log($"[AssemblyModeManager] Labels → {_labelsEnabled}");
    }
    private bool IsPartFullyConnected(VRPartBehaviour vrPart)
    {
        foreach (int idx in _connectedIdx)
        {
            var pair = _pairs[idx];
            if (ReferenceEquals(pair.socketPart, vrPart) ||
                ReferenceEquals(pair.plugPart, vrPart))
                return true;
        }
        return false;
    }
    private void Cleanup()
    {
        foreach (var go in _spawnedSockets) if (go) Destroy(go);
        foreach (var go in _spawnedPlugs) if (go) Destroy(go);
        _spawnedSockets.Clear();
        _spawnedPlugs.Clear();
        _pairs.Clear();
        _connectedIdx.Clear();
        foreach (var vrPart in _assemblyParts)
        {
            if (vrPart == null) continue;
            var ap = vrPart.GetComponent<AssemblyPart>();
            ap?.Release();
        }

        DestroyAllSockets();
        _assemblyParts.Clear();
        _assemblyBaseSet = false;

        if (AssemblyStats.Instance != null)
            AssemblyStats.Instance.OnTimerStopped -= OnAssemblyComplete;
    }
    private static void DestroyAllParts()
    {
        if (PartRegistry.Instance == null) return;
        var parts = PartRegistry.Instance.GetOrderedParts();
        foreach (var p in parts)
        {
            var mono = p as MonoBehaviour;
            if (mono != null && mono.gameObject != null)
                Destroy(mono.gameObject);
        }

        //Debug.Log($"[AssemblyModeManager] DestroyAllParts — destroyed {parts.Count} parts.");
    }
    private class ConnectionPair
    {
        public VRPartBehaviour socketPart;
        public VRPartBehaviour plugPart;
        public int socketSnapIdx;
        public int plugSnapIdx;
    }

}