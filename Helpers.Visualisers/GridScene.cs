using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>Draws a map by calling a render delegate for every cell.</summary>
internal sealed class GridScene<TMap>(TMap map, Action<TMap, Cell, Point?> renderCell) : IScene
    where TMap : IMap
{
    public string Name => "Grid";
    public void Render(Rectangle area, Point? cursor)
    {
        var grid = GridLayout.Fit(area, map.Width, map.Height);
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                var point = new Point(x, y);
                renderCell(map, new Cell(grid, point, cursor == point), cursor);
            }
        }
    }

    public (int Width, int Height) PreferredSize(int availableWidth, int availableHeight)
    {
        int pitch = GridLayout.FitPitch(availableWidth, availableHeight, map.Width, map.Height);
        return (map.Width * pitch + GridLayout.Margin * 2, map.Height * pitch + GridLayout.Margin * 2);
    }
}
