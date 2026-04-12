using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PrefabGridItemUI : MonoBehaviour
{
    [Header("Refs")]
    public Image background;   // на root
    public TMP_Text label;
    public Button addButton;

    private int _id;

    public void Init(PrefabItem data, int id)
    {
        _id = id;

        if (background) background.sprite = data.icon;
        if (label) label.text = data.displayName;

        addButton.onClick.RemoveAllListeners();
        addButton.onClick.AddListener(OnAddClicked);
    }

    void OnAddClicked()
    {
        Debug.LogWarning($"[Item] Add clicked ID = {_id}");
    }
}