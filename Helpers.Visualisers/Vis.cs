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
    {
        bool enabled =
            Environment.GetCommandLineArgs().Contains("--vis") ||
            Environment.GetEnvironmentVariable("VIS") == "1";

        ExceptionDispatchInfo? error;
        if (enabled)
        {
            _s = new Session(scene, title);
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
