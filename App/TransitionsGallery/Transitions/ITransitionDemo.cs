namespace TransitionsGallery.Transitions;

/// <summary>
/// A single transition demo. The hosting <see cref="Controls.TransitionCard"/> calls
/// <see cref="Play"/> when the user taps the stage or the replay affordance.
/// Hover/pointer-driven demos may leave this a no-op and drive themselves.
/// </summary>
public interface ITransitionDemo
{
    void Play();
}
