using UnityEngine;

// Single Responsibility: only tracks session statistics.
// Implements IStatsService so it can be mocked in tests or swapped for a network version.

public class StatsService : MonoBehaviour, IStatsService
{
    public int Errors { get; private set; }
    public int TotalAttempts { get; private set; }
    public float TotalTime { get; private set; }
    private float _startTime;

    public void Reset()
    {
        Errors = 0; TotalAttempts = 0; TotalTime = 0f;
        _startTime = Time.time;
    }

    public void RecordSuccess() => TotalAttempts++;
    public void RecordError() { Errors++; TotalAttempts++; }
    public void Finish() => TotalTime = Time.time - _startTime;
}