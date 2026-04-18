using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public class AssemblyManager : MonoBehaviour
{
    public static AssemblyManager Instance { get; private set; }

    [Header("Все детали")]
    public List<AssemblyPart> allParts = new List<AssemblyPart>();

    [Header("Физика разборки")]
    public float explosionForce = 5f;
    public float explosionRadius = 2f;
    public float explosionUpward = 1f;

    [Header("Цвета по attachId")]
    public AttachIdColorMapping[] attachIdColorMappings;

    private HashSet<AssemblyPart> _assemblyParts = new HashSet<AssemblyPart>();
    private bool _assemblyStarted = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        foreach (var p in allParts)
            if (p != null) p.SetAllAttachPointVisualsVisible(false);
    }

    // ── PUBLIC API ──────────────────────────────────────────

    public void OnSuspendButtonPressed()
    {
        if (_assemblyStarted) return; // уже есть основа — игнорируем

        AssemblyPart heldPart = GetHeldPart();
        if (heldPart == null)
        {
            Debug.Log("[AssemblyManager] Нет детали в руках.");
            return;
        }

        heldPart.SuspendInPlace();
        _assemblyParts.Add(heldPart);
        _assemblyStarted = true;

        // Открыть сокеты для всех attach points первой детали
        AssemblySocketManager.Instance?.OpenSocketsForPart(heldPart);

        // Показать совместимые визуалы на свободных деталях
        RefreshFreePartVisuals();

        Debug.Log($"[AssemblyManager] Основа сборки: {heldPart.name}");
    }
    public void OnPartAttached(AssemblyPart part, string usedAttachId, AssemblySocket socket, AttachPointData partAp)
    {
        if (_assemblyParts.Contains(part)) return;

        part.AttachToSocket(socket.transform, partAp);
        _assemblyParts.Add(part);

        // Уничтожить именно этот сокет
        AssemblySocketManager.Instance?.DestroySocketInstance(socket);

        // Открыть сокеты для оставшихся точек присоединённой детали
        AssemblySocketManager.Instance?.OpenSocketsForPart(part, excludeId: usedAttachId);

        RefreshFreePartVisuals();

        Debug.Log($"[AssemblyManager] Присоединена: {part.name}. В сборке: {_assemblyParts.Count}");
    }
    public void OnDisassembleButtonPressed()
    {
        StartCoroutine(DisassembleRoutine());
    }
    public Color GetColorForAttachId(string id)
    {
        foreach (var m in attachIdColorMappings)
            if (m.attachId == id) return m.color;
        return Color.white;
    }

    // Legacy compatibility
    public Color GetColorForTag(string tag) => GetColorForAttachId(tag);

    // ── PRIVATE ─────────────────────────────────────────────
    private void RefreshFreePartVisuals()
    {
        if (AssemblySocketManager.Instance == null) return;
        var openIds = AssemblySocketManager.Instance.GetOpenSocketIds();

        foreach (var part in allParts)
        {
            if (part == null || _assemblyParts.Contains(part)) continue;

            part.SetAllAttachPointVisualsVisible(false);

            foreach (var ap in part.attachPoints)
            {
                if (string.IsNullOrEmpty(ap.attachId)) continue;
                if (!openIds.Contains(ap.attachId)) continue;

                part.ShowAttachPointVisual(ap.attachId, true);

                // Применить цвет по attachId
                if (ap.visual != null)
                {
                    Color c = GetColorForAttachId(ap.attachId);
                    foreach (var r in ap.visual.GetComponentsInChildren<Renderer>())
                        r.material.color = c;
                }
            }
        }
    }
    private AssemblyPart GetHeldPart()
    {
        foreach (var part in allParts)
            if (part != null && part.IsBeingHeld) return part;
        return null;
    }
    private IEnumerator DisassembleRoutine()
    {
        AssemblySocketManager.Instance?.DestroyAllRuntimeSockets();
        foreach (var p in allParts)
            if (p != null) p.SetAllAttachPointVisualsVisible(false);

        Vector3 center = Vector3.zero;
        var list = new List<AssemblyPart>(_assemblyParts);

        if (list.Count > 0)
        {
            foreach (var p in list) center += p.transform.position;
            center /= list.Count;
        }

        foreach (var part in list)
        {
            if (part == null) continue;
            part.Detach();
            yield return new WaitForSeconds(0.05f);
            var rb = part.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.AddExplosionForce(explosionForce, center, explosionRadius, explosionUpward, ForceMode.Impulse);
            }
        }

        _assemblyParts.Clear();
        _assemblyStarted = false;
        Debug.Log("[AssemblyManager] Разобрано.");
    }
}

[System.Serializable]
public class AttachIdColorMapping
{
    public string attachId;
    public Color color = Color.white;
}