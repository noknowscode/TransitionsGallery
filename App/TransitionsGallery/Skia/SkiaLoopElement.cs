using System;
using Uno.WinUI.Graphics2DSK;
using TransitionsGallery.Motion;

namespace TransitionsGallery.Skia;

/// <summary>
/// Base for the continuous demos (shimmer, gradient sweeps): a viewport-gated <see cref="FrameLoop"/>
/// that exposes the loop position as <see cref="Phase"/> (0..1 over <c>periodMs</c>). Replay calls
/// <see cref="Restart"/> to re-zero the phase on the next frame.
/// </summary>
public abstract class SkiaLoopElement : SKCanvasElement
{
    private readonly double _periodMs;
#pragma warning disable IDE0052 // the loop lives exactly as long as this element — the field is the ownership
    private readonly FrameLoop _loop;
#pragma warning restore IDE0052
    private TimeSpan _start;
    private bool _hasStart;

    protected SkiaLoopElement(double periodMs)
    {
        _periodMs = periodMs;
        _loop = new FrameLoop(this, Tick);
    }

    /// <summary>Loop position in [0,1) — advances on the shared vsync clock while on-screen.</summary>
    protected float Phase { get; private set; }

    /// <summary>Re-zero the phase on the next frame (the Replay affordance).</summary>
    public void Restart() => _hasStart = false;

    private void Tick(TimeSpan now)
    {
        if (!_hasStart) { _start = now; _hasStart = true; }
        double elapsed = (now - _start).TotalMilliseconds;
        Phase = (float)((elapsed % _periodMs) / _periodMs);
        Invalidate();
    }
}
