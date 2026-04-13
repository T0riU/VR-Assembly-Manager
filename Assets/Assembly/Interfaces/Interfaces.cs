using System;
using System.Collections.Generic;
using UnityEngine;
// IPartBehaviour.cs
// Any object that can be grabbed, frozen in air, and snapped.
// VRPartBehaviour implements this. You could swap in a desktop version
// without touching AssemblyController. → Dependency Inversion Principle.
public interface IPartBehaviour
{
    int OrderIndex { get; set; }
    bool IsPlaced { get; }
    void SnapTo(UnityEngine.Transform target);
    int PartIndex { get; }
}

// ISnapPointProvider.cs
// Anything that exposes and can modify the snap-point transform data.
public interface ISnapPointProvider
{
    Transform SnapTransform { get; }
    bool IsInSnapEditMode { get; }
    int SnapPointCount { get; }
    int ActiveIndex { get; }
    List<string> GetSnapPointLabels();
    void AddSnapPoint();
    void DeleteActiveSnapPoint();
    void SetActiveIndex(int index);
    void EnterSnapEditMode();
}

// IHighlightable.cs
// Pure visual concern. Swap MaterialHighlight for OutlineHighlight any time.
public interface IHighlightable
{
    void SetHighlight(bool on);
    void FlashError();
    void SetDeleteHighlight(bool on);
}
// IAssemblyController.cs
// The orchestrator. Nothing depends on the concrete class.
public interface IAssemblyController
{
    void TrySnap(IPartBehaviour part);
    void ReportError(IPartBehaviour part);
    void SetAssemblyOrder(List<IPartBehaviour> ordered);
    void StartAssembly();
}

// IInputHandler.cs
// Decouples button events from the code that reacts to them.
// XRIInputHandler implements this for Quest. A keyboard version works for PC testing.
public interface IInputHandler
{
    event Action OnFreezePressed;
    event Action OnSnapEditPressed;
    event Action OnParametersPressed;
    event Action OnStartAssemblyPressed;
    event Action OnJoystickClick;
    event Action OnAddSnapPoint;
    event Action OnDeleteSnapPoint;
    Vector2 ParametersAxis { get;}
    Vector2 SnapEditAxis { get;}
}

// IStatsService.cs
public interface IStatsService
{
    int Errors { get; }
    int TotalAttempts { get; }
    float TotalTime { get; }
    void RecordSuccess();
    void RecordError();
    void Finish();
    void Reset();
}