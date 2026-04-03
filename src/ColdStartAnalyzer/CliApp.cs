using System.Globalization;
using System.Text.Json;

namespace ColdStartAnalyzer;

public static class CliApp
{
    public static int Run(string[] args)
    {
        if (args.Length < 1)
        {
            PrintUsage();
            return 1;
        }

        if (args[0] == "scan")
        {
            return RunScan(args[1..]);
        }

        if (args[0] == "help")
        {
            return RunWorkflowHelp(args[1..]);
        }

        return RunSingleTranscript(args[0]);
    }

    private static int RunSingleTranscript(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"Error: file not found: {filePath}");
            return 1;
        }

        try
        {
            var results = TranscriptAnalyzer.Analyze(filePath);
            string json = JsonSerializer.Serialize(results, AppJsonContext.Default.ListIntervalResult);
            Console.WriteLine(json);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int RunScan(string[] args)
    {
        if (args.Length < 1 || args[0] != "range")
        {
            Console.Error.WriteLine("Usage: coldstart-analyzer scan range --from YYYY-MM-DD [--to YYYY-MM-DD] --project-path <path> [--min-cost N]");
            return 1;
        }

        string? fromText = null;
        string? toText = null;
        string? projectPath = null;
        long? minCost = null;

        try
        {
            for (int i = 1; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg == "--from")
                {
                    fromText = ReadOptionValue(args, ref i, "--from");
                }
                else if (arg == "--to")
                {
                    toText = ReadOptionValue(args, ref i, "--to");
                }
                else if (arg == "--project-path")
                {
                    projectPath = ReadOptionValue(args, ref i, "--project-path");
                }
                else if (arg == "--min-cost")
                {
                    var raw = ReadOptionValue(args, ref i, "--min-cost");
                    if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed < 0)
                    {
                        Console.Error.WriteLine("Error: --min-cost must be a non-negative integer.");
                        return 1;
                    }

                    minCost = parsed;
                }
                else
                {
                    Console.Error.WriteLine($"Error: unknown option '{arg}'.");
                    return 1;
                }
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }

        if (fromText is null || projectPath is null)
        {
            Console.Error.WriteLine("Error: --from and --project-path are required.");
            return 1;
        }

        if (!DateOnly.TryParseExact(fromText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var fromDate))
        {
            Console.Error.WriteLine("Error: --from must be in YYYY-MM-DD format.");
            return 1;
        }

        DateOnly toDate;
        if (toText is null)
        {
            toDate = DateOnly.FromDateTime(DateTime.Now);
        }
        else if (!DateOnly.TryParseExact(toText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out toDate))
        {
            Console.Error.WriteLine("Error: --to must be in YYYY-MM-DD format.");
            return 1;
        }

        if (toDate < fromDate)
        {
            Console.Error.WriteLine("Error: --to cannot be earlier than --from.");
            return 1;
        }

        try
        {
            var options = new ScanRangeOptions(
                fromDate,
                toDate,
                Path.GetFullPath(projectPath),
                minCost ?? 0,
                TranscriptDiscovery.GetDefaultClaudeRoot(),
                TranscriptDiscovery.GetDefaultCodexRoot());
            var report = SessionScanRunner.Run(options);
            string json = JsonSerializer.Serialize(report, AppJsonContext.Default.ScanRangeReport);
            Console.WriteLine(json);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int RunWorkflowHelp(string[] args)
    {
        if (args.Length != 1)
        {
            Console.Error.WriteLine("Usage: coldstart-analyzer help <workflow-name>");
            Console.Error.WriteLine($"Available workflows: {string.Join(", ", WorkflowHelpCatalog.Names)}");
            return 1;
        }

        if (!WorkflowHelpCatalog.TryGet(args[0], out var text))
        {
            Console.Error.WriteLine($"Error: unknown workflow '{args[0]}'.");
            Console.Error.WriteLine($"Available workflows: {string.Join(", ", WorkflowHelpCatalog.Names)}");
            return 1;
        }

        Console.WriteLine(text);
        return 0;
    }

    private static string ReadOptionValue(string[] args, ref int i, string name)
    {
        if (i + 1 >= args.Length)
        {
            throw new InvalidOperationException($"Missing value for {name}.");
        }

        i++;
        return args[i];
    }

    private static void PrintUsage()
    {
        Console.Error.WriteLine("Usage:");
        Console.Error.WriteLine("  coldstart-analyzer <transcript.jsonl>");
        Console.Error.WriteLine("  coldstart-analyzer scan range --from YYYY-MM-DD [--to YYYY-MM-DD] --project-path <path> [--min-cost N]");
        Console.Error.WriteLine("  coldstart-analyzer help <workflow-name>");
    }
}
