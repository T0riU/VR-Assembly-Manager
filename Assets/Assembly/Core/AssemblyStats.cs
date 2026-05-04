using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// Tracks elapsed time and computes assembly quality metrics.
///
/// FORMULAS (from thesis):
///   C  = Ncorrect / Ntotal                           (2.5)
///   T  = 1                          if t <= topt
///        (tmax-t)/(tmax-topt)       if topt < t < tmax    (2.6)
///        0                          if t >= tmax
///   E  = max(0, 1 - ke * Ne)                         (2.7)
///   L  = 1 - (σt/tavg + kp*Npause)                   (2.8)
///   R  = wc*C + wt*T + we*E + wl*L                   (2.9)
///
/// PSEUDO-METRICS (approximations):
///   V  = Ns + Nc + Nd   (visibility)
///   I  = Na / Tt        (interactivity approximation)
///   D  = f(parts, connections, snapPoints) — assembly difficulty constant
/// </summary>
public class AssemblyStats : MonoBehaviour
{
    public static AssemblyStats Instance { get; private set; }

    // ── UI ────────────────────────────────────────────────────────────────────
    private TMP_Text _timerLabel;
    public TMP_Text GetTimerLabel() => _timerLabel;
    public void SetTimerLabel(TMP_Text value) => _timerLabel = value;

    // ── Timer ─────────────────────────────────────────────────────────────────
    public bool IsRunning { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public event Action<float> OnTimerStopped;

    // ── Scoring weights ───────────────────────────────────────────────────────
    [Header("Scoring Weights (must sum to 1)")]
    [Tooltip("wc — correctness weight")]
    public float weightCorrectness = 0.5f;
    [Tooltip("wt — time weight")]
    public float weightTime = 0.2f;
    [Tooltip("we — error weight")]
    public float weightError = 0.2f;
    [Tooltip("wl — cognitive load weight")]
    public float weightLoad = 0.1f;

    [Header("Time Thresholds (seconds)")]
    [Tooltip("topt — T=1 when elapsed <= topt")]
    public float optimalTime = 120f;
    [Tooltip("tmax — T=0 when elapsed >= tmax")]
    public float maxTime = 300f;

    [Header("Error & Load")]
    [Tooltip("ke — penalty per error (default 0.1)")]
    public float errorPenalty = 0.1f;
    [Tooltip("kp — pause penalty coefficient (default 0.1)")]
    public float pausePenaltyCoeff = 0.1f;
    [Tooltip("Pause threshold in seconds (default 5)")]
    public float pauseThreshold = 5f;

    [Header("Assembly Difficulty Weights")]
    [Tooltip("Weight of part count in difficulty formula")]
    public float diffWeightParts = 0.4f;
    [Tooltip("Weight of unique connection types")]
    public float diffWeightConnections = 0.35f;
    [Tooltip("Weight of average snap points per part")]
    public float diffWeightSnapPoints = 0.25f;
    [Tooltip("Part count considered max difficulty (scale reference)")]
    public int diffMaxParts = 20;
    [Tooltip("Unique connection types considered max difficulty")]
    public int diffMaxConnections = 10;
    [Tooltip("Avg snap points per part considered max difficulty")]
    public float diffMaxSnapPointsAvg = 4f;

    // ── Session state ─────────────────────────────────────────────────────────
    private int _totalSteps;
    private int _correctSteps;
    private int _errorCount;

    private float _lastActionTime;
    private readonly List<float> _actionIntervals = new List<float>();
    private int _pauseCount;

    private readonly List<string> _assemblyOrder = new List<string>();
    public IReadOnlyList<string> AssemblyOrder => _assemblyOrder;

    // ── Results (filled on StopTimer) ─────────────────────────────────────────
    public float ScoreCorrectness { get; private set; }   // C
    public float ScoreTime { get; private set; }   // T
    public float ScoreError { get; private set; }   // E
    public float ScoreLoad { get; private set; }   // L
    public float ScoreFinal { get; private set; }   // R

    // ── Assembly difficulty (set once at session start) ───────────────────────
    /// <summary>
    /// D in [1..5] — difficulty of the current assembly.
    /// Computed from structure, not from player performance.
    /// </summary>
    public float AssemblyDifficulty { get; private set; }
    public string DifficultyLabel { get; private set; } = "-";

    // ── Pseudo-metrics ────────────────────────────────────────────────────────
    /// <summary>V = Ns + Nc + Nd — snapshot, call when needed.</summary>
    public int VisibilityScore { get; private set; }
    /// <summary>I ≈ activeSockets / avgInterval — snapshot, call when needed.</summary>
    public float InteractivityScore { get; private set; }

    // ─────────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        if (!IsRunning) return;
        ElapsedSeconds += Time.deltaTime;
        UpdateLabel();
    }

    // ── Timer API ─────────────────────────────────────────────────────────────

    public void StartTimer()
    {
        IsRunning = true;
        _lastActionTime = ElapsedSeconds;
        Debug.Log("[AssemblyStats] Timer started.");
    }

    public void StopTimer()
    {
        if (!IsRunning) return;
        IsRunning = false;
        ComputeScores();
        Debug.Log($"[AssemblyStats] Stopped. t={FormatTime(ElapsedSeconds)} " +
                  $"C={ScoreCorrectness:F2} T={ScoreTime:F2} " +
                  $"E={ScoreError:F2} L={ScoreLoad:F2} R={ScoreFinal:F2} " +
                  $"D={AssemblyDifficulty:F1}({DifficultyLabel})");
        OnTimerStopped?.Invoke(ElapsedSeconds);
    }

    public void ResetTimer()
    {
        IsRunning = false;
        ElapsedSeconds = 0f;
        UpdateLabel();
        Debug.Log("[AssemblyStats] Timer reset.");
    }

    // ── Session reset ─────────────────────────────────────────────────────────

    public void ResetOrder()
    {
        _assemblyOrder.Clear();
        _totalSteps = 0;
        _correctSteps = 0;
        _errorCount = 0;
        _pauseCount = 0;
        _lastActionTime = 0f;
        _actionIntervals.Clear();

        ScoreCorrectness = 0f;
        ScoreTime = 0f;
        ScoreError = 0f;
        ScoreLoad = 0f;
        ScoreFinal = 0f;
        VisibilityScore = 0;
        InteractivityScore = 0f;

        Debug.Log("[AssemblyStats] Session data reset.");
    }

    // ── Difficulty (call once at assembly load) ───────────────────────────────

    /// <summary>
    /// Computes D in [1..5] from assembly structure.
    /// partCount        — total number of parts
    /// uniqueAttachIds  — number of unique connection types (attachId pairs)
    /// avgSnapPerPart   — average snap points per part
    ///
    /// D = 1 + 4 * (wd*partCount/maxParts + wc*connections/maxConn + ws*avg/maxAvg)
    /// normalized so D is always in [1..5].
    /// </summary>
    public void ComputeAssemblyDifficulty(int partCount,
                                          int uniqueAttachIds,
                                          float avgSnapPerPart)
    {
        float normParts = Mathf.Clamp01((float)partCount / Mathf.Max(1, diffMaxParts));
        float normConn = Mathf.Clamp01((float)uniqueAttachIds / Mathf.Max(1, diffMaxConnections));
        float normSnap = Mathf.Clamp01(avgSnapPerPart / Mathf.Max(0.001f, diffMaxSnapPointsAvg));

        // Normalize weights
        float wSum = diffWeightParts + diffWeightConnections + diffWeightSnapPoints;
        if (wSum < 0.001f) wSum = 1f;
        float wp = diffWeightParts / wSum;
        float wc = diffWeightConnections / wSum;
        float ws = diffWeightSnapPoints / wSum;

        float raw = wp * normParts + wc * normConn + ws * normSnap;  // [0..1]
        AssemblyDifficulty = 1f + 4f * raw;                           // [1..5]

        DifficultyLabel = AssemblyDifficulty switch
        {
            < 2f => "Дуже легко",
            < 3f => "Легко",
            < 3.5f => "Середньо",
            < 4.5f => "Складно",
            _ => "Дуже складно"
        };

        Debug.Log($"[AssemblyStats] Difficulty D={AssemblyDifficulty:F2} ({DifficultyLabel}) " +
                  $"parts={partCount} connections={uniqueAttachIds} avgSnap={avgSnapPerPart:F1}");
    }

    // ── Recording API ─────────────────────────────────────────────────────────

    /// <summary>
    /// Call when a part is attached.
    /// isCorrectOrder — true if this part had the lowest OrderIndex among free parts.
    /// </summary>
    public void RecordPartAttached(string partName, int orderIndex, bool isCorrectOrder)
    {
        RecordAction();

        _totalSteps++;
        if (isCorrectOrder) _correctSteps++;

        string mark = isCorrectOrder ? "✓" : "✗";
        string entry = $"{_assemblyOrder.Count + 1}. {mark} {partName} " +
                       $"(O{orderIndex}) @ {FormatTime(ElapsedSeconds)}";
        _assemblyOrder.Add(entry);
        Debug.Log($"[AssemblyStats] {entry}");
    }

    /// <summary>Call when player attempts wrong connection.</summary>
    public void RecordError()
    {
        _errorCount++;
        RecordAction();
        Debug.Log($"[AssemblyStats] Error #{_errorCount}");
    }

    /// <summary>Call on any meaningful player action to track rhythm.</summary>
    public void RecordAction()
    {
        if (!IsRunning) return;

        float interval = ElapsedSeconds - _lastActionTime;
        if (interval > 0f)
        {
            _actionIntervals.Add(interval);
            if (interval > pauseThreshold)
                _pauseCount++;
        }
        _lastActionTime = ElapsedSeconds;
    }

    // ── Pseudo-metrics snapshots ──────────────────────────────────────────────

    /// <summary>
    /// V = Ns + Nc + Nd
    /// Ns = assembledParts (shown process states)
    /// Nc = activeSockets  (controllable visual parameters)
    /// Nd = assembledParts (dynamic elements ≈ parts in assembly)
    /// </summary>
    public void UpdateVisibilityScore(int assembledParts, int activeSockets)
    {
        int Ns = assembledParts;
        int Nc = activeSockets;
        int Nd = assembledParts;
        VisibilityScore = Ns + Nc + Nd;
    }

    /// <summary>
    /// I ≈ Na_approx / Tt_approx
    /// Na_approx = activeSockets (unique actions available right now)
    /// Tt_approx = average action interval (response rhythm)
    /// </summary>
    public void UpdateInteractivityScore(int activeSockets)
    {
        if (_actionIntervals.Count == 0) { InteractivityScore = 0f; return; }
        float sum = 0f;
        foreach (float v in _actionIntervals) sum += v;
        float avgInterval = sum / _actionIntervals.Count;
        InteractivityScore = avgInterval > 0.001f ? activeSockets / avgInterval : 0f;
    }

    // ── Score computation ─────────────────────────────────────────────────────

    private void ComputeScores()
    {
        // C — correctness (2.5)
        ScoreCorrectness = _totalSteps > 0
            ? Mathf.Clamp01((float)_correctSteps / _totalSteps)
            : 0f;

        // T — time score (2.6)
        if (ElapsedSeconds <= optimalTime)
            ScoreTime = 1f;
        else if (ElapsedSeconds < maxTime)
            ScoreTime = (maxTime - ElapsedSeconds) / (maxTime - optimalTime);
        else
            ScoreTime = 0f;

        // E — error penalty (2.7)
        ScoreError = Mathf.Max(0f, 1f - errorPenalty * _errorCount);

        // L — cognitive load (2.8)
        ScoreLoad = ComputeCognitiveLoad();

        // Normalize weights
        float wSum = weightCorrectness + weightTime + weightError + weightLoad;
        if (wSum < 0.001f) wSum = 1f;
        float wc = weightCorrectness / wSum;
        float wt = weightTime / wSum;
        float we = weightError / wSum;
        float wl = weightLoad / wSum;

        // R — final score (2.9)
        ScoreFinal = Mathf.Clamp01(wc * ScoreCorrectness
                                 + wt * ScoreTime
                                 + we * ScoreError
                                 + wl * ScoreLoad);
    }

    /// <summary>L = 1 - (σt/tavg + kp*Npause)  clamped to [0,1]</summary>
    private float ComputeCognitiveLoad()
    {
        if (_actionIntervals.Count < 2) return 1f;

        float sum = 0f;
        foreach (float v in _actionIntervals) sum += v;
        float avg = sum / _actionIntervals.Count;
        if (avg < 0.001f) return 1f;

        float variance = 0f;
        foreach (float v in _actionIntervals)
            variance += (v - avg) * (v - avg);
        float stdDev = Mathf.Sqrt(variance / _actionIntervals.Count);

        return Mathf.Clamp01(1f - (stdDev / avg + pausePenaltyCoeff * _pauseCount));
    }

    // ── Difficulty recommendation (pseudo-D) ──────────────────────────────────

    /// <summary>
    /// Based on R and L, suggests next step — does NOT change gameplay.
    /// Maps to table 2.1 from thesis.
    /// </summary>
    public string GetDifficultyRecommendation()
    {
        if (!IsRunning && ScoreFinal == 0f)
            return "-";

        float r = ScoreFinal;
        float l = ScoreLoad;

        if (r > 0.9f && l > 0.8f) return "Відмінно — спробуй складнішу збірку (+1)";
        else if (r > 0.8f && l < 0.6f) return "Добре, але було важко — повтори (0)";
        else if (r >= 0.6f) return "Задовільно — повтори цей рівень (0)";
        else return "Складно — спробуй простішу збірку (-1)";
    }

    // ── Summary ───────────────────────────────────────────────────────────────

    public string GetSummary()
    {
        return $"Час:        {FormatTime(ElapsedSeconds)}\n" +
               $"Складність: {AssemblyDifficulty:F1}/5 ({DifficultyLabel})\n" +
               $"Оцінка:     {ScoreFinal * 100f:F0}%\n" +
               $"  Точність  : {ScoreCorrectness * 100f:F0}%\n" +
               $"  Час       : {ScoreTime * 100f:F0}%\n" +
               $"  Помилки   : {ScoreError * 100f:F0}%\n" +
               $"  Навант.   : {ScoreLoad * 100f:F0}%\n" +
               $"Помилок: {_errorCount}  |  Деталі: {_correctSteps}/{_totalSteps}\n" +
               $"Рекомендація: {GetDifficultyRecommendation()}\n" +
               $"Видимість (V): {VisibilityScore}  |  " +
               $"Інтерактивність (I): {InteractivityScore:F2}";
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void UpdateLabel()
    {
        if (_timerLabel != null)
            _timerLabel.text = FormatTime(ElapsedSeconds);
    }

    public static string FormatTime(float seconds)
    {
        int h = (int)(seconds / 3600);
        int m = (int)(seconds % 3600 / 60);
        int s = (int)(seconds % 60);
        return h > 0 ? $"{h:D2}:{m:D2}:{s:D2}" : $"{m:D2}:{s:D2}";
    }
}