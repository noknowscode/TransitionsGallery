using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo24LearnMore : UserControl, ITransitionDemo
{
    private readonly DispatcherTimer _replayRelease = new() { Interval = TimeSpan.FromMilliseconds(600) };

    public Demo24LearnMore()
    {
        InitializeComponent();
        _replayRelease.Tick += (_, _) => { _replayRelease.Stop(); UnhoverSb.Begin(); };
    }

    private void OnEnter(object sender, PointerRoutedEventArgs e) => HoverSb.Begin();

    private void OnExit(object sender, PointerRoutedEventArgs e) => UnhoverSb.Begin();

    // Replay (tap) previews the hover state and settles back.
    public void Play()
    {
        HoverSb.Begin();
        _replayRelease.Stop();
        _replayRelease.Start();
    }
}
