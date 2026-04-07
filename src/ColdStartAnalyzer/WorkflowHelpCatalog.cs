namespace ColdStartAnalyzer;

public static class WorkflowHelpCatalog
{
    private static readonly Dictionary<string, string> HelpByName = new(StringComparer.OrdinalIgnoreCase)
    {
        ["suspicious-session-triage"] = SuspiciousSessionTriage,
        ["doc-gap-review"] = DocGapReview,
    };

    public static IReadOnlyList<string> Names => ["suspicious-session-triage", "doc-gap-review"];

    public static bool TryGet(string workflowName, out string text)
    {
        return HelpByName.TryGetValue(workflowName, out text!);
    }

    private const string SuspiciousSessionTriage = """
Workflow: suspicious-session-triage

Invocation
- coldstart-analyzer help suspicious-session-triage

Purpose
- Select a small number of representative suspicious sessions from a scan report.

When To Use
- Use after `scan range` when you want one to three sessions for deeper review.

Required Inputs
- One scan report JSON.
- Optional target source (`claude` or `codex`).

Core Rules
- Rank by session, not by interval.
- Use `sources.<source>.ranked_sessions` as the canonical ranking.
- Review Claude Code and Codex separately before mixed final selection.
- Do not compare Claude and Codex token values as if they were normalized.

Steps
1. Read `sources.claude.ranked_sessions` and `sources.codex.ranked_sessions`.
2. Prefer top-ranked sessions in each source.
3. Inspect each representative interval prompt and metric values.
4. Select up to three sessions total for deeper analysis.

Output Expectations
- For each selected session, return:
  - `source`
  - `session_id`
  - `why_selected`
  - `representative_interval_summary`
""";

    private const string DocGapReview = """
Workflow: doc-gap-review

Invocation
- coldstart-analyzer help doc-gap-review

Purpose
- Judge whether a suspicious session likely reflects missing or weak project documentation.

When To Use
- Use after selecting one representative suspicious session.

Required Inputs
- One ranked session from a scan report.
- The session transcript.
- Project `AGENTS.md`.
- Project `README` or docs.
- Optional related spec/design documents.

Core Rules
- Separate documentation gaps from intrinsic task complexity and runtime instability.
- Ground conclusions in transcript evidence around the representative interval.

Steps
1. Read the representative interval prompt and metrics.
2. Inspect transcript context around that interval.
3. Identify where exploration cost was spent.
4. Check whether needed knowledge already exists in docs.
5. Separate documentation gaps from non-doc factors.
6. Propose concrete document targets.
7. Report confidence.

Output Expectations
- Return:
  - `root_cause_guess`
  - `doc_gap_candidates`
  - `non_doc_factors`
  - `recommended_doc_targets`
  - `confidence`
""";
}
