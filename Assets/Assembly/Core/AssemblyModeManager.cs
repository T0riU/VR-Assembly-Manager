using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

public class AssemblyModeManager : MonoBehaviour
{
    public static AssemblyModeManager Instance { get; private set; }

    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Assembly Menu UI")]
    public GameObject assemblyMenuRoot;
    public AssemblySettings _settings;
    [Header("Socket / Plug prefabs")]
    [Tooltip("XRSocketInteractor prefab used as the 'receiver' on the base part.")]
    public GameObject socketPrefab;
    [Tooltip("XRGrabInteractable prefab used as the 'plug' on the incoming part.")]
    public GameObject plugPrefab;

    private bool _tipsEnabled = true;
    private bool _gizmosEnabled = true;
    private bool _labelsEnabled = true;

    [Header("Current assembly name (set by AssemblyMenuUI before entering)")]
    public string currentAssemblyName;

    // ── State ─────────────────────────────────────────────────────────────────
    public bool IsActive { get; private set; }
    public bool IsAssembling { get; private set; }

    private readonly List<ConnectionPair> _pairs = new();
    private readonly HashSet<int> _connectedIdx = new();
    private readonly List<GameObject> _spawnedSockets = new();
    private readonly List<GameObject> _spawnedPlugs = new();

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
    // ═════════════════════════════════════════════════════════════════════════
    // Mode entry / exit
    // ═════════════════════════════════════════════════════════════════════════
    public void EnterAssemblyMode()
    {
        if (IsActive) return;
        IsActive = true;
        Debug.Log("[AssemblyModeManager] Enter Assembly Mode.");

        if (assemblyMenuRoot != null)
        {
            PlaceMenuInFrontOfPlayer(assemblyMenuRoot);
            assemblyMenuRoot.SetActive(true);
        }
    }
    public void ExitAssemblyMode()
    {
        if (!IsActive) return;
        Debug.Log("[AssemblyModeManager] Exit Assembly Mode.");

        StopAllCoroutines();
        Cleanup();
        DestroyAllParts();
        IsActive = false;
        IsAssembling = false;

        if (assemblyMenuRoot != null) assemblyMenuRoot.SetActive(false);

        AppModeManager.Instance?.EnterMenu();
    }
    // ═════════════════════════════════════════════════════════════════════════
    // Assembly flow
    // ═════════════════════════════════════════════════════════════════════════
    public void StartAssembly()
    {
        if (!IsActive || IsAssembling) return;
        IsAssembling = true;

        Debug.Log("[AssemblyModeManager] StartAssembly.");

        // Hide menu during play
        if (assemblyMenuRoot != null) assemblyMenuRoot.SetActive(false);
        Cleanup();
        BuildConnectionPairs();
        SpawnAllPairs();

        AssemblyStats.Instance?.ResetTimer();
        AssemblyStats.Instance?.StartTimer(); 
        if (AssemblyStats.Instance != null)
            AssemblyStats.Instance.OnTimerStopped += OnAssemblyComplete;
    }
    public void ReloadAssembly()
    {
        if (!IsActive) return;
        Debug.Log("[AssemblyModeManager] Reload.");

        StopAllCoroutines();
        Cleanup();
        IsAssembling = false;
        if (!string.IsNullOrEmpty(currentAssemblyName))
        {
            bool ok = AssemblySaveSystem.Instance?.LoadAssembly(currentAssemblyName) ?? false;
            if (!ok)
            {
                Debug.LogError("[AssemblyModeManager] Reload: cannot find assebbly.");
                ErrorPlate.Instance?.Show("Error with Assembly reload.", Color.red);
                return;
            }
        }
        AssemblyStats.Instance?.ResetTimer();
        StartAssembly();
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Connection pair logic
    // ═════════════════════════════════════════════════════════════════════════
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

        Debug.Log($"[AssemblyModeManager] Built {_pairs.Count} connection pairs.");
    }
    private void SpawnAllPairs()
    {
        for (int i = 0; i < _pairs.Count; i++)
        {
            if (!_connectedIdx.Contains(i))
                SpawnSocketPlugForPair(i);
        }
    }
    private void SpawnSocketPlugForPair(int pairIndex)
    {
        var pair = _pairs[pairIndex];
        var socketSnapPoints = pair.socketPart.GetComponent<SnapPointSetup>().GetSnapPoints();
        var socketTf = socketSnapPoints[pair.socketSnapIdx].snapTransform;

        var socketGO = Instantiate(socketPrefab, socketTf.position, socketTf.rotation, pair.socketPart.transform);
        socketGO.transform.SetParent(pair.socketPart.transform, worldPositionStays: true);
        _spawnedSockets.Add(socketGO);

        // Plug indicator on plugPart snap point
        var plugSnapSetup = pair.plugPart.GetComponent<SnapPointSetup>();
        var plugTf = plugSnapSetup.GetSnapPoints()[pair.plugSnapIdx].snapTransform;

        var plugGO = Instantiate(plugPrefab, plugTf.position, plugTf.rotation, pair.plugPart.transform);
        plugGO.transform.SetParent(pair.plugPart.transform, worldPositionStays: true);
        _spawnedPlugs.Add(plugGO);
        int plugLayer = LayerMask.NameToLayer("Plug");
        if (plugLayer >= 0 && plugLayer <= 31)
        {
            plugGO.layer = plugLayer;
            foreach (Transform child in plugGO.transform)
                child.gameObject.layer = plugLayer;
        }
        else
        {
            Debug.LogWarning("[AssemblyModeManager] Layer 'Plug' not found in Project Settings → " +
                             "skipping layer assignment. Add a layer named 'Plug' (index 0-31).");
        }
        var socket = socketGO.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactors.XRSocketInteractor>();
        if (socket != null)
        {
            int capturedIndex = pairIndex;
            // null
        }

        Debug.Log($"[AssemblyModeManager] Pair {pairIndex}: socket on '{pair.socketPart.name}' " +
                  $"@ {socketTf.position}, plug on '{pair.plugPart.name}' @ {plugTf.position}.");
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Socket event
    // ─────────────────────────────────────────────────────────────────────────


    private void CompleteConnection(
        int pairIndex, ConnectionPair pair,
        GameObject socketGO, GameObject plugGO)
    {
        Debug.Log($"[AssemblyModeManager] Pair {pairIndex} connected correctly!");

        _connectedIdx.Add(pairIndex);

        // Weld: make plugPart a child of socketPart → moves as one unit
        pair.plugPart.transform.SetParent(pair.socketPart.transform, worldPositionStays: true);

        var plugRb = pair.plugPart.GetComponent<Rigidbody>();
        if (plugRb != null)
        {
            plugRb.isKinematic = true;
            plugRb.useGravity = false;
        }
        if (_gizmosEnabled)
        {
            pair.socketPart.GetComponent<SnapPointSetup>()?.SetGizmosVisible(false);
            pair.plugPart.GetComponent<SnapPointSetup>()?.SetGizmosVisible(false);
        }
        if (_labelsEnabled)
        {
            PartLabelManager.Instance?.HideLabelForPart(pair.socketPart);
            PartLabelManager.Instance?.HideLabelForPart(pair.plugPart);
        }

        Destroy(socketGO);
        Destroy(plugGO);

        if (_connectedIdx.Count >= _pairs.Count)
            AssemblyStats.Instance?.StopTimer();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Assembly complete
    // ─────────────────────────────────────────────────────────────────────────

    private void OnAssemblyComplete(float elapsed)
    {
        IsAssembling = false;
        if (AssemblyStats.Instance != null)
            AssemblyStats.Instance.OnTimerStopped -= OnAssemblyComplete;

        Debug.Log($"[AssemblyModeManager] Assembly complete in {AssemblyStats.FormatTime(elapsed)}!");

        // Save time to file
        if (!string.IsNullOrEmpty(currentAssemblyName))
            AssemblySaveSystem.Instance?.UpdateAssemblyStats(currentAssemblyName, elapsed);

        // Re-show assembly menu with results
        if (assemblyMenuRoot != null)
        {
            PlaceMenuInFrontOfPlayer(assemblyMenuRoot);
            assemblyMenuRoot.SetActive(true);
        }
    }

    // ═════════════════════════════════════════════════════════════════════════
    // UI toggle handlers (wired from buttons in AssemblyMenuUI)
    // ═════════════════════════════════════════════════════════════════════════

    private void PlaceMenuInFrontOfPlayer(GameObject menuRoot)
    {
        if (menuRoot == null) return;

        Camera cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("[AssemblyModeManager] PlaceMenuInFrontOfPlayer — Camera.main not found.");
            return;
        }

        // Try to read distance from AssemblySettings; fall back to serialized field
        float distance = _settings.menuSpawnDistance;
        var settings = PartRegistry.Instance?.GetDefaultSettings();
        if (settings != null) distance = settings.menuSpawnDistance;

        Vector3 forward = cam.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 targetPos = cam.transform.position + forward * distance;
        targetPos.y = cam.transform.position.y;

        menuRoot.transform.position = targetPos;

        Vector3 lookDir = targetPos - cam.transform.position;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
            menuRoot.transform.rotation = Quaternion.LookRotation(lookDir);

        Debug.Log($"[AssemblyModeManager] Menu placed at {targetPos} (distance={distance})");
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

            // Only show gizmos on parts that are NOT yet connected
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
        Debug.Log($"[AssemblyModeManager] AssemblyMenu → {next}");
    }
    public void ToggleLabels()
    {
        _labelsEnabled = !_labelsEnabled;

        foreach (var p in PartRegistry.Instance.GetOrderedParts())
        {
            var vrPart = p as VRPartBehaviour;
            if (vrPart == null) continue;

            bool isConnected = IsPartFullyConnected(vrPart);
            if (!isConnected)
            {
                if (_labelsEnabled)
                    PartLabelManager.Instance?.ShowLabelForPart(vrPart);
                else
                    PartLabelManager.Instance?.HideLabelForPart(vrPart);
            }
        }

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

    // ═════════════════════════════════════════════════════════════════════════
    // Cleanup
    // ═════════════════════════════════════════════════════════════════════════
    private void Cleanup()
    {
        foreach (var go in _spawnedSockets) if (go) Destroy(go);
        foreach (var go in _spawnedPlugs) if (go) Destroy(go);
        _spawnedSockets.Clear();
        _spawnedPlugs.Clear();
        _pairs.Clear();
        _connectedIdx.Clear();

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

        Debug.Log($"[AssemblyModeManager] DestroyAllParts — destroyed {parts.Count} parts.");
    }
    // ═════════════════════════════════════════════════════════════════════════
    // Part interactability helpers
    // ═════════════════════════════════════════════════════════════════════════
    private class ConnectionPair
    {
        public VRPartBehaviour socketPart;
        public VRPartBehaviour plugPart;
        public int socketSnapIdx;
        public int plugSnapIdx;
    }
}