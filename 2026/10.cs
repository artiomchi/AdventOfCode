#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("10.txt");
var mapSets = new List<MapSolver[]>();
var startMapParse = 0;
for (int i = 0; i <= inputs.Length; i++)
{
    if (startMapParse < i && (i == inputs.Length || string.IsNullOrEmpty(inputs[i])))
    {
        var mapLines = inputs[startMapParse..i];
        var setMaps = new MapSolver[mapLines[1].Count(c => c == '@')];

        int startPos = -1;
        for (int j = 0; j < setMaps.Length; j++)
        {
            startPos = mapLines[1].IndexOf('@', ++startPos);
            var endPos = mapLines[^2].IndexOf('S', startPos);

            var innerMap = Map.FromLines(mapLines[1..^1].Select(l => l[startPos..(endPos + 1)]).ToArray());
            setMaps[j] = new MapSolver(innerMap);
        }

        mapSets.Add(setMaps);
        startMapParse = i + 1;
    }
}
var parseTime = sw.Elapsed;

var part1 = 1L;
sw.Restart();
foreach (var mapSet in mapSets)
{
    var mapTotal = 0;
    foreach (var map in mapSet)
    {
        mapTotal += map.DistanceFrom(map.Robot);
    }

    part1 *= mapTotal;
}
var part1Time = sw.Elapsed;

var part2 = 1L;
sw.Restart();
var starMaps = mapSets.Select(m => new StarMapWrapper(m)).ToList();
foreach (var map in starMaps)
{
    var gCosts = new Dictionary<StarPoint, int> { [map.Robot] = 0 };
    var open = new PriorityQueue<StarPoint, int>();
    open.Enqueue(map.Robot, map.GetHCost(map.Robot));
    var closed = new HashSet<StarPoint>();
    var parents = new Dictionary<StarPoint, (StarPoint, char)>();

    while (open.TryDequeue(out var current, out _))
    {
        if (closed.Contains(current))
            continue;
        closed.Add(current);

        if (current == map.Shelter)
            break;

        foreach (var (next, direction) in map.GetNeighbours(current))
        {
            if (closed.Contains(next))
                continue;

            var gCost = gCosts[current] + 10;
            var currentGCost = gCosts.GetValueOrDefault(next, int.MaxValue);
            if (gCost < currentGCost)
            {
                gCosts[next] = gCost;
                parents[next] = (current, direction);

                open.Enqueue(next, gCost + map.GetHCost(next));
            }
        }
    }

    var path = "";
    var currentPoint = map.Shelter;
    while (parents.ContainsKey(currentPoint))
    {
        (currentPoint, var dir) = parents[currentPoint];
        path = dir + path;
    }
    part2 *= path.Length;
}
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 48384, 39055785984);
part2.DumpAndAssert("Part 2", 11424, 821887500);

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

class StarMapWrapper
{
    private readonly Dictionary<StarPoint, int> _heuristics = [];
    private readonly MapSolver[] _maps;

    public StarMapWrapper(MapSolver[] maps)
    {
        _maps = maps;
        Robot = new StarPoint(_maps.Select(x => x.Robot));
        Shelter = new StarPoint(_maps.Select(x => x.Shelter));
    }

    public StarPoint Robot { get; }
    public StarPoint Shelter { get; }

    public IEnumerable<(StarPoint, char)> GetNeighbours(StarPoint point)
    {
        foreach (var direction in new[] { '^', '>', 'v', '<' })
        {
            var canMove = false;
            var newPoints = new Point[point.Count];
            for (int i = 0; i < point.Count; i++)
            {
                var position = point[i];
                var map = _maps[i].Map;
                var newLoc = position + direction;
                if (newLoc.IsInBounds(map) && map[newLoc] != '#')
                {
                    canMove = true;
                    newPoints[i] = newLoc;
                }
                else
                {
                    newPoints[i] = position;
                }
            }
            if (canMove)
                yield return (new StarPoint(newPoints), direction);
        }
    }

    public int GetHCost(StarPoint point)
    {
        if (_heuristics.TryGetValue(point, out var hcostval))
            return hcostval;

        if (point == Shelter)
            return 0;

        hcostval = 0;
        for (int index = 0; index < point.Count; index++)
        {
            var distance = _maps[index].DistanceFrom(point[index]);
            hcostval = Math.Max(hcostval, distance * 10);
        }
        return hcostval;
    }
}

readonly record struct StarPoint
{
    private readonly Point[] _coordinates;

    public StarPoint(IEnumerable<Point> coordinates)
    {
        _coordinates = coordinates.ToArray();
    }

    public int Count => _coordinates.Length;

    public Point this[int index] => _coordinates[index];

    public bool Equals(StarPoint other)
    {
        if (Count != other.Count)
            return false;

        for (int i = 0; i < Count; i++)
        {
            if (this[i] != other[i])
                return false;
        }

        return true;
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        for (int i = 0; i < Count; i++)
            hash.Add(this[i]);
        return hash.ToHashCode();
    }
}

class MapSolver
{
    private readonly Dictionary<Point, int> _distances = [];
    public MapSolver(Map map)
    {
        Map = map;
        Robot = map.Find('@');
        Shelter = map.Find('S');
        BuildDistances();
    }

    public Map Map { get; }
    public Point Robot { get; }
    public Point Shelter { get; }

    public int DistanceFrom(Point start)
        => _distances[start];

    private void BuildDistances()
    {
        var position = Shelter;
        var distance = 0;
        var wave = new List<Point>([position]);
        var visited = new HashSet<Point>();
        while (wave.Count > 0)
        {
            foreach (var p in wave)
                _distances[p] = distance;
            distance++;
            var nextWave = wave
                .SelectMany(p => p.Neighbours(Map))
                .Where(p => Map[p] != '#' && !visited.Contains(p))
                .Distinct()
                .ToList();
            foreach (var p in wave)
                visited.Add(p);
            wave = nextWave;
        }
    }
}
