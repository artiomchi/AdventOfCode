#!/usr/bin/env dotnet
#:project ../Helpers/AoC.Helpers.csproj
using System.Diagnostics;
using AoC.Helpers;

var sw = Stopwatch.StartNew();
var inputs = FileHelpers.ReadInputText("05.txt");
var buttons = inputs.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(s => s.Trim('[', ']')).ToArray();
var parseTime = sw.Elapsed;

sw.Restart();
var buttonsCalc = new Dictionary<int, int> { [0] = 0 };

HashSet<int> newAdded = [0];
do
{
    HashSet<int> pending = [];

    foreach (var number in newAdded)
    {
        foreach (var button in buttons)
        {
            var newValue = ApplyButton(number, button);
            if (newValue > 9999)
                continue;

            var presses = buttonsCalc.GetValueOrDefault(number, 0) + 1;
            var existingPresses = buttonsCalc.GetValueOrDefault(newValue, int.MaxValue);
            if (presses < existingPresses)
            {
                buttonsCalc[newValue] = presses;
                pending.Add(newValue);
            }
        }
    }

    newAdded = pending;
}
while (newAdded.Count > 0);
var calcTime = sw.Elapsed;

buttonsCalc.Where(kv => kv.Value <= 3).Sum(kv => kv.Key).DumpAndAssert("Part 1", 4268, 22118);
buttonsCalc.Sum(kv => kv.Key).DumpAndAssert("Part 2", 35332647, 43595896);

OutputHelpers.PrintTimings(parseTime, calcTime);

static int ApplyButton(int value, string button)
    => button switch
    {
        "oct" => int.Parse(Convert.ToString(value, 8)),
        "bksp" => value / 10,
        _ when button[0] == '*' => value * int.Parse(button[1..]),
        _ when button[0] == '/' => value / int.Parse(button[1..]),
        _ when button.Length > 1 && button[1] == '-' => int.Parse(value.ToString().Replace(button[0], button[3])),
        _ => value * 10 + int.Parse(button)
    };

