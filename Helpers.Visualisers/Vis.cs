using System.Runtime.ExceptionServices;
using Raylib_cs;

namespace AoC.Helpers.Visualisers;

public static class Vis
{
    const int StackSize = 256 * 1024 * 1024;   // solver thread stack (deep recursion)
    static Session? _s;
    public static int MaxFps { get; set; } = 60;
    public static bool Enabled => _s is not null;

    /// <summary>Per-cell render over a map: the library handles layout, spacing and the loop.</summary>
    public static void Run<TMap>(TMap map, Action<TMap, Cell> renderCell, Action solve, string title = "AoC Visualiser")
        where TMap : IMap
        => Run(new GridScene<TMap>(map, (m, c, _) => renderCell(m, c)), solve, title);

    /// <summary>Per-cell render that also receives the raw cursor (the point last passed to <see cref="Frame"/>).</summary>
    public static void Run<TMap>(TMap map, Action<TMap, Cell, Point?> renderCell, Action solve, string title = "AoC Visualiser")
        where TMap : IMap
        => Run(new GridScene<TMap>(map, renderCell), solve, title);

    /// <summary>Full custom render into the given area (non-grid visualisations).</summary>
    public static void Run(Action<Rectangle, Point?> render, Action solve, string title = "AoC Visualiser")
        => Run(new DelegateScene(render), solve, title);

    public static void Run(IScene scene, Action solve, string title = "AoC Visualiser")
        => Run([scene], solve, title);

    /// <summary>
    /// Several scenes the user cycles through with Tab (first one is shown initially).
    /// The solver can still switch with <see cref="Show"/>.
    /// </summary>
    public static void Run(IReadOnlyList<IScene> scenes, Action solve, string title = "AoC Visualiser")
    {
        if (scenes.Count == 0)
            throw new ArgumentException("At least one scene is required", nameof(scenes));
        bool enabled =
            Environment.GetCommandLineArgs().Contains("--vis") ||
            Environment.GetEnvironmentVariable("VIS") == "1";

        ExceptionDispatchInfo? error;
        if (enabled)
        {
            _s = new Session(scenes, title);
            error = _s.Run(solve);
        }
        else
        {
            error = null;
            var t = new Thread(() =>
            {
                try { solve(); } catch (Exception e) { error = ExceptionDispatchInfo.Capture(e); }
            }, StackSize);
            t.Start(); t.Join();
        }
        error?.Throw();
    }

    /// <summary>Scene factories that attach a HUD name, for use in a scene list.</summary>
    public static IScene Grid<TMap>(string name, TMap map, Action<TMap, Cell> renderCell) where TMap : IMap
        => new NamedScene(name, new GridScene<TMap>(map, (m, c, _) => renderCell(m, c)));

    public static IScene Grid<TMap>(string name, TMap map, Action<TMap, Cell, Point?> renderCell) where TMap : IMap
        => new NamedScene(name, new GridScene<TMap>(map, renderCell));

    public static IScene Custom(string name, Action<Rectangle, Point?> render)
        => new NamedScene(name, new DelegateScene(render));

    /// <summary>
    /// Switch what is drawn (e.g. a new map, or a different kind of render). Takes effect on the next presented frame.
    /// Call from the solver thread. If the scene is part of the cycle list, Tab continues from it.
    /// With fit, the window is resized to the scene's preferred size; off by default so the window doesn't jump.
    /// </summary>
    public static void Show(IScene scene, bool fit = false) => _s?.Show(scene, fit);

    /// <summary>The scene currently drawn, or null when visualisation is off.</summary>
    public static IScene? Scene => _s?.Current;

    /// <summary>False when the window is closed, or visualisation is off. Solver loops that only exist to animate should check this.</summary>
    public static bool IsOpen => _s is { Closed: false };

    /// <summary>
    /// Offer a frame. Default may be dropped and may block (paced/paused); force never drops (resets, final states).
    /// hold implies force and then keeps the frame on screen for at least that long (fixed-schedule animation);
    /// pausing or closing cuts it short. The cursor is handed to render.
    /// </summary>
    public static void Frame(Point? cursor = null, bool force = false, TimeSpan? hold = null) => _s?.Frame(cursor, force, hold);
    public static void Pause(Point? cursor = null) => _s?.Pause(cursor); // programmatic breakpoint
}
