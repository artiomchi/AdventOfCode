using System.Diagnostics;

namespace AoC.Helpers;

[DebuggerDisplay("({X}, {Y})")]
readonly public record struct Point(int X, int Y)
{
    public static Point Parse(ReadOnlySpan<char> s, IFormatProvider? provider = null)
    {
        var comma = s.IndexOf(',');
        if (comma < 0)
            throw new FormatException($"Invalid Point: {s}");
        return new(int.Parse(s[..comma].Trim(), provider), int.Parse(s[(comma + 1)..].Trim(), provider));
    }

    public static implicit operator Point((int x, int y) p) => new(p.x, p.y);

    public static Point operator +(Point p, Vector v) => new(p.X + v.X, p.Y + v.Y);
    public static Point operator +(Point p, (int x, int y) v) => new(p.X + v.x, p.Y + v.y);
    public static Point operator -(Point p, Vector v) => new(p.X - v.X, p.Y - v.Y);
    public static Point operator -(Point p, (int x, int y) v) => new(p.X - v.x, p.Y - v.y);
    public static Vector operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);
    public static bool operator >(Point a, Point b) => a.X > b.X || a.Y > b.Y;
    public static bool operator <(Point a, Point b) => a.X < b.X || a.Y < b.Y;

    public Point Move(Vector direction, int length = 1)
        => this + direction * length;

    public bool IsInBounds(IMap map)
        => IsInBounds(map.Width, map.Height);

    public bool IsInBounds(int width, int height)
        => 0 <= X && X < width && 0 <= Y && Y < height;

    public IEnumerable<Point> Neighbours(Map map)
    {
        foreach (var direction in Vector.Directions)
        {
            var neighbour = this + direction;
            if (neighbour.IsInBounds(map))
                yield return neighbour;
        }
    }

    public string Coordinates => $"({X}, {Y})";

    public static IEnumerable<Point> Enumerate(Point a, Point b)
    {
        for (var x = a.X; x <= b.X; x++)
        {
            for (var y = a.Y; y <= b.Y; y++)
            {
                yield return new Point(x, y);
            }
        }
    }
}
