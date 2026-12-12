#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("11.txt");
var instructions = inputs.Select(line => new Instruction(line)).ToArray();
var parseTime = sw.Elapsed;

var target = 2026L;

sw.Restart();
var part1 = instructions.Aggregate(target, (current, instruction) => instruction.Apply(current));
var part1Time = sw.Elapsed;

sw.Restart();
var options = new List<Solutions> { target };
Console.WriteLine("Instructions: " + instructions.Length);
foreach (var instruction in instructions.Reverse())
{
    options = instruction.ReverseApply(options);
}
var part2 = options.CountSolutions();

var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 3545, 13059428);
part2.DumpAndAssert("Part 2", 40, 142216182003510);

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

internal partial class Instruction
{
    private readonly char? _conditionDirection;
    private readonly long? _conditionValue;
    private readonly Func<long, bool> _condition;
    private readonly Func<long, long> _operation;
    private readonly Func<long, long> _reverseOperation;

    public Instruction(string line)
    {
        (var value1, var op, var value2, _conditionDirection, _conditionValue) = Parse(line);

        _condition = _conditionValue.HasValue
            ? _conditionDirection == '>'
                ? acc => acc > _conditionValue.Value
                : acc => acc < _conditionValue.Value
            : acc => true;
        var intValue = op == '+' ? long.Parse(value2) : long.Parse(value1);
        _operation = op == '+'
            ? acc => acc + intValue
            : acc => intValue - acc;
        _reverseOperation = op == '+'
            ? acc => acc - intValue
            : acc => intValue - acc;
    }

    public long Apply(long acc)
    {
        if (_condition(acc))
            acc = _operation(acc);
        return acc;
    }

    public List<Solutions> ReverseApply(List<Solutions> accs)
    {
        if (_conditionDirection.HasValue && _conditionValue.HasValue)
        {
            var results = new List<Solutions>();
            foreach (var acc in accs)
            {
                void ValidateAndAdd(Solutions solutions, bool shouldMatch = false)
                {
                    var split = solutions.Split(_conditionDirection.Value, _conditionValue.Value);
                    foreach (var s in split.Enumerate())
                    {
                        if (_condition(s.Min) == shouldMatch)
                            results.Add(s);
                    }
                }

                ValidateAndAdd(acc, shouldMatch: false);

                var preChange = acc.Apply(_reverseOperation);
                ValidateAndAdd(preChange, shouldMatch: true);
            }

            if (results.Count > 1)
            {
                results.Sort((s1, s2) => s1.Min.CompareTo(s2.Min));
                for (int i = results.Count - 2; i >= 0; i--)
                {
                    if (results[i].Max + 1 >= results[i + 1].Min)
                    {
                        results[i] = Solutions.From(results[i].Min, results[i + 1].Max);
                        results.RemoveAt(i + 1);
                    }
                }
            }
            return results;
        }
        else
        {
            for (int i = 0; i < accs.Count; i++)
            {
                accs[i] = accs[i] switch
                {
                    long l => _reverseOperation(l),
                    SolutionRange r => Solutions.From(_reverseOperation(r.Min), _reverseOperation(r.Max))
                };
            }
            return accs;
        }
    }

    [ParseFormat("acc = {value1} {op} {value2} if acc {direction} {compareTo}")]
    [ParseFormat("acc = {value1} {op} {value2}")]
    internal static partial (string value1, char op, string value2, char? direction, long? compareTo) Parse(string line);
}

readonly union Solutions(long, SolutionRange)
{
    internal static Solutions From(long min, long max)
        => min == max
            ? min
            : min > max
            ? new SolutionRange(max, min)
            : new SolutionRange(min, max);
}

readonly record struct SolutionRange(long Min, long Max)
{
    public long Count => Max - Min + 1;
}

static class Extensions
{
    extension(IEnumerable<Solutions> solutions)
    {
        internal long CountSolutions()
            => solutions.Aggregate(
                0L,
                (a, s) => a + s switch
                {
                    long l => 1,
                    SolutionRange r => r.Count,
                });
    }

    extension((Solutions, Solutions?) split)
    {
        internal IEnumerable<Solutions> Enumerate()
        {
            yield return split.Item1;
            if (split.Item2 != null)
                yield return split.Item2.Value;
        }
    }

    extension(Solutions solutions)
    {
        internal long Min
            => solutions switch
            {
                long l => l,
                SolutionRange r => r.Min,
            };
        internal long Max
            => solutions switch
            {
                long l => l,
                SolutionRange r => r.Max,
            };

        internal (Solutions, Solutions?) Split(char condition, long value)
        {
            if (solutions is not SolutionRange range)
                return (solutions, null);

            if ((condition == '<' && value <= range.Min) ||
                (condition == '>' && value >= range.Max) ||
                value < range.Min || value > range.Max)
            {
                return (solutions, null);
            }

            if (range.Count == 2)
                return (range.Min, range.Max);
            if (value == range.Min)
                return (range.Min, Solutions.From(range.Min + 1, range.Max));
            if (value == range.Max)
                return (Solutions.From(range.Min, range.Max - 1), range.Max);
            return condition == '>'
                ? (Solutions.From(range.Min, value), Solutions.From(value + 1, range.Max))
                : (Solutions.From(range.Min, value - 1), Solutions.From(value, range.Max));
        }

        internal Solutions Apply(Func<long, long> operation)
            => solutions switch
            {
                long l => operation(l),
                SolutionRange r => Solutions.From(operation(r.Min), operation(r.Max)),
            };
    }
}
