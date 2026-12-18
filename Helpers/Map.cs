namespace AoC.Helpers;

public interface IMap
{
    int Width { get; }
    int Height { get; }
}

public sealed class Map(int width, int height) : Map<char>(width, height)
{
    public override char EmptyCell { get; } = ' ';
}

public class Map<T>(int width, int height) : IMap where T : struct, IComparable<T>
{
    public virtual T EmptyCell { get; } = default!;

    private T[,]? _savePoint;
    public T[,] Matrix { get; private set; } = new T[width, height];
    public int Width => width;
    public int Height => height;

    public T this[int x, int y] { get => Matrix[x, y]; set => Matrix[x, y] = value; }
    public T this[Point p] { get => Matrix[p.X, p.Y]; set => Matrix[p.X, p.Y] = value; }

    public bool TryGetValue(Point point, out T value)
    {
        if (point.IsInBounds(this))
        {
            value = Matrix[point.X, point.Y];
            return true;
        }

        value = default;
        return false;
    }

    public Map<T> Fill()
        => Fill(EmptyCell);

    public Map<T> Fill(T value)
    {
        for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
                Matrix[x, y] = value;
        return this;
    }

    public void FillFrom(Map<T> source, Point startLocation)
    {
        for (var x = 0; x < source.Width; x++)
            for (var y = 0; y < source.Height; y++)
                Matrix[startLocation.X + x, startLocation.Y + y] = source[x, y];
    }

    public Map<T> FillExceptWalls(T value, T wall)
    {
        for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
                if (!Matrix[x, y].Equals(wall))
                    Matrix[x, y] = value;
        return this;
    }

    public Point? TryFind(T value)
    {
        for (var x = 0; x < Width; x++)
            for (var y = 0; y < Height; y++)
                if (Matrix[x, y].Equals(value))
                    return (x, y);
        return null;
    }

    public Point Find(T value)
        => TryFind(value) ?? throw new Exception("Could not find point");

    public static Map FromString(string source)
        => FromLines(source.Split(Environment.NewLine));
    public static Map FromLines(string[] lines)
    {
        var map = new Map(lines[0].Length, lines.Length);
        foreach (var (y, line) in lines.Index())
            foreach (var (x, c) in line.Index())
                map[x, y] = c;
        map.Save();
        return map;
    }

    public IEnumerable<Point> AllPoints()
    {
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                yield return new Point(x, y);
    }

    public void Save()
    {
        _savePoint = (T[,])Matrix.Clone();
    }

    public void Reset()
    {
        if (_savePoint is null)
            throw new InvalidOperationException("Not saved yet");
        Matrix = (T[,])_savePoint.Clone();
    }

    public Map<T> Rotate()
    {
        var rotated = new Map<T>(Height, Width);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                rotated[y, Width - 1 - x] = Matrix[x, y];
        return rotated;
    }

    public Map<T> Flip()
    {
        var flipped = new Map<T>(Width, Height);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                flipped[x, Height - 1 - y] = Matrix[x, y];
        return flipped;
    }

    public override string ToString()
    {
        var padding = typeof(T) == typeof(int)
            ? AllPoints().Max(p => Matrix[p.X, p.Y]).ToString()!.Length + 1
            : 0;

        var result = new System.Text.StringBuilder();
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                if (padding > 0)
                    result.Append(Matrix[x, y].ToString()!.PadLeft(padding));
                else
                    result.Append(Matrix[x, y]);
            }
            result.AppendLine();
        }
        return result.ToString();
    }
}
