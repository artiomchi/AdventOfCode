using System.Runtime.ExceptionServices;
using Raylib_cs;

namespace AoC.Helpers.Visualisers;

public static class Vis
{
    const int StackSize = 256 * 1024 * 1024;   // solver thread stack (deep recursion)
    static Session? _s;
    public static int MaxFps { get; set; } = 60;
    public static bool Enabled => _s is not null;

    public static void Run(int cols, int rows, Action<GridLayout> render, Action solve, string title = "AoC Visualiser")
    {
        bool enabled =
            Environment.GetCommandLineArgs().Contains("--vis") ||
            Environment.GetEnvironmentVariable("VIS") == "1";

        ExceptionDispatchInfo? error;
        if (enabled)
        {
            _s = new Session(render, title, cols, rows);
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

    public static void Frame() => _s?.Frame(false);  // may drop, may block (paced/paused)
    public static void Force() => _s?.Frame(true);   // never dropped (resets, final states)
    public static void Pause() => _s?.Pause();       // programmatic breakpoint
}
