using System;
using Microsoft.UI.Xaml;

namespace TransitionsGallery.Motion;

/// <summary>
/// A tick loop that runs ONLY while its host is on (or near) screen, for continuous Skia demos
/// (shimmer, gradient). Ticks come from the shared 30fps <see cref="LoopClock"/> timer — never
/// from CompositionTarget.Rendering, which would hold the compositor at a permanent 60fps even
/// while idle. Visibility comes from <see cref="ViewportGate"/> (ScrollViewer-computed, because
/// EffectiveViewportChanged lies on this Uno version); reduced-motion is gated via
/// <see cref="Reduced"/>. The callback receives a monotonic timestamp for time-based phase math.
/// </summary>
public sealed class FrameLoop
{
    private readonly Action<TimeSpan> _onTick;
    private readonly ViewportGate _gate;
    private bool _loaded;
    private bool _enabled = true;
    private bool _subscribed;

    public FrameLoop(FrameworkElement host, Action<TimeSpan> onTick)
    {
        _onTick = onTick;
        _gate = new ViewportGate(host, Update);
        host.Loaded += (_, _) => { _loaded = true; Update(); };
        host.Unloaded += (_, _) => { _loaded = false; Update(); };
    }

    /// <summary>App-state switch on top of the visibility/reduced-motion gates — e.g. a skeleton
    /// pulse that should stop while the revealed content is showing.</summary>
    public bool Enabled
    {
        get => _enabled;
        set { _enabled = value; Update(); }
    }

    private void Update()
    {
        bool run = _enabled && _loaded && _gate.IsVisible && Reduced.AnimationsEnabled;
        if (run && !_subscribed) { LoopClock.Subscribe(_onTick); _subscribed = true; }
        else if (!run && _subscribed) { LoopClock.Unsubscribe(_onTick); _subscribed = false; }
    }
}
