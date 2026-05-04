using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UINavigator : MonoBehaviour
{
    public static UINavigator Instance { get; private set; }

    [Header("Screens — assign the panel GameObjects in Inspector")]
    public MainMenuScreen mainMenu;
    public SettingsMenuScreen settingsMenu;
    public AssemblyShopScreen assemblyShopMenu;

    private readonly Stack<UIScreen> _history = new();
    private UIScreen _current;
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        mainMenu?.Hide();
        settingsMenu?.Hide();
        assemblyShopMenu?.Hide();

        GoTo(mainMenu);
    }
    public void GoTo(UIScreen screen)
    {
        if (screen == null) return;
        if (AppModeManager.Instance != null && !AppModeManager.Instance.IsMenu)
        {
            Debug.LogWarning($"[UINavigator] GoTo({screen.GetType().Name}) blocked — not in Menu mode.");
            return;
        }
        MenuModeManager.Instance?.SetMenuRootVisible(true);
        if (_current != null)
        {
            _current.Hide();
            _history.Push(_current);
        }
        _current = screen;
        _current.Show();
    }
    public void GoBack()
    {
        if (_history.Count == 0) { Debug.LogWarning("[UINavigator] GoBack — stack empty."); return; }
        _current?.Hide();
        _current = _history.Pop();
        _current.Show();
        Debug.Log($"[UINavigator] ← {_current.GetType().Name}");
    }
    public void HideAll()
    {
        _current?.Hide();
        MenuModeManager.Instance?.SetMenuRootVisible(false);
    }

    public void ShowCurrent()
    {
        MenuModeManager.Instance?.SetMenuRootVisible(true);
        if (_current != null)
            _current.Show();
        else
            GoTo(mainMenu);
    }
    public void GoToMainMenu()
    {
        _current?.Hide();
        _history.Clear();
        _current = mainMenu;
        _current?.Show();
    }
}