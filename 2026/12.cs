#!/usr/bin/env dotnet
#:project ../Helpers.Visualisers/AoC.Helpers.Visualisers.csproj
using System.Diagnostics;
using System.Reflection;
using AoC.Helpers;
using AoC.Helpers.Visualisers;
using Raylib_cs;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("12.txt");
var rooms = Room.ParseRooms(inputs).ToDictionary(r => r.Name);
var parseTime = sw.Elapsed;

#region Visualise
// void SolveBFS(Map map)
// {
//     foreach (var start in map.AllPoints().Where(p => p.X == 0 && map[p] is '.' or '*'))
//     {
//         var distance = 0;
//         var parents = new Dictionary<Point, Point>();
//         var wave = new List<Point>([start]);
//         var visited = new HashSet<Point>();
//         while (wave.Count > 0)
//         {
//             var endPoints = wave.Where(p => p.X == map.Width - 1);
//             foreach (var point in endPoints)
//             {
//                 var current = point;
//                 do
//                 {
//                     map[current] = '*';
//                 }
//                 while (parents.TryGetValue(current, out current));
//             }
//             if (endPoints.Any())
//                 break;

//             distance++;
//             var nextWave = wave
//                 .SelectMany(p => p.Neighbours(map).Select(n => (p, n)))
//                 .Where(x => map[x.n] != '#' && !visited.Contains(x.n))
//                 .Distinct()
//                 .ToList();
//             foreach (var (p, n) in nextWave)
//                 parents[n] = p;
//             foreach (var p in wave)
//                 visited.Add(p);
//             wave.Clear();
//             wave.AddRange(nextWave.Select(x => x.n));
//         }
//     }
// }

// var dimension = rooms.Values.First().MundaneMap.Width;
// var scenes = new List<IScene>();

// foreach (var room in rooms.Values)
// {
//     var mundaneT = new Map(dimension, dimension);
//     mundaneT.FillFrom(room.MundaneMap, (0, 0));
//     SolveBFS(mundaneT);
//     scenes.Add(Vis.Grid(room.Name + " mundane", mundaneT, RenderCell));
// }

// foreach (var room in rooms.Values)
// {
//     var recursiveT1 = new Map(dimension * dimension, dimension * dimension);
//     foreach (var point in room.RecursiveMap.AllPoints())
//         recursiveT1.FillFrom(rooms[room.RecursiveMap[point]].MundaneMap, (point.X * dimension, point.Y * dimension));
//     SolveBFS(recursiveT1);
//     scenes.Add(Vis.Grid(room.Name + " Recursive 1", recursiveT1, RenderCell));
// }

// if (dimension < 7)
// {
// foreach (var room in rooms.Values)
// {
//     var recursiveT2 = new Map(dimension * dimension * dimension, dimension * dimension * dimension);
//     foreach (var point1 in room.RecursiveMap.AllPoints())
//     {
//         var recursiveT2Map = rooms[room.RecursiveMap[point1]].RecursiveMap;
//         foreach (var point2 in recursiveT2Map.AllPoints())
//             recursiveT2.FillFrom(rooms[recursiveT2Map[point2]].MundaneMap, (point1.X * dimension * dimension + point2.X * dimension, point1.Y * dimension * dimension + point2.Y * dimension));
//     }
//     SolveBFS(recursiveT2);
//     scenes.Add(Vis.Grid(room.Name + " Recursive 2", recursiveT2, RenderCell));
// }
// }
#endregion


Vis.Run((r, p) => {}, () =>
{
    Vis.Frame(force: true);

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

    var rec1 = 0L;
    sw.Restart();
    var startRoom = rooms['T'];
    rec1 = startRoom.RecursiveDistances[Dir.Left][Dir.Right];
    var rec1Time = sw.Elapsed;

    var rec8 = 0L;
    sw.Restart();
    var rec8Time = sw.Elapsed;

    rec1.DumpAndAssert("T Recursive*1", 40, 1282);
    rec8.DumpAndAssert("T Recursive*8");

    OutputHelpers.PrintTimings(parseTime, mapProcessTime, rec1Time, rec8Time);
});

// static void RenderCell(Map map, Cell cell)
// {
//     var color = map[cell.Point] switch
//     {
//         '.' => new(35, 35, 40, 255),
//         '*' => Color.Gold,
//         '#' => Color.Gray,
//         _ => Color.Purple,
//     };
//     cell.Fill(color);
// }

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

    public Dictionary<Dir, Dictionary<Dir, int>> MundaneDistances { get; private set; } = [];
    public Dictionary<Dir, Dictionary<Dir, int>> RecursiveDistances { get; private set; } = [];

    public void SolveMundane()
    {
        MundaneDistances = SimpleSolve(
            p => Direction.Cardinal
                .Select(d => new PointEdge(p.Point.Move(d), d))
                .Where(p => p.Point.IsInBounds(MundaneMap) && MundaneMap[p.Point] != '#')
                .Select(p => (p, 1)));
            //p => p.Neighbours(MundaneMap).Where(p => MundaneMap[p] != '#').Select(p => (p, 1)));
    }

    public void SolveRecursive(Dictionary<char, Room> rooms)
    {
        RecursiveDistances = SimpleSolve(
            p =>
            {
                var result = new List<(PointEdge, int)>();
                var room = rooms[RecursiveMap[p.Point]];
                var roomSwitch = p.Edge switch
                {
                    Dir.Left when p.Point.X > 0 => (new PointEdge(p.Point.Move(Dir.Left), Dir.Right), 1),
                    Dir.Up when p.Point.Y > 0 => (new PointEdge(p.Point.Move(Dir.Up), Dir.Down), 1),
                    Dir.Right when p.Point.X < RecursiveMap.Width - 1 => (new PointEdge(p.Point.Move(Dir.Right), Dir.Left), 1),
                    Dir.Down when p.Point.Y < RecursiveMap.Height - 1 => (new PointEdge(p.Point.Move(Dir.Down), Dir.Up), 1),
                    _ => ((PointEdge, int)?)null,
                };
                if (roomSwitch.HasValue)
                    result.Add(roomSwitch.Value);

                if (MundaneDistances.TryGetValue(p.Edge, out var distances))
                {
                    foreach (var (dir, distance) in distances)
                    {
                        result.Add((new(p.Point, dir), distance));
                    }
                }
                return result;
            });
    }

    internal Dictionary<Dir, Dictionary<Dir, int>> SimpleSolve(Func<PointEdge, IEnumerable<(PointEdge, int)>> getNeighbours)
    {
        var result = new Dictionary<Dir, Dictionary<Dir, int>>();
        var dirMap = new Dictionary<Dir, PointEdge>
        {
            [Dir.Left] = new(Left, Dir.Left),
            [Dir.Up] = new(Top, Dir.Up),
            [Dir.Down] = new(Bottom, Dir.Down),
            [Dir.Right] = new(Right, Dir.Right),
        };
        void SolveFrom(Dir start)
        {
            var startPoint = dirMap[start];
            var targets = Direction.Cardinal.Except([start]).ToArray();
            var queue = new PriorityQueue<PointEdge, int>([(startPoint, 0)]);
            var visited = new HashSet<PointEdge>();
            while (queue.TryDequeue(out var current, out var currentDistance))
            {
                visited.Add(current);

                if (current != startPoint)
                {
                    var (endDir, currentMatch) = dirMap.SingleOrDefault(x => x.Value == current);
                    if (currentMatch == current)
                    {
                        if (!result.ContainsKey(start))
                            result[start] = [];
                        if (!result.ContainsKey(endDir))
                            result[endDir] = [];
                        result[start][endDir] = currentDistance;
                        result[endDir][start] = currentDistance;
                    }
                }

                foreach (var (neigbhour, distance) in getNeighbours(current))
                {
                    if (visited.Contains(neigbhour))
                        continue;

                    var newDist = distance + currentDistance;
                    queue.Enqueue(neigbhour, newDist);
                }
            }
        }

        SolveFrom(Dir.Left);
        SolveFrom(Dir.Up);
        SolveFrom(Dir.Down);

        return result;
    }

    // internal void SolveRecursive(Dictionary<char, Room> rooms)
    // {
    //     for (int i = 0; i < RecursiveMap.Width; i++)
    //     {
    //         for (int j = 0; j < RecursiveMap.Width; j++)
    //         {
    //             var start = (0, i);
    //             var end = (RecursiveMap.Width - 1, j);
    //             var cost = SolveRecursive(rooms, start, end);
    //             if (cost.HasValue)
    //                 RecursiveDistances[(start, end)] = cost.Value;
    //         }
    //     }
    // }

    // private Direction GetDirection(Dir from, Dir to)
    //     => (from, to) switch
    //     {
    //         (Dir.Left, Dir.Up)    => Dir.UpLeft,
    //         (Dir.Left, Dir.Right) => Dir.Right,
    //         (Dir.Left, Dir.Down)  => Dir.DownLeft,
    //         (Dir.Up, Dir.Left)    => Dir.UpLeft,
    //         (Dir.Up, Dir.Down) => Dir.Down,
    //         (Dir.Up, Dir.Right)  => Dir.UpRight,
    //         (Dir.Down, Dir.Left)    => Dir.DownLeft,
    //         (Dir.Down, Dir.Up) => Dir.Down,
    //         (Dir.Down, Dir.Right)  => Dir.DownRight,
    //         _ => Dir.None,
    //     };

    // private int? SolveRecursive(Dictionary<char, Room> rooms, Point start, Point end)
    // {
    //     static Point GetEdge(Point room, Dir edge)
    //         => edge switch
    //         {
    //             Dir.Up => (room.X * 2 + 1, room.Y * 2),
    //             Dir.Left => (room.X * 2, room.Y * 2 + 1),
    //             Dir.Right => (room.X * 2 + 2, room.Y * 2 + 1),
    //             Dir.Down => (room.X * 2 + 1, room.Y * 2 + 2),
    //             _ => throw new NotSupportedException(),
    //         };

    //     var connections = new Dictionary<Point, Dictionary<Point, int>>();
    //     void RecordConnection(Point a, Point b, int cost)
    //     {
    //         if (!connections.ContainsKey(a))
    //             connections[a] = [];
    //         if (!connections.ContainsKey(b))
    //             connections[b] = [];
    //         connections[a][b] = cost;
    //         connections[b][a] = cost;
    //     }
    //     foreach (var point in RecursiveMap.AllPoints())
    //     {
    //         var room = rooms[RecursiveMap[point]];
    //         foreach (var (dir, cost) in room.MundaneDistances)
    //         {
    //             var (ad, bd) = dir switch
    //             {
    //                 Dir.Down => (Dir.Up, Dir.Down),
    //                 Dir.Right => (Dir.Left, Dir.Right),
    //                 Dir.UpLeft => (Dir.Left, Dir.Up),
    //                 Dir.UpRight => (Dir.Up, Dir.Right),
    //                 Dir.DownLeft => (Dir.Left, Dir.Down),
    //                 Dir.DownRight => (Dir.Down, Dir.Right),
    //                 _ => throw new NotSupportedException(),
    //             };
    //             RecordConnection(GetEdge(point, ad), GetEdge(point, bd), cost);
    //         }
    //     }

    //     // Adjust points to edges
    //     start = GetEdge(start, Dir.Left);
    //     end = GetEdge(end, Dir.Right);

    //     var costBase = RecursiveMap.Width;
    //     int getHCost(Point point)
    //     {
    //         var xdiff = Math.Abs(end.X - point.X);
    //         var ydiff = Math.Abs(end.Y - point.Y);
    //         return
    //             Math.Min(xdiff, ydiff) * costBase * 14 / 10 +
    //             (Math.Max(xdiff, ydiff) - Math.Min(xdiff, ydiff)) * costBase;
    //     }

    //     var gCosts = new Dictionary<Point, int> { [start] = 0 };
    //     var hCosts = new Dictionary<Point, int> { [start] = getHCost(start) };
    //     var open = new PriorityQueue<Point, int>();
    //     open.Enqueue(start, hCosts[start]);
    //     var closed = new HashSet<Point>();
    //     var parents = new Dictionary<Point, (Point, int)>();

    //     while (open.TryDequeue(out var current, out _))
    //     {
    //         if (closed.Contains(current))
    //             continue;
    //         closed.Add(current);

    //         if (current == end)
    //             break;

    //         foreach (var (next, gCost) in connections.GetValueOrDefault(current, []))
    //         {
    //             if (closed.Contains(next))
    //                 continue;

    //             var currentGCost = gCosts.GetValueOrDefault(next, int.MaxValue);
    //             if (gCost < currentGCost)
    //             {
    //                 gCosts[next] = gCost;
    //                 parents[next] = (current, gCost);

    //                 if (!hCosts.TryGetValue(next, out var hCost))
    //                     hCost = hCosts[next] = getHCost(next);
    //                 open.Enqueue(next, gCost + hCost);
    //             }
    //         }
    //     }

    //     if (!parents.ContainsKey(end))
    //         return null;

    //     var totalCost = 0;
    //     var currentPoint = end;
    //     while (parents.TryGetValue(currentPoint, out var x))
    //     {
    //         (currentPoint, var cost) = x;
    //         totalCost += cost;
    //     }
    //     return totalCost;
    // }

    internal static List<Room> ParseRooms(string[] lines)
    {
        int dimension = 0;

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

            if (dimension == 0)
                dimension = recursiveMap.Width;

            Debug.Assert(recursiveMap.Width == dimension);
            Debug.Assert(recursiveMap.Height == dimension);
            Debug.Assert(mundaneMap.Width == dimension);
            Debug.Assert(mundaneMap.Height == dimension);

            rooms.Add(new Room(name, recursiveMap, mundaneMap));
        }

        return rooms;
    }

    [ParseFormat("Room \"{name}\":")]
    private static partial char ParseName(string line);
}

[DebuggerDisplay("({Point.X}, {Point.Y}) -> {Edge})")]
readonly record struct PointEdge(Point Point, Dir Edge);
