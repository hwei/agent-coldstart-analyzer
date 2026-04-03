namespace ColdStartAnalyzer;

public static class TranscriptAnalyzer
{
    public static List<IntervalResult> Analyze(string transcriptPath)
    {
        var source = TranscriptDetector.Detect(transcriptPath);
        if (source == TranscriptSource.Unknown)
        {
            throw new InvalidOperationException("could not detect transcript source (expected Claude Code or Codex JSONL).");
        }

        List<ParsedInterval> intervals = source switch
        {
            TranscriptSource.ClaudeCode => ClaudeCodeParser.Parse(transcriptPath),
            TranscriptSource.Codex => CodexParser.Parse(transcriptPath),
            _ => throw new InvalidOperationException("unknown transcript source"),
        };

        return MetricsComputer.Compute(intervals, source);
    }
}
