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
var options = new HashSet<long> { target };
foreach (var instruction in instructions.Reverse())
{
    options = instruction.ReverseApply(options);
}
var part2 = options.Count;
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 3545, 13059428);
part2.DumpAndAssert("Part 2", 40);

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

internal partial class Instruction
{
    private readonly bool _hasCondition;
    private readonly Func<long, bool> _condition;
    private readonly Func<long, long> _operation;
    private readonly Func<long, long> _reverseOperation;

    public Instruction(string line)
    {
        var (value1, op, value2, direction, compareTo) = Parse(line);

        _hasCondition = compareTo.HasValue;
        _condition = compareTo.HasValue
            ? direction == '>'
                ? acc => acc > compareTo.Value
                : acc => acc < compareTo.Value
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

    public HashSet<long> ReverseApply(HashSet<long> accs)
    {
        var results = new HashSet<long>();
        foreach (var acc in accs)
        {
            if (_hasCondition)
            {
                if (_hasCondition && !_condition(acc))
                    results.Add(acc);

                var preChange = _reverseOperation(acc);
                if (_condition(preChange))
                    results.Add(preChange);
            }
            else
            {
                results.Add(_reverseOperation(acc));
            }
        }

        return results;
    }

    [ParseFormat("acc = {value1} {op} {value2} if acc {direction} {compareTo}")]
    [ParseFormat("acc = {value1} {op} {value2}")]
    internal static partial (string value1, char op, string value2, char? direction, long? compareTo) Parse(string line);
}
