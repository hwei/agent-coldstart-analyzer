using ColdStartAnalyzer;
using Xunit;

namespace ColdStartAnalyzer.Tests;

public class SessionScanReportBuilderTests
{
    [Fact]
    public void Build_UsesHighestCostIntervalPerSession_ThenBurdenRatioTieBreaker()
    {
        var options = new ScanRangeOptions(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            @"F:\repo",
            0,
            @"F:\claude",
            @"F:\codex");

        var sessionA = new AnalyzedSession(
            new DiscoveredSession(TranscriptSource.ClaudeCode, "A", new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero), @"F:\a.jsonl"),
            new List<IntervalResult>
            {
                Interval(0, 600, 0.8),
                Interval(1, 1000, 0.4),
                Interval(2, 1000, 0.7),
            });
        var sessionB = new AnalyzedSession(
            new DiscoveredSession(TranscriptSource.ClaudeCode, "B", new DateTimeOffset(2026, 3, 3, 0, 0, 0, TimeSpan.Zero), @"F:\b.jsonl"),
            new List<IntervalResult>
            {
                Interval(0, 1200, 0.2),
            });

        var report = SessionScanReportBuilder.Build(options, [sessionA, sessionB], []);
        var ranked = report.Sources.Claude.RankedSessions;

        Assert.Equal(2, ranked.Count);
        Assert.Equal("B", ranked[0].SessionId);
        Assert.Equal(1200, ranked[0].SessionScore);
        Assert.Equal("A", ranked[1].SessionId);
        Assert.Equal(1000, ranked[1].SessionScore);
        Assert.Equal(0.7, ranked[1].RepresentativeInterval.BurdenRatio);
    }

    [Fact]
    public void Build_SeparatesSources_AndAppliesMinCostFilter()
    {
        var options = new ScanRangeOptions(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            @"F:\repo",
            900,
            @"F:\claude",
            @"F:\codex");

        var claude = new AnalyzedSession(
            new DiscoveredSession(TranscriptSource.ClaudeCode, "claude-1", new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero), @"F:\c1.jsonl"),
            new List<IntervalResult> { Interval(0, 1000, 0.4) });
        var codexBelow = new AnalyzedSession(
            new DiscoveredSession(TranscriptSource.Codex, "codex-1", new DateTimeOffset(2026, 3, 4, 0, 0, 0, TimeSpan.Zero), @"F:\x1.jsonl"),
            new List<IntervalResult> { Interval(0, 700, 0.9) });
        var codexAbove = new AnalyzedSession(
            new DiscoveredSession(TranscriptSource.Codex, "codex-2", new DateTimeOffset(2026, 3, 5, 0, 0, 0, TimeSpan.Zero), @"F:\x2.jsonl"),
            new List<IntervalResult> { Interval(0, 950, 0.1) });

        var report = SessionScanReportBuilder.Build(options, [claude, codexBelow, codexAbove], []);

        Assert.Single(report.Sources.Claude.RankedSessions);
        Assert.Equal("claude-1", report.Sources.Claude.RankedSessions[0].SessionId);
        Assert.Single(report.Sources.Codex.RankedSessions);
        Assert.Equal("codex-2", report.Sources.Codex.RankedSessions[0].SessionId);
        Assert.Equal(2, report.Sources.Codex.SessionCount);
    }

    [Fact]
    public void Build_PreservesFailures()
    {
        var options = new ScanRangeOptions(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            @"F:\repo",
            0,
            @"F:\claude",
            @"F:\codex");
        var failures = new List<ScanFailure>
        {
            new()
            {
                Source = "claude",
                TranscriptPath = @"F:\bad.jsonl",
                Error = "Access denied",
            },
        };

        var report = SessionScanReportBuilder.Build(options, [], failures);
        Assert.Single(report.Failures);
        Assert.Equal("claude", report.Failures[0].Source);
        Assert.Equal(@"F:\bad.jsonl", report.Failures[0].TranscriptPath);
    }

    private static IntervalResult Interval(int index, long cost, double burden)
    {
        return new IntervalResult
        {
            IntervalIndex = index,
            UserPrompt = "prompt",
            StartTime = "2026-03-01T00:00:00Z",
            EndTime = "2026-03-01T00:01:00Z",
            ColdStartCostTokens = cost,
            AgentOutputTokens = 100,
            BurdenRatio = burden,
            SubagentCount = 0,
        };
    }
}
