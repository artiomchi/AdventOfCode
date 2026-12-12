#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("12.txt");
var rooms = Room.ParseRooms(inputs).ToDictionary(r => r.Name);
var parseTime = sw.Elapsed;

sw.Restart();
foreach (var room in rooms.Values)
{
    room.SolveMundane();
}
foreach (var room in rooms.Values)
{
    room.SolveRecursive(rooms);
}
var mapProcessTime = sw.Elapsed;

var part1 = 0L;
sw.Restart();
var startRoom = rooms['T'];
var minDistance = startRoom.RecursiveDistances.Values.Min() - 1;
Console.WriteLine("Min distance for T*1: " + minDistance);
var part1Time = sw.Elapsed;

var part2 = 0L;
sw.Restart();
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1");
part2.DumpAndAssert("Part 2");

OutputHelpers.PrintTimings(parseTime, mapProcessTime, part1Time, part2Time);

partial class Room
{
    private Room(char name, Map recursiveMap, Map mundaneMap)
    {
        Name = name;
        RecursiveMap = recursiveMap;
        MundaneMap = mundaneMap;

        Left = (0, mundaneMap.Height / 2);
        Right = (mundaneMap.Width - 1, mundaneMap.Height / 2);
        Top = (mundaneMap.Height / 2, 0);
        Bottom = (mundaneMap.Height / 2, mundaneMap.Width - 1);

        Debug.Assert(mundaneMap[Left] == '.');
        Debug.Assert(mundaneMap[Right] == '.');
        Debug.Assert(mundaneMap[Top] == '.');
        Debug.Assert(mundaneMap[Bottom] == '.');
    }

    public char Name { get; }
    public Map RecursiveMap { get; }
    public Map MundaneMap { get; }
    public Point Left { get; }
    public Point Right { get; }
    public Point Top { get; }
    public Point Bottom { get; }

    public Dictionary<Direction, int> MundaneDistances { get; } = [];
    public Dictionary<(Point, Point), int> RecursiveDistances { get; } = [];

    internal void SolveMundane()
    {
        void SolveFrom(Point start)
        {
            var targets = new[] { Left, Right, Top, Bottom }.Except([start]).ToArray();
            var distance = 0;
            var wave = new List<Point>([start]);
            var visited = new HashSet<Point>();
            while (wave.Count > 0)
            {
                foreach (var p in wave.Intersect(targets))
                    MundaneDistances[GetDirection(start, p)] = distance + 1;
                distance++;
                var nextWave = wave
                    .SelectMany(p => p.Neighbours(MundaneMap))
                    .Where(p => MundaneMap[p] != '#' && !visited.Contains(p))
                    .Distinct()
                    .ToList();
                foreach (var p in wave)
                    visited.Add(p);
                wave = nextWave;
            }
        }

        SolveFrom(Left);
        SolveFrom(Top);
        SolveFrom(Right);
        SolveFrom(Bottom);
    }

    internal void SolveRecursive(Dictionary<char, Room> rooms)
    {
        for (int i = 0; i < RecursiveMap.Width; i++)
        {
            for (int j = 0; j < RecursiveMap.Width; j++)
            {
                var start = (0, i);
                var end = (RecursiveMap.Width - 1, j);
                var cost = SolveRecursive(rooms, start, end);
                if (cost.HasValue)
                    RecursiveDistances[(start, end)] = cost.Value;
            }
        }
    }

    private Direction GetDirection(Point from, Point to)
    {
        if ((from, to) == (Left, Top))
            return Dir.UpLeft;
        if ((from, to) == (Left, Right))
            return Dir.Right;
        if ((from, to) == (Left, Bottom))
            return Dir.DownLeft;
        if ((from, to) == (Top, Left))
            return Dir.UpLeft;
        if ((from, to) == (Top, Bottom))
            return Dir.Down;
        if ((from, to) == (Top, Right))
            return Dir.UpRight;
        if ((from, to) == (Right, Top))
            return Dir.UpRight;
        if ((from, to) == (Right, Left))
            return Dir.Right;
        if ((from, to) == (Right, Bottom))
            return Dir.DownRight;
        if ((from, to) == (Bottom, Left))
            return Dir.DownLeft;
        if ((from, to) == (Bottom, Top))
            return Dir.Down;
        if ((from, to) == (Bottom, Right))
            return Dir.DownRight;

        return Dir.None;
    }

    private int? SolveRecursive(Dictionary<char, Room> rooms, Point start, Point end)
    {
        static Point GetEdge(Point room, Dir edge)
            => edge switch
            {
                Dir.Up => (room.X * 2 + 1, room.Y * 2),
                Dir.Left => (room.X * 2, room.Y * 2 + 1),
                Dir.Right => (room.X * 2 + 2, room.Y * 2 + 1),
                Dir.Down => (room.X * 2 + 1, room.Y * 2 + 2),
                _ => throw new NotSupportedException(),
            };

        var connections = new Dictionary<Point, Dictionary<Point, int>>();
        void RecordConnection(Point a, Point b, int cost)
        {
            if (!connections.ContainsKey(a))
                connections[a] = [];
            if (!connections.ContainsKey(b))
                connections[b] = [];
            connections[a][b] = cost;
            connections[b][a] = cost;
        }
        foreach (var point in RecursiveMap.AllPoints())
        {
            var room = rooms[RecursiveMap[point]];
            foreach (var (dir, cost) in room.MundaneDistances)
            {
                var (ad, bd) = dir switch
                {
                    Dir.Down => (Dir.Up, Dir.Down),
                    Dir.Right => (Dir.Left, Dir.Right),
                    Dir.UpLeft => (Dir.Left, Dir.Up),
                    Dir.UpRight => (Dir.Up, Dir.Right),
                    Dir.DownLeft => (Dir.Left, Dir.Down),
                    Dir.DownRight => (Dir.Down, Dir.Right),
                    _ => throw new NotSupportedException(),
                };
                RecordConnection(GetEdge(point, ad), GetEdge(point, bd), cost);
            }
        }

        // Adjust points to edges
        start = GetEdge(start, Dir.Left);
        end = GetEdge(end, Dir.Right);

        var costBase = RecursiveMap.Width;
        int getHCost(Point point)
        {
            var xdiff = Math.Abs(end.X - point.X);
            var ydiff = Math.Abs(end.Y - point.Y);
            return
                Math.Min(xdiff, ydiff) * costBase * 14 / 10 +
                (Math.Max(xdiff, ydiff) - Math.Min(xdiff, ydiff)) * costBase;
        }

        var gCosts = new Dictionary<Point, int> { [start] = 0 };
        var hCosts = new Dictionary<Point, int> { [start] = getHCost(start) };
        var open = new PriorityQueue<Point, int>();
        open.Enqueue(start, hCosts[start]);
        var closed = new HashSet<Point>();
        var parents = new Dictionary<Point, (Point, int)>();

        while (open.TryDequeue(out var current, out _))
        {
            if (closed.Contains(current))
                continue;
            closed.Add(current);

            if (current == end)
                break;

            foreach (var (next, gCost) in connections.GetValueOrDefault(current, []))
            {
                if (closed.Contains(next))
                    continue;

                var currentGCost = gCosts.GetValueOrDefault(next, int.MaxValue);
                if (gCost < currentGCost)
                {
                    gCosts[next] = gCost;
                    parents[next] = (current, gCost);

                    if (!hCosts.TryGetValue(next, out var hCost))
                        hCost = hCosts[next] = getHCost(next);
                    open.Enqueue(next, gCost + hCost);
                }
            }
        }

        if (!parents.ContainsKey(end))
            return null;

        var totalCost = 0;
        var currentPoint = end;
        while (parents.TryGetValue(currentPoint, out var x))
        {
            (currentPoint, var cost) = x;
            totalCost += cost;
        }
        return totalCost;
    }

    internal static List<Room> ParseRooms(string[] lines)
    {
        var rooms = new List<Room>();
        var i = 0;
        while (i < lines.Length)
        {
            var name = ParseName(lines[i]);
            i+=2;

            var mapEnd = i;
            while(!string.IsNullOrEmpty(lines[mapEnd]))
                mapEnd++;
            var recursiveMap = Map.FromLines(lines[i..mapEnd]);
            i = mapEnd + 1;

            mapEnd = i;
            while(lines.Length > mapEnd && !string.IsNullOrEmpty(lines[mapEnd]))
                mapEnd++;
            var mundaneMap = Map.FromLines(lines[i..mapEnd]);
            i = mapEnd + 2;

            rooms.Add(new Room(name, recursiveMap, mundaneMap));
        }

        return rooms;
    }

    [ParseFormat("Room \"{name}\":")]
    private static partial char ParseName(string line);
}
