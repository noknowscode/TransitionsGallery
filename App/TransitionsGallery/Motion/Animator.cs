using System;
using System.Collections.Generic;

namespace TransitionsGallery.Motion;

/// <summary>One tweened value: From→To over Duration after Delay, eased, written via Apply.</summary>
public sealed class Track
{
    public double From;
    public double To;
    public double DelayMs;
    public double DurationMs;
    public CubicBezier Ease = CubicBezier.SmoothOut;
    public Action<double> Apply = _ => { };

    /// <summary>
    /// When true the track writes nothing until its delay elapses. Required for the second leg
    /// of a chained sequence on one value (dip → settle): without it the delayed leg pins the
    /// value to its From for the whole delay, clamping the first leg's tween.
    /// </summary>
    public bool ChainAfterDelay;

    public double EndMs => DelayMs + DurationMs;

    public void Evaluate(double elapsedMs)
    {
        double local = (elapsedMs - DelayMs) / DurationMs;
        if (local <= 0) { if (!ChainAfterDelay) Apply(From); return; }
        if (local >= 1) { Apply(To); return; }
        Apply(From + (To - From) * Ease.Ease(local));
    }
}

/// <summary>
/// Drives a set of <see cref="Track"/>s off the shared vsync <see cref="FrameClock"/> and invalidates the
/// target each frame. Skia's RenderOverride only re-runs on Invalidate(), so animation state is mutated on
/// the UI thread here, then a redraw is requested. Elapsed time comes from the compositor's frame timestamp
/// (monotonic, sub-millisecond), which is smoother than a DispatcherTimer's ~16ms best-effort ticks.
/// </summary>
public sealed class Animator
{
    private readonly Action _invalidate;
    private readonly Action<TimeSpan> _onFrame;
    private List<Track> _tracks = new();
    private TimeSpan _start;
    private bool _hasStart;
    private double _totalMs;
    private bool _running;

    public event Action? Completed;

    public Animator(Action invalidate)
    {
        _invalidate = invalidate;
        _onFrame = OnFrame;
    }

    public bool IsRunning => _running;

    public void Start(IEnumerable<Track> tracks)
    {
        Stop();
        _tracks = new List<Track>(tracks);
        _totalMs = 0;
        foreach (var t in _tracks) _totalMs = Math.Max(_totalMs, t.EndMs);
        _hasStart = false;   // first frame captures the start timestamp
        // apply frame 0 immediately so there is no flash of the previous state
        foreach (var t in _tracks) t.Evaluate(0);
        _invalidate();
        _running = true;
        FrameClock.Subscribe(_onFrame);
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        FrameClock.Unsubscribe(_onFrame);
    }

    private void OnFrame(TimeSpan now)
    {
        if (!_hasStart) { _start = now; _hasStart = true; }
        double elapsed = (now - _start).TotalMilliseconds;
        foreach (var t in _tracks) t.Evaluate(elapsed);
        _invalidate();

        if (elapsed >= _totalMs)
        {
            Stop();
            Completed?.Invoke();
        }
    }
}
