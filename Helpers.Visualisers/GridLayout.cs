using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>Integer-pitch grid layout, recomputed every frame so resizing never yields fractional cells.</summary>
public readonly record struct GridLayout(int Cols, int Rows, int Pitch, float X, float Y)
{
    public const int Margin = 8;

    public int Spacing => Pitch >= 6 ? Math.Max(1, Pitch / 10) : 0;
    public int Scale => Pitch - Spacing;                 // drawn cell size
    public int Thickness => Math.Max(1, Scale / 4);

    /// <summary>Top-left pixel of cell (col,row); draw a Scale x Scale rect there.</summary>
    public Rectangle Cell(int col, int row) => new(X + col * Pitch, Y + row * Pitch, Scale, Scale);

    public static int FitPitch(float width, float height, int cols, int rows) =>
        Math.Max(2, (int)Math.Floor(Math.Min((width - Margin * 2) / cols, (height - Margin * 2) / rows)));

    /// <summary>Largest integer pitch that fits the area, grid centred in it.</summary>
    public static GridLayout Fit(Rectangle area, int cols, int rows)
    {
        int pitch = FitPitch(area.Width, area.Height, cols, rows);
        float
            x = area.X + (area.Width - cols * pitch) / 2,
            y = area.Y + (area.Height - rows * pitch) / 2;
        return new(cols, rows, pitch, x, y);
    }
}
