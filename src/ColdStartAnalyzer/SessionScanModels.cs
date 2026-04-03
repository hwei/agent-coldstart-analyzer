using System.Globalization;

namespace ColdStartAnalyzer;

public sealed record ScanRangeOptions(
    DateOnly FromDate,
    DateOnly ToDate,
    string ProjectPath,
    long MinCost,
    string ClaudeRoot,
    string CodexRoot);

public sealed record DiscoveredSession(
    TranscriptSource Source,
    string SessionId,
    DateTimeOffset SessionTime,
    string TranscriptPath);

public sealed record AnalyzedSession(
    DiscoveredSession Session,
    List<IntervalResult> Intervals);

public static class SessionFormatting
{
    public static string ToIsoUtc(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);
    }
}
