using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.Foundation;
using TransitionsGallery.Motion;
using TransitionsGallery.Transitions;

namespace TransitionsGallery.Controls;

[ContentProperty(Name = nameof(DemoContent))]
public sealed partial class TransitionCard : UserControl
{
    private bool _entered;

    public TransitionCard()
    {
        InitializeComponent();

        // Entrance: plates fade + rise in a column-staggered cascade at startup. Decorative
        // chrome motion, so it is gated on reduced motion (the demos themselves are the exhibit
        // and stay on demand). Loaded-based on purpose: per-scroll entrances are not observable
        // here — EffectiveViewportChanged reports every element as visible on this Uno version.
        if (Reduced.AnimationsEnabled)
        {
            CardRoot.Opacity = 0;
            Loaded += (_, _) =>
            {
                if (_entered) return;
                _entered = true;
                EntranceSb.BeginTime = TimeSpan.FromMilliseconds((Index - 1) % 4 * 65);
                EntranceSb.Begin();
            };
        }
    }

    public int Index
    {
        get => (int)GetValue(IndexProperty);
        set => SetValue(IndexProperty, value);
    }

    public static readonly DependencyProperty IndexProperty =
        DependencyProperty.Register(nameof(Index), typeof(int), typeof(TransitionCard),
            new PropertyMetadata(0, OnIndexChanged));

    private static void OnIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (TransitionCard)d;
        int index = (int)e.NewValue;
        card.IndexLabel = $"FIG. {index:00}";
        // Stable per-figure automation identity: screen readers announce which plate the
        // button replays, and UI tests can target Replay_NN instead of positional refs.
        AutomationProperties.SetAutomationId(card.ReplayButton, $"Replay_{index:00}");
        AutomationProperties.SetName(card.ReplayButton, $"Replay figure {index}");
    }

    public string IndexLabel
    {
        get => (string)GetValue(IndexLabelProperty);
        set => SetValue(IndexLabelProperty, value);
    }

    public static readonly DependencyProperty IndexLabelProperty =
        DependencyProperty.Register(nameof(IndexLabel), typeof(string), typeof(TransitionCard),
            new PropertyMetadata("FIG. 00"));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(TransitionCard),
            new PropertyMetadata(string.Empty));

    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(TransitionCard),
            new PropertyMetadata(string.Empty));

    public string Tokens
    {
        get => (string)GetValue(TokensProperty);
        set => SetValue(TokensProperty, value);
    }

    public static readonly DependencyProperty TokensProperty =
        DependencyProperty.Register(nameof(Tokens), typeof(string), typeof(TransitionCard),
            new PropertyMetadata(string.Empty));

    public object? DemoContent
    {
        get => GetValue(DemoContentProperty);
        set => SetValue(DemoContentProperty, value);
    }

    public static readonly DependencyProperty DemoContentProperty =
        DependencyProperty.Register(nameof(DemoContent), typeof(object), typeof(TransitionCard),
            new PropertyMetadata(null));

    private void Play() => (DemoContent as ITransitionDemo)?.Play();

    private void OnReplayClick(object sender, RoutedEventArgs e)
    {
        SpinSb.Begin();
        Play();
    }

    private void OnReplayPressed(object sender, PointerRoutedEventArgs e) => PressDownSb.Begin();

    private void OnReplayReleased(object sender, PointerRoutedEventArgs e) => PressUpSb.Begin();

    private void OnStageTapped(object sender, TappedRoutedEventArgs e) => Play();

    private void OnStageSizeChanged(object sender, SizeChangedEventArgs e)
        => StageClip.Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height);
}
