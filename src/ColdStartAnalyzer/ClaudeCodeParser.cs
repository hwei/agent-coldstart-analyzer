using System.Text.Json;

namespace ColdStartAnalyzer;

/// <summary>
/// Parses Claude Code JSONL transcript files.
/// </summary>
public static class ClaudeCodeParser
{
    public static List<ParsedInterval> Parse(string filePath)
    {
        var lines = ReadLines(filePath);
        return SliceIntoIntervals(lines, filePath);
    }

    private static List<ClaudeCodeLine> ReadLines(string filePath)
    {
        var result = new List<ClaudeCodeLine>();
        foreach (var raw in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            try
            {
                var line = JsonSerializer.Deserialize(raw, AppJsonContext.Default.ClaudeCodeLine);
                if (line != null) result.Add(line);
            }
            catch (JsonException)
            {
                // skip malformed lines
            }
        }
        return result;
    }

    private static List<ParsedInterval> SliceIntoIntervals(List<ClaudeCodeLine> lines, string filePath)
    {
        var intervals = new List<ParsedInterval>();
        ParsedInterval? current = null;
        // Track uuids seen in current interval for dedup
        var seenUuids = new HashSet<string>();

        string? sessionDir = Path.GetDirectoryName(filePath);
        string? sessionId = Path.GetFileNameWithoutExtension(filePath);
        string? subagentDir = sessionDir != null && sessionId != null
            ? Path.Combine(sessionDir, sessionId, "subagents")
            : null;

        foreach (var line in lines)
        {
            // Skip sidechain (subagent) messages in the main file
            if (line.IsSidechain) continue;

            if (line.Type == "user" && IsExternalUserMessage(line))
            {
                // Finalize previous interval
                if (current != null)
                {
                    current.EndTime = line.Timestamp;
                    intervals.Add(current);
                }

                // Start new interval
                current = new ParsedInterval
                {
                    UserPrompt = ExtractUserText(line),
                    StartTime = line.Timestamp,
                };
                seenUuids = new HashSet<string>();
                continue;
            }

            if (current == null) continue;

            if (line.Type == "assistant" && line.Message?.Usage != null)
            {
                var uuid = line.Uuid ?? string.Empty;
                if (!string.IsNullOrEmpty(uuid) && !seenUuids.Add(uuid))
                {
                    // Duplicate — same UUID already processed
                    continue;
                }

                var usage = line.Message.Usage;
                long contextSize = usage.InputTokens + usage.CacheReadInputTokens + usage.CacheCreationInputTokens;
                current.LlmCalls.Add((contextSize, usage.OutputTokens));
            }
        }

        // Last interval stays open (no closing user message) — include it
        if (current != null)
        {
            intervals.Add(current);
        }

        // Attach subagent paths to each interval (simplified: attach all subagents to all intervals)
        // A more precise approach would require correlating timestamps; for V1 we attach to every interval.
        if (subagentDir != null && Directory.Exists(subagentDir))
        {
            var subagentFiles = Directory.GetFiles(subagentDir, "*.jsonl");
            // Assign subagents to intervals based on message timestamps
            AssignSubagentsToIntervals(intervals, subagentFiles);
        }

        return intervals;
    }

    private static void AssignSubagentsToIntervals(List<ParsedInterval> intervals, string[] subagentFiles)
    {
        // For each subagent file, read first timestamp and assign to matching interval
        foreach (var subFile in subagentFiles)
        {
            string? firstTimestamp = null;
            foreach (var raw in File.ReadLines(subFile))
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                try
                {
                    var line = JsonSerializer.Deserialize(raw, AppJsonContext.Default.ClaudeCodeLine);
                    if (line?.Timestamp != null)
                    {
                        firstTimestamp = line.Timestamp;
                        break;
                    }
                }
                catch { }
            }

            if (firstTimestamp == null)
            {
                // Can't determine, attach to all intervals
                foreach (var interval in intervals)
                    interval.SubagentPaths.Add(subFile);
                continue;
            }

            // Find the interval that contains this timestamp
            bool assigned = false;
            for (int i = 0; i < intervals.Count; i++)
            {
                var interval = intervals[i];
                string? start = interval.StartTime;
                string? end = interval.EndTime;

                bool afterStart = start == null || string.Compare(firstTimestamp, start, StringComparison.Ordinal) >= 0;
                bool beforeEnd = end == null || string.Compare(firstTimestamp, end, StringComparison.Ordinal) < 0;

                if (afterStart && beforeEnd)
                {
                    interval.SubagentPaths.Add(subFile);
                    assigned = true;
                    break;
                }
            }

            if (!assigned && intervals.Count > 0)
            {
                // Attach to last interval as fallback
                intervals[^1].SubagentPaths.Add(subFile);
            }
        }
    }

    private static bool IsExternalUserMessage(ClaudeCodeLine line)
    {
        if (line.Message == null) return false;
        // External user message: content is a plain string
        return line.Message.Content.ValueKind == JsonValueKind.String;
    }

    private static string? ExtractUserText(ClaudeCodeLine line)
    {
        if (line.Message?.Content.ValueKind == JsonValueKind.String)
            return line.Message.Content.GetString();
        return null;
    }

    /// <summary>
    /// Computes the context growth across all subagent transcripts for a given set of paths.
    /// Returns (totalContextGrowth, subagentCount).
    /// </summary>
    public static (long TotalContextGrowth, int SubagentCount) ComputeSubagentMetrics(List<string> subagentPaths)
    {
        long total = 0;
        int count = 0;

        foreach (var path in subagentPaths)
        {
            var (growth, _) = ComputeSubagentFileMetrics(path);
            total += growth;
            count++;
        }

        return (total, count);
    }

    private static (long ContextGrowth, long OutputTokens) ComputeSubagentFileMetrics(string filePath)
    {
        long firstContext = -1;
        long lastContext = -1;
        long outputTokens = 0;
        var seenUuids = new HashSet<string>();

        foreach (var raw in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            try
            {
                var line = JsonSerializer.Deserialize(raw, AppJsonContext.Default.ClaudeCodeLine);
                if (line?.Type == "assistant" && line.Message?.Usage != null)
                {
                    var uuid = line.Uuid ?? string.Empty;
                    if (!string.IsNullOrEmpty(uuid) && !seenUuids.Add(uuid)) continue;

                    var usage = line.Message.Usage;
                    long ctx = usage.InputTokens + usage.CacheReadInputTokens + usage.CacheCreationInputTokens;
                    if (firstContext < 0) firstContext = ctx;
                    lastContext = ctx;
                    outputTokens += usage.OutputTokens;
                }
            }
            catch { }
        }

        long growth = (firstContext >= 0 && lastContext >= 0) ? Math.Max(0, lastContext - firstContext) : 0;
        return (growth, outputTokens);
    }
}
