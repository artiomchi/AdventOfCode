using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>
/// Something the session can draw. Called on the window thread while the solver is parked,
/// so it may read live solver state without locking.
/// </summary>
public interface IScene
{
    /// <summary>Shown in the HUD; matters most when cycling between scenes.</summary>
    string Name => GetType().Name;

    /// <summary>Draw into <paramref name="area"/> (the window minus the HUD). <paramref name="cursor"/> is whatever the solver last passed to <see cref="Vis.Frame"/>.</summary>
    void Render(Rectangle area, Point? cursor);

    /// <summary>Content size for the initial window, given the space available (80% of the monitor, minus HUD).</summary>
    (int Width, int Height) PreferredSize(int availableWidth, int availableHeight) => (800, 600);
}
