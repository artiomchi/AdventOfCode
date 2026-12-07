#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("07.txt");
var locationInstructions = inputs
    .Select<string, LocationInstruction>(line => line[line.IndexOf(" is ") + " is ".Length] switch
    {
        'a' => AbsoluteLocation.Parse(line),
        'b' => MidpointInstruction.Parse(line),
        _ => RelativeInstruction.Parse(line),
    })
    .ToArray();
var parseTime = sw.Elapsed;

sw.Restart();
var locations = Solve(locationInstructions);
var mapTime = sw.Elapsed;

var part1 = locations["SHOVEL"];
var part2 = locations["X"];


part1.Coordinates.DumpAndAssert("Part 1", "(10185, 13797)", "(16465, 19237)");
part2.Coordinates.DumpAndAssert("Part 2", "(11489, 10361)");

OutputHelpers.PrintTimings(parseTime, mapTime);

static Dictionary<string, Point> Solve(LocationInstruction[] instructions)
{
    var pivots = new Dictionary<string, MatrixRow>();

    foreach (var instruction in instructions)
    {
        var row = instruction.ToMatrixRow();

        foreach (var name in row.Values.Keys.Where(pivots.ContainsKey).ToArray())
            row.Reduce(name, pivots[name]);

        if (row.Values.Count == 0)
        {
            if (!row.Constant.IsZero)
                throw new InvalidOperationException($"Inconsistent instruction: {instruction}");
            continue;
        }

        var pivot = row.Values.Keys.First();
        row.Scale(pivot);

        foreach (var otherRow in pivots.Values.ToArray())
            otherRow.Reduce(pivot, row);

        pivots[pivot] = row;
    }

    return pivots
        .Where(p => p.Value.Values.Count == 0)
        .ToDictionary(p => p.Key, p => new Point(p.Value.Constant.X.ConvertToInt(), p.Value.Constant.Y.ConvertToInt()));
}

closed record LocationInstruction(string Item)
{
    internal abstract MatrixRow ToMatrixRow();
}

record AbsoluteLocation(string Item, Point Coordinates) : LocationInstruction(Item)
{
    // Item = Coordinates
    internal override MatrixRow ToMatrixRow()
        => ([(Item, 1)],
            Coordinates);

    internal static AbsoluteLocation Parse(string line)
    {
        var start = line.IndexOf(" at ") + " at ".Length;
        var parts = line[start..].Split(",");
        return new AbsoluteLocation(
            line[..line.IndexOf(" is ")],
            (int.Parse(parts[0]), int.Parse(parts[1])));
    }
}

record RelativeInstruction(string Item, Vector Distance, string RelativeTo) : LocationInstruction(Item)
{
    // Item - RelativeTo = Distance
    internal override MatrixRow ToMatrixRow()
        => ([(Item, 1), (RelativeTo, -1)],
            Distance);

    internal static RelativeInstruction Parse(string line)
    {
        var start = line.IndexOf(" is ") + " is ".Length;
        var fromIndex = line.IndexOf(" from ");
        var parts = line[start..fromIndex].Split(",");
        return new RelativeInstruction(
            line[..line.IndexOf(" is ")],
            (int.Parse(parts[0]), int.Parse(parts[1])),
            line[(fromIndex + " from ".Length)..]);
    }
}

record MidpointInstruction(string Item, string RelativeToA, string RelativeToB) : LocationInstruction(Item)
{
    // 2*Item - RelativeToA - RelativeToB = 0
    internal override MatrixRow ToMatrixRow()
        => ([(Item, 2), (RelativeToA, -1), (RelativeToB, -1)],
            new RationalCoordinates(0, 0));

    internal static MidpointInstruction Parse(string line)
    {
        var start = line.IndexOf("between ") + "between ".Length;
        var parts = line[start..].Split(" and ").Order().ToArray();
        return new MidpointInstruction(
            line[..line.IndexOf(" is ")],
            parts[0],
            parts[1]);
    }
}

readonly record struct RationalCoordinates(Rational X, Rational Y)
{
    public bool IsZero => X.IsZero && Y.IsZero;

    public static implicit operator RationalCoordinates(Point p) => new(p.X, p.Y);
    public static implicit operator RationalCoordinates(Vector p) => new(p.X, p.Y);

    public static RationalCoordinates operator -(RationalCoordinates p, RationalCoordinates v) => new(p.X - v.X, p.Y - v.Y);

    public static RationalCoordinates operator *(RationalCoordinates p, Rational v) => new(p.X * v, p.Y * v);
    public static RationalCoordinates operator /(RationalCoordinates p, Rational v) => new(p.X / v, p.Y / v);
}

class MatrixRow
{
    public Dictionary<string, Rational> Values { get; } = [];
    public RationalCoordinates Constant { get; set; }

    public void Reduce(string name, MatrixRow other)
    {
        if (!Values.Remove(name, out var factor))
            return;

        foreach (var (key, value) in other.Values)
        {
            var newValue = Values.GetValueOrDefault(key, 0) - value * factor;
            if (newValue.IsZero)
                Values.Remove(key);
            else
                Values[key] = newValue;
        }
        Constant -= other.Constant * factor;
    }

    public void Scale(string name)
    {
        Values.Remove(name, out var factor);

        foreach (var key in Values.Keys.ToArray())
            Values[key] /= factor;
        Constant /= factor;
    }

    public static implicit operator MatrixRow(((string Item, int Coefficient)[] Values, RationalCoordinates Constant) row)
    {
        var matrixRow = new MatrixRow { Constant = row.Constant };
        foreach (var (item, coefficient) in row.Values)
            matrixRow.Values[item] = coefficient;
        return matrixRow;
    }
}
