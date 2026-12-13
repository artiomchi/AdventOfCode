#!/usr/bin/env dotnet
#:project ../Helpers.Visualisers/AoC.Helpers.Visualisers.csproj
using System.Diagnostics;
using AoC.Helpers;
using AoC.Helpers.Visualisers;
using Raylib_cs;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("09.txt");
var map = Map.FromLines(inputs);
var parseTime = sw.Elapsed;

Vis.Run(
    map,
    RenderCell,
    () =>
    {
        Vis.Frame(force: true);

        sw.Restart();
        bool found;
        do {
            found = false;
            foreach (var point in map.AllPoints())
            {
                if (map[point] != '.')
                    continue;
                var validTraces = ValidTraces(map, point);
                if (validTraces.Length == 1)
                {
                    map[point] = validTraces[0];
                    found = true;
                }
            }
        } while (found);

        var part1 = GetPrintTime(map);
        var part1Time = sw.Elapsed;

        sw.Restart();
        // Find empty islands in the map
        var emptyCells = map.AllPoints().Where(p => map[p] == '.').ToList();
        var islands = new List<List<Point>>();
        while (emptyCells.Count > 0)
        {
            var island = new List<Point>([emptyCells[0]]);
            emptyCells.RemoveAt(0);
            bool added;
            do
            {
                added = false;
                var newCells = island
                    .SelectMany(p => Vector.Directions.Select(v => p.Move(v)))
                    .Distinct()
                    .Except(island)
                    .Intersect(emptyCells)
                    .ToArray();
                if (newCells.Length > 0)
                {
                    island.AddRange(newCells);
                    emptyCells.RemoveAll(newCells.Contains);
                    added = true;
                }
            } while (added);

            islands.Add(island);
        }
        islands = islands.OrderBy(i => i.Count).ToList();

        map.Save();
        do
        {
            foreach (var island in islands.ToArray())
            {
                var solutions = new List<List<(Point, char)>>();

                var queue = new Queue<List<(Point, char)>>();
                islandAttempt: do
                {
                    map.Reset();
                    var traces = queue.Count > 0 ? queue.Dequeue() : [];
                    foreach (var (point, trace) in traces)
                        map[point] = trace;
                    Vis.Frame(force: true, cursor: island[0]);

                    foreach (var point in island.Where(p => map[p] == '.'))
                    {
                        var validTraces = ValidTraces(map, point);
                        if (validTraces.Length == 0)
                        {
                            continue islandAttempt;
                        }
                        else if (validTraces.Length == 1)
                        {
                            traces.Add((point, validTraces[0]));
                            map[point] = validTraces[0];
                            Vis.Frame(point);
                        }
                        else
                        {
                            foreach (var trace in validTraces)
                                queue.Enqueue(traces.Append((point, trace)).ToList());
                            continue islandAttempt;
                        }
                    }

                    Vis.Frame(force: true, cursor: island[0]);
                    // Validate
                    var visited = new HashSet<Point>();
                    bool foundLoop = false, foundBroken = false;
                    pointSearch: foreach (var start in island)
                    {
                        if (visited.Contains(start))
                            continue;
                        Vis.Frame(force: true, cursor: start);

                        if (foundLoop)
                            continue islandAttempt;

                        visited.Add(start);

                        var position = start;
                        var orientation = Constants.TraceDirections[map[position]][0];
                        do
                        {
                            Move(map, ref position, ref orientation);
                            if (position == start)
                            {
                                foundLoop = true;
                                continue pointSearch;
                            }
                            visited.Add(position);

                            if (map[position] == '.')
                            {
                                foundBroken = true;
                                continue pointSearch;
                            }
                        }
                        while (position != start);
                    }

                    if (foundLoop && foundBroken)
                        continue islandAttempt;

                    solutions.Add(traces);
                }
                while (queue.Count > 0);

                if (solutions.Count == 1)
                {
                    map.Reset();
                    foreach (var (point, trace) in solutions[0])
                        map[point] = trace;
                    map.Save();
                    islands.Remove(island);
                }
            }
        }
        while (islands.Count > 0);
        Vis.Frame(force: true);

        if (map.TryFind('.') != null)
            throw new InvalidOperationException("No valid solution found.");

        var part2 = GetPrintTime(map);
        var part2Time = sw.Elapsed;

        part1.DumpAndAssert("Part 1", 290521, 8086139415);
        part2.DumpAndAssert("Part 2", 662985, 2663193, 8740966149);

        OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);
    });

static long GetPrintTime(Map map)
{
    var result = 0L;
    foreach (var point in map.AllPoints())
    {
        if (map[point] is '.' or '#')
            continue;
        var traceCost = map[point] switch
        {
            '|' => 2,
            '-' => 3,
            'F' => 5,
            '7' => 7,
            'L' => 11,
            'J' => 13,
            _ => 0
        };
        result += (1 + point.Y + point.X * 1000) * traceCost;
    }
    return result;
}

static void Move(Map map, ref Point position, ref Vector orientation)
{
    position = position.Move(orientation);
    var trace = map[position];
    orientation = trace switch
    {
        '|' when orientation.X == 0 => orientation,
        '-' when orientation.Y == 0 => orientation,
        'F' when orientation == '^' => '>',
        'F' when orientation == '<' => 'v',
        '7' when orientation == '^' => '<',
        '7' when orientation == '>' => 'v',
        'L' when orientation == 'v' => '>',
        'L' when orientation == '<' => '^',
        'J' when orientation == 'v' => '<',
        'J' when orientation == '>' => '^',
        '.' => orientation,
        _ => throw new InvalidOperationException($"Invalid operation for trace '{trace}' and orientation '{orientation}'")
    };
}

static char[] ValidTraces(Map map, Point position)
    => Constants.AllTraces.Where(trace => IsValidTrace(map, position, trace)).ToArray();

static bool IsValidTrace(Map map, Point position, char trace)
{
    if (position.X == 0 && trace is '-' or '7' or 'J')
        return false;
    if (position.X == map.Width - 1 && trace is '-' or 'F' or 'L')
        return false;
    if (position.Y == 0 && trace is '|' or 'J' or 'L')
        return false;
    if (position.Y == map.Height - 1 && trace is '|' or 'F' or '7')
        return false;

    if (position.X > 0)
    {
        var left = map[position.X - 1, position.Y];
        if (left is '#' or '|' or 'J' or '7' && trace is '-' or 'J' or '7')
            return false;
        if (left is '-' or 'F' or 'L' && trace is '|' or 'F' or 'L')
            return false;
    }
    if (position.X < map.Width - 1)
    {
        var right = map[position.X + 1, position.Y];
        if (right is '#' or '|' or 'F' or 'L' && trace is '-' or 'F' or 'L')
            return false;
        if (right is '-' or 'J' or '7' && trace is '|' or 'J' or '7')
            return false;
    }
    if (position.Y > 0)
    {
        var top = map[position.X, position.Y - 1];
        if (top is '#' or '-' or 'L' or 'J' && trace is '|' or 'L' or 'J')
            return false;
        if (top is '|' or 'F' or '7' && trace is '-' or 'F' or '7')
            return false;
    }
    if (position.Y < map.Height - 1)
    {
        var bottom = map[position.X, position.Y + 1];
        if (bottom is '#' or '-' or 'F' or '7' && trace is '|' or 'F' or '7')
            return false;
        if (bottom is '|' or 'J' or 'L' && trace is '-' or 'J' or 'L')
            return false;
    }
    return true;
}

static void RenderCell(Map map, Cell cell)
{
    Color EmptyCell = new(35, 35, 40, 255);
    Color TraceCell = new(20, 20, 25, 255);
    Color Blocked = Color.Gray;
    Color TraceColor = Color.Gold;
    Color CursorColor = Color.Red;

    var value = map[cell.Point];
    var sides = value switch
    {
        '|' => Sides.Up | Sides.Down,
        '-' => Sides.Left | Sides.Right,
        'F' => Sides.Down | Sides.Right,
        '7' => Sides.Down | Sides.Left,
        'L' => Sides.Up | Sides.Right,
        'J' => Sides.Up | Sides.Left,
        _ => Sides.None,
    };

    cell.Fill(value == '#'
        ? Blocked
        : sides != Sides.None
            ? TraceCell
            : EmptyCell);
    if (sides != Sides.None)
        cell.Connect(sides, cell.IsCursor ? CursorColor : TraceColor);
    else if (cell.IsCursor)
        cell.Outline(CursorColor);
}

static class Constants
{
    public static readonly char[] AllTraces = ['|', '-', 'F', '7', 'L', 'J'];
    public static readonly IReadOnlyDictionary<char, Vector[]> TraceDirections = new Dictionary<char, Vector[]>
    {
        ['|'] = ['v', '^'],
        ['-'] = ['>', '<'],
        ['F'] = ['>', 'v'],
        ['7'] = ['<', 'v'],
        ['L'] = ['>', '^'],
        ['J'] = ['<', '^']
    };
}
