using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AssemblyGridItemUI : MonoBehaviour
{
    [Header("Refs")]
    public Image background;
    public TMP_Text nameLabel;
    public Button editButton;
    public Button playButton;
    public Button deleteButton;

    private string _assemblyName;

    public void Init(
        string assemblyName,
        Sprite thumbnail,
        string infoText,
        Action<string> onEdit,
        Action<string> onPlay,
        Action onDelete)
    {
        _assemblyName = assemblyName;

        if (background != null) background.sprite = thumbnail;
        if (nameLabel != null) nameLabel.text = assemblyName;

        editButton?.onClick.RemoveAllListeners();
        editButton?.onClick.AddListener(() => onEdit?.Invoke(_assemblyName));

        playButton?.onClick.RemoveAllListeners();
        playButton?.onClick.AddListener(() => onPlay?.Invoke(_assemblyName));

        deleteButton?.onClick.RemoveAllListeners();
        deleteButton?.onClick.AddListener(() => onDelete?.Invoke());
    }
}