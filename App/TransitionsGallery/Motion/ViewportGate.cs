using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace TransitionsGallery.Motion;

/// <summary>
/// True element-on-screen tracking. EffectiveViewportChanged on this Uno version reports the
/// WINDOW viewport for every element regardless of scroll position (probe-validated 2026-08-17:
/// off-screen elements receive visible=1008x601 on every scroll), so it cannot gate anything.
/// This walks to the ancestor ScrollViewer and intersects the element's bounds with the real
/// viewport on every ViewChanged. A 200px margin starts loops just before they scroll in.
/// </summary>
public sealed class ViewportGate
{
    private const double Margin = 200;

    private readonly FrameworkElement _host;
    private readonly Action _visibleChanged;
    private ScrollViewer? _scroller;
    private bool _visible = true;   // fail-safe: with no scroller found, run (never freeze)

    public bool IsVisible => _visible;

    public ViewportGate(FrameworkElement host, Action visibleChanged)
    {
        _host = host;
        _visibleChanged = visibleChanged;
        host.Loaded += (_, _) => Attach();
        host.Unloaded += (_, _) => Detach();
    }

    private void Attach()
    {
        Detach();
        _scroller = FindScroller(_host);
        if (_scroller != null)
        {
            _scroller.ViewChanged += OnViewChanged;
            _scroller.SizeChanged += OnScrollerSizeChanged;
        }
        Reevaluate();
    }

    private void Detach()
    {
        if (_scroller == null) return;
        _scroller.ViewChanged -= OnViewChanged;
        _scroller.SizeChanged -= OnScrollerSizeChanged;
        _scroller = null;
    }

    private void OnViewChanged(object? sender, ScrollViewerViewChangedEventArgs e) => Reevaluate();

    private void OnScrollerSizeChanged(object sender, SizeChangedEventArgs e) => Reevaluate();

    private static ScrollViewer? FindScroller(DependencyObject start)
    {
        for (var d = VisualTreeHelper.GetParent(start); d != null; d = VisualTreeHelper.GetParent(d))
            if (d is ScrollViewer sv)
                return sv;
        return null;
    }

    private void Reevaluate()
    {
        bool visible = ComputeVisible();
        if (visible == _visible) return;
        _visible = visible;
        _visibleChanged();
    }

    private bool ComputeVisible()
    {
        if (_scroller == null) return true;
        double w = _host.ActualWidth, h = _host.ActualHeight;
        if (w <= 0 || h <= 0) return true;   // pre-layout: assume visible until measured

        var topLeft = _host.TransformToVisual(_scroller).TransformPoint(new Point(0, 0));
        return topLeft.Y < _scroller.ViewportHeight + Margin
            && topLeft.Y + h > -Margin
            && topLeft.X < _scroller.ViewportWidth + Margin
            && topLeft.X + w > -Margin;
    }
}
