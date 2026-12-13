using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>Integer-pitch grid layout, recomputed every frame so resizing never yields fractional cells.</summary>
public readonly record struct GridLayout(int Cols, int Rows, int Pitch, int X, int Y)
{
    public const int Margin = 8;

    public int Spacing => Pitch >= 6 ? Math.Max(1, Pitch / 10) : 0;
    public int Scale => Pitch - Spacing; // drawn cell size
    public int Thickness => Math.Max(1, Scale / 4);

    /// <summary>Pixel rectangle of cell <paramref name="p"/>, Scale x Scale.</summary>
    public Rectangle Cell(Point p) => new(X + p.X * Pitch, Y + p.Y * Pitch, Scale, Scale);

    public void Fill(Point p, Color color) => Raylib.DrawRectangleRec(Cell(p), color);

    public void Outline(Point p, Color color)
        => Raylib.DrawRectangleLines(X + p.X * Pitch, Y + p.Y * Pitch, Scale, Scale, color);

    /// <summary>
    /// Centre square plus an arm to each requested edge. Up/left arms also cross the gap between
    /// cells, so lines join seamlessly with neighbours that connect back.
    /// </summary>
    public void Connect(Point p, Sides sides, Color color)
    {
        if (sides == Sides.None)
            return;
        int
            x = X + p.X * Pitch,
            y = Y + p.Y * Pitch,
            t = Thickness,
            cx = x + (Scale - t) / 2,
            cy = y + (Scale - t) / 2;
        Raylib.DrawRectangle(cx, cy, t, t, color);
        if (sides.HasFlag(Sides.Up))
            Raylib.DrawRectangle(cx, y - Spacing, t, cy - y + Spacing, color);
        if (sides.HasFlag(Sides.Down))
            Raylib.DrawRectangle(cx, cy + t, t, y + Scale - cy - t, color);
        if (sides.HasFlag(Sides.Left))
            Raylib.DrawRectangle(x - Spacing, cy, cx - x + Spacing, t, color);
        if (sides.HasFlag(Sides.Right))
            Raylib.DrawRectangle(cx + t, cy, x + Scale - cx - t, t, color);
    }

    public static int FitPitch(float width, float height, int cols, int rows) =>
        Math.Max(2, (int)Math.Floor(Math.Min((width - Margin * 2) / cols, (height - Margin * 2) / rows)));

    /// <summary>Largest integer pitch that fits the area, grid centred in it.</summary>
    public static GridLayout Fit(Rectangle area, int cols, int rows)
    {
        int pitch = FitPitch(area.Width, area.Height, cols, rows);
        return new(cols, rows, pitch,
            (int)(area.X + (area.Width - cols * pitch) / 2),
            (int)(area.Y + (area.Height - rows * pitch) / 2));
    }
}
