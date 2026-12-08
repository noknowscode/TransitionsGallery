namespace TransitionsGallery.Motion;

/// <summary>
/// Reduced-motion gate (xaml-design-polish Rule 9). Decorative, always-running motion — the three
/// continuous shimmer/gradient loops — is suppressed when the OS animations setting is off. On-demand
/// Replay is deliberately preserved: a reduced-motion user pressing Replay is explicitly asking to see it.
/// </summary>
public static class Reduced
{
    private static bool? _cached;

    public static bool AnimationsEnabled
    {
        get
        {
            if (_cached is { } v) return v;
            try { _cached = new Windows.UI.ViewManagement.UISettings().AnimationsEnabled; }
            catch { _cached = true; }
            return _cached.Value;
        }
    }
}
