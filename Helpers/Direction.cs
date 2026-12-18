using System.Diagnostics;

namespace AoC.Helpers;

[DebuggerDisplay("{DebuggerDisplay,nq}")]
readonly public union Direction(Dir, char, Vector)
{
    public static Dir[] Cardinal { get; } = [Dir.Left, Dir.Up, Dir.Right, Dir.Down];
    public static Dir[] All { get; } = [
        Dir.Left, Dir.Up, Dir.Right, Dir.Down,
        Dir.UpLeft, Dir.UpRight, Dir.DownRight, Dir.DownLeft];

    private string DebuggerDisplay
        => this switch
        {
            Dir d => d.ToString(),
            char c => c.ToString(),
            Vector v => $"({v.X}, {v.Y})"
        };
}

public enum Dir
{
    None = 0,
    Left = 4,
    Right = 6,
    Up = 8,
    Down = 2,
    UpLeft = 7,
    UpRight = 9,
    DownLeft = 1,
    DownRight = 3,
}
