using System;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Raylib_cs;

namespace AoC.Helpers.Visualisers;

internal sealed class Session
{
    static readonly Color Background = Color.Black;
    public static int MaxFps { get; set; } = 60;

    const int HudH = 26;
    static readonly double[] Speeds = [1, 3, 10, 30, 100, 300, 1000, 3000, 10000, double.PositiveInfinity];


    private readonly Action<GridLayout> _render;
    private readonly (string Title, int Cols, int Rows) _window;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    readonly SemaphoreSlim
        _wantFrame = new(0),
        _frameDrawn = new(0),
        _wake = new(0);

    volatile bool _paused, _closed, _done, _parked;
    volatile int _speedIdx = Speeds.Length - 1;      // start unlimited
    int _stepRequests;
    long _calls, _nextStep, _nextDraw;               // solver thread
    bool _dirty;                                     // window (main) thread
    int _frames, _fps; long _statCalls, _statT, _stepsPerSec;

    public Session(Action<GridLayout> render, string title, int cols, int rows)
        => (_render, _window) = (render, (title, cols, rows));

    public ExceptionDispatchInfo? Run(Action solve)
    {
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        // Hidden until sized: monitor info is only available once a window exists.
        Raylib.SetConfigFlags(ConfigFlags.HiddenWindow | ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint);
        Raylib.InitWindow(800, 600, _window.Title);
        SizeToGrid();
        Raylib.ClearWindowState(ConfigFlags.HiddenWindow);

        ExceptionDispatchInfo? error = null;
        var solver = new Thread(() =>
        {
            try
            {
                solve();
            }
            catch (Exception ex)
            {
                error = ExceptionDispatchInfo.Capture(ex); Console.Error.WriteLine(ex);
            }
            _done = true;
            Present();
        })
        { IsBackground = true };
        solver.Start();

        try
        {
            while (!Raylib.WindowShouldClose())
            {
                if (_wantFrame.Wait(16)) // draws only when asked
                {
                    Draw(release: true);
                }
                else
                {
                    Raylib.PollInputEvents(); // idle: no GPU work
                    if ((_parked || _done) && (_dirty || Raylib.IsWindowResized()))
                        Draw(release: false); // solver is stopped → safe
                }
                HandleKeys();
                UpdateStats();
            }
        }
        finally
        {
            _closed = true;
            _frameDrawn.Release();
            _wake.Release();
            Raylib.CloseWindow();
        }

        solver.Join();
        return error;
    }

    void SizeToGrid() // window = grid at the largest integer pitch fitting 80% of the monitor
    {
        var (_, cols, rows) = _window;
        int
            monitor = Raylib.GetCurrentMonitor(),
            mw = Raylib.GetMonitorWidth(monitor),
            mh = Raylib.GetMonitorHeight(monitor),
            pitch = GridLayout.FitPitch(mw * 0.8f, (mh * 0.8f) - HudH, cols, rows),
            w = cols * pitch + GridLayout.Margin * 2,
            h = rows * pitch + GridLayout.Margin * 2 + HudH;
        var pos = Raylib.GetMonitorPosition(monitor);
        Raylib.SetWindowSize(w, h);
        Raylib.SetWindowPosition((int)pos.X + (mw - w) / 2, (int)pos.Y + (mh - h) / 2);
    }

    void Draw(bool release)
    {
        _dirty = false;
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Background);
        _render(GridLayout.Fit(
            new Rectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight() - HudH),
            _window.Cols, _window.Rows));
        if (release)
            _frameDrawn.Release(); // solver resumes while we swap buffers
        DrawHud();
        Raylib.EndDrawing();
        _frames++;
    }

    void HandleKeys()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Space))
        {
            _paused = !_paused;
            _dirty = true;
            _wake.Release();
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Right) && _paused)
        {
            Interlocked.Increment(ref _stepRequests);
            _wake.Release();
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Up))
            Speed(+1);
        if (Raylib.IsKeyPressed(KeyboardKey.Down))
            Speed(-1);
    }

    void Speed(int d)
    {
        _speedIdx = Math.Clamp(_speedIdx + d, 0, Speeds.Length - 1);
        _dirty = true;
        _wake.Release();
    }

    void UpdateStats()
    {
        long t = _clock.ElapsedTicks;
        if (t - _statT < Stopwatch.Frequency)
            return;
        _fps = _frames; _frames = 0;
        long c = Volatile.Read(ref _calls);
        _stepsPerSec = c - _statCalls;
        _statCalls = c;
        _statT = t;
        _dirty = true;
    }

    void DrawHud()
    {
        int
            w = Raylib.GetScreenWidth(),
            h = Raylib.GetScreenHeight();
        double s = Speeds[_speedIdx];
        string speed = double.IsPositiveInfinity(s)
            ? "max"
            : $"{s:0}/s";
        string state = _paused
            ? "PAUSED"
            : _done
                ? "DONE (Esc to exit)"
                : "running";
        Raylib.DrawRectangle(0, h - HudH, w, HudH, Color.DarkGray);
        Raylib.DrawText(
            $"{state} | speed {speed} | {_fps} fps | {_stepsPerSec:N0} steps/s | " +
            "Space pause, Right step, Up/Down speed", 8, h - HudH + 6, 14, Color.White);
    }

    public void Frame(bool force)
    {
        if (_closed)
            return;
        _calls++;
        Pace();
        if (_paused)
        {
            Park();
            return;
        }
        if (force || _clock.ElapsedTicks >= _nextDraw)
            Present();
    }

    public void Pause()
    {
        _paused = true;
        Frame(true);
    }

    void Pace() // blocking mode: hold the solver to N steps/sec
    {
        int idx = _speedIdx;
        double speed = Speeds[idx];
        if (double.IsPositiveInfinity(speed))
            return;
        long
        freq = Stopwatch.Frequency,
        now = _clock.ElapsedTicks;
        if (now - _nextStep > freq / 10)
            _nextStep = now; // no burst after a stall
        while (!_closed && !_paused && _speedIdx == idx && (now = _clock.ElapsedTicks) < _nextStep)
            _wake.Wait((int)Math.Max(1, (_nextStep - now) * 1000 / freq));
        _nextStep = (_speedIdx == idx ? _nextStep : now) + (long)(freq / speed);
    }

    void Park() // paused: show current state, wait for resume or single-step
    {
        _parked = true;
        Present();
        while (_paused && Volatile.Read(ref _stepRequests) == 0 && !_closed)
            _wake.Wait();
        _parked = false;
        if (Volatile.Read(ref _stepRequests) > 0)
            Interlocked.Decrement(ref _stepRequests);
    }

    void Present()
    {
        if (_closed) return;
        _wantFrame.Release();
        _frameDrawn.Wait(); // solver is parked while the delegate reads live state
        _nextDraw = _clock.ElapsedTicks + Stopwatch.Frequency / Math.Max(1, MaxFps);
    }
}
