using Microsoft.UI.Xaml.Controls;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo01Modal : UserControl, ITransitionDemo
{
    public Demo01Modal()
    {
        InitializeComponent();
        Loaded += (_, _) => OpenSb.Begin();
        // Replay shows the exit then the entrance, settling back to the open state.
        CloseSb.Completed += (_, _) => OpenSb.Begin();
    }

    public void Play()
    {
        // Begin the close directly — Stopping OpenSb first would snap the dialog to its
        // closed base values instantly, so the close tween would never be seen. CloseSb
        // takes over the same properties from their current (open) values.
        CloseSb.Begin();
    }
}
