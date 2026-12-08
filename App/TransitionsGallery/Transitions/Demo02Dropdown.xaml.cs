using Microsoft.UI.Xaml.Controls;

namespace TransitionsGallery.Transitions;

public sealed partial class Demo02Dropdown : UserControl, ITransitionDemo
{
    public Demo02Dropdown()
    {
        InitializeComponent();
        Loaded += (_, _) => OpenSb.Begin();
        CloseSb.Completed += (_, _) => OpenSb.Begin();
    }

    public void Play()
    {
        // Begin the close directly — stopping OpenSb first would snap the menu to its hidden
        // base values, so the close tween would never be seen. CloseSb takes over the shared
        // properties from their current (open) values.
        CloseSb.Begin();
    }
}
