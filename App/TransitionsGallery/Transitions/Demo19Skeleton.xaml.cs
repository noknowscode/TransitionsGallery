using System;
using Microsoft.UI.Xaml.Controls;
using TransitionsGallery.Motion;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo19Skeleton : UserControl, ITransitionDemo
{
    private readonly FrameLoop _pulse;
    private bool _revealed;

    public Demo19Skeleton()
    {
        InitializeComponent();
        // The pulse (1 → 0.5 → 1 over 1000ms, linear) is driven off the shared 30fps LoopClock
        // instead of a forever storyboard: a running storyboard holds the compositor at display
        // refresh even for a slow decorative loop, and it cannot be viewport-gated. FrameLoop
        // brings visibility gating, reduced-motion, and the shared low-rate pulse for free.
        _pulse = new FrameLoop(this, Tick);
        // On reveal the pulse stops only after the cross-fade lands, so no snap is visible.
        RevealSb.Completed += (_, _) => _pulse.Enabled = false;
    }

    private void Tick(TimeSpan now)
    {
        double ms = now.TotalMilliseconds % 1000;
        Skeleton.Opacity = ms < 500 ? 1 - ms / 1000 : 0.5 + (ms - 500) / 1000;
    }

    public void Play()
    {
        _revealed = !_revealed;
        if (_revealed)
        {
            RevealSb.Begin();
        }
        else
        {
            HideSb.Begin();
            _pulse.Enabled = true;
        }
    }
}
