#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("06.txt");
var parseTime = sw.Elapsed;

sw.Restart();
var connections = new Dictionary<int, List<int>>();
foreach (var line in inputs)
{
    var lights = line
        .Split([',','-'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Select(int.Parse)
        .ToArray();
    foreach (var light in lights[1..])
    {
        var fromList = connections[lights[0]] = connections.GetValueOrDefault(lights[0], []);
        fromList.Add(light);

        var toList = connections[light] = connections.GetValueOrDefault(light, []);
        toList.Add(lights[0]);
    }
}
var corners = connections.Where(kv => kv.Value.Count == 2).Select(kv => kv.Key).ToArray();
var processTime = sw.Elapsed;

int part1;
sw.Restart();
var distanceMaps = corners.Select(corner => GetLongestDistanceMap(connections, corner)).ToArray();
part1 = connections.Keys.Single(light => distanceMaps.Select(dm => dm[light]).Distinct().Count() == 1);
var part1Time = sw.Elapsed;

sw.Restart();
var map = BuildMap(connections, corners[0]);
var tested = 0;
Vector? offset;
while ((offset = ValidateAndFindOffset(map)) == null  && tested++ < 7)
{
    map = tested == 4 ? map.Flip() : map.Rotate();
}
if (offset == null)
    throw new Exception("Unable to validate and find offset for the map.");

var part2 = map.Find(2026).Move(offset.Value);
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 6, 943);
part2.Coordinates.DumpAndAssert("Part 2", "(43, 58)");

OutputHelpers.PrintTimings(parseTime, processTime, part1Time, part2Time);

static Dictionary<int, int> GetLongestDistanceMap(Dictionary<int, List<int>> connections, int start)
{
    var distanceMap = new Dictionary<int, int>();
    var queue = new Queue<int>();
    queue.Enqueue(start);
    distanceMap[start] = 0;

    while (queue.Count > 0)
    {
        var current = queue.Dequeue();
        var currentDistance = distanceMap[current];
        foreach (var neighbor in connections[current])
        {
            if (!distanceMap.ContainsKey(neighbor))
            {
                distanceMap[neighbor] = currentDistance + 1;
                queue.Enqueue(neighbor);
            }
        }
    }

    return distanceMap;
}

static Map<int> BuildMap(Dictionary<int, List<int>> connections, int start)
{
    int width = 0, height = 0;
    var edge = new List<int> { start };
    int previous = -1, current = start;
    // Build the edge of the map by traversing the connections starting from the start node.
    do
    {
        var neighbours = connections[current];
        int next;
        if (edge.Count == 1)
        {
            next = neighbours[0];
        }
        else if (neighbours.Count == 2)
        {
            next = neighbours.Single(l => l != previous);
            // Update the width and height based on the number of discovered edge nodes.
            if (width == 0)
                width = edge.Count;
            else if (height == 0)
                height = edge.Count - width + 1;
        }
        else
        {
            next = neighbours.Single(l => l != previous && connections[l].Count <= 3);
        }

        if (next == start)
            break;

        edge.Add(next);
        previous = current;
        current = next;
    } while (current != start);

    // Build the initial map with the edge nodes placed correctly.
    var map = new Map<int>(width, height);
    for (int i = 0; i < map.Width; i++)
    {
        map[i, 0] = edge[i];
        map[i, height - 1] = edge[^(height - 1 + i)];
    }
    for (int i = 1; i < map.Height - 1; i++)
    {
        map[width - 1, i] = edge[width - 1 + i];
        map[0, i] = edge[^i];
    }

    // Fill the rest of the map with the remaining nodes.
    var queue = new Queue<(int, Point)>();
    queue.Enqueue((current, new Point(0, 1)));
    while (queue.Count > 0)
    {
        (current, var position) = queue.Dequeue();
        var newNeighbours = connections[current].Except(edge).ToList();
        var emptyPositions = Vector.Directions
            .Select(d => position.Move(d))
            .Where(p => p.IsInBounds(map) && map[p] == 0)
            .ToList();

        foreach (var nextLight in newNeighbours)
        {
            var nextNeighbours = connections[nextLight];
            var nextPosition = emptyPositions
                .Single(p =>
                {
                    var knownNeighbours = Vector.Directions
                        .Select(d => p.Move(d))
                        .Where(np => np.IsInBounds(map) && map[np] != 0)
                        .Select(np => map[np])
                        .ToList();
                    return nextNeighbours.Intersect(knownNeighbours).Count() == knownNeighbours.Count;
                });

            emptyPositions.Remove(nextPosition);
            map[nextPosition] = nextLight;
            edge.Add(nextLight);
            queue.Enqueue((nextLight, nextPosition));
        }
    }

    return map;
}

static Vector? ValidateAndFindOffset(Map<int> map)
{
    Point desired1 = (47, 30), desired2 = (29, 59), desired3 = (56, 35);

    var actual1 = map.Find(1);
    var offset = actual1.X > desired1.X ? actual1 - desired1 : desired1 - actual1;

    var point1 = actual1.Move(offset);
    var point2 = map.Find(2).Move(offset);
    var point3 = map.Find(3).Move(offset);

    if (point1 != desired1 || point2 != desired2 || point3 != desired3)
        return null;

    return offset;
}
