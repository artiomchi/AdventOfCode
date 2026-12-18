using Raylib_cs;

namespace AoC.Helpers.Visualisers;

/// <summary>Scene from a plain delegate, for non-grid visualisations.</summary>
internal sealed class DelegateScene(Action<Rectangle, Point?> render) : IScene
{
    public string Name => "Custom";
    public void Render(Rectangle area, Point? cursor) => render(area, cursor);
}
