using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.UI.Xaml;

namespace TransitionsGallery.Motion;

/// <summary>
/// The shared tick source for CONTINUOUS decorative loops, deliberately built on a 30fps
/// DispatcherTimer instead of <see cref="FrameClock"/>: a CompositionTarget.Rendering
/// subscription forces the compositor to produce frames at display refresh for as long as it is
/// held (probe-measured: 3 idle loop subscriptions = a permanent 60fps pump at ~50-65% of a
/// core), while a timer only costs a frame when a tick actually invalidates something. 30fps is
/// indistinguishable for multi-second gradient washes, and every subscriber shares the same
/// pulse so concurrent loops coalesce their invalidations into the same frame.
/// </summary>
public static class LoopClock
{
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static readonly List<Action<TimeSpan>> _subs = new();
    private static Action<TimeSpan>[] _tick = Array.Empty<Action<TimeSpan>>();
    private static bool _dirty;
    private static DispatcherTimer? _timer;

    public static void Subscribe(Action<TimeSpan> onTick)
    {
        if (_subs.Contains(onTick)) return;
        _subs.Add(onTick);
        _dirty = true;
        if (_timer == null)
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _timer.Tick += OnTick;
        }
        if (!_timer.IsEnabled) _timer.Start();
    }

    public static void Unsubscribe(Action<TimeSpan> onTick)
    {
        if (!_subs.Remove(onTick)) return;
        _dirty = true;
        if (_subs.Count == 0) _timer?.Stop();
    }

    private static void OnTick(object? sender, object e)
    {
        if (_dirty) { _tick = _subs.ToArray(); _dirty = false; }
        var now = Clock.Elapsed;
        foreach (var cb in _tick) cb(now);
    }
}
