using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>Gives any scene a HUD name.</summary>
internal sealed class NamedScene(string name, IScene inner) : IScene
{
    public string Name => name;
    public void Render(Rectangle area, Point? cursor) => inner.Render(area, cursor);
    public (int Width, int Height) PreferredSize(int w, int h) => inner.PreferredSize(w, h);
}
