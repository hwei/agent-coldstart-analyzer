using System.Text.Json;

namespace ColdStartAnalyzer;

/// <summary>
/// Parses Codex CLI JSONL transcript files.
/// </summary>
public static class CodexParser
{
    public static List<ParsedInterval> Parse(string filePath)
    {
        var rawLines = ReadLines(filePath);
        return SliceIntoIntervals(rawLines);
    }

    private static List<CodexLine> ReadLines(string filePath)
    {
        var result = new List<CodexLine>();
        foreach (var raw in File.ReadLines(filePath))
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            try
            {
                var line = JsonSerializer.Deserialize(raw, AppJsonContext.Default.CodexLine);
                if (line != null) result.Add(line);
            }
            catch (JsonException)
            {
                // skip malformed lines
            }
        }
        return result;
    }

    private static List<ParsedInterval> SliceIntoIntervals(List<CodexLine> lines)
    {
        var intervals = new List<ParsedInterval>();
        ParsedInterval? current = null;

        // For deduplication of token_count events: track last seen total_token_usage key
        // Codex dedup: identical total_token_usage values are duplicates
        var seenTotalKeys = new HashSet<string>();

        // Running total_token_usage input to detect growth per call
        // We use last_token_usage.input_tokens as the context window size for each call
        // and deduplicate by total_token_usage fingerprint

        foreach (var line in lines)
        {
            if (line.Type == "event_msg" && IsUserMessage(line))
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
                seenTotalKeys = new HashSet<string>();
                continue;
            }

            if (current == null) continue;

            if (line.Type == "event_msg" && IsTokenCount(line))
            {
                var info = ExtractTokenInfo(line);
                if (info?.TotalTokenUsage == null || info.LastTokenUsage == null) continue;

                // Dedup key: total_token_usage fingerprint
                string dedupKey = $"{info.TotalTokenUsage.InputTokens}:{info.TotalTokenUsage.OutputTokens}:{info.TotalTokenUsage.ReasoningOutputTokens}";
                if (!seenTotalKeys.Add(dedupKey)) continue;

                long contextSize = info.LastTokenUsage.InputTokens;
                long outputTokens = info.LastTokenUsage.OutputTokens;
                current.LlmCalls.Add((contextSize, outputTokens));
            }
        }

        // Last interval stays open — include it
        if (current != null)
        {
            intervals.Add(current);
        }

        return intervals;
    }

    private static bool IsUserMessage(CodexLine line)
    {
        if (line.Payload.ValueKind != JsonValueKind.Object) return false;
        if (line.Payload.TryGetProperty("type", out var typeEl))
            return typeEl.GetString() == "user_message";
        return false;
    }

    private static bool IsTokenCount(CodexLine line)
    {
        if (line.Payload.ValueKind != JsonValueKind.Object) return false;
        if (line.Payload.TryGetProperty("type", out var typeEl))
            return typeEl.GetString() == "token_count";
        return false;
    }

    private static string? ExtractUserText(CodexLine line)
    {
        if (line.Payload.TryGetProperty("message", out var msg))
            return msg.GetString();
        return null;
    }

    private static CodexTokenInfo? ExtractTokenInfo(CodexLine line)
    {
        if (line.Payload.TryGetProperty("info", out var info))
        {
            try
            {
                return JsonSerializer.Deserialize(info.GetRawText(), AppJsonContext.Default.CodexTokenInfo);
            }
            catch { }
        }
        return null;
    }
}
