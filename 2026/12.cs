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
for (int i = 1; i <= 9; i++)
{
    foreach (var room in rooms.Values)
    {
        room.SolveRecursive(rooms, i);
    }
}
var mapProcessTime = sw.Elapsed;

var startRoom = rooms['T'];
startRoom.Distances[0][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*0", 6, 34);
startRoom.Distances[1][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*1", 40, 1236);
startRoom.Distances[2][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*2");
startRoom.Distances[3][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*3");
startRoom.Distances[4][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*4");
startRoom.Distances[5][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*5");
startRoom.Distances[6][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*6");
startRoom.Distances[7][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*7");
startRoom.Distances[8][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*8");
startRoom.Distances[9][Dir.Left][Dir.Right].DumpAndAssert("T Recursive*9", 19472200);

OutputHelpers.PrintTimings(parseTime, mapProcessTime);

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

    public Dictionary<int, Dictionary<Dir, Dictionary<Dir, long>>> Distances { get; private set; } = [];

    public void SolveMundane()
    {
        Distances[0] = SimpleSolve(
            p => Direction.Cardinal
                .Select(d => new PointEdge(p.Point.Move(d), d))
                .Where(p => p.Point.IsInBounds(MundaneMap) && MundaneMap[p.Point] != '#')
                .Select(p => (p, 1L)));
    }

    public void SolveRecursive(Dictionary<char, Room> rooms, int recursionLevel)
    {
        Distances[recursionLevel] = SimpleSolve(
            p =>
            {
                var result = new List<(PointEdge, long)>();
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

                var room = rooms[RecursiveMap[p.Point]];
                if (room.Distances[recursionLevel - 1].TryGetValue(p.Edge, out var distances))
                {
                    foreach (var (dir, distance) in distances)
                    {
                        result.Add((new(p.Point, dir), distance));
                    }
                }
                return result;
            });
    }

    internal Dictionary<Dir, Dictionary<Dir, long>> SimpleSolve(Func<PointEdge, IEnumerable<(PointEdge, long)>> getNeighbours)
    {
        var result = new Dictionary<Dir, Dictionary<Dir, long>>();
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
            var queue = new PriorityQueue<PointEdge, long>([(startPoint, 0)]);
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
                        if (!result[start].TryGetValue(endDir, out var oldDistance))
                            result[start][endDir] = currentDistance;
                        if (!result[endDir].TryGetValue(start, out oldDistance))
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
