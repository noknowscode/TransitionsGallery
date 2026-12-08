using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;

namespace TransitionsGallery.Motion;

/// <summary>
/// One vsync-aligned frame tick shared by every live animation. <see cref="CompositionTarget.Rendering"/>
/// fires once per composition frame — unlike a DispatcherTimer, which drifts off the render clock and
/// congests the dispatcher queue when many run at once (the source of the multi-tile stutter). Subscribers
/// are ref-counted: the Rendering hook is attached only while at least one animation is live, so an idle
/// gallery costs nothing. All callbacks receive the same frame timestamp, so every demo advances in lock-step.
/// </summary>
public static class FrameClock
{
    private static readonly List<Action<TimeSpan>> _subs = new();
    private static Action<TimeSpan>[] _frame = Array.Empty<Action<TimeSpan>>();
    private static bool _dirty;
    private static bool _hooked;

    public static void Subscribe(Action<TimeSpan> onFrame)
    {
        if (_subs.Contains(onFrame)) return;
        _subs.Add(onFrame);
        _dirty = true;
        if (!_hooked)
        {
            CompositionTarget.Rendering += OnRendering;
            _hooked = true;
        }
    }

    public static void Unsubscribe(Action<TimeSpan> onFrame)
    {
        if (!_subs.Remove(onFrame)) return;
        _dirty = true;
        if (_subs.Count == 0 && _hooked)
        {
            CompositionTarget.Rendering -= OnRendering;
            _hooked = false;
        }
    }

    private static void OnRendering(object? sender, object e)
    {
        // Snapshot only when membership changed, so a callback may (un)subscribe mid-frame without
        // mutating the list we are iterating, and steady-state frames allocate nothing.
        if (_dirty) { _frame = _subs.ToArray(); _dirty = false; }
        var time = (e as RenderingEventArgs)?.RenderingTime ?? default;
        foreach (var cb in _frame) cb(time);
    }
}
