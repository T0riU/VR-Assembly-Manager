using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class PrefabGridItemUI : MonoBehaviour
{
    [Header("Refs")]
    public Image background;
    public TMP_Text label;
    public Button addButton;

    private PrefabItem _data;

    public void Init(PrefabItem data, int id)
    {
        _data = data;

        if (background != null) background.sprite = data.icon;
        if (label != null) label.text = data.displayName;

        addButton.onClick.RemoveAllListeners();
        addButton.onClick.AddListener(OnAddClicked);

        Debug.Log($"[PrefabGridItemUI] Initialized id={id} name='{data.displayName}'");
    }

    private void OnAddClicked()
    {
        Debug.Log($"[PrefabGridItemUI] Add clicked: '{_data?.displayName}'");

        if (PrefabSpawner.Instance == null)
        {
            Debug.LogError("[PrefabGridItemUI] PrefabSpawner.Instance is null — add PrefabSpawner to the scene.");
            return;
        }

        PrefabSpawner.Instance.Spawn(_data);
    }
}