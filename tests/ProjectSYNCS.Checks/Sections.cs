using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

// How the sections listed in Program.cs are run. All of them: in several processes at once, with only
// the failures printed and everything else in out/checks.txt. Named ones (`only`), or any other word on
// the command line (a report asked for): here, one after the other, printing as they go.
public static partial class Sections
{
    // The long ones, spread so each process ends at about the same time; every section not named here
    // runs in one more.
    private static readonly string[][] LongOnes =
    [
        ["PaintChecks"],
        ["CraftingChecks", "ForagePlaceChecks", "JarLotteryChecks"],
        ["VisitSimulation", "VisitChecks", "StoryChecks", "StoryEngineChecks", "OldEventChecks", "EventFaceChecks"],
        ["AccessoryArtChecks", "CosmeticScreenChecks", "AccessoryFitChecks", "BadgeChecks", "MascotWardrobeChecks"],
    ];

    private const int MostPrinted = 40;

    private static readonly List<(string Name, Func<Task> Run)> Listed = [];

    // The section's name is its class, read from the call itself.
    public static void Section(Func<Task> run, [CallerArgumentExpression(nameof(run))] string call = "") =>
        Listed.Add((ClassName().Match(call).Groups[1].Value, run));

    public static void Section(Action run, [CallerArgumentExpression(nameof(run))] string call = "") =>
        Section(() => { run(); return Task.CompletedTask; }, call);

    /// <summary>Runs what the command line asks for; the process's exit code.</summary>
    public static async Task<int> RunAsync(string[] args)
    {
        var known = Listed.Select(s => s.Name).ToHashSet();
        var only = args is ["only", var names, ..] ? names.Split(',') : null;
        var unknown = (only ?? []).Concat(LongOnes.SelectMany(p => p)).Where(n => !known.Contains(n)).ToList();
        if (unknown.Count > 0 || args is ["only"])
        {
            Console.WriteLine($"No such section: {string.Join(", ", unknown)}. There are: {string.Join(", ", known)}");
            return 1;
        }
        if (args.Length == 0) return await RunAllAsync();

        foreach (var (name, run) in Listed)
            if (only?.Contains(name) ?? true) await run();
        Console.WriteLine(Check.Failures == 0 ? "ALL CHECKS PASSED" : $"{Check.Failures} FAILURE(S)");
        return Check.Failures == 0 ? 0 : 1;
    }

    private static async Task<int> RunAllAsync()
    {
        var clock = Stopwatch.StartNew();
        var rest = Listed.Select(s => s.Name).Except(LongOnes.SelectMany(p => p)).ToArray();
        var parts = await Task.WhenAll(LongOnes.Append(rest).Select(RunPartAsync));

        var log = Path.Combine(StoryChecks.RepoRoot(), "tests", "ProjectSYNCS.Checks", "out", "checks.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        await File.WriteAllTextAsync(log, string.Concat(parts.Select(p => p.Output)));

        var failures = parts.SelectMany(p => p.Output.Split('\n')).Where(l => l.StartsWith("FAIL ")).Select(l => l.TrimEnd()).ToList();
        foreach (var line in failures.Take(MostPrinted)) Console.WriteLine(line);
        if (failures.Count > MostPrinted) Console.WriteLine($"… and {failures.Count - MostPrinted} more");
        // A part that died never counted its failures: its last lines say where.
        foreach (var (names, output, _) in parts.Where(p => p.Code != 0 && !p.Output.Contains(" FAILURE(S)")))
        {
            Console.WriteLine($"DIED while running {string.Join(", ", names)}:");
            foreach (var line in output.TrimEnd().Split('\n').TakeLast(15)) Console.WriteLine("  " + line.TrimEnd());
        }

        var passed = parts.All(p => p.Code == 0);
        Console.WriteLine($"{(passed ? "ALL CHECKS PASSED" : "CHECKS FAILED")}: {Listed.Count} sections in {clock.Elapsed.TotalSeconds:0} s, {failures.Count} failure(s). What they printed: tests/ProjectSYNCS.Checks/out/checks.txt");
        return passed ? 0 : 1;
    }

    private static async Task<(string[] Names, string Output, int Code)> RunPartAsync(string[] names)
    {
        using var part = Process.Start(new ProcessStartInfo("dotnet", [Assembly.GetExecutingAssembly().Location, "only", string.Join(',', names)])
        {
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
        })!;
        var errors = part.StandardError.ReadToEndAsync();
        var output = await part.StandardOutput.ReadToEndAsync();
        await part.WaitForExitAsync();
        return (names, output + await errors, part.ExitCode);
    }

    [GeneratedRegex(@"(\w+)\.Run\b")]
    private static partial Regex ClassName();
}
