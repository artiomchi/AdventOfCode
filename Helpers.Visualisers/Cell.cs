using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>One cell of a grid scene. Draw with Fill/Outline/Connect</summary>
public readonly struct Cell(GridLayout grid, Point point, bool isCursor)
{
    public Point Point { get; } = point;
    public bool IsCursor { get; } = isCursor;
    public GridLayout Grid { get; } = grid; // escape hatch for custom drawing

    public void Fill(Color color) => Grid.Fill(Point, color);
    public void Outline(Color color) => Grid.Outline(Point, color);
    public void Connect(Sides sides, Color color) => Grid.Connect(Point, sides, color);
}
