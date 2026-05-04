using UnityEngine;
using TMPro;
using System.Collections.Generic;

[System.Serializable]
public class CalloutTextVariant
{
    public string key;
    public string text;
}
public enum CalloutID
{
    // Right Controller
    Right_Primary,
    Right_Secondary,
    Right_Joystick,
    Right_Grab,

    // Left Controller
    Left_Primary,
    Left_Secondary,
    Left_Joysticke,
    Left_Grab,

    Left_Menu,
}
[System.Serializable]
public class CalloutItem
{
    public CalloutID id;
    public GameObject root;
    public TMP_Text text;

    [Header("Text Variants")]
    public List<CalloutTextVariant> variants = new List<CalloutTextVariant>();
    private CanvasGroup _canvasGroup;
    private Dictionary<string, string> _lookup;

    public void Init()
    {
        _lookup = new Dictionary<string, string>();

        foreach (var v in variants)
        {
            if (!_lookup.ContainsKey(v.key))
                _lookup.Add(v.key, v.text);
        }
        if (root != null)
            _canvasGroup = root.GetComponentInChildren<CanvasGroup>(includeInactive: true);
    }

    public void SetActive(bool state)
    {
        if (root == null) return;
        root.SetActive(state);
    }
    public void SetText(string value)
    {
        if (text != null)
            text.text = value;
    }
    public void SetVariant(string key)
    {
        if (_lookup != null && _lookup.TryGetValue(key, out var value))
        {
            SetText(value);
        }
        else
        {
            Debug.LogWarning($"[CalloutItem] Variant '{key}' not found for {id}");
        }
    }
}
