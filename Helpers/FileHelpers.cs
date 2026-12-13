using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace AoC.Helpers;

public static partial class FileHelpers
{
    public static string ReadInputText(string fileName, [CallerFilePath] string scriptPath = null!)
        => File.ReadAllText(GetInputFilePath(fileName, scriptPath));
    public static string[] ReadInputLines(string fileName, [CallerFilePath] string scriptPath = null!)
        => File.ReadAllLines(GetInputFilePath(fileName, scriptPath));

    private static string GetInputFilePath(string fileName, string scriptPath)
    {
        var args = Environment.GetCommandLineArgs().Where(a => !a.StartsWith("--")).ToArray();
        if (args.Length > 1 && fileName.EndsWith(".txt"))
        {
            Console.WriteLine("Input file variant: " + args[1]);
            fileName = fileName[..^4] + "." + args[1] + ".txt";
        }

        var filePath = Path.Combine(Path.GetDirectoryName(scriptPath)!, ".inputs", fileName);
        if (!File.Exists(filePath))
        {
            var match = GetInputFileRegex().Match(fileName);
            if (!match.Success)
                throw new FileNotFoundException($"Input file not found: {filePath}");

            if (match.Groups["sample"].Success)
                throw new FileNotFoundException($"Sample input file not found: {filePath}");

            var yearPart = Path.GetFileName(Path.GetDirectoryName(scriptPath)!);
            if (!int.TryParse(yearPart, out var year))
                throw new InvalidOperationException($"Script is not located in a year folder: {scriptPath}");

            var sessionFileName = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(scriptPath)!, "..", ".session"));
            if (!File.Exists(sessionFileName))
                throw new InvalidOperationException($"Session file not found: {sessionFileName}. Can not download new input file. Get a new session cookie from adventofcode.com.");

            using var client = new HttpClient();
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://adventofcode.com/{year}/day/{match.Groups["day"].Value}/input");
            request.Headers.Add("Cookie", $"session={File.ReadAllText(sessionFileName).Trim()}");
            request.Headers.TryAddWithoutValidation("User-Agent", "AoC input downloader for github.com/artiomchi/AdventOfCode");
            using var response = client.SendAsync(request).GetAwaiter().GetResult();
            response.EnsureSuccessStatusCode();

            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
            File.WriteAllText(filePath, response.Content.ReadAsStringAsync().GetAwaiter().GetResult().TrimEnd('\n', '\r'));
            Console.WriteLine($"Downloaded input file to: {filePath}");
        }

        return filePath;
    }

    [GeneratedRegex(@"^0?(?<day>\d{1,2})(?<sample>\.sample)?\.txt$", RegexOptions.IgnoreCase)]
    private static partial Regex GetInputFileRegex();
}
