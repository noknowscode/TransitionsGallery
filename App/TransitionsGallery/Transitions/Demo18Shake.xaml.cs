using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo18Shake : UserControl, ITransitionDemo
{
    // Algebrica is monochrome — the shake motion and copy carry the error, not colour,
    // so the "error" emphasis is simply the ink token.
    private static readonly Brush ErrorBrush = (Brush)Application.Current.Resources["InkBrush"];
    private readonly DispatcherTimer _revert = new() { Interval = TimeSpan.FromSeconds(3) };
    private Brush? _restBorder;
    private Brush? _restHelper;

    public Demo18Shake()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            _restBorder = Field.BorderBrush;
            _restHelper = Helper.Foreground;
        };
        _revert.Tick += (_, _) =>
        {
            _revert.Stop();
            if (_restBorder is not null) Field.BorderBrush = _restBorder;
            if (_restHelper is not null) Helper.Foreground = _restHelper;
            Helper.Text = "Enter your password";
        };
    }

    public void Play()
    {
        Field.BorderBrush = ErrorBrush;
        Helper.Foreground = ErrorBrush;
        Helper.Text = "Incorrect password";
        ShakeSb.Begin();
        _revert.Stop();
        _revert.Start();
    }
}
