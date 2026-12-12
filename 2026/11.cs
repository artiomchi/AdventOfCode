#!/usr/bin/env dotnet
#:package Microsoft.Z3@4.11.2
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;
using Microsoft.Z3;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputLines("11.txt");
var instructions = inputs.Select(line => new Instruction(line)).ToArray();
var parseTime = sw.Elapsed;

var target = 2026L;

sw.Restart();
var part1 = instructions.Aggregate(target, (current, instruction) => instruction.Apply(current));
var part1Time = sw.Elapsed;

sw.Restart();
using var ctx = new Context();
var solver = ctx.MkSolver();

var x = ctx.MkIntConst("x");
var acc = x;
foreach (var (index, line) in inputs.Index())
{
    var exp = Z3Helper.ParseInstruction(ctx, index, line, ref acc);
    solver.Add(exp);
}
solver.Add(ctx.MkEq(acc, ctx.MkInt(2026)));

var part2 = 0;
while (true)
{
    var status = solver.Check();
    if (status == Status.UNSATISFIABLE)
        break;
    if (status != Status.SATISFIABLE)
        throw new InvalidOperationException($"Z3 returned {status}.");

    var model = solver.Model;
    var x1Value = model.Evaluate(x, true);
    solver.Add(ctx.MkNot(ctx.MkEq(x, x1Value)));
    part2++;
}
var part2Time = sw.Elapsed;

part1.DumpAndAssert("Part 1", 3545, 13059428);
part2.DumpAndAssert("Part 2", 40);

OutputHelpers.PrintTimings(parseTime, part1Time, part2Time);

internal partial class Instruction
{
    private readonly Func<long, bool> _condition;
    private readonly Func<long, long> _operation;

    public Instruction(string line)
    {
        var (value1, op, value2, direction, compareTo) = Parse(line);

        _condition = compareTo.HasValue
            ? direction == '>'
                ? acc => acc > compareTo.Value
                : acc => acc < compareTo.Value
            : acc => true;
        var intValue = op == '+' ? long.Parse(value2) : long.Parse(value1);
        _operation = op == '+'
            ? acc => acc + intValue
            : acc => intValue - acc;
    }

    public long Apply(long acc)
    {
        if (_condition(acc))
            acc = _operation(acc);
        return acc;
    }

    [ParseFormat("acc = {value1} {op} {value2} if acc {direction} {compareTo}")]
    [ParseFormat("acc = {value1} {op} {value2}")]
    internal static partial (string value1, char op, string value2, char? direction, long? compareTo) Parse(string line);
}

public static partial class Z3Helper
{
    internal static BoolExpr ParseInstruction(Context ctx, int index, string instruction, ref IntExpr acc)
    {
        var (value1, op, value2, direction, compareTo) = Parse(instruction);
        var result = ctx.MkIntConst("acc" + index);
        var operation = op == '+'
            ? ctx.MkAdd(acc, ctx.MkInt(long.Parse(value2)))
            : ctx.MkSub(ctx.MkInt(long.Parse(value1)), acc);

        BoolExpr resultExpr;
        if (direction != null && compareTo != null)
        {
            var cond = direction == '>'
                ? ctx.MkGt(acc, ctx.MkInt(compareTo.Value))
                : ctx.MkLt(acc, ctx.MkInt(compareTo.Value));
            resultExpr = ctx.MkEq(result, ctx.MkITE(cond, operation, acc));
        }
        else
        {
            resultExpr = ctx.MkEq(result, operation);
        }

        acc = result;
        return resultExpr;
    }

    [ParseFormat("acc = {value1} {op} {value2} if acc {direction} {compareTo}")]
    [ParseFormat("acc = {value1} {op} {value2}")]
    internal static partial (string value1, char op, string value2, char? direction, long? compareTo) Parse(string line);
}
