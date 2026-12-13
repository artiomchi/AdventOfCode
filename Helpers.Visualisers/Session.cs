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


    readonly IReadOnlyList<IScene> _scenes;
    volatile IScene _scene;                          // written by solver (Show) or window thread (Tab)
    volatile bool _fitPending;
    private readonly string _title;
    readonly Stopwatch _clock = Stopwatch.StartNew();
    readonly SemaphoreSlim
        _wantFrame = new(0),
        _frameDrawn = new(0),
        _wake = new(0);

    volatile bool _paused, _closed, _done, _parked;
    volatile int _speedIdx = Speeds.Length - 1;      // start unlimited
    int _stepRequests;
    long _calls, _nextStep, _nextDraw;               // solver thread
    Point? _cursor;                                  // written by solver, read by render while solver is parked
    bool _dirty;                                     // window (main) thread
    int _frames, _fps; long _statCalls, _statT, _stepsPerSec;

    public Session(IReadOnlyList<IScene> scenes, string title)
        => (_scenes, _scene, _title) = (scenes, scenes[0], title);

    public IScene Current => _scene;

    public void Show(IScene scene, bool fit)
    {
        _scene = scene;
        _fitPending |= fit;
    }

    public ExceptionDispatchInfo? Run(Action solve)
    {
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        // Hidden until sized: monitor info is only available once a window exists.
        Raylib.SetConfigFlags(ConfigFlags.HiddenWindow | ConfigFlags.ResizableWindow | ConfigFlags.VSyncHint);
        Raylib.InitWindow(800, 600, _title);
        SizeToScene();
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
                if (_fitPending)
                {
                    _fitPending = false;
                    SizeToScene();
                    _dirty = true;
                }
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

    void SizeToScene() // 80% of the monitor is the budget; the scene decides how much of it to use
    {
        int
            monitor = Raylib.GetCurrentMonitor(),
            mw = Raylib.GetMonitorWidth(monitor),
            mh = Raylib.GetMonitorHeight(monitor);
        var (cw, ch) = _scene.PreferredSize((int)(mw * 0.8f), (int)(mh * 0.8f) - HudH);
        int
            w = cw,
            h = ch + HudH;
        var pos = Raylib.GetMonitorPosition(monitor);
        Raylib.SetWindowSize(w, h);
        Raylib.SetWindowPosition((int)pos.X + (mw - w) / 2, (int)pos.Y + (mh - h) / 2);
    }

    void Draw(bool release)
    {
        _dirty = false;
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Background);
        _scene.Render(new Rectangle(0, 0, Raylib.GetScreenWidth(), Raylib.GetScreenHeight() - HudH), _cursor);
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
        if (Raylib.IsKeyPressed(KeyboardKey.Tab) && _scenes.Count > 1)
            CycleScene(Raylib.IsKeyDown(KeyboardKey.LeftShift) || Raylib.IsKeyDown(KeyboardKey.RightShift) ? -1 : +1);
        if (Raylib.IsKeyPressed(KeyboardKey.Up))
            Speed(+1);
        if (Raylib.IsKeyPressed(KeyboardKey.Down))
            Speed(-1);
    }

    void CycleScene(int d)
    {
        int n = _scenes.Count, i = -1;
        for (int k = 0; k < n; k++)
            if (ReferenceEquals(_scenes[k], _scene)) { i = k; break; }
        _scene = _scenes[i < 0 ? (d > 0 ? 0 : n - 1) : (i + d + n) % n];
        _dirty = true; // redrawn immediately if parked/done, else on the solver's next frame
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
        var scene = _scene;
        string name = $"{scene.Name} | ";
        Raylib.DrawText(
            $"{state} | {name}speed {speed} | {_fps} fps | {_stepsPerSec:N0} steps/s | " +
            "Space pause, Right step, Up/Down speed" + (_scenes.Count > 1 ? ", Tab scene" : ""),
            8, h - HudH + 6, 14, Color.White);
    }

    public bool Closed => _closed;

    public void Frame(Point? cursor, bool force, TimeSpan? hold)
    {
        if (_closed)
            return;
        _cursor = cursor;
        _calls++;
        Pace();
        if (_paused)
        {
            Park();
            return;
        }
        if (force || hold is not null || _clock.ElapsedTicks >= _nextDraw)
        {
            Present();
            if (hold is { } h)
                Hold(h);
        }
    }

    public void Pause(Point? cursor)
    {
        _paused = true;
        Frame(cursor, true, null);
    }

    void Hold(TimeSpan hold) // keep the presented frame on screen; pause/close cut it short
    {
        long
            freq = Stopwatch.Frequency,
            until = _clock.ElapsedTicks + (long)(hold.TotalSeconds * freq),
            now;
        while (!_closed && !_paused && (now = _clock.ElapsedTicks) < until)
            _wake.Wait((int)Math.Max(1, (until - now) * 1000 / freq));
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
