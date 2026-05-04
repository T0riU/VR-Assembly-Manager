using System.Collections.Generic;
using UnityEngine;

public class AssemblySocketManager : MonoBehaviour
{
    public static AssemblySocketManager Instance { get; private set; }
    [Tooltip("Socket prefab with AssemblySocket component + Collider (trigger) + Renderer")]
    public GameObject socketPrefab;
    private Dictionary<string, List<AssemblySocket>> _sockets
        = new Dictionary<string, List<AssemblySocket>>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        var allParts = FindObjectsByType<AssemblyPart>(FindObjectsInactive.Exclude);
        foreach (var p in allParts)
            p.RefreshTagColor();
    }

    public void OpenSocketsForPart(AssemblyPart part, string excludeId = null)
    {
        if (socketPrefab == null) return;

        foreach (var ap in part.attachPoints)
        {
            if (string.IsNullOrEmpty(ap.attachId)) continue;
            if (ap.attachId == excludeId) continue;
            if (ap.point == null) continue;
            var go = Instantiate(socketPrefab, ap.point);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            var socket = go.GetComponent<AssemblySocket>();
            if (socket == null) { Destroy(go); continue; }

            socket.acceptedAttachId = ap.attachId;
            socket.ownerPart = part;

            Color c = AssemblyManager.Instance != null
                ? AssemblyManager.Instance.GetColorForAttachId(ap.attachId)
                : Color.white;
            socket.SetColor(c);
            socket.SetVisible(true);

            if (!_sockets.ContainsKey(ap.attachId))
                _sockets[ap.attachId] = new List<AssemblySocket>();
            _sockets[ap.attachId].Add(socket);
        }
    }

    public HashSet<string> GetOpenSocketIds()
    {
        var ids = new HashSet<string>();
        foreach (var kv in _sockets)
            if (kv.Value != null && kv.Value.Count > 0)
                ids.Add(kv.Key);
        return ids;
    }
    public void DestroySocketInstance(AssemblySocket socket)
    {
        foreach (var list in _sockets.Values)
        {
            if (list.Remove(socket))
            {
                Destroy(socket.gameObject);
                return;
            }
        }
    }

    public void HideAllSockets()
    {
        foreach (var list in _sockets.Values)
            foreach (var s in list)
                if (s != null) s.SetVisible(false);
    }

    public void DestroyAllRuntimeSockets()
    {
        foreach (var list in _sockets.Values)
            foreach (var s in list)
                if (s != null) Destroy(s.gameObject);
        _sockets.Clear();
    }

}