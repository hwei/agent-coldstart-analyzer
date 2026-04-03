namespace ColdStartAnalyzer;

public static class SessionScanReportBuilder
{
    public static ScanRangeReport Build(
        ScanRangeOptions options,
        IReadOnlyList<AnalyzedSession> analyzedSessions,
        IReadOnlyList<ScanFailure> failures)
    {
        var claudeSessions = analyzedSessions.Where(x => x.Session.Source == TranscriptSource.ClaudeCode).ToList();
        var codexSessions = analyzedSessions.Where(x => x.Session.Source == TranscriptSource.Codex).ToList();

        return new ScanRangeReport
        {
            TimeWindow = new ScanTimeWindow
            {
                From = options.FromDate.ToString("yyyy-MM-dd"),
                To = options.ToDate.ToString("yyyy-MM-dd"),
            },
            ProjectPath = options.ProjectPath,
            Sources = new ScanSources
            {
                Claude = BuildSource(claudeSessions, options.MinCost),
                Codex = BuildSource(codexSessions, options.MinCost),
            },
            Failures = failures.ToList(),
        };
    }

    private static ScanSourceReport BuildSource(List<AnalyzedSession> sessions, long minCost)
    {
        var ranked = new List<RankedSession>();
        int intervalCount = 0;

        foreach (var analyzed in sessions)
        {
            intervalCount += analyzed.Intervals.Count;
            if (analyzed.Intervals.Count == 0)
            {
                continue;
            }

            var representative = analyzed.Intervals
                .OrderByDescending(x => x.ColdStartCostTokens)
                .ThenByDescending(x => x.BurdenRatio)
                .First();

            if (representative.ColdStartCostTokens < minCost)
            {
                continue;
            }

            ranked.Add(new RankedSession
            {
                SessionId = analyzed.Session.SessionId,
                SessionTime = SessionFormatting.ToIsoUtc(analyzed.Session.SessionTime),
                TranscriptPath = analyzed.Session.TranscriptPath,
                SessionScore = representative.ColdStartCostTokens,
                IntervalCount = analyzed.Intervals.Count,
                RepresentativeInterval = representative,
            });
        }

        ranked = ranked
            .OrderByDescending(x => x.SessionScore)
            .ThenByDescending(x => x.RepresentativeInterval.BurdenRatio)
            .ThenByDescending(x => x.SessionTime)
            .ToList();

        return new ScanSourceReport
        {
            SessionCount = sessions.Count,
            IntervalCount = intervalCount,
            RankedSessions = ranked,
        };
    }
}
