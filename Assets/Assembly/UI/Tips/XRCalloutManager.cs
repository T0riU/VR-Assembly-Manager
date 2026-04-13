using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class XRCalloutManager : MonoBehaviour
{
    public static XRCalloutManager Instance;

    [Header("Global Switch")]
    public bool enableAll = true;

    [Header("UI Toggle Button (как Delete Mode)")]
    [Tooltip("Кнопка в UI для переключения видимости всех Tooltip-ов")]
    public Button toggleCalloutsButton;

    [Header("All Callouts")]
    public List<CalloutItem> callouts = new List<CalloutItem>();

    private Dictionary<CalloutID, CalloutItem> _lookup;
    private Image _toggleButtonImage;
    private string _lastKey = AssemblySettings.CalloutKeyNone;

    // ─── Lifecycle ────────────────────────────────────────────────────────────
    void Awake()
    {
        Instance = this;
        _lookup = new Dictionary<CalloutID, CalloutItem>();
        foreach (var c in callouts)
        {
            c.Init();
            if (!_lookup.ContainsKey(c.id))
                _lookup.Add(c.id, c);
        }
    }

    private void Start()
    {
        ApplyGlobalState();

        ShowAllWithKey(_lastKey);

        if (toggleCalloutsButton != null)
        {
            _toggleButtonImage = toggleCalloutsButton.GetComponent<Image>();
            toggleCalloutsButton.onClick.AddListener(ToggleCalloutsVisibility);
            RefreshToggleButtonVisual();
        }

        var settings = PartRegistry.Instance?.GetDefaultSettings();
        if (settings?.toggleCalloutsAction != null)
        {
            settings.toggleCalloutsAction.action.performed += OnToggleCalloutsAction;
            settings.toggleCalloutsAction.action.Enable();
            Debug.Log("[XRCalloutManager] toggleCalloutsAction bound.");
        }
    }

    private void OnDestroy()
    {
        var settings = PartRegistry.Instance?.GetDefaultSettings();
        if (settings?.toggleCalloutsAction != null)
            settings.toggleCalloutsAction.action.performed -= OnToggleCalloutsAction;

        if (toggleCalloutsButton != null)
            toggleCalloutsButton.onClick.RemoveListener(ToggleCalloutsVisibility);
    }

    // ─── Toggle Callouts ──────────────────────────────────────────────────────
    private void OnToggleCalloutsAction(InputAction.CallbackContext ctx)
    {
        Debug.LogWarning("[XRCalloutManager] toggleCalloutsAction controller button pressed.");
        ToggleCalloutsVisibility();
    }

    public void ToggleCalloutsVisibility()
    {
        enableAll = !enableAll;
        Debug.Log($"[XRCalloutManager] Tooltips visibility → {enableAll}");
        ApplyGlobalState();
        RefreshToggleButtonVisual();
    }

    private void ApplyGlobalState()
    {
        if (!enableAll)
            HideAllImmediate();
        else
            ShowAllWithKey(_lastKey);
    }

    private void RefreshToggleButtonVisual()
    {
        if (_toggleButtonImage == null) return;
        _toggleButtonImage.fillCenter = enableAll;
    }

    // ─── Basic ────────────────────────────────────────────────────────────────
    public void Show(CalloutID id)
    {
        if (!enableAll) return;
        if (_lookup.TryGetValue(id, out var c))
            c.SetActive(true);
    }

    public void Hide(CalloutID id)
    {
        if (_lookup.TryGetValue(id, out var c))
            c.SetActive(false);
    }

    public void HideAll()
    {
        if (!enableAll) return; // уже скрыты через ApplyGlobalState
        HideAllImmediate();
    }

    private void HideAllImmediate()
    {
        foreach (var c in callouts)
            c.SetActive(false);
    }

    public void SetGlobal(bool state)
    {
        enableAll = state;
        ApplyGlobalState();
        RefreshToggleButtonVisual();
    }

    // ─── Text Control ─────────────────────────────────────────────────────────
    public void SetText(CalloutID id, string text)
    {
        if (_lookup.TryGetValue(id, out var c))
            c.SetText(text);
    }

    public void SetVariant(CalloutID id, string key)
    {
        if (_lookup.TryGetValue(id, out var c))
            c.SetVariant(key);
    }

    public void ShowWithVariant(CalloutID id, string key)
    {
        if (!enableAll) return;
        if (_lookup.TryGetValue(id, out var c))
        {
            c.SetVariant(key);
            c.SetActive(true);
        }
    }

    public void ShowOnlyWithVariant(string key, params CalloutID[] ids)
    {
        HideAllImmediate();
        if (!enableAll) return;
        foreach (var id in ids)
            ShowWithVariant(id, key);
    }

    public void ShowAllWithKey(string key)
    {
        _lastKey = key;

        if (!enableAll)
        {
            HideAllImmediate();
            return;
        }

        bool hideAll = string.IsNullOrEmpty(key);
        foreach (var c in callouts)
        {
            if (hideAll)
            {
                c.SetActive(false);
                continue;
            }
            bool hasVariant = c.variants.Exists(v => v.key == key);
            if (hasVariant)
            {
                c.SetVariant(key);
                c.SetActive(true);
            }
            else
            {
                c.SetActive(false);
            }
        }
        Debug.Log($"[XRCalloutManager] ShowAllWithKey('{key}')");
    }
}