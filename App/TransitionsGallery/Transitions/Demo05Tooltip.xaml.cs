using Microsoft.UI.Xaml.Controls;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo05Tooltip : UserControl, ITransitionDemo
{
    public Demo05Tooltip()
    {
        InitializeComponent();
        Loaded += (_, _) => InSb.Begin();
        OutSb.Completed += (_, _) => InSb.Begin();
    }

    public void Play()
    {
        // Begin the out directly — stopping InSb first would snap the tip to its hidden base
        // opacity, killing the 50ms exit fade. OutSb takes over Opacity from its current value.
        OutSb.Begin();
    }
}
