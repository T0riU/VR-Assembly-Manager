using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Base class for every UI screen.
/// Each screen is a single panel (GameObject). The UINavigator shows/hides them.
/// </summary>
public abstract class UIScreen : MonoBehaviour
{
    /// <summary>Called by UINavigator just before this screen becomes visible.</summary>
    public virtual void OnShow() { }

    /// <summary>Called by UINavigator just before this screen is hidden.</summary>
    public virtual void OnHide() { }

    public void Show() { gameObject.SetActive(true); OnShow(); }
    public void Hide() { OnHide(); gameObject.SetActive(false); }
}