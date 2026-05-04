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
    public virtual void OnShow() { }
    public virtual void OnHide() { }

    public void Show() { gameObject.SetActive(true); OnShow(); }
    public void Hide() { OnHide(); gameObject.SetActive(false); }
}