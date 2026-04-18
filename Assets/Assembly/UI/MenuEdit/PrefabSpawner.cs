using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PrefabSpawner : MonoBehaviour
{
    public static PrefabSpawner Instance { get; private set; }
    [Tooltip("The camera / XR rig head used to determine spawn position and forward direction. " +
             "Leave null to fall back to Camera.main.")]
    public Transform playerHead;

    private AssemblySettings _settings;
    private Transform _partsParent;
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
    }

    private void Start()
    {
        _settings = PartRegistry.Instance?.GetDefaultSettings();
        if (_settings == null)
        {
            Debug.LogError("[PrefabSpawner] Could not retrieve AssemblySettings.");
            return;
        }

        // Locate the Parts parent once.
        var partsGO = GameObject.FindWithTag(_settings.partsParentTag);
        if (partsGO != null)
        {
            _partsParent = partsGO.transform;
        }
        else
        {
            Debug.LogWarning($"[PrefabSpawner] No GameObject with tag '{_settings.partsParentTag}' found. " +
                             "Parts will be spawned at the scene root. " +
                             "Create an empty GameObject and assign the tag, or update AssemblySettings.partsParentTag.");
        }

        if (playerHead == null)
            playerHead = Camera.main?.transform;

        if (playerHead == null)
            Debug.LogError("[PrefabSpawner] playerHead is null and no Camera.main found. Assign it in the Inspector.");
    }
    public void Spawn(PrefabItem item)
    {
        if (item?.prefab == null)
        {
            Debug.LogError("[PrefabSpawner] Spawn called with null item or prefab.");
            return;
        }
        if (playerHead == null)
        {
            Debug.LogError("[PrefabSpawner] Cannot spawn — playerHead is null.");
            return;
        }

        float dist = _settings != null ? _settings.spawnDistance : 0.5f;

        float yaw = playerHead.eulerAngles.y;
        Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        Vector3 basePos = playerHead.position + forward * dist;
        basePos.y = playerHead.position.y;

        Vector3 randomOffset = new Vector3(
            Random.Range(-_settings.spawnHorizontalSpread, _settings.spawnHorizontalSpread),
            Random.Range(-_settings.spawnVerticalSpread, _settings.spawnVerticalSpread),
            Random.Range(-_settings.spawnHorizontalSpread, _settings.spawnHorizontalSpread)
        );

        Vector3 spawnPos = basePos + randomOffset;

        var go = Instantiate(item.prefab, spawnPos, Quaternion.identity, _partsParent);
        go.name = item.displayName;
        PartLabelManager.Instance?.RebuildOrder();
        Debug.Log($"[PrefabSpawner] Spawned '{item.displayName}' at {spawnPos} yaw={yaw:F1} " +
                  $"(parent={(_partsParent != null ? _partsParent.name : "scene root")}).");
    }
}