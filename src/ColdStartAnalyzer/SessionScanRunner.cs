namespace ColdStartAnalyzer;

public static class SessionScanRunner
{
    public static ScanRangeReport Run(ScanRangeOptions options)
    {
        var (discoveredSessions, discoveryFailures) = TranscriptDiscovery.Discover(options);
        var analyzedSessions = new List<AnalyzedSession>();
        var failures = discoveryFailures.ToList();

        foreach (var session in discoveredSessions)
        {
            try
            {
                var intervals = TranscriptAnalyzer.Analyze(session.TranscriptPath);
                analyzedSessions.Add(new AnalyzedSession(session, intervals));
            }
            catch (Exception ex)
            {
                failures.Add(new ScanFailure
                {
                    Source = session.Source == TranscriptSource.ClaudeCode ? "claude" : "codex",
                    TranscriptPath = session.TranscriptPath,
                    Error = ex.Message,
                });
            }
        }

        return SessionScanReportBuilder.Build(options, analyzedSessions, failures);
    }
}
