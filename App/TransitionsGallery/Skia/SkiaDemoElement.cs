using System;
using Microsoft.UI.Xaml;
using SkiaSharp;
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Transitions;

namespace TransitionsGallery.Skia;

/// <summary>
/// Base for every one-shot Skia demo: owns the demo's <see cref="Animator"/> (pre-wired to
/// <see cref="Redraw"/>) and can mint extra animators for multi-phase choreography.
/// Pass <c>playOnLoaded: true</c> to run the entrance once the element is in the tree —
/// deferred one beat (400ms) so the card entrances land before the exhibits start. Replay
/// calls Play() directly and is never delayed.
///
/// Rendering is picture-cached: on the Skia renderer ANY on-screen animation redraws the whole
/// window, so a settled demo would otherwise re-execute its draw code (text shaping included)
/// every frame a neighbouring loop is running. While this demo's own state changes it draws
/// live; once settled, the next window redraw records one <see cref="SKPicture"/> and every
/// redraw after that is a cheap op-replay until <see cref="Redraw"/> marks new state.
/// </summary>
public abstract class SkiaDemoElement : SKCanvasElement
{
    private readonly DispatcherTimer? _firstPlay;
    private SKPicture? _settled;
    private SKSize _settledSize;
    private bool _dirty = true;

    protected SkiaDemoElement(bool playOnLoaded = false)
    {
        Anim = CreateAnimator();
        if (playOnLoaded)
        {
            _firstPlay = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _firstPlay.Tick += (_, _) => { _firstPlay!.Stop(); (this as ITransitionDemo)?.Play(); };
            Loaded += (_, _) => { _firstPlay.Stop(); _firstPlay.Start(); };
        }
    }

    /// <summary>The demo's primary animator.</summary>
    protected Animator Anim { get; }

    /// <summary>Extra animator on the same invalidate target, for out/in phase pairs.</summary>
    protected Animator CreateAnimator() => new(Redraw);

    /// <summary>Animated state changed: invalidate the settled cache and request a frame.
    /// Demos call this instead of Invalidate so the cache stays honest.</summary>
    protected void Redraw()
    {
        _dirty = true;
        Invalidate();
    }

    protected sealed override void RenderOverride(SKCanvas canvas, Size area)
    {
        var size = new SKSize((float)area.Width, (float)area.Height);

        if (_dirty)
        {
            // Mid-animation: draw live, drop the stale settled frame.
            _settled?.Dispose();
            _settled = null;
            _dirty = false;
            Render(canvas, area);
            return;
        }

        if (_settled == null || _settledSize != size)
        {
            using var recorder = new SKPictureRecorder();
            var recording = recorder.BeginRecording(new SKRect(0, 0, size.Width, size.Height));
            Render(recording, area);
            _settled = recorder.EndRecording();
            _settledSize = size;
        }

        canvas.DrawPicture(_settled);
    }

    /// <summary>Draw the demo. Runs live while animating; runs once into the settled cache at rest.</summary>
    protected abstract void Render(SKCanvas canvas, Size area);
}
