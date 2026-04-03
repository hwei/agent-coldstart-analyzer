using System.Text.Json;
using ColdStartAnalyzer;

if (args.Length < 1)
{
    Console.Error.WriteLine("Usage: coldstart-analyzer <transcript.jsonl>");
    return 1;
}

string filePath = args[0];

if (!File.Exists(filePath))
{
    Console.Error.WriteLine($"Error: file not found: {filePath}");
    return 1;
}

// Auto-detect transcript source
var source = TranscriptDetector.Detect(filePath);
if (source == TranscriptSource.Unknown)
{
    Console.Error.WriteLine("Error: could not detect transcript source (expected Claude Code or Codex JSONL).");
    return 1;
}

// Parse transcript into intervals
List<ParsedInterval> intervals = source switch
{
    TranscriptSource.ClaudeCode => ClaudeCodeParser.Parse(filePath),
    TranscriptSource.Codex => CodexParser.Parse(filePath),
    _ => throw new InvalidOperationException("Unknown source"),
};

// Compute metrics
var results = MetricsComputer.Compute(intervals, source);

// Output JSON array to stdout
string json = JsonSerializer.Serialize(results, AppJsonContext.Default.ListIntervalResult);
Console.WriteLine(json);

return 0;
