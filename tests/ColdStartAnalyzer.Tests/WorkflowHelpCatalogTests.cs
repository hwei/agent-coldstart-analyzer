using ColdStartAnalyzer;
using Xunit;

namespace ColdStartAnalyzer.Tests;

public class WorkflowHelpCatalogTests
{
    [Fact]
    public void Catalog_ExposesExpectedWorkflowNames()
    {
        Assert.Contains("suspicious-session-triage", WorkflowHelpCatalog.Names);
        Assert.Contains("doc-gap-review", WorkflowHelpCatalog.Names);
    }

    [Fact]
    public void SuspiciousSessionTriage_HelpAlignsWithScanReportModel()
    {
        Assert.True(WorkflowHelpCatalog.TryGet("suspicious-session-triage", out var text));
        Assert.Contains("coldstart-analyzer help suspicious-session-triage", text);
        Assert.Contains("ranked_sessions", text);
        Assert.Contains("session, not by interval", text);
        Assert.Contains("Claude Code and Codex separately", text);
    }

    [Fact]
    public void DocGapReview_HelpContainsRequiredOutputContract()
    {
        Assert.True(WorkflowHelpCatalog.TryGet("doc-gap-review", out var text));
        Assert.Contains("coldstart-analyzer help doc-gap-review", text);
        Assert.Contains("root_cause_guess", text);
        Assert.Contains("doc_gap_candidates", text);
        Assert.Contains("non_doc_factors", text);
        Assert.Contains("recommended_doc_targets", text);
        Assert.Contains("confidence", text);
    }
}
