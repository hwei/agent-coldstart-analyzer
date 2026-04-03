namespace ColdStartAnalyzer;

/// <summary>
/// Computes cold-start metrics from parsed intervals.
/// </summary>
public static class MetricsComputer
{
    // Floor to avoid division by zero
    private const long OutputFloor = 1;

    public static List<IntervalResult> Compute(List<ParsedInterval> intervals, TranscriptSource source)
    {
        var results = new List<IntervalResult>();

        for (int i = 0; i < intervals.Count; i++)
        {
            var interval = intervals[i];
            var result = ComputeInterval(i, interval, source);
            results.Add(result);
        }

        return results;
    }

    private static IntervalResult ComputeInterval(int index, ParsedInterval interval, TranscriptSource source)
    {
        // Compute main agent context growth
        long mainContextGrowth = ComputeContextGrowth(interval.LlmCalls);

        // Compute agent output tokens (sum of deduplicated output tokens)
        long agentOutputTokens = 0;
        foreach (var (_, outputTokens) in interval.LlmCalls)
            agentOutputTokens += outputTokens;

        // Subagent context growth (Claude Code only)
        long subagentContextGrowth = 0;
        int subagentCount = 0;
        if (source == TranscriptSource.ClaudeCode && interval.SubagentPaths.Count > 0)
        {
            var (growth, count) = ClaudeCodeParser.ComputeSubagentMetrics(interval.SubagentPaths);
            subagentContextGrowth = growth;
            subagentCount = count;
        }

        long coldStartCostTokens = mainContextGrowth + subagentContextGrowth;
        double burdenRatio = (double)coldStartCostTokens / Math.Max(agentOutputTokens, OutputFloor);

        return new IntervalResult
        {
            IntervalIndex = index,
            UserPrompt = interval.UserPrompt,
            StartTime = interval.StartTime,
            EndTime = interval.EndTime,
            ColdStartCostTokens = coldStartCostTokens,
            AgentOutputTokens = agentOutputTokens,
            BurdenRatio = Math.Round(burdenRatio, 4),
            SubagentCount = subagentCount,
        };
    }

    private static long ComputeContextGrowth(List<(long ContextSize, long OutputTokens)> calls)
    {
        if (calls.Count == 0) return 0;

        long first = calls[0].ContextSize;
        long last = calls[^1].ContextSize;
        return Math.Max(0, last - first);
    }
}
